using System;
using System.Collections.Generic;
using System.Linq;
using EpicLoot.Config;
using EpicLoot.GatedItemType;

namespace EpicLoot.Adventure.Feature;

public class GambleAdventureFeature : AdventureFeature
{
	private const int PoolStream = 1;

	public override int RefreshInterval => AdventureDataManager.Config.Gamble.RefreshInterval;

	public List<SecretStashItemInfo> GetGambleItems()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || AdventureDataManager.Config == null)
		{
			return new List<SecretStashItemInfo>();
		}
		Random random = GetRandom();
		List<SecretStashItemInfo> availableGambles = GetAvailableGambles(GetRandom(1));
		AdventureFeature.RollOnListNTimes(random, availableGambles, AdventureDataManager.Config.Gamble.GamblesCount, out var results);
		AdventureFeature.RollOnListNTimes(random, availableGambles, AdventureDataManager.Config.Gamble.ForestTokenGamblesCount, out var results2);
		foreach (SecretStashItemInfo item in results2)
		{
			Currencies cost = item.Cost.Clone();
			SecretStashItemInfo secretStashItemInfo = new SecretStashItemInfo(item.ItemID, item.Item, cost, isGamble: true);
			secretStashItemInfo.Cost.Coins = (int)((float)item.Cost.Coins * AdventureDataManager.Config.Gamble.ForestTokenGambleCoinsCost);
			secretStashItemInfo.Cost.ForestTokens = random.Next(AdventureDataManager.Config.Gamble.ForestTokenGambleCostMin, AdventureDataManager.Config.Gamble.ForestTokenGambleCostMax + 1);
			secretStashItemInfo.Cost.IronBountyTokens = 0;
			secretStashItemInfo.Cost.GoldBountyTokens = 0;
			secretStashItemInfo.GuaranteedRarity = true;
			secretStashItemInfo.Rarity = ItemRarity.Rare;
			results.Add(secretStashItemInfo);
		}
		AdventureFeature.RollOnListNTimes(random, availableGambles, AdventureDataManager.Config.Gamble.IronBountyGamblesCount, out var results3);
		foreach (SecretStashItemInfo item2 in results3)
		{
			Currencies cost2 = item2.Cost.Clone();
			SecretStashItemInfo secretStashItemInfo2 = new SecretStashItemInfo(item2.ItemID, item2.Item, cost2, isGamble: true);
			secretStashItemInfo2.Cost.Coins = (int)((float)item2.Cost.Coins * AdventureDataManager.Config.Gamble.IronBountyGambleCoinsCost);
			secretStashItemInfo2.Cost.ForestTokens = 0;
			secretStashItemInfo2.Cost.IronBountyTokens = AdventureDataManager.Config.Gamble.IronBountyGambleCost;
			secretStashItemInfo2.Cost.GoldBountyTokens = 0;
			secretStashItemInfo2.GuaranteedRarity = true;
			secretStashItemInfo2.Rarity = ItemRarity.Epic;
			results.Add(secretStashItemInfo2);
		}
		AdventureFeature.RollOnListNTimes(random, availableGambles, AdventureDataManager.Config.Gamble.GoldBountyGamblesCount, out var results4);
		foreach (SecretStashItemInfo item3 in results4)
		{
			Currencies cost3 = item3.Cost.Clone();
			SecretStashItemInfo secretStashItemInfo3 = new SecretStashItemInfo(item3.ItemID, item3.Item, cost3, isGamble: true);
			secretStashItemInfo3.Cost.Coins = (int)((float)item3.Cost.Coins * AdventureDataManager.Config.Gamble.GoldBountyGambleCoinsCost);
			secretStashItemInfo3.Cost.ForestTokens = 0;
			secretStashItemInfo3.Cost.IronBountyTokens = 0;
			secretStashItemInfo3.Cost.GoldBountyTokens = AdventureDataManager.Config.Gamble.GoldBountyGambleCost;
			secretStashItemInfo3.GuaranteedRarity = true;
			secretStashItemInfo3.Rarity = ItemRarity.Legendary;
			results.Add(secretStashItemInfo3);
		}
		results = AdventureFeature.SortListByRarity(results);
		if (ELConfig.RemovePurchasedGambles.Value)
		{
			AdventureSaveData saveData = localPlayer.GetAdventureSaveData();
			int interval = GetCurrentInterval();
			results.RemoveAll((SecretStashItemInfo x) => saveData.HasPurchasedGamble(interval, GetGambleID(x)));
		}
		return results;
	}

	public static string GetGambleID(SecretStashItemInfo itemInfo)
	{
		if (!itemInfo.GuaranteedRarity)
		{
			return itemInfo.ItemID;
		}
		return $"{itemInfo.ItemID}|{itemInfo.Rarity}";
	}

	public void RecordGamblePurchase(Player player, SecretStashItemInfo itemInfo)
	{
		if (!(player == null) && itemInfo != null && itemInfo.IsGamble)
		{
			player.GetAdventureSaveData().PurchasedGamble(GetCurrentInterval(), GetGambleID(itemInfo));
			player.SaveAdventureSaveData();
		}
	}

	private List<SecretStashItemInfo> GetAvailableGambles(Random random)
	{
		List<SecretStashItemInfo> list = new List<SecretStashItemInfo>();
		HashSet<string> hashSet = new HashSet<string>();
		foreach (string gamble in AdventureDataManager.Config.Gamble.Gambles)
		{
			int num = 2;
			GatedItemTypeMode gatedItemTypeMode = EpicLoot.GetGatedItemTypeMode();
			if (gatedItemTypeMode == GatedItemTypeMode.Unlimited)
			{
				gatedItemTypeMode = GatedItemTypeMode.PlayerMustKnowRecipe;
			}
			bool allowItemFallback = gatedItemTypeMode == GatedItemTypeMode.CurrentBiomeGradualUnlock;
			for (int i = 0; i < num; i++)
			{
				if (string.IsNullOrEmpty(gamble))
				{
					continue;
				}
				List<string> validBosses = GatedItemTypeHelper.DetermineValidBosses(gatedItemTypeMode, lowestFirst: false);
				string gatedItemFromType = GatedItemTypeHelper.GetGatedItemFromType(gamble, gatedItemTypeMode, hashSet, validBosses, allowDuplicate: false, allowTypeFallback: false, allowItemFallback, random);
				if (!string.IsNullOrEmpty(gatedItemFromType))
				{
					ItemDrop itemDrop = AdventureFeature.CreateItemDrop(gatedItemFromType);
					if (!(itemDrop == null))
					{
						ItemDrop.ItemData itemData = itemDrop.m_itemData;
						Currencies gambleCost = GetGambleCost(gatedItemFromType);
						list.Add(new SecretStashItemInfo(gatedItemFromType, itemData, gambleCost, isGamble: true));
						hashSet.Add(gatedItemFromType);
						ZNetScene.instance.Destroy(itemDrop.gameObject);
					}
				}
			}
		}
		return list;
	}

	public Currencies GetGambleCost(string itemId)
	{
		SecretStashItemConfig secretStashItemConfig = AdventureDataManager.Config.Gamble.GambleCosts.Find((SecretStashItemConfig x) => x.Item == itemId);
		return new Currencies
		{
			Coins = (secretStashItemConfig?.CoinsCost ?? 10000),
			ForestTokens = (secretStashItemConfig?.ForestTokenCost ?? 0),
			IronBountyTokens = (secretStashItemConfig?.IronBountyTokenCost ?? 0),
			GoldBountyTokens = (secretStashItemConfig?.GoldBountyTokenCost ?? 0)
		};
	}

	public ItemDrop.ItemData GenerateGambleItem(SecretStashItemInfo itemInfo)
	{
		float[] array = AdventureDataManager.Config.Gamble.GambleRarityChance;
		if (itemInfo.GuaranteedRarity)
		{
			array = AdventureDataManager.Config.Gamble.GambleRarityChanceByRarity[(int)itemInfo.Rarity];
		}
		float num = ((array.Length != 0) ? array[0] : 1f);
		Random random = new Random();
		float num2 = array.Sum();
		if (random.NextDouble() * (double)num2 < (double)num)
		{
			return itemInfo.Item.Clone();
		}
		float[] array2 = new float[Rarities.Count];
		for (int i = 0; i < array2.Length; i++)
		{
			array2[i] = ((array.Length > i + 1) ? array[i + 1] : 1f);
		}
		LootTable lootTable = new LootTable();
		lootTable.Object = "Console";
		lootTable.LeveledLoot = new List<LeveledLootDef>
		{
			new LeveledLootDef
			{
				Level = 1,
				Drops = new float[1][] { new float[2] { 1f, 1f } },
				Loot = new LootDrop[1]
				{
					new LootDrop
					{
						Item = itemInfo.ItemID,
						Rarity = array2,
						Weight = 1f
					}
				}
			}
		};
		LootTable lootTable2 = lootTable;
		bool cheatDisableGating = LootRoller.CheatDisableGating;
		bool cheatRollingItem = LootRoller.CheatRollingItem;
		List<ItemDrop.ItemData> list;
		try
		{
			LootRoller.CheatDisableGating = true;
			LootRoller.CheatRollingItem = true;
			list = LootRoller.RollLootTable(lootTable2, 1, "Gamble", Player.m_localPlayer.transform.position);
		}
		finally
		{
			LootRoller.CheatRollingItem = cheatRollingItem;
			LootRoller.CheatDisableGating = cheatDisableGating;
		}
		if (list.Count <= 0)
		{
			return null;
		}
		return list[0];
	}
}
