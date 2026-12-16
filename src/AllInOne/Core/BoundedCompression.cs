using System;
using System.IO;
using System.IO.Compression;

namespace AllInOne;

// The game uses single-member GZip for world/blueprint data. Exploration
// snapshots use raw Deflate, with the size supplied by the local minimap.
internal static class BoundedCompression
{
	internal static byte[] GZip(byte[] payload, int limit, bool exact = false)
	{
		if (payload == null || payload.Length < 18 || limit <= 0 ||
			payload[0] != 0x1f || payload[1] != 0x8b || payload[2] != 8) return null;
		// ISIZE is little-endian and untrusted. Check it against a local budget
		// before allocating, then verify the actual output, including EOF.
		int end = payload.Length - 4;
		int length = payload[end] | payload[end + 1] << 8 | payload[end + 2] << 16 | payload[end + 3] << 24;
		if (length <= 0 || length > limit || exact && length != limit) return null;
		return Decode(payload, length, gzip: true);
	}

	internal static byte[] Deflate(byte[] payload, int expected, int limit)
	{
		if (payload == null || payload.Length == 0 || expected <= 0 || expected > limit) return null;
		return Decode(payload, expected, gzip: false);
	}

	private static byte[] Decode(byte[] payload, int expected, bool gzip)
	{
		try
		{
			using var source = new MemoryStream(payload, writable: false);
			using Stream input = gzip ? new GZipStream(source, CompressionMode.Decompress)
				: new DeflateStream(source, CompressionMode.Decompress);
			var output = new byte[expected];
			for (int offset = 0; offset < output.Length;)
			{
				int read = input.Read(output, offset, output.Length - offset);
				if (read == 0) return null;
				offset += read;
			}
			return input.ReadByte() == -1 ? output : null;
		}
		catch (Exception error) when (error is IOException or InvalidDataException) { return null; }
	}
}
