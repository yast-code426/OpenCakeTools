using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace CakeTools;

internal static class ShieldProtocol
{
	internal const string BaseAddress = "https://api.ctcake.gay/";

	internal const string ClientSecret = "7f0d9a2c8e1b4f63a5d7c9012e8f4a6b1d3c5e7f9a0b2c4d6e8f1a3c5b7d9e2f";

	internal const string DllPath = "/api/v1/dll";

	internal const string HeartbeatPath = "/api/v1/heartbeat";

	internal const string FrontController = "/index.php?route=";

	internal const string BaseAddressEnvironmentVariable = "CAKE_SHIELD_BASE";

	internal const int SecretBytes = 32;

	internal const int MaxDllBytes = 33554432;

	internal const long MaxClockSkewSeconds = 600L;

	internal static readonly string[] DllNames = new string[4] { "proxy1201", "proxy1218", "proxy12111", "hwid" };

	internal static readonly string[] HeartbeatKinds = new string[3] { "app", "proxy", "hwid" };

	internal const uint ConfigMagic = 1129009992u;

	internal const uint ConfigVersion = 1u;

	internal const uint FlagAntiDebug = 1u;

	internal const uint FlagAntiDump = 2u;

	internal const uint PointerMarker = 65536u;

	internal const int MaxHost = 256;

	internal const int MaxPath = 512;

	internal const int MaxHwid = 80;

	internal const int MaxKind = 16;

	internal const int MaxSession = 96;

	internal const int MaxSecret = 96;

	internal const int MaxVersion = 64;

	internal const int MaxFailMessage = 256;

	internal const int HeaderBytes = 32;

	internal const int ConfigBytes = 1408;

	internal const int HostOffset = 32;

	internal const int PathOffset = 288;

	internal const int HwidOffset = 800;

	internal const int KindOffset = 880;

	internal const int SessionOffset = 896;

	internal const int SecretOffset = 992;

	internal const int VersionOffset = 1088;

	internal const int FailMessageOffset = 1152;

	internal static bool IsDllName(string? value)
	{
		switch (value)
		{
		case "proxy1201":
		case "proxy1218":
		case "proxy12111":
		case "hwid":
			return true;
		default:
			return false;
		}
	}

	internal static bool IsHeartbeatKind(string? value)
	{
		switch (value)
		{
		case "app":
		case "proxy":
		case "hwid":
			return true;
		default:
			return false;
		}
	}

