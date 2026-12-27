using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class ShieldDllClient : IDisposable
{
	private readonly HttpClient http;

	private readonly bool ownsHttp;

	private readonly Func<string> hwid;

	private readonly Uri baseAddress;

	internal ShieldDllClient(HttpClient? http = null, Func<string>? hwid = null, Uri? baseAddress = null)
	{
		this.hwid = hwid ?? new Func<string>(HardwareIdentity.GetHwid);
		if ((object)baseAddress == null)
		{
			baseAddress = ShieldProtocol.ResolveBaseAddress();
		}
		this.baseAddress = baseAddress;
		ownsHttp = http == null;
		this.http = http ?? new HttpClient(new NetworkLoggingHandler(new HttpClientHandler()))
		{
			Timeout = TimeSpan.FromSeconds(60.0)
		};
	}

	internal Task<ShieldDllSet> FetchDllsAsync(params string[] names)
	{
		return FetchDllsAsync(CancellationToken.None, names);
	}

	internal async Task<ShieldDllSet> FetchDllsAsync(CancellationToken ct, params string[] names)
	{
		ct.ThrowIfCancellationRequested();
		int num = names.Length;
		if ((num > 3 || num == 0) ? true : false)
		{
			throw new ShieldFailure("DLL 请求数量无效。");
		}
		for (num = 0; num < names.Length; num++)
		{
			if (!ShieldProtocol.IsDllName(names[num]))
			{
				throw new ShieldFailure("DLL 名称不在白名单内。");
			}
		}
		if (names.Distinct<string>(StringComparer.Ordinal).Count() != names.Length)
		{
			throw new ShieldFailure("DLL 请求重复。");
		}
		Task<ShieldDll>[] tasks = names.Select((string name) => FetchDllAsync(name, ct)).ToArray();
		ShieldDll[] results = new ShieldDll[names.Length];
		try
		{
			await Task.WhenAll(tasks);
			for (int i = 0; i < names.Length; i++)
			{
				ShieldDll[] array = results;
				int num2 = i;
				array[num2] = await tasks[i];
			}
			return new ShieldDllSet(names, results);
		}
		catch
		{
			Task<ShieldDll>[] array2 = tasks;
			foreach (Task<ShieldDll> task in array2)
			{
				if (task.IsCompletedSuccessfully)
				{
					task.Result.Dispose();
					continue;
				}
				task.ContinueWith(delegate(Task<ShieldDll> t)
				{
					if (t.IsCompletedSuccessfully)
					{
						t.Result.Dispose();
					}
					_ = t.Exception;
				}, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
			}
			throw;
		}
	}

	internal async Task<ShieldDll> FetchDllAsync(string name, CancellationToken ct = default(CancellationToken))
	{
		if (!ShieldProtocol.IsDllName(name))
		{
			throw new ShieldFailure("DLL 名称不在白名单内。");
		}
		string value = hwid();
		if (!ShieldProtocol.IsHwid(value))
		{
			throw new ShieldFailure("设备标识无效，请重启 Cake Tools 后重试。");
		}
		long timestamp = ShieldProtocol.UnixNow();
		string text = ShieldProtocol.NewNonce();
		string message = ShieldProtocol.DllMessage("GET", timestamp, text, value, name);
		string requestUri = ShieldProtocol.RequestUri(baseAddress, "/api/v1/dll", ShieldProtocol.DllQuery(name), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
		using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, requestUri);
		request.Headers.Add("X-Cake-Timestamp", timestamp.ToString(CultureInfo.InvariantCulture));
		request.Headers.Add("X-Cake-Nonce", text);
		request.Headers.Add("X-Cake-Signature", ShieldProtocol.Sign(message, "7f0d9a2c8e1b4f63a5d7c9012e8f4a6b1d3c5e7f9a0b2c4d6e8f1a3c5b7d9e2f"));
		request.Headers.Add("X-Cake-Hwid", value);
		request.Headers.CacheControl = new CacheControlHeaderValue
		{
			NoStore = true
		};
		HttpResponseMessage httpResponseMessage;
		try
		{
			httpResponseMessage = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
		}
		catch (OperationCanceledException) when (ct.IsCancellationRequested)
		{
			throw;
		}
		catch (TaskCanceledException)
		{
			throw new ShieldFailure("下载 " + Label(name) + " 超时，请检查网络后重试。");
		}
		catch (HttpRequestException ex3)
		{
			throw new ShieldFailure("无法连接授权服务器下载 " + Label(name) + "：" + ex3.Message);
		}
		using (httpResponseMessage)
		{
			if (httpResponseMessage.StatusCode != HttpStatusCode.OK)
			{
				throw new ShieldFailure(Describe(name, httpResponseMessage));
			}
			byte[] declared = ReadDeclaredHash(httpResponseMessage, name);
			try
			{
				long? contentLength = httpResponseMessage.Content.Headers.ContentLength;
				if (contentLength.HasValue && contentLength.GetValueOrDefault() > 33554432)
				{
					throw new ShieldFailure(Label(name) + " 超过 32MB 上限，已拒绝。");
				}
				if (contentLength.HasValue && contentLength.GetValueOrDefault() == 0L)
				{
					throw new ShieldFailure(Label(name) + " 为空，请稍后重试。");
				}
				using ShieldReceiveBuffer buffer = new ShieldReceiveBuffer(contentLength.GetValueOrDefault());
				await using (Stream stream = await httpResponseMessage.Content.ReadAsStreamAsync(ct))
				{
					byte[] chunk = new byte[65536];
					try
					{
						int length;
						while ((length = await stream.ReadAsync(chunk, ct)) > 0)
						{
							buffer.Write(chunk.AsSpan(0, length));
						}
					}
					finally
					{
						CryptographicOperations.ZeroMemory(chunk);
					}
				}
				if (buffer.Length == 0)
				{
					throw new ShieldFailure(Label(name) + " 为空，请稍后重试。");
				}
				byte[] array = SHA256.HashData(buffer.Written);
				try
				{
					if (!CryptographicOperations.FixedTimeEquals(array, declared))
					{
						throw new ShieldFailure(Label(name) + " 校验失败（SHA-256 不匹配），已丢弃。");
					}
				}
				finally
				{
					CryptographicOperations.ZeroMemory(array);
				}
				return new ShieldDll(name, buffer.Written.ToArray());
			}
			finally
			{
				CryptographicOperations.ZeroMemory(declared);
			}
		}
	}

	private static byte[] ReadDeclaredHash(HttpResponseMessage response, string name)
	{
		string text = null;
		if (response.Headers.TryGetValues("X-Cake-Dll-Sha256", out IEnumerable<string> values))
		{
			text = values.FirstOrDefault();
		}
		if (string.IsNullOrWhiteSpace(text))
		{
			throw new ShieldFailure(Label(name) + " 响应缺少 X-Cake-Dll-Sha256，已拒绝。");
		}
		text = text.Trim();
		if (text.Length != 64)
		{
			throw new ShieldFailure(Label(name) + " 响应哈希格式无效，已拒绝。");
		}
		byte[] array;
		try
		{
			array = Convert.FromHexString(text);
		}
		catch (FormatException)
		{
			throw new ShieldFailure(Label(name) + " 响应哈希格式无效，已拒绝。");
		}
		if (response.Headers.TryGetValues("X-Cake-Dll-Size", out IEnumerable<string> values2) && long.TryParse(values2.FirstOrDefault(), NumberStyles.None, CultureInfo.InvariantCulture, out var result) && result > 0 && result <= 33554432)
		{
			long? contentLength = response.Content.Headers.ContentLength;
			if (contentLength.HasValue)
			{
				long valueOrDefault = contentLength.GetValueOrDefault();
				if (valueOrDefault != result)
				{
					CryptographicOperations.ZeroMemory(array);
					throw new ShieldFailure(Label(name) + " 响应大小与声明不一致，已拒绝。");
				}
			}
		}
		return array;
	}

	internal async Task<bool> SendHeartbeatAsync(string kind, string? session = null, CancellationToken ct = default(CancellationToken), Action<string>? log = null)
	{
		if (!ShieldProtocol.IsHeartbeatKind(kind))
		{
			throw new ShieldFailure("心跳类型无效。");
		}
		string text = hwid();
		if (!ShieldProtocol.IsHwid(text))
		{
			return false;
		}
		if (session != null && !ShieldProtocol.IsNonce(session))
		{
			session = null;
		}
		long timestamp = ShieldProtocol.UnixNow();
		string text2 = ShieldProtocol.NewNonce();
		string message = ShieldProtocol.HeartbeatMessage(timestamp, text2, text, kind);
		string content = "{\"kind\":\"" + kind + "\",\"hwid\":\"" + text + "\",\"version\":\"" + Escape(UpdateInstaller.CurrentVersion) + "\",\"session\":\"" + (session ?? ShieldProtocol.NewSessionToken()) + "\"}";
		string requestUri = ShieldProtocol.RequestUri(baseAddress, "/api/v1/heartbeat", "", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
		using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, requestUri)
		{
			Content = new StringContent(content, Encoding.UTF8, "application/json")
		};
		request.Headers.Add("X-Cake-Timestamp", timestamp.ToString(CultureInfo.InvariantCulture));
		request.Headers.Add("X-Cake-Nonce", text2);
		request.Headers.Add("X-Cake-Signature", ShieldProtocol.Sign(message, "7f0d9a2c8e1b4f63a5d7c9012e8f4a6b1d3c5e7f9a0b2c4d6e8f1a3c5b7d9e2f"));
		request.Headers.Add("X-Cake-Hwid", text);
		request.Headers.CacheControl = new CacheControlHeaderValue
		{
			NoStore = true
		};
		try
		{
			using HttpResponseMessage response = await http.SendAsync(request, HttpCompletionOption.ResponseContentRead, ct);
			if (response.StatusCode != HttpStatusCode.OK)
			{
				if (log != null)
				{
					string text3 = ((int)response.StatusCode).ToString();
					log("心跳被拒绝：" + text3 + " " + SafeError(await response.Content.ReadAsStringAsync(ct)));
				}
				return false;
			}
			return (await response.Content.ReadAsStringAsync(ct)).Contains("\"ok\":true", StringComparison.Ordinal);
		}
		catch (OperationCanceledException) when (ct.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception ex2)
		{
			log?.Invoke("心跳发送失败：" + ex2.GetType().Name);
			return false;
		}
	}

	private static string SafeError(string body)
	{
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(body);
			JsonElement value;
			return jsonDocument.RootElement.TryGetProperty("error", out value) ? (value.GetString() ?? "") : "";
		}
		catch
		{
			return "";
		}
	}

	private static string Escape(string value)
	{
		return value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);
	}

	private static string Label(string name)
	{
		return name switch
		{
			"proxy1201" => "包转发组件 1.20.1", 
			"proxy1218" => "包转发组件 1.21.8", 
			"proxy12111" => "包转发组件 1.21.11", 
			"hwid" => "HWID 组件", 
			_ => "组件", 
		};
	}

	private static string Describe(string name, HttpResponseMessage response)
	{
		string body;
		try
		{
			body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
		}
		catch
		{
			body = "";
		}
		string text = SafeError(body) switch
		{
			"invalid_hwid" => "设备标识被拒绝", 
			"invalid_dll_name" => "组件名称被拒绝", 
			"invalid_client_proof" => "客户端签名无效，请校准系统时间后重试", 
			"nonce_reused" => "请求重放被拒绝，请重试", 
			"dll_unavailable" => "服务器暂未提供该组件", 
			"nonce_store_unavailable" => "服务器繁忙", 
			"not_found" => "授权接口不存在", 
			_ => "HTTP " + (int)response.StatusCode, 
		};
		return "下载" + Label(name) + "失败：" + text + "。请稍后重试或联系管理员。";
	}

	public void Dispose()
	{
		if (ownsHttp)
		{
			http.Dispose();
		}
	}
}
