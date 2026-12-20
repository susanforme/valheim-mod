using System;
using Common;

namespace EpicLoot.Adventure;

[Serializable]
public class TreasureMapChestInfo
{
	public int Interval;

	public Heightmap.Biome Biome;

	public TreasureMapState State;

	public SerializableVector3 Position;

	public SerializableVector3 MinimapCircleOffset;

	public long PlayerID;

	public void ToPackage(ZPackage pkg)
	{
		pkg.Write(Interval);
		pkg.Write((int)Biome);
		pkg.Write((int)State);
		Position.ToPackage(pkg);
		MinimapCircleOffset.ToPackage(pkg);
		pkg.Write(PlayerID);
	}

	public static TreasureMapChestInfo FromPackage(ZPackage pkg)
	{
		return new TreasureMapChestInfo
		{
			Interval = pkg.ReadInt(),
			Biome = (Heightmap.Biome)pkg.ReadInt(),
			State = (TreasureMapState)pkg.ReadInt(),
			Position = SerializableVector3.FromPackage(pkg),
			MinimapCircleOffset = SerializableVector3.FromPackage(pkg),
			PlayerID = pkg.ReadLong()
		};
	}
}