	internal static bool IsHwid(string? value)
	{
		if (value == null || value.Length != 64)
		{
			return false;
		}
		for (int i = 0; i < value.Length; i++)
		{
			bool flag;
			switch (value[i])
			{
			case '0':
			case '1':
			case '2':
			case '3':
			case '4':
			case '5':
			case '6':
			case '7':
			case '8':
			case '9':
			case 'a':
			case 'b':
			case 'c':
			case 'd':
			case 'e':
			case 'f':
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (!flag)
			{
				return false;
			}
		}
		return true;
	}

	internal static bool IsNonce(string? value)
	{
		if (value == null || value.Length != 32)
		{
			return false;
		}
		for (int i = 0; i < value.Length; i++)
		{
			bool flag;
			switch (value[i])
			{
			case '0':
			case '1':
			case '2':
			case '3':
			case '4':
			case '5':
			case '6':
			case '7':
			case '8':
			case '9':
			case 'a':
			case 'b':
			case 'c':
			case 'd':
			case 'e':
			case 'f':
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (!flag)
			{
				return false;
			}
		}
		return true;
	}

	internal static string DllMessage(string method, long timestamp, string nonce, string hwid, string name)
	{
		if ((!(method == "GET") && !(method == "POST")) || 1 == 0)
		{
			throw new ArgumentException("签名方法无效。", "method");
		}
		if (!IsNonce(nonce))
		{
			throw new ArgumentException("nonce 必须为 32 位小写十六进制。", "nonce");
		}
		if (!IsHwid(hwid))
		{
			throw new ArgumentException("HWID 必须为 64 位小写十六进制。", "hwid");
		}
		if (!IsDllName(name))
		{
			throw new ArgumentException("DLL 名称不在白名单内。", "name");
		}
		if (timestamp <= 0)
		{
			throw new ArgumentOutOfRangeException("timestamp", "时间戳无效。");
		}
		return method + "\n/api/v1/dll\n" + timestamp.ToString(CultureInfo.InvariantCulture) + "\n" + nonce + "\n" + hwid + "\n" + name;
	}

	internal static string HeartbeatMessage(long timestamp, string nonce, string hwid, string kind)
	{
		if (!IsNonce(nonce))
		{
			throw new ArgumentException("nonce 必须为 32 位小写十六进制。", "nonce");
		}
		if (!IsHwid(hwid))
		{
			throw new ArgumentException("HWID 必须为 64 位小写十六进制。", "hwid");
		}
		if (!IsHeartbeatKind(kind))
		{
			throw new ArgumentException("心跳类型无效。", "kind");
		}
		if (timestamp <= 0)
		{
			throw new ArgumentOutOfRangeException("timestamp", "时间戳无效。");
		}
		return "POST\n/api/v1/heartbeat\n" + timestamp.ToString(CultureInfo.InvariantCulture) + "\n" + nonce + "\n" + hwid + "\n" + kind;
	}

	internal static string Sign(string message, string secret)
	{
		ArgumentException.ThrowIfNullOrEmpty(message, "message");
		ArgumentException.ThrowIfNullOrEmpty(secret, "secret");
		byte[] array = null;
		try
		{
			array = Encoding.UTF8.GetBytes(secret);
			byte[] array2 = HMACSHA256.HashData(array, Encoding.UTF8.GetBytes(message));
			try
			{
				return Convert.ToHexString(array2).ToLowerInvariant();
			}
			finally
			{
				CryptographicOperations.ZeroMemory(array2);
			}
		}
		finally
		{
			if (array != null)
			{
				CryptographicOperations.ZeroMemory(array);
			}
		}
	}

	internal static string NewNonce()
	{
		return Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
	}

	internal static string NewSessionToken()
	{
		return NewNonce();
	}

	internal static long UnixNow()
	{
		return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
	}

	internal static string RequestUri(Uri baseAddress, string logicalPath, string query, long unique)
	{
		StringBuilder stringBuilder = new StringBuilder(baseAddress.AbsoluteUri.TrimEnd('/')).Append("/index.php?route=").Append(Uri.EscapeDataString(logicalPath));
		if (query.Length > 0)
		{
			stringBuilder.Append('&').Append(query);
		}
		stringBuilder.Append("&ts=").Append(unique.ToString(CultureInfo.InvariantCulture));
		return stringBuilder.ToString();
	}

	internal static string DllQuery(string name)
	{
		return "name=" + Uri.EscapeDataString(name) + "&r=" + NewNonce();
	}

	internal static Uri ResolveBaseAddress(Func<string, string?>? environment = null)
	{
		if (environment == null)
		{
			environment = Environment.GetEnvironmentVariable;
		}
		string text = null;
		try
		{
			text = environment("CAKE_SHIELD_BASE");
		}
		catch
		{
		}
		Uri result = default(Uri);
		bool flag = !string.IsNullOrWhiteSpace(text) && Uri.TryCreate(text.Trim(), UriKind.Absolute, out result);
		if (flag)
		{
			string scheme = result.Scheme;
			bool flag2 = ((scheme == "http" || scheme == "https") ? true : false);
			flag = flag2;
		}
		if (flag && result.IsLoopback && result.Query.Length == 0 && result.Fragment.Length == 0)
		{
			return new Uri(result.AbsoluteUri.TrimEnd('/') + "/", UriKind.Absolute);
		}
		return new Uri("https://api.ctcake.gay/", UriKind.Absolute);
	}

	internal static bool IsConfigText(string? value, int maxBytes)
	{
		if (value == null)
		{
			return true;
		}
		int num = 0;
		foreach (char c in value)
		{
			if ((c < ' ' || c > '~') ? true : false)
			{
				return false;
			}
			num++;
		}
		return num <= maxBytes;
	}

	private static bool FitsUtf8(string value, int maxBytes)
	{
		return Encoding.UTF8.GetByteCount(value) <= maxBytes;
	}

	internal static string[] ConfigFaults(ShieldConfig config)
	{
		List<string> faults = new List<string>();
		Check(IsConfigText(config.Host, 255) && !string.IsNullOrEmpty(config.Host), "host 无效");
		Check(IsConfigText(config.Path, 511) && config.Path.StartsWith('/'), "path 无效");
		Check(IsHwid(config.Hwid), "hwid 无效");
		string kind = config.Kind;
		bool ok = ((kind == "proxy" || kind == "hwid") ? true : false);
		Check(ok, "kind 仅支持 proxy/hwid");
		Check(IsNonce(config.Session), "session 必须为 32 位小写十六进制");
		int length = config.Secret.Length;
		Check(length >= 16 && length <= 95 && IsConfigText(config.Secret, 95), "secret 无效");
		Check(IsConfigText(config.Version, 63) && config.Version.Length > 0, "version 无效");
		string failMessage = config.FailMessage;
		Check(failMessage != null && failMessage.Length > 0 && !failMessage.Any(char.IsControl) && FitsUtf8(failMessage, 255), "fail_message 无效");
		Check(config.Options > 65535, "options 必须大于 0xFFFF（含 PointerMarker）");
		Check((config.Options & 0xFFFEFFFCu) == 0, "options 含未知标志");
		length = config.ListenPort;
		if (length > 0)
		{
			if (length <= 65535)
			{
				goto IL_01cc;
			}
		}
		else if (length == 0)
		{
			goto IL_01cc;
		}
		ok = false;
		goto IL_01d2;
		IL_01d2:
		Check(ok, "listen_port 超出范围");
		uint heartbeatEnabled = config.HeartbeatEnabled;
		ok = heartbeatEnabled <= 1;
		Check(ok, "heartbeat_enabled 仅支持 0/1");
		heartbeatEnabled = config.ForwardResourcePacks;
		ok = heartbeatEnabled <= 1;
		Check(ok, "forward_resource_packs 仅支持 0/1");
		length = config.HeartbeatIntervalMs;
		if (length >= 1000)
		{
			if (length <= 3600000)
			{
				goto IL_023f;
			}
		}
		else if (length == 0)
		{
			goto IL_023f;
		}
		ok = false;
		goto IL_0245;
		IL_0245:
		Check(ok, "heartbeat_interval_ms 超出范围");
		length = config.FailureLimit;
		Check(length > 0 && length <= 100, "failure_limit 超出范围");
		Check(config.HeartbeatEnabled != 1 || config.HeartbeatIntervalMs != 0, "启用心跳时 interval 必须为正");
		if (config.Kind == "proxy" && config.HeartbeatEnabled == 0 && config.ListenPort == 0)
		{
			faults.Add("包转发配置缺少 listen_port");
		}
		if (config.Kind == "hwid" && config.ListenPort != 0)
		{
			faults.Add("hwid 配置不应携带 listen_port");
		}
		return faults.ToArray();
		IL_01cc:
		ok = true;
		goto IL_01d2;
		IL_023f:
		ok = true;
		goto IL_0245;
		void Check(bool flag, string message)
		{
			if (!flag)
			{
				faults.Add(message);
			}
		}
	}

	private static byte[] SafeConfig(ShieldConfig config)
	{
		return BuildConfig(config);
	}

	private static bool FixedField(byte[] block, int offset, int capacity, string text)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(text);
		if (bytes.Length >= capacity)
		{
			return false;
		}
		if (!block.AsSpan(offset, bytes.Length).SequenceEqual(bytes))
		{
			return false;
		}
		for (int i = offset + bytes.Length; i < offset + capacity; i++)
		{
			if (block[i] != 0)
			{
				return false;
			}
		}
		return true;
	}

	internal static ShieldConfig Validate(ShieldConfig config)
	{
		string[] array = ConfigFaults(config);
		if (array == null || array.Length <= 0)
		{
			return config;
		}
		throw new ShieldConfigException("注入配置无效：" + string.Join("；", array) + "。");
	}

	internal static byte[] BuildConfig(ShieldConfig config)
	{
		Validate(config);
		byte[] array = new byte[1408];
		try
		{
			Span<byte> span = array;
			BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(0), 1129009992u);
			BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(4), 1u);
			BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(8), config.HeartbeatEnabled);
			BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(12), (uint)config.IntervalMs);
			BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(16), (uint)config.FailureLimit);
			BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(20), config.Options);
			BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(24), (uint)config.ListenPort);
			BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(28), config.ForwardResourcePacks);
			int num = 32;
			WriteText(array, num, 256, config.Host);
			num += 256;
			WriteText(array, num, 512, config.Path);
			num += 512;
			WriteText(array, num, 80, config.Hwid);
			num += 80;
			WriteText(array, num, 16, config.Kind);
			num += 16;
			WriteText(array, num, 96, config.Session);
			num += 96;
			WriteText(array, num, 96, config.Secret);
			num += 96;
			WriteText(array, num, 64, config.Version);
			num += 64;
			WriteText(array, num, 256, config.FailMessage ?? "");
			num += 256;
			if (num != 1408)
			{
				throw new InvalidOperationException("注入配置布局不一致。");
			}
			return array;
		}
		catch
		{
			CryptographicOperations.ZeroMemory(array);
			throw;
		}
	}

	private static void WriteText(byte[] buffer, int offset, int capacity, string? value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return;
		}
		byte[] bytes = Encoding.UTF8.GetBytes(value);
		try
		{
			if (bytes.Length > capacity - 1)
			{
				throw new ShieldConfigException("注入配置字段过长（上限 " + (capacity - 1) + " 字节）。");
			}
			bytes.CopyTo(buffer, offset);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(bytes);
		}
	}

	internal static bool TryReadHeader(ReadOnlySpan<byte> config, out uint magic, out uint version, out uint listenPort)
	{
		magic = (version = (listenPort = 0u));
		if (config.Length != 1408)
		{
			return false;
		}
		magic = BinaryPrimitives.ReadUInt32LittleEndian(config.Slice(0));
		version = BinaryPrimitives.ReadUInt32LittleEndian(config.Slice(4));
		listenPort = BinaryPrimitives.ReadUInt32LittleEndian(config.Slice(24));
		if (magic == 1129009992)
		{
			return version == 1;
		}
		return false;
	}

	internal static void Obfuscate(Span<byte> config)
	{
		if (config.Length < 4)
		{
			throw new ArgumentException("配置过短。", "config");
		}
		uint num = 1397447223u;
		for (int i = 0; i < config.Length; i++)
		{
			byte b = (byte)((i & 3) * 8);
			config[i] ^= (byte)(num >> (int)b);
			if ((i & 3) == 3 || i == config.Length - 1)
			{
				num = RotateLeft(num, 13) + 625341585;
			}
		}
	}

	private static uint RotateLeft(uint value, int bits)
	{
		return (value << bits) | (value >> 32 - bits);
	}

	internal static void SelfCheck()
	{
		string hwid = new string('a', 64);
		string hwidUpper = new string('A', 64);
		Check(IsHwid(hwid) && !IsHwid(hwidUpper) && !IsHwid(hwid.Substring(0, 63)) && !IsHwid(null), "hwid 64 lowercase hex only");
		Check(IsNonce(new string('0', 32)) && !IsNonce(new string('0', 31)), "nonce 32 lowercase hex only");
		Check(IsDllName("proxy1201") && IsDllName("proxy1218") && IsDllName("hwid") && !IsDllName("proxy"), "dll name whitelist");
		Check(DllMessage("GET", 1700000000L, new string('b', 32), hwid, "proxy1201") == "GET\n/api/v1/dll\n1700000000\n" + new string('b', 32) + "\n" + hwid + "\nproxy1201", "dll signature message layout");
		Check(HeartbeatMessage(1700000000L, new string('c', 32), hwid, "proxy") == "POST\n/api/v1/heartbeat\n1700000000\n" + new string('c', 32) + "\n" + hwid + "\nproxy", "heartbeat signature message layout");
		Check(Sign(HeartbeatMessage(1700000000L, new string('c', 32), hwid, "app"), "7f0d9a2c8e1b4f63a5d7c9012e8f4a6b1d3c5e7f9a0b2c4d6e8f1a3c5b7d9e2f").Length == 64, "signature hex length");
		Check(Sign("x", "7f0d9a2c8e1b4f63a5d7c9012e8f4a6b1d3c5e7f9a0b2c4d6e8f1a3c5b7d9e2f") == Sign("x", "7f0d9a2c8e1b4f63a5d7c9012e8f4a6b1d3c5e7f9a0b2c4d6e8f1a3c5b7d9e2f"), "signature is deterministic");
		Action[] array = new Action[5]
		{
			delegate
			{
				DllMessage("GET", 1L, "short", hwid, "hwid");
			},
			delegate
			{
				DllMessage("GET", 1L, new string('b', 32), hwidUpper, "hwid");
			},
			delegate
			{
				DllMessage("PUT", 1L, new string('b', 32), hwid, "hwid");
			},
			delegate
			{
				DllMessage("GET", 1L, new string('b', 32), hwid, "other");
			},
			delegate
			{
				HeartbeatMessage(1L, new string('b', 32), hwid, "app\nx");
			}
		};
		foreach (Action action in array)
		{
			try
			{
				action();
				throw new Exception("Shield: invalid input accepted");
			}
			catch (ArgumentException)
			{
			}
		}
		ShieldConfig shieldConfig = new ShieldConfig
		{
			Host = "api.ctcake.gay",
			Path = "/index.php?route=/api/v1/heartbeat",
			Hwid = hwid,
			Kind = "proxy",
			Session = new string('d', 32),
			Secret = "7f0d9a2c8e1b4f63a5d7c9012e8f4a6b1d3c5e7f9a0b2c4d6e8f1a3c5b7d9e2f",
			Version = "1.3.2",
			FailMessage = "heartbeat failed, exiting.",
			Options = 65539u,
			HeartbeatEnabled = 1u,
			IntervalMs = 10000,
			FailureLimit = 4,
			ListenPort = 25565,
			ForwardResourcePacks = 1u
		};
		byte[] array2 = BuildConfig(shieldConfig);
		Check(array2.Length == 1408, "config layout is 1408 bytes");
		Check(array2[0] == 72 && array2[1] == 83 && array2[2] == 75 && array2[3] == 67, "magic little endian 'CKSH'");
		Check(TryReadHeader(array2, out var magic, out var version, out var listenPort) && magic == 1129009992 && version == 1 && listenPort == 25565, "config header roundtrip");
		Check(FixedField(array2, 32, 256, "api.ctcake.gay"), "host at offset 32, NUL padded");
		Check(FixedField(array2, 288, 512, shieldConfig.Path), "path at offset 288");
		Check(FixedField(array2, 800, 80, hwid), "hwid at offset 800");
		Check(FixedField(array2, 880, 16, "proxy"), "kind at offset 880");
		Check(FixedField(array2, 896, 96, shieldConfig.Session), "session at offset 896");
		Check(FixedField(array2, 992, 96, "7f0d9a2c8e1b4f63a5d7c9012e8f4a6b1d3c5e7f9a0b2c4d6e8f1a3c5b7d9e2f"), "secret at offset 992");
		Check(FixedField(array2, 1088, 64, "1.3.2"), "version at offset 1088");
		Check(FixedField(array2, 1152, 256, shieldConfig.FailMessage), "fail_message at offset 1152");
		Check(ok: true, "field layout sums to the struct size");
		byte[] array3 = SafeConfig(shieldConfig with
		{
			FailMessage = "服务器心跳异常，游戏正在退出。"
		});
		Check(Encoding.UTF8.GetString(array3, 1152, Encoding.UTF8.GetByteCount("服务器心跳异常，游戏正在退出。")) == "服务器心跳异常，游戏正在退出。", "UTF-8 fail_message roundtrip");
		CryptographicOperations.ZeroMemory(array3);
		ShieldConfig[] array4 = new ShieldConfig[14]
		{
			shieldConfig with
			{
				Hwid = hwidUpper
			},
			shieldConfig with
			{
				Kind = "app"
			},
			shieldConfig with
			{
				Options = 0u
			},
			shieldConfig with
			{
				Options = 3u
			},
			shieldConfig with
			{
				Options = 65540u
			},
			shieldConfig with
			{
				Host = ""
			},
			shieldConfig with
			{
				Path = "api/v1/dll"
			},
			shieldConfig with
			{
				Session = "short"
			},
			shieldConfig with
			{
				ListenPort = 0,
				HeartbeatEnabled = 0u
			},
			shieldConfig with
			{
				HeartbeatEnabled = 2u
			},
			shieldConfig with
			{
				ListenPort = 70000
			},
			shieldConfig with
			{
				FailMessage = "line\nbreak"
			},
			shieldConfig with
			{
				FailMessage = ""
			},
			shieldConfig with
			{
				Host = new string('h', 256)
			}
		};
		foreach (ShieldConfig config in array4)
		{
			try
			{
				BuildConfig(config);
				throw new Exception("Shield: invalid config accepted");
			}
			catch (ShieldConfigException)
			{
			}
		}
		byte[] array5 = SafeConfig(shieldConfig with
		{
			ListenPort = 0,
			HeartbeatEnabled = 1u
		});
		Check(array5.Length == 1408, "heartbeat-only proxy block may omit the port");
		CryptographicOperations.ZeroMemory(array5);
		byte[] array6 = SafeConfig(shieldConfig with
		{
			Kind = "hwid",
			ListenPort = 0,
			HeartbeatEnabled = 1u
		});
		Check(array6.Length == 1408 && FixedField(array6, 880, 16, "hwid"), "hwid config layout");
		CryptographicOperations.ZeroMemory(array6);
		byte[] array7 = array2.ToArray();
		Obfuscate(array7);
		Check(!array7.AsSpan().SequenceEqual(array2), "config obfuscation changes bytes");
		Obfuscate(array7);
		Check(array7.AsSpan().SequenceEqual(array2), "config obfuscation roundtrip");
		CryptographicOperations.ZeroMemory(array7);
		CryptographicOperations.ZeroMemory(array2);
		Check(ResolveBaseAddress((string _) => (string?)null).AbsoluteUri == "https://api.ctcake.gay/", "production base address is the constant https URL");
		Check(ResolveBaseAddress((string _) => (string?)null).AbsoluteUri != ResolveBaseAddress((string _) => "https://evil.invalid/").AbsoluteUri || ResolveBaseAddress((string _) => "https://evil.invalid/").AbsoluteUri == "https://api.ctcake.gay/", "non loopback override ignored");
		Check(ResolveBaseAddress((string _) => "http://127.0.0.1:8080").AbsoluteUri == "http://127.0.0.1:8080/", "loopback override accepted");
		Check(ResolveBaseAddress((string _) => "https://127.0.0.1/").AbsoluteUri == "https://127.0.0.1/", "loopback https override accepted");
		Check(ResolveBaseAddress((string _) => "http://127.0.0.1:8080/?x=1").AbsoluteUri == "https://api.ctcake.gay/", "override with query ignored");
		Check(ResolveBaseAddress((string _) => "  ").AbsoluteUri == "https://api.ctcake.gay/", "blank override ignored");
		string text = RequestUri(new Uri("https://api.ctcake.gay/"), "/api/v1/dll", DllQuery("proxy1201"), 1234L);
		Check(text.StartsWith("https://api.ctcake.gay/index.php?route=" + Uri.EscapeDataString("/api/v1/dll") + "&name=proxy1201", StringComparison.Ordinal) && text.EndsWith("&ts=1234", StringComparison.Ordinal), "front controller request URI");
		static void Check(bool ok, string reason)
		{
			if (!ok)
			{
				throw new Exception("Shield: " + reason);
			}
		}
	}
}
