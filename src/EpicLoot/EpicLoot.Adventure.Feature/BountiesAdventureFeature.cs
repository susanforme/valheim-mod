using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using Common;
using EpicLoot.Biomes;
using EpicLoot.Config;
using EpicLoot_UnityLib;
using Jotunn.Managers;
using Newtonsoft.Json;
using UnityEngine;

namespace EpicLoot.Adventure.Feature;

public class BountiesAdventureFeature : AdventureFeature
{
	public sealed class BountyFilterNote
	{
		public string TargetID;

		public string ConfiguredBiome;

		public Heightmap.Biome Biome;

		public string Reason;
	}

	private readonly HashSet<ZDOID> _reportedKills = new HashSet<ZDOID>();

	public BountyLedger BountyLedger => BountyManagmentSystem.Instance.BountyLedger;

	public override int RefreshInterval => AdventureDataManager.Config.Bounties.RefreshInterval;

	public List<BountyInfo> GetAvailableBounties()
	{
		return GetAvailableBounties(GetCurrentInterval());
	}

	public bool BossBountiesGated()
	{
		GatedBountyMode value = ELConfig.BossBountyMode.Value;
		if ((uint)(value - 1) <= 1u)
		{
			return true;
		}
		return false;
	}

	public List<BountyInfo> GetAvailableBounties(int interval, bool removeAcceptedBounties = true, List<BountyFilterNote> diagnostics = null)
	{
		Player localPlayer = Player.m_localPlayer;
		MultiValueDictionary<Heightmap.Biome, BountyTargetConfig> multiValueDictionary = new MultiValueDictionary<Heightmap.Biome, BountyTargetConfig>();
		bool flag = BossBountiesGated();
		HashSet<Heightmap.Biome> hashSet = (flag ? ComputeUnlockedBiomes(ELConfig.BossBountyMode.Value, (string name) => ZoneSystem.instance.GetGlobalKey(name)) : null);
		foreach (BountyTargetConfig target in AdventureDataManager.Config.Bounties.Targets)
		{
			if (PrefabManager.Instance.GetPrefab(target.TargetID) == null)
			{
				EpicLoot.Log("Could not find bounty prefab " + target.TargetID);
				Note(target, Heightmap.Biome.None, "prefab not found");
				continue;
			}
			Heightmap.Biome biome = target.GetBiome();
			if (biome == Heightmap.Biome.None)
			{
				Note(target, biome, "biome name does not resolve");
			}
			else if (flag && !hashSet.Contains(biome))
			{
				Note(target, biome, "biome boss not defeated");
			}
			else if (!BiomeDataManager.IsDiscoveredBy(localPlayer, biome))
			{
				Note(target, biome, "biome not discovered");
			}
			else
			{
				multiValueDictionary.Add(biome, target);
			}
		}
		AdventureSaveData saveData = localPlayer.GetAdventureSaveData();
		List<BountyInfo> list = new List<BountyInfo>();
		foreach (KeyValuePair<Heightmap.Biome, List<BountyTargetConfig>> item in multiValueDictionary)
		{
			Heightmap.Biome key = item.Key;
			System.Random random = AdventureFeature.GetRandomForInterval(interval, RefreshInterval, BiomeDataManager.GetName(key).GetStableHashCode());
			BountyTargetConfig bountyTargetConfig = AdventureFeature.RollOnList(random, item.Value);
			list.Add(new BountyInfo
			{
				Biome = key,
				Interval = interval,
				PlayerID = localPlayer.GetPlayerID(),
				Target = new BountyTargetInfo
				{
					MonsterID = bountyTargetConfig.TargetID,
					Level = GetTargetLevel(random, bountyTargetConfig.RewardGold > 0, isAdd: false),
					Count = 1
				},
				TargetName = GenerateTargetName(random),
				RewardIron = bountyTargetConfig.RewardIron,
				RewardGold = bountyTargetConfig.RewardGold,
				RewardCoins = bountyTargetConfig.RewardCoins,
				Adds = bountyTargetConfig.Adds.Select((BountyTargetAddConfig x) => new BountyTargetInfo
				{
					MonsterID = x.ID,
					Count = x.Count,
					Level = GetTargetLevel(random, isGold: false, isAdd: true)
				}).ToList()
			});
		}
		if (removeAcceptedBounties)
		{
			list.RemoveAll((BountyInfo x) => saveData.Bounties.Exists((BountyInfo taken) => taken.Interval == x.Interval && taken.Biome == x.Biome));
		}
		return list;
		void Note(BountyTargetConfig config, Heightmap.Biome biome2, string reason)
		{
			diagnostics?.Add(new BountyFilterNote
			{
				TargetID = config.TargetID,
				ConfiguredBiome = config.Biome,
				Biome = biome2,
				Reason = reason
			});
		}
	}

