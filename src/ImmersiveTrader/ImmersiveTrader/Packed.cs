using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;

namespace ImmersiveTrader;

internal static class Packed
{
	internal static Stream Open(Assembly assembly, string resource)
	{
		Stream manifestResourceStream = assembly.GetManifestResourceStream(resource);
		if (manifestResourceStream == null)
		{
			return null;
		}
		if (resource.EndsWith(".gz", StringComparison.OrdinalIgnoreCase))
		{
			return manifestResourceStream;
		}
		int num = manifestResourceStream.ReadByte();
		int num2 = manifestResourceStream.ReadByte();
		manifestResourceStream.Position = 0L;
		if (num != 31 || num2 != 139)
		{
			return manifestResourceStream;
		}
		MemoryStream memoryStream = new MemoryStream();
		using (manifestResourceStream)
		{
			using GZipStream gZipStream = new GZipStream(manifestResourceStream, CompressionMode.Decompress);
			gZipStream.CopyTo(memoryStream);
		}
		memoryStream.Position = 0L;
		return memoryStream;
	}
}
