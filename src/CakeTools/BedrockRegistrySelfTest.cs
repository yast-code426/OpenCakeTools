using System;
using System.Collections.Generic;
using CakeTools.BedrockProxy;

namespace CakeTools;

internal static class BedrockRegistrySelfTest
{
	private static void Check(bool ok, string reason)
	{
		if (!ok)
		{
			throw new Exception("BedrockRegistry: " + reason);
		}
	}

	internal static void Run()
	{
		IReadOnlyList<string> registryResourceNames = JavaBedrockBridge.RegistryResourceNames;
		Check(registryResourceNames.Count == 12, $"expected 12 registry blobs, found {registryResourceNames.Count}");
		foreach (string item in registryResourceNames)
		{
			byte[] array = JavaBedrockBridge.LoadRegistryResource(item);
			Check(array.Length > 100, $"{item} is empty or truncated ({array.Length} bytes)");
		}
		byte[] array2 = JavaBedrockBridge.LoadRegistryResource("tags.bin");
		Check(array2.Length > 100, $"tags.bin is empty or truncated ({array2.Length} bytes)");
	}
}