	internal static HashSet<Heightmap.Biome> ComputeUnlockedBiomes(GatedBountyMode mode, Func<string, bool> hasKey)
	{
		HashSet<Heightmap.Biome> hashSet = new HashSet<Heightmap.Biome>();
		bool flag = mode == GatedBountyMode.BossKillUnlocksNextBiomeBounties;
		bool flag2 = true;
		bool flag3 = false;
		IReadOnlyList<string> readOnlyList = null;
		foreach (BiomeDefinition item in BiomeDataManager.BiomesInOrder)
		{
			bool flag4 = item.BossDefeatedKeys.All(hasKey);
			if (readOnlyList != null && !SameKeySet(readOnlyList, item.BossDefeatedKeys))
			{
				flag2 = flag3;
			}
			readOnlyList = item.BossDefeatedKeys;
			flag3 = flag4;
			if (flag4 || (flag & flag2))
			{
				hashSet.Add(item.Biome);
			}
		}
		return hashSet;
	}

	private static bool SameKeySet(IReadOnlyList<string> a, IReadOnlyList<string> b)
	{
		if (a.Count == b.Count)
		{
			return a.All(b.Contains);
		}
		return false;
	}

	public static string GenerateTargetName(System.Random random)
	{
		List<string> specialNames = AdventureDataManager.Config.Bounties.Names.SpecialNames;
		List<string> prefixes = AdventureDataManager.Config.Bounties.Names.Prefixes;
		List<string> suffixes = AdventureDataManager.Config.Bounties.Names.Suffixes;
		if (specialNames.Count == 0 && (prefixes.Count == 0 || suffixes.Count == 0))
		{
			return string.Empty;
		}
		if (random.NextDouble() <= (double)AdventureDataManager.Config.Bounties.Names.ChanceForSpecialName)
		{
			return AdventureFeature.RollOnList(random, specialNames);
		}
		string text = Localization.instance.Localize(AdventureFeature.RollOnList(random, prefixes));
		string text2 = Localization.instance.Localize(AdventureFeature.RollOnList(random, suffixes));
		string text3 = ((text2.StartsWith(" ") || text2.StartsWith(",")) ? "$mod_epicloot_bounties_targetnameformat_nospace" : "$mod_epicloot_bounties_targetnameformat");
		return Localization.instance.Localize(text3, text, text2);
	}

	private static int GetTargetLevel(System.Random random, bool isGold, bool isAdd)
	{
		int minValue;
		if (isAdd)
		{
			minValue = AdventureDataManager.Config.Bounties.AddsMinLevel;
		}
		else
		{
			minValue = (isGold ? AdventureDataManager.Config.Bounties.GoldMinLevel : AdventureDataManager.Config.Bounties.IronMinLevel);
		}
		int num;
		if (isAdd)
		{
			num = AdventureDataManager.Config.Bounties.AddsMaxLevel;
		}
		else
		{
			num = (isGold ? AdventureDataManager.Config.Bounties.GoldMaxLevel : AdventureDataManager.Config.Bounties.IronMaxLevel);
		}
		return random.Next(minValue, num + 1);
	}

	public List<BountyInfo> GetClaimableBounties()
	{
		List<BountyInfo> result = new List<BountyInfo>();
		AdventureSaveData adventureSaveData = Player.m_localPlayer.GetAdventureSaveData();
		if (adventureSaveData == null)
		{
			return result;
		}
		return adventureSaveData.GetClaimableBounties().Concat(adventureSaveData.GetInProgressBounties()).ToList();
	}

	public IEnumerator AcceptBounty(Player player, BountyInfo bounty, Action<bool, Vector3> callback)
	{
		player.Message(MessageHud.MessageType.Center, "$mod_epicloot_bounties_locatingmsg");
		AdventureSaveData saveData = player.GetAdventureSaveData();
		yield return BountyLocationEarlyCache.TryGetBiomePoint(bounty.Biome, (bool success, Vector3 spawnPoint) =>
		{
			if (success)
			{
				if (!saveData.AcceptedBounty(bounty, spawnPoint, Vector3.zero))
				{
					EpicLoot.LogWarningForce("Save data refused bounty " + bounty.ID + " " + $"({bounty.Biome}, state={bounty.State}); nothing was spawned.");
					callback?.Invoke(arg1: false, spawnPoint);
					return;
				}
				saveData.NumberOfTreasureMapsOrBountiesStarted++;
				player.SaveAdventureSaveData();
				SpawnBountyInitilizer(bounty, spawnPoint, Vector3.zero);
			}
			callback?.Invoke(success, spawnPoint);
		});
	}

