using System;
using System.Text;

namespace CakeTools;

internal static class G79AuthSelfTest
{
	private static void Check(bool ok, string reason)
	{
		if (!ok)
		{
			throw new Exception("G79Auth: " + reason);
		}
	}

	internal static void Run()
	{
		string text = G79Auth.BuildPeNetworkGameAuthV2("4638866978460665031", "MHYwEAYHKoZIzj0CAQYFK4EEACIDYgAEVysh4bMe34Pem18Y1TOAn2SeaVFe/ks5X0C0kCNtwy2UfV3aFL891zBmeiYn0+Y72Hf7igzhUfC4nm3b5g7rUAFHvZlVdIhrAPaRTpWIzA5SkhILJ1a44XaanNRl8R+0", "CTCAKE__", "3052438926");
		Check(text == "{\"bit\":\"64\",\"clientKey\":\"MHYwEAYHKoZIzj0CAQYFK4EEACIDYgAEVysh4bMe34Pem18Y1TOAn2SeaVFe/ks5X0C0kCNtwy2UfV3aFL891zBmeiYn0+Y72Hf7igzhUfC4nm3b5g7rUAFHvZlVdIhrAPaRTpWIzA5SkhILJ1a44XaanNRl8R+0\",\"displayName\":\"CTCAKE__\",\"engineVersion\":\"3.10.5.301327\",\"netease_sid\":\"4638866978460665031:NetworkGame\",\"os_name\":\"android\",\"patchVersion\":\"3.10.16.302017\",\"uid\":3052438926}", "PE authv2 payload matches the captured client bytes");
		string s = G79Auth.DynamicToken("/authentication-v2", text + "\n", "0Jfdtckbw96cn3eF");
		Check(Convert.ToHexString(Encoding.UTF8.GetBytes(s)) == "655433764C4778394B4C76376F6A703131", "PE authv2 dynamic token matches the captured user-token");
		string text2 = G79Auth.BuildNetworkGameAuthV2("123", "key", "name", "42");
		Check(text2.Contains("\"os_name\":\"windows\"", StringComparison.Ordinal) && text2.Contains("\"pcCheck\":\"0\"", StringComparison.Ordinal), "PC authv2 payload unchanged");
	}
}
