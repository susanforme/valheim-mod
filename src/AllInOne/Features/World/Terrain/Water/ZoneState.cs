// Adapted from Chistix Dry Pits 1.0.0 (plugin 0.3.0), with permission.
using System;
using System.IO;

namespace AllInOne.Terrain.Water;

internal sealed class ZoneState
{
	internal const int Dry = int.MinValue;
	// Keep the legacy encoding for ordinary sea-level records. Elevated
	// millimetres need more than a signed short in the mountains.
	// GZip, little-endian. Heights are millimetres relative to sea level.
	private const int ByteCount = 8 + FloodPage.Count * 2 + (FloodPage.Count + 7) / 8;
	private const int ExtendedBytes = ByteCount + FloodPage.Count * 2;
	internal readonly int[] Levels = new int[FloodPage.Count];

	internal readonly bool[] Reclaimed = new bool[FloodPage.Count];

	internal bool Trivial
	{
		get
		{
			for (int i = 0; i < FloodPage.Count; i++)
			{
				if (Levels[i] != Dry || Reclaimed[i])
				{
					return false;
				}
			}
			return true;
		}
	}

	internal static ZoneState Capture(FloodPage p)
	{
		ZoneState zoneState = new ZoneState();
		for (int i = 0; i < FloodPage.Count; i++)
		{
			zoneState.Reclaimed[i] = p.Reclaimed[i];
			zoneState.Levels[i] = p.IsNode(i) && p.Depth[i] > .0005f
				? (int)Math.Round((p.Ground[i] + p.Depth[i]) * 1000f) : Dry;
		}
		return zoneState;
	}

	internal float DepthAt(int i, float ground)
	{
		if (Levels[i] == Dry)
		{
			return 0f;
		}
		return Math.Max(0f, Levels[i] / 1000f - ground);
	}

	internal byte[] Serialize()
	{
		bool extended = Array.Exists(Levels, value => value != Dry && (value > 0 || value <= short.MinValue));
		using MemoryStream memoryStream = new MemoryStream(extended ? ExtendedBytes : ByteCount);
		using BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
		binaryWriter.Write(extended ? 2 : 1);
		binaryWriter.Write(FloodPage.Size);
		foreach (int value in Levels)
		{
			if (extended) binaryWriter.Write(value);
			else binaryWriter.Write(value == Dry ? short.MinValue : (short)value);
		}
		byte b = 0;
		for (int j = 0; j < FloodPage.Count; j++)
		{
			if (Reclaimed[j])
			{
				b |= (byte)(1 << (j & 7));
			}
			if ((j & 7) == 7 || j == FloodPage.Count - 1)
			{
				binaryWriter.Write(b);
				b = 0;
			}
		}
		binaryWriter.Flush();
		return memoryStream.ToArray();
	}

	internal static ZoneState Decode(byte[] payload)
	{
		if (payload == null || payload.Length > ExtendedBytes + 128) return null;
		return Deserialize(BoundedCompression.GZip(payload, ExtendedBytes));
	}

	internal static ZoneState Deserialize(byte[] data)
	{
		if (data == null || (data.Length != ByteCount && data.Length != ExtendedBytes))
		{
			return null;
		}
		try
		{
			using BinaryReader binaryReader = new BinaryReader(new MemoryStream(data));
			bool extended = data.Length == ExtendedBytes;
			if (binaryReader.ReadInt32() != (extended ? 2 : 1) || binaryReader.ReadInt32() != FloodPage.Size)
			{
				return null;
			}
			ZoneState zoneState = new ZoneState();
			for (int i = 0; i < FloodPage.Count; i++)
			{
				int value = extended ? binaryReader.ReadInt32() : binaryReader.ReadInt16();
				if (!extended) value = value == short.MinValue ? Dry : Math.Min(0, value);
				if (value != Dry && (value < -1000000 || value > 1000000)) return null;
				zoneState.Levels[i] = value;
			}
			byte b = 0;
			for (int j = 0; j < FloodPage.Count; j++)
			{
				if ((j & 7) == 0)
				{
					b = binaryReader.ReadByte();
				}
				zoneState.Reclaimed[j] = (b & (1 << (j & 7))) != 0;
			}
			return zoneState;
		}
		catch (EndOfStreamException)
		{
			return null;
		}
	}
}