	private static void SpawnBountyInitilizer(BountyInfo bounty, Vector3 spawnPoint, Vector3 offset)
	{
		bounty.Position = spawnPoint;
		AdventureSpawnController.CreateForBounty(bounty, spawnPoint);
		Minimap.instance.ShowPointOnMap(spawnPoint + offset);
	}

	private static void OnBountyTargetSlain(BountyInfo bounty, string monsterID, bool isAdd)
	{
		if (!(Player.m_localPlayer == null) && bounty.PlayerID == Player.m_localPlayer.GetPlayerID())
		{
			OnBountyTargetSlain(Player.m_localPlayer.GetAdventureSaveData(), bounty.ID, monsterID, isAdd);
		}
	}

	private static void OnBountyTargetSlain(AdventureSaveData saveData, string bountyID, string monsterID, bool isAdd)
	{
		if (saveData == null)
		{
			return;
		}
		BountyInfo bountyInfoByID = saveData.GetBountyInfoByID(bountyID);
		if (bountyInfoByID == null || !saveData.HasAcceptedBounty(bountyInfoByID.Interval, bountyInfoByID.ID) || bountyInfoByID.State != BountyState.InProgress)
		{
			return;
		}
		EpicLoot.Log("Bounty Target Slain: bounty=" + bountyInfoByID.ID + " monsterId=" + monsterID + " (" + (isAdd ? "add" : "main target") + ")");
		if (!isAdd && bountyInfoByID.Target.MonsterID == monsterID)
		{
			bountyInfoByID.Slain = true;
		}
		if (isAdd)
		{
			foreach (BountyTargetInfo add in bountyInfoByID.Adds)
			{
				if (add.MonsterID == monsterID && add.Count > 0)
				{
					add.Count--;
					break;
				}
			}
		}
		if (bountyInfoByID.Slain && bountyInfoByID.Adds.Sum((BountyTargetInfo x) => x.Count) == 0)
		{
			MessageHud.instance.ShowBiomeFoundMsg("$mod_epicloot_bounties_completemsg", playStinger: true);
			bountyInfoByID.State = BountyState.Complete;
			RemoveMinimapPin(bountyInfoByID);
		}
		PlayerExtensions_Adventure.PersistLocalPlayerAdventureData();
	}

