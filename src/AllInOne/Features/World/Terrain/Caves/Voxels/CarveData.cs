using System;
using System.Collections.Generic;

namespace AllInOne.Terrain.Caves.Voxels;

internal static class CarveData
{
	public const int Version = 9;

	// Both the legacy and current settings allow at most 20k operations.
	// A v9 scoop has the largest record (34 fixed bytes + direction + depth).
	// Do not reject old saves just because the current world uses a lower cap.
	private const int MaxOperations = 20000;
	private const int MaxBytes = 8 + MaxOperations * 50;

	public static readonly int ZdoKey = SaveKeys.CaveOperations.GetStableHashCode();

	private static readonly HashSet<int> WarnedPayloads = new();

	public static byte[] Serialize(List<CarveOp> operations)
	{
		ZPackage zPackage = new();
		zPackage.Write(Version);
		zPackage.Write(operations.Count);
		foreach (CarveOp operation in operations)
		{
			operation.Write(zPackage);
		}
		return Utils.Compress(zPackage.GetArray());
	}

	public static CarveDataState Read(byte[]? bytes, out List<CarveOp> operations)
	{
		operations = new List<CarveOp>();
		if (bytes == null || bytes.Length == 0)
		{
			return CarveDataState.Empty;
		}
		try
		{
			byte[] raw = BoundedCompression.GZip(bytes, MaxBytes);
			if (raw == null || raw.Length < 8) throw new System.IO.InvalidDataException();
			ZPackage zPackage = new ZPackage(raw);
			int num = zPackage.ReadInt();
			if (num > Version)
			{
				WarnOnce(bytes, string.Format("Unknown cave data version {0}. The zone is read-only until you update.", num));
				return CarveDataState.Unreadable;
			}
			int num2 = zPackage.ReadInt();
			if (num < 1 || num2 < 0 || num2 > MaxOperations || num2 > (zPackage.Size() - zPackage.GetPos()) / 20) return CarveDataState.Unreadable;
			List<CarveOp> list = new List<CarveOp>(num2);
			for (int i = 0; i < num2; i++)
			{
				list.Add(CarveOp.Read(zPackage, num));
			}
			operations = list;
			return CarveDataState.Ok;
		}
		catch (Exception ex)
		{
			WarnOnce(bytes, string.Format("Cannot read cave data ({0}). Original records retained.", ex.Message));
			return CarveDataState.Unreadable;
		}
	}

	private static void WarnOnce(byte[] payload, string message)
	{
		int num = payload.Length;
		for (int i = 0; i < payload.Length; i += 64)
		{
			num = num * 31 + payload[i];
		}
		if (WarnedPayloads.Add(num))
		{
			AllInOnePlugin.Log.LogWarning(message);
		}
	}

	internal static void Reset() => WarnedPayloads.Clear();
}
