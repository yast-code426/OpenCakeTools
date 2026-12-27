using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class ChannelLoginFlowSelfTest
{
	private sealed class Script : HttpMessageHandler
	{
		internal readonly Queue<Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>> Steps = new Queue<Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>>();

		internal int Calls;

		internal void Add(Func<HttpRequestMessage, HttpResponseMessage> step)
		{
			Steps.Enqueue((HttpRequestMessage r, CancellationToken _) => Task.FromResult(step(r)));
		}

		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
		{
			ct.ThrowIfCancellationRequested();
			Calls++;
			if (Steps.Count == 0)
			{
				throw new Exception("Unexpected scripted HTTP request.");
			}
			return Steps.Dequeue()(request, ct);
		}
	}

	private static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK)
	{
		return new HttpResponseMessage(status)
		{
			Content = new StringContent(body)
		};
	}

	private static void Check(bool value, string message)
	{
		if (!value)
		{
			throw new Exception(message);
		}
	}

	private static async Task Reject(Func<Task> action)
	{
		try
		{
			await action();
		}
		catch (AuthFailure)
		{
			return;
		}
		throw new Exception("Expected authentication rejection.");
	}

	private static void Register(Script script, bool clean = true)
	{
		script.Add(delegate(HttpRequestMessage r)
		{
			Check(r.RequestUri.AbsolutePath == "/mpay/games/x19/devices", "device registration endpoint");
			if (clean)
			{
				Check(!r.Headers.Contains("Cookie"), "transaction cookie isolation");
			}
			HttpResponseMessage httpResponseMessage = Json("{\"device\":{\"id\":\"device-test\",\"key\":\"000102030405060708090a0b0c0d0e0f\"}}", HttpStatusCode.Created);
			httpResponseMessage.Headers.TryAddWithoutValidation("Set-Cookie", "local=session-test; Path=/; Secure");
			return httpResponseMessage;
		});
	}

	internal static async Task Run()
	{
		Check(ChannelLoginFlow.SafeVerification(new Uri("https://service.mkey.163.com/verify")), "explicit verification host allowed");
		string[] array = new string[6] { "https://attacker.163.com/", "https://reg.163.com.evil.invalid/", "https://user@reg.163.com/", "http://reg.163.com/", "https://reg.163.com:444/", "https://reg.163.com/#fragment" };
		for (int i = 0; i < array.Length; i++)
		{
			Check(!ChannelLoginFlow.SafeVerification(new Uri(array[i])), "unsafe verification URL rejected");
		}
		await Reject(delegate
		{
			ChannelLoginFlow.CaptchaMime(Encoding.UTF8.GetBytes("<svg></svg>"));
			return Task.CompletedTask;
		});
		await Reject(delegate
		{
			ChannelLoginFlow.CaptchaMime(new byte[8] { 137, 80, 78, 71, 13, 10, 26, 10 });
			return Task.CompletedTask;
		});
		byte[] oversized = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+a5V8AAAAASUVORK5CYII=");
		BinaryPrimitives.WriteInt32BigEndian(oversized.AsSpan(16, 4), 100000);
		await Reject(delegate
		{
			ChannelLoginFlow.CaptchaMime(oversized);
			return Task.CompletedTask;
		});
		await Reject(delegate
		{
			ChannelLoginFlow.CaptchaMime(new byte[262145]);
			return Task.CompletedTask;
		});
		Script script = new Script();
		Register(script);
		script.Add(delegate(HttpRequestMessage r)
		{
			Check(r.RequestUri.AbsolutePath.EndsWith("/get_sms"), "phone send endpoint");
			Check(r.Headers.GetValues("Cookie").Single().Contains("local=session-test"), "transaction cookie continuity");
			return Json("{\"code\":1373,\"reply_sms\":{\"number\":\"12345\",\"content\":\"TEST\"}}", HttpStatusCode.BadRequest);
		});
		script.Steps.Enqueue(async delegate(HttpRequestMessage r, CancellationToken ct)
		{
			string text = await r.Content.ReadAsStringAsync(ct);
			Check(text.Contains("up_content=TEST") && text.Contains("smscode="), "upstream verification fields");
			return Json("{\"ticket\":\"ticket-test\"}");
		});
		script.Steps.Enqueue(async delegate(HttpRequestMessage r, CancellationToken ct)
		{
			Check(r.RequestUri.AbsolutePath.EndsWith("/finish"), "phone finish endpoint");
			Check((await r.Content.ReadAsStringAsync(ct)).Contains("ticket=ticket-test"), "phone finish ticket");
			return Json("{\"user\":{\"id\":\"test-user\",\"token\":\"secret-test\"}}");
		});
		ChannelLoginFlow flow = new ChannelLoginFlow(script);
		try
		{
			ChannelLoginStep channelLoginStep = await flow.Begin("phone", "15500000000", "", default(CancellationToken));
			Check(channelLoginStep.Challenge?.Kind == "upstream-sms" && channelLoginStep.Challenge.Content == "TEST", "upstream SMS challenge");
			ChannelLoginStep channelLoginStep2 = await flow.Continue("", default(CancellationToken));
			Check(channelLoginStep2.Session?.Channel == "netease" && (object)channelLoginStep2.Challenge == null, "phone session only after finish");
			Check(!channelLoginStep2.ToString().Contains("secret-test"), "redacted step string");
			await Reject(async delegate
			{
				await flow.Continue("", default(CancellationToken));
			});
			Register(script);
			script.Add((HttpRequestMessage _) => Json("{}"));
			Check((await flow.Begin("phone", "15500000000", "", default(CancellationToken))).Challenge?.Kind == "sms", "ordinary SMS challenge");
			script.Add((HttpRequestMessage _) => Json("{\"code\":1001}", HttpStatusCode.BadRequest));
			Check((await flow.Continue("wrong", default(CancellationToken))).Challenge?.Kind == "sms", "wrong SMS remains challenge");
		}
		finally
		{
			if (flow != null)
			{
				await flow.DisposeAsync();
			}
		}
		Check(script.Steps.Count == 0, "phone script consumed");
		Script captcha = new Script();
		captcha.Add((HttpRequestMessage _) => Json("{\"result\":\"https://ptlogin.4399.com/oauth2/authorize.do?client_id=test&state=test-state&ref=test\"}"));
		captcha.Add((HttpRequestMessage _) => Json("primed"));
		captcha.Add(Image);
		captcha.Steps.Enqueue(async delegate(HttpRequestMessage r, CancellationToken ct)
		{
			string text = await r.Content.ReadAsStringAsync(ct);
			Check(text.Contains("captcha=wrong") && text.Contains("captcha_id=") && text.Contains("bizId=2100001792") && text.Contains("isVaildRealname=false"), "4399 exact form fields");
			return Json("验证码错误");
		});
		captcha.Add(Image);
		ChannelLoginFlow flow2 = new ChannelLoginFlow(captcha);
		try
		{
			Check((await flow2.Begin("4399", "test", "not-a-real-password", default(CancellationToken))).Challenge?.Kind == "image-captcha", "manual captcha");
			Check((await flow2.Continue("wrong", default(CancellationToken))).Challenge?.Kind == "image-captcha", "wrong captcha refresh");
			using CancellationTokenSource cancelled = new CancellationTokenSource();
			cancelled.Cancel();
			int calls = captcha.Calls;
			try
			{
				await flow2.Refresh(cancelled.Token);
				throw new Exception("Cancellation ignored");
			}
			catch (OperationCanceledException)
			{
			}
			Check(captcha.Calls == calls, "cancelled request never sent");
			flow2.UtcNow = () => DateTimeOffset.UtcNow.AddMinutes(6.0);
			await Reject(async delegate
			{
				await flow2.Refresh(default(CancellationToken));
			});
			Check(captcha.Calls == calls, "expired challenge never sent");
		}
		finally
		{
			if (flow2 != null)
			{
				await flow2.DisposeAsync();
			}
		}
		Check(captcha.Steps.Count == 0, "captcha script consumed");
		Script script2 = new Script();
		Register(script2);
		script2.Add((HttpRequestMessage _) => Json("{\"code\":1351,\"verify_url\":\"https://service.mkey.163.com/verify\"}", HttpStatusCode.Forbidden));
		script2.Add((HttpRequestMessage _) => Json("{\"user\":{\"id\":\"test-user\",\"token\":\"secret-test\"}}"));
		await using (ChannelLoginFlow flow3 = new ChannelLoginFlow(script2))
		{
			Check((await flow3.Begin("email", "test@example.invalid", "test", default(CancellationToken))).Challenge?.Kind == "external-verification", "1351 external verification");
			Check((object)(await flow3.Continue("", default(CancellationToken))).Session != null, "explicit retry after external verification");
		}
		Script attempts = new Script();
		Register(attempts);
		for (int num = 0; num < 8; num++)
		{
			attempts.Add((HttpRequestMessage _) => Json("{}"));
		}
		ChannelLoginFlow flow4 = new ChannelLoginFlow(attempts);
		try
		{
			await flow4.Begin("phone", "15500000000", "", default(CancellationToken));
			for (int i2 = 0; i2 < 7; i2++)
			{
				await flow4.Refresh(default(CancellationToken));
			}
			int calls = attempts.Calls;
			await Reject(async delegate
			{
				await flow4.Refresh(default(CancellationToken));
			});
			Check(attempts.Calls == calls, "eight-attempt cap");
		}
		finally
		{
			if (flow4 != null)
			{
				await flow4.DisposeAsync();
			}
		}
		Script shared = new Script();
		Register(shared);
		shared.Add((HttpRequestMessage _) => Json("{}"));
		Register(shared);
		shared.Add((HttpRequestMessage _) => Json("{}"));
		await using (ChannelLoginFlow a = new ChannelLoginFlow(shared))
		{
			await using ChannelLoginFlow b = new ChannelLoginFlow(shared);
			await a.Begin("phone", "15500000000", "", default(CancellationToken));
			await b.Begin("phone", "15500000001", "", default(CancellationToken));
			Check(shared.Steps.Count == 0, "shared handler does not share transaction cookies");
		}
		static HttpResponseMessage Image(HttpRequestMessage _)
		{
			return new HttpResponseMessage(HttpStatusCode.OK)
			{
				Content = new ByteArrayContent(Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+a5V8AAAAASUVORK5CYII="))
			};
		}
	}
}
