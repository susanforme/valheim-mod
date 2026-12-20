using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace EpicLoot.Adventure;

[Serializable]
public class AdventureSaveData
{
	public long WorldID;

	public int NumberOfTreasureMapsOrBountiesStarted;

	public List<TreasureMapChestInfo> TreasureMaps = new List<TreasureMapChestInfo>();

	public List<BountyInfo> Bounties = new List<BountyInfo>();

	public List<PurchasedGambleInfo> PurchasedGambles = new List<PurchasedGambleInfo>();

	[NonSerialized]
	public bool DebugMode;

	[NonSerialized]
	public int IntervalOverride;

	public void ToPackage(ZPackage pkg)
	{
		pkg.Write(WorldID);
		pkg.Write(NumberOfTreasureMapsOrBountiesStarted);
		pkg.Write(TreasureMaps.Count);
		foreach (TreasureMapChestInfo treasureMap in TreasureMaps)
		{
			treasureMap.ToPackage(pkg);
		}
		pkg.Write(Bounties.Count);
		foreach (BountyInfo bounty in Bounties)
		{
			bounty.ToPackage(pkg);
		}
		pkg.Write(PurchasedGambles.Count);
		foreach (PurchasedGambleInfo purchasedGamble in PurchasedGambles)
		{
			purchasedGamble.ToPackage(pkg);
		}
	}

	public static AdventureSaveData FromPackage(ZPackage pkg, int version)
	{
		AdventureSaveData adventureSaveData = new AdventureSaveData();
		adventureSaveData.WorldID = pkg.ReadLong();
		adventureSaveData.NumberOfTreasureMapsOrBountiesStarted = pkg.ReadInt();
		int num = pkg.ReadInt();
		adventureSaveData.TreasureMaps = new List<TreasureMapChestInfo>(num);
		for (int i = 0; i < num; i++)
		{
			adventureSaveData.TreasureMaps.Add(TreasureMapChestInfo.FromPackage(pkg));
		}
		int num2 = pkg.ReadInt();
		adventureSaveData.Bounties = new List<BountyInfo>(num2);
		for (int j = 0; j < num2; j++)
		{
			adventureSaveData.Bounties.Add(BountyInfo.FromPackage(pkg));
		}
		if (version >= 2)
		{
			int num3 = pkg.ReadInt();
			adventureSaveData.PurchasedGambles = new List<PurchasedGambleInfo>(num3);
			for (int k = 0; k < num3; k++)
			{
				adventureSaveData.PurchasedGambles.Add(PurchasedGambleInfo.FromPackage(pkg));
			}
		}
		return adventureSaveData;
	}

	public int PruneStaleRecords(int currentBountyInterval, int currentTreasureInterval, int currentGambleInterval)
	{
		return Bounties.RemoveAll((BountyInfo x) => (x.State == BountyState.Claimed || x.State == BountyState.Abandoned) && x.Interval < currentBountyInterval) + TreasureMaps.RemoveAll((TreasureMapChestInfo x) => x.State == TreasureMapState.Found && x.Interval < currentTreasureInterval) + PurchasedGambles.RemoveAll((PurchasedGambleInfo x) => x.Interval < currentGambleInterval);
	}

	public void PurchasedGamble(int interval, string gambleID)
	{
		if (!string.IsNullOrEmpty(gambleID) && !HasPurchasedGamble(interval, gambleID))
		{
			PurchasedGambles.Add(new PurchasedGambleInfo
			{
				Interval = interval,
				GambleID = gambleID
			});
		}
	}

	public bool HasPurchasedGamble(int interval, string gambleID)
	{
		return PurchasedGambles.Exists((PurchasedGambleInfo x) => x.Interval == interval && x.GambleID == gambleID);
	}

	public bool PurchasedTreasureMap(TreasureMapChestInfo chestInfo)
	{
		if (!DebugMode)
		{
			if (HasPurchasedTreasureMap(chestInfo.Interval, chestInfo.Biome))
			{
				EpicLoot.LogError($"Player has already purchased treasure map! (interval={chestInfo.Interval} biome={chestInfo.Biome})");
				return false;
			}
		}
		else if (IntervalOverride != 0)
		{
			chestInfo.Interval = IntervalOverride;
		}
		TreasureMaps.Add(chestInfo);
		NumberOfTreasureMapsOrBountiesStarted++;
		Tuple<int, Heightmap.Biome> key = new Tuple<int, Heightmap.Biome>(chestInfo.Interval, chestInfo.Biome);
		if (!MinimapController.TreasureMapPins.ContainsKey(key))
		{
			AreaPinInfo value = MinimapController.CreateTreasurePinInfo(chestInfo);
			MinimapController.AddPinJobToQueue(new PinJob
			{
				Task = MinimapPinQueueTask.AddTreasurePin,
				DebugMode = DebugMode,
				TreasurePin = new KeyValuePair<Tuple<int, Heightmap.Biome>, AreaPinInfo>(key, value)
			});
		}
		return true;
	}

