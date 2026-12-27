using System.IO;
using System.Security.Cryptography;

namespace CakeTools;

internal static class EmbeddedNativePayloads
{
	internal static ShieldDll Read(string name)
	{
		string name2 = name switch
		{
			"proxy1201" => "CakeTools.Native.proxy1201.dll", 
			"proxy12111" => "CakeTools.Native.proxy12111.dll", 
			"proxy1218" => "CakeTools.Native.proxy1218.dll", 
			"hwid" => "CakeTools.Native.hwid.dll", 
			_ => throw new ShieldFailure("此组件没有内嵌版本。"), 
		};
		using Stream stream = typeof(EmbeddedNativePayloads).Assembly.GetManifestResourceStream(name2) ?? throw new ShieldFailure("内嵌组件缺失，将改用云端组件。");
		long length = stream.Length;
		if ((length < 1024 || length > 33554432) ? true : false)
		{
			throw new ShieldFailure("内嵌组件大小无效。");
		}
		byte[] array = new byte[checked((int)stream.Length)];
		try
		{
			stream.ReadExactly(array);
			if (array[0] != 77 || array[1] != 90)
			{
				throw new ShieldFailure("内嵌组件格式无效。");
			}
			return new ShieldDll(name, array);
		}
		catch
		{
			CryptographicOperations.ZeroMemory(array);
			throw;
		}
	}
}
