// Adapted from Chistix Dry Pits 1.0.0 (plugin 0.3.0), with permission.
using System;
using System.IO;

namespace AllInOne.Terrain.Water;

internal sealed class ZoneState
{
	internal const short Dry = short.MinValue;
	private const int Version = 1;
	// GZip, little-endian. Heights are millimetres relative to sea level.
	private const int ByteCount = 8 + FloodPage.Count * 2 + (FloodPage.Count + 7) / 8;
	internal readonly short[] Levels = new short[FloodPage.Count];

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
			zoneState.Levels[i] = ((p.IsNode(i) && p.Depth[i] > 0.0005f) ? ((short)Math.Max(-32767, Math.Min(0, (int)Math.Round((p.Ground[i] + p.Depth[i]) * 1000f)))) : Dry);
		}
		return zoneState;
	}

	internal float DepthAt(int i, float ground)
	{
		if (Levels[i] == Dry || ground >= 0f)
		{
			return 0f;
		}
		return Math.Max(0f, Math.Min(0f - ground, (float)Levels[i] / 1000f - ground));
	}

	internal byte[] Serialize()
	{
		using MemoryStream memoryStream = new MemoryStream(ByteCount);
		using BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
		binaryWriter.Write(Version);
		binaryWriter.Write(FloodPage.Size);
		short[] levels = Levels;
		foreach (short value in levels)
		{
			binaryWriter.Write(value);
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
		if (payload == null || payload.Length > ByteCount + 128) return null;
		return Deserialize(BoundedCompression.GZip(payload, ByteCount, exact: true));
	}

	internal static ZoneState Deserialize(byte[] data)
	{
		if (data == null || data.Length != ByteCount)
		{
			return null;
		}
		try
		{
			using BinaryReader binaryReader = new BinaryReader(new MemoryStream(data));
			if (binaryReader.ReadInt32() != Version || binaryReader.ReadInt32() != FloodPage.Size)
			{
				return null;
			}
			ZoneState zoneState = new ZoneState();
			for (int i = 0; i < FloodPage.Count; i++)
			{
				zoneState.Levels[i] = Math.Min((short)0, binaryReader.ReadInt16());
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