	public bool FoundTreasureChest(int interval, Heightmap.Biome biome)
	{
		TreasureMapChestInfo treasureMapChestInfo = GetTreasureMapChestInfo(interval, biome);
		if (treasureMapChestInfo != null && treasureMapChestInfo.State == TreasureMapState.Purchased)
		{
			treasureMapChestInfo.State = TreasureMapState.Found;
			Tuple<int, Heightmap.Biome> key = new Tuple<int, Heightmap.Biome>(treasureMapChestInfo.Interval, treasureMapChestInfo.Biome);
			if (!MinimapController.TreasureMapPins.ContainsKey(key))
			{
				return true;
			}
			MinimapController.AddPinJobToQueue(new PinJob
			{
				Task = MinimapPinQueueTask.RemoveTreasurePin,
				DebugMode = DebugMode,
				TreasurePin = new KeyValuePair<Tuple<int, Heightmap.Biome>, AreaPinInfo>(key, MinimapController.TreasureMapPins[key])
			});
			return true;
		}
		return false;
	}

	public TreasureMapChestInfo GetTreasureMapChestInfo(int interval, Heightmap.Biome biome)
	{
		return TreasureMaps.Find((TreasureMapChestInfo x) => x.Interval == interval && x.Biome == biome);
	}

	public bool HasPurchasedTreasureMap(int interval, Heightmap.Biome biome)
	{
		return TreasureMaps.Exists((TreasureMapChestInfo x) => x.Interval == interval && x.Biome == biome);
	}

	public List<TreasureMapChestInfo> GetUnfoundTreasureChests()
	{
		return TreasureMaps.Where((TreasureMapChestInfo x) => x.State == TreasureMapState.Purchased).ToList();
	}

	public bool AcceptedBounty(BountyInfo bounty, Vector3 spawnPoint, Vector3 offset)
	{
		if (HasAcceptedBounty(bounty.Interval, bounty.ID))
		{
			EpicLoot.LogError($"Player has already accepted bounty! (interval={bounty.Interval} bountyID={bounty.ID})");
			return false;
		}
		if (bounty.State != BountyState.Available)
		{
			EpicLoot.LogError($"Can only accept available bounties! (interval={bounty.Interval} bountyID={bounty.ID})");
			return false;
		}
		bounty.State = BountyState.InProgress;
		bounty.Position = spawnPoint;
		bounty.MinimapCircleOffset = offset;
		Bounties.Add(bounty);
		string iD = bounty.ID;
		if (!MinimapController.BountyPins.ContainsKey(iD))
		{
			AreaPinInfo value = MinimapController.CreateBountyPinInfo(bounty);
			MinimapController.AddPinJobToQueue(new PinJob
			{
				Task = MinimapPinQueueTask.AddBountyPin,
				DebugMode = DebugMode,
				BountyPin = new KeyValuePair<string, AreaPinInfo>(iD, value)
			});
		}
		return true;
	}

	public BountyInfo GetBountyInfoByID(string bountyID)
	{
		return Bounties.Find((BountyInfo x) => x.ID == bountyID);
	}

	public bool HasAcceptedBounty(int interval, string bountyID)
	{
		return Bounties.Exists((BountyInfo x) => x.Interval == interval && x.ID == bountyID);
	}

	public bool BountyIsInProgress(int interval, string bountyID)
	{
		return Bounties.Exists((BountyInfo x) => x.State == BountyState.InProgress && x.Interval == interval && x.ID == bountyID);
	}

	public List<BountyInfo> GetInProgressBounties()
	{
		return Bounties.Where((BountyInfo x) => x.State == BountyState.InProgress).ToList();
	}

	public List<BountyInfo> GetClaimableBounties()
	{
		return Bounties.Where((BountyInfo x) => x.State == BountyState.Complete).ToList();
	}

	public void AbandonedBounty(string bountyID)
	{
		BountyInfo bountyInfoByID = GetBountyInfoByID(bountyID);
		if (bountyInfoByID != null && bountyInfoByID.State == BountyState.InProgress)
		{
			bountyInfoByID.State = BountyState.Abandoned;
		}
	}
}
