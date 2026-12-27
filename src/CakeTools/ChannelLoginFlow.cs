using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class ChannelLoginFlow : IChannelLoginFlow, IAsyncDisposable
{
	private sealed record Reply(int Status, byte[] Body, Uri? Location)
	{
		public override string ToString()
		{
			return "Reply { response = [redacted] }";
		}
	}

	private sealed record JsonReply(int Status, JsonObject Json)
	{
		public override string ToString()
		{
			return "JsonReply { response = [redacted] }";
		}
	}

	private const string Mpay = "https://service.mkey.163.com";

	private const string Callback = "https://m.4399api.com/openapi/oauth-callback.html?gamekey=44770&game_key=115716";

	private const string Login4399 = "https://ptlogin.4399.com/oauth2/loginAndAuthorize.do?channel=&sdk=op&sdk_version=3.18.0.682";

	private readonly HttpClient http;

	private readonly SemaphoreSlim gate = new SemaphoreSlim(1, 1);

	private CookieContainer cookies = new CookieContainer();

	private string provider = "";

	private string identifier = "";

	private string password = "";

	private string device = "";

	private string deviceKey = "";

	private string unique = "";

	private string captcha = "";

	private JsonObject? oauth;

	private ChannelChallenge? challenge;

	private Func<CancellationToken, Task<ChannelLoginStep>>? resume;

	private DateTimeOffset expires;

	private int attempts;

	private bool active;

	private bool disposed;

	internal Func<DateTimeOffset> UtcNow { get; set; } = () => DateTimeOffset.UtcNow;

	public ChannelLoginFlow(HttpMessageHandler? handler = null)
	{
		http = new HttpClient(handler ?? new NetworkLoggingHandler(new HttpClientHandler
		{
			AllowAutoRedirect = false,
			UseCookies = false,
			AutomaticDecompression = (DecompressionMethods.GZip | DecompressionMethods.Deflate)
		}), handler == null)
		{
			Timeout = TimeSpan.FromSeconds(30.0)
		};
	}

	public Task<ChannelLoginStep> Begin(string provider, string identifier, string password, CancellationToken ct)
	{
		return Execute(async delegate(CancellationToken token)
		{
			Clear();
			bool flag;
			switch (provider)
			{
			case "email":
			case "4399":
			case "phone":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (!flag)
			{
				throw new AuthFailure("不支持的登录渠道。");
			}
			if (string.IsNullOrWhiteSpace(identifier) || identifier.Length > 320 || password.Length > 1024 || (provider != "phone" && password.Length == 0))
			{
				throw new AuthFailure("请填写有效的账号和密码。");
			}
			flag = provider == "phone";
			if (flag)
			{
				int length = identifier.Length;
				bool flag2 = ((length < 5 || length > 20) ? true : false);
				flag = flag2 || identifier.Any((char c) => !char.IsAsciiDigit(c) && c != '+');
			}
			if (flag)
			{
				throw new AuthFailure("请输入有效的手机号码。");
			}
			this.provider = provider;
			this.identifier = identifier;
			this.password = ((provider == "phone") ? "" : password);
			active = true;
			expires = UtcNow().AddMinutes(5.0);
			attempts = 1;
			return (provider == "4399") ? (await Prepare4399(token)) : (await Register(token));
		}, ct, check: false);
	}

	public Task<ChannelLoginStep> Continue(string answer, CancellationToken ct)
	{
		return Execute(async delegate(CancellationToken token)
		{
			if (answer.Length > 256)
			{
				throw new AuthFailure("验证输入过长。");
			}
			if (challenge?.Kind == "external-verification")
			{
				return await (resume ?? throw new AuthFailure("无法恢复验证。"))(token);
			}
			if (provider == "4399" && challenge?.Kind == "image-captcha")
			{
				if (string.IsNullOrWhiteSpace(answer))
				{
					throw new AuthFailure("请输入图片验证码。");
				}
				return await LoginWithCaptcha(answer.Trim(), token);
			}
			bool flag = provider == "phone";
			if (flag)
			{
				string text = challenge?.Kind;
				bool flag2 = ((text == "sms" || text == "upstream-sms") ? true : false);
				flag = flag2;
			}
			if (flag)
			{
				return await VerifySms((challenge.Kind == "sms") ? answer.Trim() : "", token);
			}
			throw new AuthFailure("没有可继续的验证步骤。");
		}, ct);
	}

	public Task<ChannelLoginStep> Refresh(CancellationToken ct)
	{
		return Execute(async delegate(CancellationToken token)
		{
			if (challenge?.Kind == "external-verification")
			{
				return await (resume ?? throw new AuthFailure("无法恢复验证。"))(token);
			}
			if (provider == "4399" && challenge?.Kind == "image-captcha")
			{
				return await Captcha(token);
			}
			bool flag = provider == "phone";
			if (flag)
			{
				string text = challenge?.Kind;
				bool flag2 = ((text == "sms" || text == "upstream-sms") ? true : false);
				flag = flag2;
			}
			if (flag)
			{
				return await SendSms(token);
			}
			throw new AuthFailure("没有可刷新的验证步骤。");
		}, ct);
	}

	private async Task<ChannelLoginStep> Execute(Func<CancellationToken, Task<ChannelLoginStep>> action, CancellationToken ct, bool check = true)
	{
		await gate.WaitAsync(ct);
		try
		{
			ObjectDisposedException.ThrowIf(disposed, this);
			ct.ThrowIfCancellationRequested();
			if (check)
			{
				CheckAlive();
				if (++attempts > 8)
				{
					throw new AuthFailure("验证尝试次数已达上限，请重新登录。");
				}
			}
			using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
			deadline.CancelAfter(check ? (expires - UtcNow()) : TimeSpan.FromMinutes(5.0));
			ChannelLoginStep obj = await action(deadline.Token);
			CheckAlive();
			if ((object)obj.Session != null)
			{
				Clear();
			}
			return obj;
		}
		catch (JsonException)
		{
			Clear();
			throw new AuthFailure("渠道响应格式无效；未创建会话。");
		}
		catch (HttpRequestException)
		{
			Clear();
			throw new AuthFailure("渠道网络请求失败；未创建会话。");
		}
		catch
		{
			Clear();
			throw;
		}
		finally
		{
			gate.Release();
		}
	}

	private void CheckAlive()
	{
		if (!active || UtcNow() >= expires)
		{
			throw new AuthFailure("登录验证已过期或已结束，请重新登录。");
		}
	}

	private void Clear()
	{
		active = false;
		identifier = (password = (device = (deviceKey = (unique = (captcha = "")))));
		oauth = null;
		challenge = null;
		resume = null;
		cookies = new CookieContainer();
	}

	private ChannelLoginStep Ask(ChannelChallenge value)
	{
		challenge = value;
		return new ChannelLoginStep(null, value);
	}

	private static Dictionary<string, string> Base()
	{
		return new Dictionary<string, string>
		{
			["app_channel"] = "netease",
			["app_mode"] = "2",
			["app_type"] = "games",
			["arch"] = "win_x64",
			["cv"] = "c4.2.0",
			["mcount_app_key"] = "EEkEEXLymcNjM42yLY3Bn6AO15aGy4yq",
			["mcount_transaction_id"] = "0",
			["process_id"] = "1000",
			["sv"] = "10.0.22621",
			["updater_cv"] = "c1.0.0",
			["game_id"] = "x19",
			["gv"] = "c1.25.0"
		};
	}

	private static string Text(JsonNode? node, string key)
	{
		return node?[key]?.ToString() ?? "";
	}

	private static string Required(JsonNode? node, string key)
	{
		string text = Text(node, key);
		if (text.Length == 0 || text.Length > 16384)
		{
			throw new AuthFailure("渠道响应缺少必要字段；未创建会话。");
		}
		return text;
	}

	private static string Required4399(JsonNode? node, string key)
	{
		string text = Text(node, key);
		if (text.Length == 0 || text.Length > 16384)
		{
			throw new AuthFailure("4399 回调缺少有效的 " + key + "；未创建会话。");
		}
		return text;
	}

	private async Task<ChannelLoginStep> Register(CancellationToken ct)
	{
		unique = Guid.NewGuid().ToString("N");
		Dictionary<string, string> dictionary = Base();
		dictionary["unique_id"] = unique;
		dictionary["brand"] = "Microsoft";
		dictionary["device_model"] = "pc_mode";
		dictionary["device_name"] = "CakeTools-PC";
		dictionary["device_type"] = "Computer";
		dictionary["init_urs_device"] = "0";
		dictionary["mac"] = string.Join(":", from b in RandomNumberGenerator.GetBytes(6)
			select b.ToString("x2"));
		dictionary["resolution"] = "1920x1080";
		dictionary["system_name"] = "windows";
		dictionary["system_version"] = "10.0.22621";
		JsonReply jsonReply = await PostMpay("/mpay/games/x19/devices", dictionary, ct);
		if (External(jsonReply.Json, Register, out ChannelLoginStep step))
		{
			return step;
		}
		EnsureOk(jsonReply);
		device = Required(jsonReply.Json["device"], "id");
		deviceKey = Required(jsonReply.Json["device"], "key");
		if (device.Any((char c) => !char.IsAsciiLetterOrDigit(c) && c != '-' && c != '_'))
		{
			throw new AuthFailure("渠道设备 ID 无效。");
		}
		return (!(provider == "email")) ? (await SendSms(ct)) : (await Email(ct));
	}

	private async Task<ChannelLoginStep> Email(CancellationToken ct)
	{
		JsonObject jsonObject = new JsonObject
		{
			["username"] = identifier,
			["password"] = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(password))).ToLowerInvariant(),
			["unique_id"] = unique
		};
		byte[] array;
		try
		{
			array = Convert.FromHexString(deviceKey);
		}
		catch (FormatException)
		{
			throw new AuthFailure("渠道设备密钥无效。");
		}
		Dictionary<string, string> dictionary = Base();
		try
		{
			int num = array.Length;
			if ((num != 16 && num != 24 && num != 32) || 1 == 0)
			{
				throw new AuthFailure("渠道设备密钥无效。");
			}
			using Aes aes = Aes.Create();
			aes.Key = array;
			dictionary["params"] = Convert.ToHexString(aes.EncryptEcb(Encoding.UTF8.GetBytes(jsonObject.ToJsonString()), PaddingMode.PKCS7)).ToLowerInvariant();
		}
		finally
		{
			CryptographicOperations.ZeroMemory(array);
		}
		dictionary["unique_id"] = unique;
		dictionary["un"] = Convert.ToBase64String(Encoding.UTF8.GetBytes(identifier));
		dictionary["opt_fields"] = "nickname,avatar,realname_status,mobile_bind_status,mask_related_mobile,related_login_status";
		JsonReply jsonReply = await PostMpay("/mpay/games/x19/devices/" + device + "/users", dictionary, ct);
		if (External(jsonReply.Json, Email, out ChannelLoginStep step))
		{
			return step;
		}
		EnsureOk(jsonReply);
		return MpaySession(jsonReply.Json);
	}

	private async Task<ChannelLoginStep> SendSms(CancellationToken ct)
	{
		Dictionary<string, string> dictionary = Base();
		dictionary["device_id"] = device;
		dictionary["mobile"] = identifier;
		JsonReply jsonReply = await PostMpay("/mpay/api/users/login/mobile/get_sms", dictionary, ct);
		if (External(jsonReply.Json, SendSms, out ChannelLoginStep step))
		{
			return step;
		}
		if (Text(jsonReply.Json, "code") == "1373")
		{
			return Ask(new ChannelChallenge("upstream-sms", "请使用该手机发送指定短信，然后点击继续检查。", null, Required(jsonReply.Json["reply_sms"], "number"), Required(jsonReply.Json["reply_sms"], "content")));
		}
		EnsureOk(jsonReply);
		return Ask(new ChannelChallenge("sms", "请输入手机收到的短信验证码。"));
	}

	private async Task<ChannelLoginStep> VerifySms(string code, CancellationToken ct)
	{
		Dictionary<string, string> dictionary = Base();
		dictionary["device_id"] = device;
		dictionary["mobile"] = identifier;
		dictionary["smscode"] = code;
		dictionary["up_content"] = ((challenge?.Kind == "upstream-sms") ? (challenge.Content ?? "") : "");
		JsonReply jsonReply = await PostMpay("/mpay/api/users/login/mobile/verify_sms", dictionary, ct);
		ChannelChallenge originalChallenge = challenge;
		if (External(jsonReply.Json, delegate(CancellationToken token)
		{
			challenge = originalChallenge;
			return VerifySms(code, token);
		}, out ChannelLoginStep step))
		{
			return step;
		}
		if (!Ok(jsonReply))
		{
			string text = challenge?.Kind;
			if ((text == "sms" || text == "upstream-sms") ? true : false)
			{
				return Ask(challenge with
				{
					Message = "短信验证未通过，请检查后重试。"
				});
			}
			EnsureOk(jsonReply);
		}
		string ticket = Required(jsonReply.Json, "ticket");
		return await FinishPhone(ticket, ct);
	}

	private async Task<ChannelLoginStep> FinishPhone(string ticket, CancellationToken ct)
	{
		Dictionary<string, string> dictionary = Base();
		dictionary["device_id"] = device;
		dictionary["ticket"] = ticket;
		dictionary["opt_fields"] = "nickname,avatar,realname_status,mobile_bind_status,mask_related_mobile,related_login_status";
		JsonReply jsonReply = await PostMpay("/mpay/api/users/login/mobile/finish?un=" + Uri.EscapeDataString(Convert.ToBase64String(Encoding.UTF8.GetBytes(identifier))), dictionary, ct);
		if (External(jsonReply.Json, (CancellationToken token) => FinishPhone(ticket, token), out ChannelLoginStep step))
		{
			return step;
		}
		EnsureOk(jsonReply);
		return MpaySession(jsonReply.Json);
	}

	private ChannelLoginStep MpaySession(JsonObject json)
	{
		string text = Required(json["user"], "id");
		string text2 = Required(json["user"], "token");
		return new ChannelLoginStep(new ChannelSession(new JsonObject
		{
			["gameid"] = "x19",
			["login_channel"] = "netease",
			["app_channel"] = "netease",
			["platform"] = "pc",
			["sdkuid"] = text,
			["sessionid"] = text2,
			["sdk_version"] = "4.2.0",
			["udid"] = Guid.NewGuid().ToString("N").ToUpperInvariant(),
			["deviceid"] = device,
			["aim_info"] = "{\"aim\":\"127.0.0.1\",\"country\":\"CN\",\"tz\":\"+0800\",\"tzid\":\"\"}"
		}.ToJsonString(), text, "netease", UtcNow()), null);
	}

	private bool External(JsonObject json, Func<CancellationToken, Task<ChannelLoginStep>> retry, out ChannelLoginStep? step)
	{
		step = null;
		if (Text(json, "code") != "1351")
		{
			return false;
		}
		if (!Uri.TryCreate(Required(json, "verify_url"), UriKind.Absolute, out Uri result) || !SafeVerification(result))
		{
			throw new AuthFailure("渠道要求额外验证，但验证地址不在安全允许列表。");
		}
		resume = retry;
		step = Ask(new ChannelChallenge("external-verification", "请在浏览器完成官方验证后继续；本工具不会绕过浏览器安全验证。", null, null, null, result.AbsoluteUri));
		return true;
	}

	private async Task<ChannelLoginStep> Prepare4399(CancellationToken ct)
	{
		Reply reply = await Send(new Uri("https://m.4399api.com/openapi/oauth-callback.html?gamekey=44770&game_key=115716"), null, ct);
		EnsureHttp(reply.Status);
		oauth = Parse(reply.Body);
		Uri uri = new Uri(Required(oauth, "result"), UriKind.Absolute);
		if (!Allowed(uri) || uri.Host != "ptlogin.4399.com")
		{
			throw new AuthFailure("4399 OAuth 地址不受信任。");
		}
		Dictionary<string, string> dictionary = Query(uri);
		if (!dictionary.TryGetValue("client_id", out var value) || value.Length == 0 || !dictionary.TryGetValue("state", out var value2) || value2.Length == 0)
		{
			throw new AuthFailure("4399 OAuth 参数不完整。");
		}
		oauth = new JsonObject
		{
			["client_id"] = value,
			["state"] = value2,
			["ref"] = dictionary.GetValueOrDefault("ref", "")
		};
		EnsureHttp((await Send(uri, null, ct, follow: true)).Status);
		return await Captcha(ct);
	}

	private async Task<ChannelLoginStep> Captcha(CancellationToken ct)
	{
		captcha = Guid.NewGuid().ToString("N").ToUpperInvariant();
		Reply obj = await Send(new Uri("https://ptlogin.4399.com/ptlogin/captcha.do?captchaId=" + captcha), null, ct);
		EnsureHttp(obj.Status);
		byte[] body = obj.Body;
		string text = CaptchaMime(body);
		return Ask(new ChannelChallenge("image-captcha", "请手动输入图片验证码。", "data:" + text + ";base64," + Convert.ToBase64String(body)));
	}

	internal static string CaptchaMime(byte[] bytes)
	{
		Span<byte> span = bytes.AsSpan();
		int num = 0;
		int num2 = 0;
		string text = "";
		if (span.Length > 262144)
		{
			throw new AuthFailure("验证码图片过大。");
		}
		bool flag;
		if (span.Length >= 33 && span.Slice(0, 8).SequenceEqual(new byte[8] { 137, 80, 78, 71, 13, 10, 26, 10 }) && BinaryPrimitives.ReadInt32BigEndian(span.Slice(8, 4)) == 13 && span.Slice(12, 4).SequenceEqual("IHDR"u8))
		{
			num = BinaryPrimitives.ReadInt32BigEndian(span.Slice(16, 4));
			num2 = BinaryPrimitives.ReadInt32BigEndian(span.Slice(20, 4));
			text = "image/png";
			int num3;
			for (int i = 8; i + 12 <= span.Length; i += num3 + 12)
			{
				num3 = BinaryPrimitives.ReadInt32BigEndian(span.Slice(i, 4));
				if (num3 < 0 || num3 > span.Length - i - 12)
				{
					throw new AuthFailure("验证码 PNG 数据无效。");
				}
				if (span.Slice(i + 4, 4).SequenceEqual("acTL"u8))
				{
					throw new AuthFailure("不支持动态验证码图片。");
				}
			}
		}
		else if (span.Length > 4 && span[0] == byte.MaxValue && span[1] == 216)
		{
			int j = 2;
			while (j + 4 <= span.Length && span[j++] == byte.MaxValue)
			{
				for (; j < span.Length && span[j] == byte.MaxValue; j++)
				{
				}
				if (j + 3 > span.Length)
				{
					break;
				}
				byte b = span[j++];
				if ((uint)(b - 217) <= 1u)
				{
					break;
				}
				if ((b < 208 || b > 215) && b != 1)
				{
					int num4 = BinaryPrimitives.ReadUInt16BigEndian(span.Slice(j, 2));
					if (num4 < 2 || num4 > span.Length - j)
					{
						break;
					}
					flag = (uint)(b - 192) <= 2u;
					if (flag && num4 >= 8)
					{
						num2 = BinaryPrimitives.ReadUInt16BigEndian(span.Slice(j + 3, 2));
						num = BinaryPrimitives.ReadUInt16BigEndian(span.Slice(j + 5, 2));
						text = "image/jpeg";
						break;
					}
					j += num4;
				}
			}
		}
		flag = text.Length == 0;
		if (!flag)
		{
			bool flag2 = ((num < 1 || num > 2048) ? true : false);
			flag = flag2;
		}
		bool flag3 = flag;
		if (!flag3)
		{
			bool flag2 = ((num2 < 1 || num2 > 2048) ? true : false);
			flag3 = flag2;
		}
		if (flag3 || (long)num * (long)num2 > 1000000)
		{
			throw new AuthFailure("验证码图片格式或尺寸无效；可能需要浏览器安全验证。");
		}
		return text;
	}

	private async Task<ChannelLoginStep> LoginWithCaptcha(string answer, CancellationToken ct)
	{
		Dictionary<string, string> nameValueCollection = new Dictionary<string, string>
		{
			["auth_action"] = "ORILOGIN",
			["bizId"] = "2100001792",
			["captcha"] = answer,
			["captcha_id"] = captcha,
			["client_id"] = Required(oauth, "client_id"),
			["isInputRealname"] = "false",
			["isVaildRealname"] = "false",
			["password"] = password,
			["redirect_uri"] = "https://m.4399api.com/openapi/oauth-callback.html?gamekey=44770&game_key=115716",
			["ref"] = Text(oauth, "ref"),
			["response_type"] = "TOKEN",
			["scope"] = "basic",
			["sec"] = "0",
			["state"] = Required(oauth, "state"),
			["username"] = identifier
		};
		Reply reply = await Send(new Uri("https://ptlogin.4399.com/oauth2/loginAndAuthorize.do?channel=&sdk=op&sdk_version=3.18.0.682"), new FormUrlEncodedContent(nameValueCollection), ct);
		if (Encoding.UTF8.GetString(reply.Body).Contains("验证码错误", StringComparison.Ordinal))
		{
			return await Captcha(ct);
		}
		bool flag = (object)reply.Location == null;
		if (!flag)
		{
			int status = reply.Status;
			bool flag2 = ((status < 300 || status > 399) ? true : false);
			flag = flag2;
		}
		if (flag)
		{
			throw new AuthFailure("4399 未明确完成 HTTP 授权；账号错误或额外浏览器验证不能自动处理。");
		}
		Uri uri = new Uri(new Uri("https://ptlogin.4399.com/oauth2/loginAndAuthorize.do?channel=&sdk=op&sdk_version=3.18.0.682"), reply.Location);
		if (!Allowed(uri) || uri.Host != "m.4399api.com" || uri.AbsolutePath != "/openapi/oauth-callback.html")
		{
			throw new AuthFailure("4399 返回了非预期授权回调；未创建会话。");
		}
		Reply obj = await Send(uri, null, ct, follow: true);
		EnsureHttp(obj.Status);
		JsonNode node = Parse(obj.Body)["result"] ?? throw new AuthFailure("4399 回调未包含登录结果；未创建会话。");
		string uid = Required4399(node, "uid");
		string text = Required4399(node, "state");
		JsonObject sauth = new JsonObject
		{
			["aim_info"] = "{\"aim\":\"127.0.0.1\",\"country\":\"CN\",\"tz\":\"+0800\",\"tzid\":\"\"}",
			["realname"] = "{\"realname_type\":2}",
			["app_channel"] = "4399com",
			["platform"] = "ad",
			["client_login_sn"] = "4399_Gen",
			["gameid"] = "x19",
			["login_channel"] = "4399com",
			["sdk_version"] = "3.12.2",
			["sdkuid"] = uid,
			["sessionid"] = text,
			["udid"] = Guid.NewGuid().ToString("N").Substring(0, 16),
			["deviceid"] = "4399_Gen"
		};
		Reply obj2 = await Send(new Uri("https://mgbsdk.matrix.netease.com/x19/sdk/uni_sauth"), new StringContent(sauth.ToJsonString(), Encoding.UTF8, "application/json"), ct);
		EnsureHttp(obj2.Status);
		string text2 = Text(Parse(obj2.Body), "code");
		if (text2 != "200")
		{
			throw new AuthFailure("4399 会话校验未通过（code=" + ChannelAuth.NumericCode(text2) + "）；可能需要重新登录或完成额外验证。未创建会话。");
		}
		return new ChannelLoginStep(new ChannelSession(sauth.ToJsonString(), uid, "4399com", UtcNow()), null);
	}

	private static Dictionary<string, string> Query(Uri uri)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.Ordinal);
		string[] array = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split('=', 2);
			string key = Uri.UnescapeDataString(array2[0].Replace('+', ' '));
			if (!dictionary.TryAdd(key, (array2.Length == 2) ? Uri.UnescapeDataString(array2[1].Replace('+', ' ')) : ""))
			{
				throw new AuthFailure("OAuth 参数重复。");
			}
		}
		return dictionary;
	}

	private async Task<JsonReply> PostMpay(string path, Dictionary<string, string> form, CancellationToken ct)
	{
		Reply reply = await Send(new Uri("https://service.mkey.163.com" + path), new FormUrlEncodedContent(form), ct);
		return new JsonReply(reply.Status, Parse(reply.Body));
	}

	private static JsonObject Parse(byte[] bytes)
	{
		return (JsonNode.Parse(bytes) as JsonObject) ?? throw new AuthFailure("渠道响应格式无效。");
	}

	private static bool Ok(JsonReply reply)
	{
		int status = reply.Status;
		if (status >= 200 && status < 300)
		{
			if (reply.Json["code"] != null)
			{
				return Text(reply.Json, "code") == "0";
			}
			return true;
		}
		return false;
	}

	private static void EnsureOk(JsonReply reply)
	{
		if (!Ok(reply))
		{
			throw new AuthFailure("渠道拒绝登录请求（code=" + ChannelAuth.NumericCode(Text(reply.Json, "code")) + "）；未创建会话。");
		}
	}

	private static void EnsureHttp(int status)
	{
		if ((status < 200 || status >= 300) ? true : false)
		{
			throw new AuthFailure($"渠道返回 HTTP {status}；未创建会话。");
		}
	}

	internal static bool SafeVerification(Uri uri)
	{
		bool flag = uri.IsAbsoluteUri && uri.Scheme == "https" && uri.Port == 443 && uri.UserInfo.Length == 0 && uri.AbsoluteUri.Length <= 8192 && uri.Fragment.Length == 0;
		if (flag)
		{
			bool flag2;
			switch (uri.Host)
			{
			case "service.mkey.163.com":
			case "reg.163.com":
			case "m.reg.163.com":
			case "id.163.com":
			case "dl.reg.163.com":
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			flag = flag2;
		}
		return flag;
	}

	private static bool Allowed(Uri uri)
	{
		bool flag = uri.Scheme == "https" && uri.Port == 443 && uri.UserInfo.Length == 0;
		if (flag)
		{
			bool flag2;
			switch (uri.Host)
			{
			case "service.mkey.163.com":
			case "ptlogin.4399.com":
			case "m.4399api.com":
			case "mgbsdk.matrix.netease.com":
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			flag = flag2;
		}
		return flag;
	}

	private async Task<Reply> Send(Uri uri, HttpContent? content, CancellationToken ct, bool follow = false)
	{
		int redirects = 0;
		while (true)
		{
			CheckAlive();
			ct.ThrowIfCancellationRequested();
			if (!Allowed(uri))
			{
				break;
			}
			using (HttpRequestMessage request = new HttpRequestMessage((content == null) ? HttpMethod.Get : HttpMethod.Post, uri)
			{
				Content = content
			})
			{
				request.Headers.UserAgent.ParseAdd((provider == "4399") ? "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/129.0.0.0 Safari/537.36" : "WPFLauncher/0.0.0.0");
				if (uri.Host == "ptlogin.4399.com")
				{
					request.Headers.Referrer = new Uri("https://ptlogin.4399.com/");
					if (content != null)
					{
						request.Headers.TryAddWithoutValidation("Origin", "https://ptlogin.4399.com");
					}
				}
				string cookieHeader = cookies.GetCookieHeader(uri);
				if (cookieHeader.Length != 0)
				{
					request.Headers.TryAddWithoutValidation("Cookie", cookieHeader);
				}
				using (HttpResponseMessage response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct))
				{
					Uri uri2 = response.RequestMessage?.RequestUri;
					if ((object)uri2 != null && uri2 != uri)
					{
						throw new AuthFailure("HTTP handler 不得自动重定向。");
					}
					if (response.Headers.TryGetValues("Set-Cookie", out IEnumerable<string> values))
					{
						foreach (string item in values)
						{
							try
							{
								cookies.SetCookies(uri, item);
							}
							catch (CookieException)
							{
								throw new AuthFailure("渠道 cookie 无效。");
							}
						}
					}
					Reply result;
					await using (Stream stream = await response.Content.ReadAsStreamAsync(ct))
					{
						byte[] body = await ChannelAuth.ReadBounded(stream, 1048576, ct);
						int statusCode = (int)response.StatusCode;
						if (!follow || content != null || statusCode < 300 || statusCode >= 400)
						{
							goto IL_03e8;
						}
						Uri location = response.Headers.Location;
						if ((object)location == null)
						{
							goto IL_03e8;
						}
						if (redirects >= 4)
						{
							throw new AuthFailure("渠道重定向次数过多。");
						}
						uri = new Uri(uri, location);
						goto end_IL_01dc;
						IL_03e8:
						result = new Reply(statusCode, body, response.Headers.Location);
					}
					int num;
					if (num == 2)
					{
						return result;
					}
					result = null;
					goto end_IL_0095;
					end_IL_01dc:;
				}
				end_IL_0095:;
			}
			redirects++;
		}
		content?.Dispose();
		throw new AuthFailure("渠道请求地址不在 HTTPS 允许列表。");
	}

	public async ValueTask DisposeAsync()
	{
		await gate.WaitAsync();
		try
		{
			if (!disposed)
			{
				disposed = true;
				Clear();
				http.Dispose();
			}
		}
		finally
		{
			gate.Release();
		}
	}
}
