using System;
using System.IO;

namespace PlanBuild.Blueprints;

// Wire format from Blueprint.ToBlob: line count, BinaryWriter strings,
// thumbnail byte count and optional PNG. Validate before creating any pieces.
internal static class BlueprintData
{
	private const int MaxBytes = 16 * 1024 * 1024;
	private const int MaxLines = 250000;
	internal const int MaxCompressed = MaxBytes + 65536;

	internal static bool TryRead(byte[] payload, bool loadImage, out string[] lines, out byte[] thumbnail)
	{
		lines = null;
		thumbnail = null;
		if (payload == null || payload.Length > MaxCompressed) return false;
		byte[] data = AllInOne.BoundedCompression.GZip(payload, MaxBytes);
		if (data == null || data.Length < 8) return false;
		try
		{
			using var input = new MemoryStream(data, writable: false);
			using var reader = new BinaryReader(input);
			int count = reader.ReadInt32();
			if (count < 0 || count > MaxLines || count > data.Length - 8) return false;
			var entries = new string[count];
			for (int i = 0; i < count; i++) entries[i] = reader.ReadString();
			int bytes = reader.ReadInt32();
			if (bytes < 0 || bytes != input.Length - input.Position) return false;
			if (loadImage && bytes > 0)
			{
				// ToBlob always writes PNG. Bound the decoded texture too.
				int offset = (int)input.Position;
				if (bytes < 24 || ReadBigEndian(data, offset) != 0x89504e47 ||
					ReadBigEndian(data, offset + 4) != 0x0d0a1a0a || ReadBigEndian(data, offset + 12) != 0x49484452)
					return false;
				uint width = ReadBigEndian(data, offset + 16), height = ReadBigEndian(data, offset + 20);
				if (width == 0 || height == 0 || (ulong)width * height > 4096UL * 4096) return false;
				thumbnail = reader.ReadBytes(bytes);
			}
			lines = entries;
			return true;
		}
		catch (Exception e) when (e is IOException or FormatException or ArgumentException) { return false; }
	}

	private static uint ReadBigEndian(byte[] bytes, int i) =>
		(uint)(bytes[i] << 24 | bytes[i + 1] << 16 | bytes[i + 2] << 8 | bytes[i + 3]);
}
