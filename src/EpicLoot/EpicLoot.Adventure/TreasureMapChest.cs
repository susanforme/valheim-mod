using System.Collections.Generic;
using EpicLoot.Biomes;
using UnityEngine;

namespace EpicLoot.Adventure;

public class TreasureMapChest : MonoBehaviour
{
	public Heightmap.Biome Biome;

	public int Interval;

	public string LootTableName => "TreasureMapChest_" + BiomeDataManager.GetName(Biome);

	public void Setup(long playerID, Heightmap.Biome biome, int treasureMapInterval)
	{
		Reinitialize(biome, treasureMapInterval, hasBeenFound: false, playerID);
		Container component = GetComponent<Container>();
		if (component == null || component.m_nview == null)
		{
			EpicLoot.LogError($"Trying to set up TreasureMapChest ({biome} {treasureMapInterval}) but there was no Container component!");
			return;
		}
		ZDO zDO = component.m_nview.GetZDO();
		if (zDO != null && zDO.IsValid())
		{
			component.GetInventory().RemoveAll();
			zDO.Set("TreasureMapChest.Interval", Interval);
			zDO.Set("TreasureMapChest.Biome", Biome.ToString());
			zDO.Set("creator", playerID);
			List<ItemDrop.ItemData> items = LootRoller.RollLootTable(LootTableName, 1, LootTableName, transform.position);
			TreasureMapBiomeInfoConfig treasureMapBiomeInfoConfig = AdventureDataManager.Config.TreasureMap.BiomeInfo.Find((TreasureMapBiomeInfoConfig x) => x.GetBiome() == biome);
			int reservedSlots = ((treasureMapBiomeInfoConfig != null && treasureMapBiomeInfoConfig.ForestTokens > 0) ? 1 : 0) + ((treasureMapBiomeInfoConfig != null && treasureMapBiomeInfoConfig.IronTokens > 0) ? 1 : 0) + ((treasureMapBiomeInfoConfig != null && treasureMapBiomeInfoConfig.GoldTokens > 0) ? 1 : 0) + ((treasureMapBiomeInfoConfig != null && treasureMapBiomeInfoConfig.Coins > 0) ? 1 : 0);
			ContainerCapacity.AddItems(component, items, reservedSlots);
			if (treasureMapBiomeInfoConfig != null && treasureMapBiomeInfoConfig.ForestTokens > 0)
			{
				component.m_inventory.AddItem("ForestToken", treasureMapBiomeInfoConfig.ForestTokens, 1, 0, 0L, string.Empty, cheated: false);
			}
			if (treasureMapBiomeInfoConfig != null && treasureMapBiomeInfoConfig.IronTokens > 0)
			{
				component.m_inventory.AddItem("IronBountyToken", treasureMapBiomeInfoConfig.IronTokens, 1, 0, 0L, string.Empty, cheated: false);
			}
			if (treasureMapBiomeInfoConfig != null && treasureMapBiomeInfoConfig.GoldTokens > 0)
			{
				component.m_inventory.AddItem("GoldBountyToken", treasureMapBiomeInfoConfig.GoldTokens, 1, 0, 0L, string.Empty, cheated: false);
			}
			if (treasureMapBiomeInfoConfig != null && treasureMapBiomeInfoConfig.Coins > 0)
			{
				component.m_inventory.AddItem("Coins", treasureMapBiomeInfoConfig.Coins, 1, 0, 0L, string.Empty, cheated: false);
			}
			component.Save();
		}
		else
		{
			EpicLoot.LogError($"Trying to set up TreasureMapChest ({biome} {treasureMapInterval}) but ZDO was not valid!");
		}
	}

	public void Reinitialize(Heightmap.Biome biome, int treasureMapInterval, bool hasBeenFound, long ownerPlayerId)
	{
		Biome = biome;
		Interval = treasureMapInterval;
		gameObject.layer = 12;
		Container component = GetComponent<Container>();
		if (component != null)
		{
			string text = Localization.instance.Localize("$mod_epicloot_treasurechest_name", BiomeDataManager.GetLocalizationToken(Biome), (treasureMapInterval + 1).ToString());
			component.m_name = Localization.instance.Localize(text);
			component.m_privacy = (hasBeenFound ? Container.PrivacySetting.Public : Container.PrivacySetting.Private);
			component.m_autoDestroyEmpty = true;
			component.m_checkGuardStone = false;
		}
		Piece component2 = GetComponent<Piece>();
		if (component2 != null)
		{
			component2.m_creator = ownerPlayerId;
		}
		if (!hasBeenFound)
		{
			gameObject.AddComponent<Beacon>().m_range = EpicLoot.GetAndvaranautRange();
		}
		Object.Destroy(gameObject.GetComponent<WearNTear>());
	}

	public static bool IsLockedFor(Container container, long playerID)
	{
		ZDO chestZdo = GetChestZdo(container);
		if (chestZdo == null || chestZdo.GetBool("TreasureMapChest.HasBeenFound"))
		{
			return false;
		}
		long num = chestZdo.GetLong(ZDOVars.s_creator, 0L);
		if (num != 0L)
		{
			return num != playerID;
		}
		return false;
	}

	public static bool IsBuyer(Container container, long playerID)
	{
		ZDO chestZdo = GetChestZdo(container);
		if (chestZdo != null && playerID != 0L)
		{
			return chestZdo.GetLong(ZDOVars.s_creator, 0L) == playerID;
		}
		return false;
	}

	private static ZDO GetChestZdo(Container container)
	{
		if (!container.TryGetComponent<TreasureMapChest>(out var _))
		{
			return null;
		}
		ZDO zDO = ((container.m_nview == null) ? null : container.m_nview.GetZDO());
		if (zDO == null || !zDO.IsValid())
		{
			return null;
		}
		return zDO;
	}
}
