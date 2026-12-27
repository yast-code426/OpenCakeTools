using System;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class ShieldTestFixtures
{
	private sealed class StubHandler : HttpMessageHandler
	{
		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
		{
			string text = request.RequestUri?.AbsoluteUri ?? "";
			byte[] array = Dll(text.Contains("name=hwid", StringComparison.Ordinal) ? "hwid" : (text.Contains("name=proxy12111", StringComparison.Ordinal) ? "proxy12111" : (text.Contains("name=proxy1218", StringComparison.Ordinal) ? "proxy1218" : "proxy1201")));
			return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
			{
				Content = new ByteArrayContent(array),
				Headers = 
				{
					{
						"X-Cake-Dll-Sha256",
						Convert.ToHexString(SHA256.HashData(array))
					},
					{
						"X-Cake-Dll-Size",
						array.Length.ToString(CultureInfo.InvariantCulture)
					}
				}
			});
		}
	}

	internal const string FixedHwid = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

	internal const string FixedSession = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";

	internal static byte[] Dll(string name)
	{
		byte[] array = new byte[(name == "hwid") ? 2048 : 4096];
		array[0] = 77;
		array[1] = 90;
		for (int i = 2; i < array.Length; i++)
		{
			array[i] = (byte)(i * 31 + name.Length);
		}
		return array;
	}

	internal static ShieldPayloads Payloads(string version)
	{
		return new ShieldPayloads(new ShieldDllClient(new HttpClient(new StubHandler())
		{
			BaseAddress = new Uri("https://fixture.invalid/")
		}, () => "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", new Uri("https://fixture.invalid/")), version, "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", null, preferEmbedded: true, Embed);
	}

	private static ShieldDll Embed(string name)
	{
		bool flag;
		switch (name)
		{
		case "proxy1201":
		case "proxy1218":
		case "proxy12111":
		case "hwid":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (!flag)
		{
			throw new ShieldFailure("此组件没有内嵌版本。");
		}
		return new ShieldDll(name, Dll(name));
	}
}
