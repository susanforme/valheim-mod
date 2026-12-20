using System;
using System.Collections.Generic;
using Common;

namespace EpicLoot.Adventure;

[Serializable]
public class BountyInfo
{
	public const int Version = 1;

	public int Interval;

	public long PlayerID;

	public Heightmap.Biome Biome;

	public BountyState State;

	public BountyTargetInfo Target = new BountyTargetInfo();

	public string TargetName = "";

	public int RewardIron;

	public int RewardGold;

	public int RewardCoins;

	public SerializableVector3 Position;

	public SerializableVector3 MinimapCircleOffset;

	public List<BountyTargetInfo> Adds = new List<BountyTargetInfo>();

	public bool Slain;

	public string ID => $"Bounty.{PlayerID}.{Interval}.{Biome}.{Target.MonsterID}";

	public void ToPackage(ZPackage pkg)
	{
		pkg.Write(1);
		pkg.Write(Interval);
		pkg.Write(PlayerID);
		pkg.Write((int)Biome);
		pkg.Write((int)State);
		Target.ToPackage(pkg);
		pkg.Write(TargetName);
		pkg.Write(RewardIron);
		pkg.Write(RewardGold);
		pkg.Write(RewardCoins);
		Position.ToPackage(pkg);
		MinimapCircleOffset.ToPackage(pkg);
		pkg.Write(Adds.Count);
		foreach (BountyTargetInfo add in Adds)
		{
			add.ToPackage(pkg);
		}
		pkg.Write(Slain);
	}

	public static BountyInfo FromPackage(ZPackage pkg)
	{
		BountyInfo bountyInfo = new BountyInfo();
		pkg.ReadInt();
		bountyInfo.Interval = pkg.ReadInt();
		bountyInfo.PlayerID = pkg.ReadLong();
		bountyInfo.Biome = (Heightmap.Biome)pkg.ReadInt();
		bountyInfo.State = (BountyState)pkg.ReadInt();
		bountyInfo.Target = BountyTargetInfo.FromPackage(pkg);
		bountyInfo.TargetName = pkg.ReadString();
		bountyInfo.RewardIron = pkg.ReadInt();
		bountyInfo.RewardGold = pkg.ReadInt();
		bountyInfo.RewardCoins = pkg.ReadInt();
		bountyInfo.Position = SerializableVector3.FromPackage(pkg);
		bountyInfo.MinimapCircleOffset = SerializableVector3.FromPackage(pkg);
		int num = pkg.ReadInt();
		bountyInfo.Adds = new List<BountyTargetInfo>();
		for (int i = 0; i < num; i++)
		{
			bountyInfo.Adds.Add(BountyTargetInfo.FromPackage(pkg));
		}
		bountyInfo.Slain = pkg.ReadBool();
		return bountyInfo;
	}
}
