using System;
using System.IO;
using System.IO.Compression;
using AllInOne;
using PlanBuild.Blueprints;

internal static class CompressionTests
{
	internal static void Run()
	{
		var segment = MapShareChannel.Compress(new byte[1024 * 1024]);
		if (MapShareChannel.Decode(segment, 1) != null || MapShareChannel.Decode(segment, int.MaxValue) != null ||
			MapShareChannel.Decode(segment, -1) != null || MapShareChannel.Decode(null, 32) != null)
			throw new Exception("Invalid exploration size accepted.");

		static byte[] Blueprint(int lines, int imageSize, byte[] image)
		{
			using var buffer = new MemoryStream();
			using (var gzip = new GZipStream(buffer, CompressionMode.Compress, true))
			using (var writer = new BinaryWriter(gzip))
			{
				writer.Write(lines);
				writer.Write("#Name:房屋");
				writer.Write("#Pieces");
				writer.Write(imageSize);
				writer.Write(image);
			}
			return buffer.ToArray();
		}

		var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jRZkAAAAASUVORK5CYII=");
		var blob = Blueprint(2, png.Length, png);
		if (!BlueprintData.TryRead(blob, true, out var lines, out var image) || lines.Length != 2 ||
			lines[0] != "#Name:房屋" || image.Length != png.Length ||
			!BlueprintData.TryRead(blob, false, out _, out image) || image != null ||
			!BlueprintData.TryRead(Blueprint(2, 0, Array.Empty<byte>()), true, out _, out image) || image != null)
			throw new Exception("Valid blueprint rejected.");
		png[16] = png[20] = 127;
		if (BlueprintData.TryRead(Blueprint(int.MaxValue, 0, png), true, out _, out _) ||
			BlueprintData.TryRead(Blueprint(2, int.MaxValue, png), true, out _, out _) ||
			BlueprintData.TryRead(Blueprint(2, -1, png), false, out _, out _) ||
			BlueprintData.TryRead(Blueprint(2, png.Length, png), true, out _, out _))
			throw new Exception("Oversized blueprint accepted.");
	}
}
