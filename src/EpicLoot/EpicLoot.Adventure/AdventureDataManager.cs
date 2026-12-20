using System;
using System.Collections.Generic;
using System.Linq;
using EpicLoot.Adventure.Feature;
using EpicLoot.Biomes;
using UnityEngine;

namespace EpicLoot.Adventure;

public static class AdventureDataManager
{
	public static AdventureDataConfig Config;

	private static readonly Dictionary<string, Sprite> _cachedTrophySprites = new Dictionary<string, Sprite>();

	public static SecretStashAdventureFeature SecretStash;

	public static GambleAdventureFeature Gamble;

	public static TreasureMapsAdventureFeature TreasureMaps;

	public static BountiesAdventureFeature Bounties;

	public static int CheatNumberOfBounties = -1;

	public static event Action? OnSetupAdventureData;

	public static void Initialize(AdventureDataConfig config)
	{
		Config = config;
		if (Config?.SecretStash != null && Config.SecretStash.RollsPerRarity.Count == 0)
		{
			Config.SecretStash.RollsPerRarity = Enumerable.Repeat(1, Rarities.Count).ToList();
		}
		TemperMan.ApplyConfig(Config?.Tempering);
		ReportUnresolvedBiomes();
		BiomeDataManager.SetLegacyBosses(Config?.Bounties?.Bosses);
		OnSetupAdventureData?.Invoke();
		SecretStash = new SecretStashAdventureFeature();
		Gamble = new GambleAdventureFeature();
		TreasureMaps = new TreasureMapsAdventureFeature();
		Bounties = new BountiesAdventureFeature();
		Config.TreasureMap.UpdateBiomeList();
		EpicLoot.Log("Updated/setup Adventure Data");
	}

	public static AdventureDataConfig GetCFG()
	{
		return Config;
	}

	public static void OnBiomeDataChanged()
	{
		if (Config != null)
		{
			ReportUnresolvedBiomes();
			Config.TreasureMap?.UpdateBiomeList();
		}
	}

	private static void ReportUnresolvedBiomes()
	{
		foreach (TreasureMapBiomeInfoConfig item in Config?.TreasureMap?.BiomeInfo ?? new List<TreasureMapBiomeInfoConfig>())
		{
			item.GetBiome();
		}
		foreach (BountyTargetConfig item2 in Config?.Bounties?.Targets ?? new List<BountyTargetConfig>())
		{
			item2.GetBiome();
		}
	}

	public static Sprite GetTrophyIconForMonster(string monsterID, bool isGold)
	{
		if (_cachedTrophySprites.TryGetValue(monsterID, out var value))
		{
			return value;
		}
		if (ZNetScene.instance != null)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(monsterID);
			if (prefab != null)
			{
				CharacterDrop component = prefab.GetComponent<CharacterDrop>();
				if (component != null)
				{
					ItemDrop itemDrop = (from x in component.m_drops
						where x.m_prefab != null
						select x.m_prefab.GetComponent<ItemDrop>() into x
						where x != null
						select x).FirstOrDefault((ItemDrop x) => x.m_itemData.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trophy);
					if (itemDrop != null)
					{
						value = itemDrop.m_itemData.GetIcon();
						if (value != null)
						{
							_cachedTrophySprites.Add(monsterID, value);
						}
						return value;
					}
				}
			}
		}
		string key = "NoTrophy" + (isGold ? "Gold" : "Iron") + "Sprite";
		if (_cachedTrophySprites.TryGetValue(key, out value))
		{
			return value;
		}
		if (ObjectDB.instance != null)
		{
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(isGold ? "GoldBountyToken" : "IronBountyToken");
			if (itemPrefab != null)
			{
				value = itemPrefab.GetComponent<ItemDrop>().m_itemData.GetIcon();
				if (value != null)
				{
					_cachedTrophySprites.Add(key, value);
				}
				return value;
			}
		}
		return null;
	}

	public static string GetBountyName(BountyInfo bountyInfo)
	{
		return Localization.instance.Localize(string.IsNullOrEmpty(bountyInfo.TargetName) ? GetMonsterName(bountyInfo.Target.MonsterID) : bountyInfo.TargetName);
	}

	public static string GetMonsterName(string monsterID)
	{
		return ZNetScene.instance.GetPrefab(monsterID)?.GetComponent<Character>()?.m_name ?? monsterID;
	}

	public static void OnZNetStart()
	{
		SecretStash.OnZNetStart();
		Gamble.OnZNetStart();
		TreasureMaps.OnZNetStart();
		Bounties.OnZNetStart();
	}

	public static void OnZNetDestroyed()
	{
		SecretStash.OnZNetDestroyed();
		Gamble.OnZNetDestroyed();
		TreasureMaps.OnZNetDestroyed();
		Bounties.OnZNetDestroyed();
		BountyLocationEarlyCache.Reset();
	}

	public static void OnWorldSave()
	{
		SecretStash.OnWorldSave();
		Gamble.OnWorldSave();
		TreasureMaps.OnWorldSave();
		Bounties.OnWorldSave();
	}
}