	public void ClaimBountyReward(BountyInfo bountyInfo)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null) && localPlayer.GetAdventureSaveData().HasAcceptedBounty(bountyInfo.Interval, bountyInfo.ID) && bountyInfo.State == BountyState.Complete)
		{
			bountyInfo.State = BountyState.Claimed;
			localPlayer.SaveAdventureSaveData();
			MessageHud.instance.ShowBiomeFoundMsg("$mod_epicloot_bounties_claimedmsg", playStinger: true);
			if (bountyInfo.RewardIron > 0)
			{
				InventoryManagement.Instance.GiveItem("IronBountyToken", bountyInfo.RewardIron);
			}
			if (bountyInfo.RewardGold > 0)
			{
				InventoryManagement.Instance.GiveItem("GoldBountyToken", bountyInfo.RewardGold);
			}
			if (bountyInfo.RewardCoins > 0)
			{
				InventoryManagement.Instance.GiveItem("Coins", bountyInfo.RewardCoins);
			}
			API.RaiseBountyCompleted(localPlayer, bountyInfo.Target?.MonsterID);
		}
	}

	public void AbandonBounty(BountyInfo bountyInfo)
	{
		AdventureSaveData adventureSaveData = Player.m_localPlayer.GetAdventureSaveData();
		if (adventureSaveData != null && bountyInfo != null && adventureSaveData.BountyIsInProgress(bountyInfo.Interval, bountyInfo.ID))
		{
			adventureSaveData.AbandonedBounty(bountyInfo.ID);
			PlayerExtensions_Adventure.PersistLocalPlayerAdventureData();
			RemoveMinimapPin(bountyInfo);
			ZPackage zPackage = new ZPackage();
			bountyInfo.ToPackage(zPackage);
			ZRoutedRpc.instance?.InvokeRoutedRPC("AbandonBounty", zPackage);
		}
	}

	private void RPC_Server_AbandonBounty(long sender, ZPackage pkg)
	{
		if (Common.Utils.IsServer())
		{
			BountyInfo bountyInfo;
			try
			{
				bountyInfo = BountyInfo.FromPackage(pkg);
			}
			catch (Exception)
			{
				return;
			}
			if (!SenderIsPlayer(sender, bountyInfo.PlayerID))
			{
				EpicLoot.LogWarning($"Ignored a request from peer {sender} to remove someone else's bounty {bountyInfo.ID}.");
			}
			else
			{
				ZNet.instance.StartCoroutine(RemoveBountySpawns(bountyInfo));
			}
		}
	}

	private static IEnumerator RemoveBountySpawns(BountyInfo bounty)
	{
		List<string> list = new List<string>
		{
			"EL_SpawnController",
			bounty.Target?.MonsterID
		};
		list.AddRange(bounty.Adds.Select((BountyTargetInfo x) => x.MonsterID));
		int removed = 0;
		foreach (string prefab in list.Where((string x) => !string.IsNullOrEmpty(x)).Distinct())
		{
			List<ZDO> zdos = new List<ZDO>();
			int index = 0;
			while (ZDOMan.instance != null && !ZDOMan.instance.GetAllZDOsWithPrefabIterative(prefab, zdos, ref index))
			{
				yield return null;
			}
			if (ZDOMan.instance == null)
			{
				yield break;
			}
			foreach (ZDO item in zdos)
			{
				if (((!(prefab == "EL_SpawnController")) ? (item.GetString("BountyID") == bounty.ID) : (AdventureSpawnController.TryReadBounty(item, out var bountyInfo) && bountyInfo.ID == bounty.ID)) && item.IsValid())
				{
					ZNetView zNetView = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(item) : null);
					item.SetOwner(ZDOMan.GetSessionID());
					if (zNetView != null)
					{
						ZNetScene.instance.Destroy(zNetView.gameObject);
					}
					else
					{
						ZDOMan.instance.DestroyZDO(item);
					}
					removed++;
				}
			}
		}
		EpicLoot.Log($"Removed {removed} spawner and creature object(s) of abandoned bounty {bounty.ID}.");
	}

	private static void RemoveMinimapPin(BountyInfo bountyInfo)
	{
		if (MinimapController.BountyPins.ContainsKey(bountyInfo.ID))
		{
			MinimapController.AddPinJobToQueue(new PinJob
			{
				Task = MinimapPinQueueTask.RemoveBountyPin,
				DebugMode = MinimapController.DebugMode,
				BountyPin = new KeyValuePair<string, AreaPinInfo>(bountyInfo.ID, MinimapController.BountyPins[bountyInfo.ID])
			});
		}
	}

	public void RegisterRPC(ZRoutedRpc routedRpc)
	{
		if (!ZNet.instance.IsDedicated())
		{
			routedRpc.Register<string>("SendKillLogs", RPC_Client_ReceiveKillLogs);
			routedRpc.Register<ZPackage, string, bool>("SlayBountyTargetFromServer", RPC_Client_SlayBountyTargetFromServer);
		}
		if (Common.Utils.IsServer())
		{
			routedRpc.Register<ZDOID, string, bool>("SlayBountyTarget", RPC_SlayBountyTarget);
			routedRpc.Register<long>("RequestKillLogs", RPC_Server_RequestKillLogs);
			routedRpc.Register<ZPackage>("AbandonBounty", RPC_Server_AbandonBounty);
		}
	}

	private static bool IsFromServer(long sender)
	{
		if (!ZNet.instance.IsServer())
		{
			ZNetPeer serverPeer = ZNet.instance.GetServerPeer();
			if (serverPeer != null)
			{
				return sender == serverPeer.m_uid;
			}
			return false;
		}
		return sender == ZDOMan.GetSessionID();
	}

	private void RPC_Client_SlayBountyTargetFromServer(long sender, ZPackage pkg, string monsterID, bool isAdd)
	{
		if (IsFromServer(sender))
		{
			OnBountyTargetSlain(BountyInfo.FromPackage(pkg), monsterID, isAdd);
		}
	}

	public void RPC_SlayBountyTarget(long sender, ZDOID creatureID, string monsterID, bool isAdd)
	{
		if (!Common.Utils.IsServer())
		{
			return;
		}
		ZDO zDO = ZDOMan.instance.GetZDO(creatureID);
		if (zDO == null || zDO.GetOwner() != sender || zDO.GetString("MonsterID") != monsterID || zDO.GetBool("IsAdd") != isAdd)
		{
			EpicLoot.LogWarning($"Ignored a bounty kill report from peer {sender}: the creature is gone, not " + "owned by that peer, or not that bounty's " + monsterID + ".");
			return;
		}
		if (_reportedKills.Count >= 4096)
		{
			_reportedKills.Clear();
		}
		if (_reportedKills.Add(creatureID))
		{
			BountyInfo bountyInfo;
			try
			{
				bountyInfo = BountyInfo.FromPackage(new ZPackage(zDO.GetString("BountyData")));
			}
			catch (Exception)
			{
				EpicLoot.LogWarning("Bounty creature " + monsterID + " carries no readable bounty; the kill is not credited.");
				return;
			}
			if (!(bountyInfo.ID != zDO.GetString("BountyID")))
			{
				EpicLoot.Log("Bounty kill: " + monsterID + " (" + (isAdd ? "minion" : "target") + ") for " + bountyInfo.ID);
				ZPackage zPackage = new ZPackage();
				bountyInfo.ToPackage(zPackage);
				ZRoutedRpc.instance.InvokeRoutedRPC(0L, "SlayBountyTargetFromServer", zPackage, monsterID, isAdd);
				AddSlainBountyTargetToLedger(bountyInfo, monsterID, isAdd);
				API.RaiseBountyTargetSlain(bountyInfo, monsterID, isAdd);
			}
		}
	}

	private void AddSlainBountyTargetToLedger(BountyInfo bounty, string monsterID, bool isAdd)
	{
		if (BountyLedger == null)
		{
			EpicLoot.LogError("[BountyLedger] Server tried to add kill log to bounty ledger but BountyLedger was null");
		}
		else if (Player.m_localPlayer != null && Player.m_localPlayer.GetPlayerID() == bounty.PlayerID)
		{
			EpicLoot.Log($"[BountyLedger] This player ({bounty.PlayerID}) is the hosting local player");
		}
		else if ((from zdo in ZNet.instance.GetAllCharacterZDOS()
			select zdo.GetLong("playerID", 0L)).Any((long playerID) => playerID == bounty.PlayerID))
		{
			EpicLoot.Log($"[BountyLedger] This player ({bounty.PlayerID}) is connected to server, " + "do not need to log the kill.");
		}
		else
		{
			BountyLedger.AddKillLog(bounty.PlayerID, bounty.ID, monsterID, isAdd);
		}
	}

	public override void OnWorldSave()
	{
		BountyManagmentSystem.Instance.Save();
	}

	private static bool SenderIsPlayer(long sender, long playerID)
	{
		if (sender == ZDOMan.GetSessionID())
		{
			if (Player.m_localPlayer != null)
			{
				return Player.m_localPlayer.GetPlayerID() == playerID;
			}
			return false;
		}
		ZNetPeer peer = ZNet.instance.GetPeer(sender);
		ZDO zDO = ((peer != null) ? ZDOMan.instance.GetZDO(peer.m_characterID) : null);
		if (zDO != null)
		{
			return zDO.GetLong(ZDOVars.s_playerID, 0L) == playerID;
		}
		return false;
	}

	private void RPC_Server_RequestKillLogs(long sender, long playerID)
	{
		if (!Common.Utils.IsServer() || BountyLedger == null || !SenderIsPlayer(sender, playerID))
		{
			return;
		}
		List<BountyKillLog> allKillLogs = BountyLedger.GetAllKillLogs(playerID);
		if (allKillLogs != null && allKillLogs.Count != 0)
		{
			string text = JsonConvert.SerializeObject(allKillLogs, Formatting.Indented);
			if (!text.IsNullOrWhiteSpace())
			{
				ZRoutedRpc.instance.InvokeRoutedRPC(sender, "SendKillLogs", text);
				BountyLedger.RemoveKillLogsForPlayer(playerID);
			}
		}
	}

	private void RPC_Client_ReceiveKillLogs(long sender, string logData)
	{
		if (!IsFromServer(sender))
		{
			return;
		}
		BountyKillLog[] array = JsonConvert.DeserializeObject<BountyKillLog[]>(logData);
		if (array != null && !(Player.m_localPlayer == null))
		{
			AdventureSaveData adventureSaveData = Player.m_localPlayer.GetAdventureSaveData();
			BountyKillLog[] array2 = array;
			foreach (BountyKillLog bountyKillLog in array2)
			{
				OnBountyTargetSlain(adventureSaveData, bountyKillLog.BountyID, bountyKillLog.MonsterID, bountyKillLog.IsAdd);
			}
		}
	}
}
