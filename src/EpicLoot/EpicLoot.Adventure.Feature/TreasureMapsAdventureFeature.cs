using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using EpicLoot.Biomes;
using UnityEngine;

namespace EpicLoot.Adventure.Feature;

public class TreasureMapsAdventureFeature : AdventureFeature
{
	public override int RefreshInterval => AdventureDataManager.Config.TreasureMap.RefreshInterval;

	public List<TreasureMapItemInfo> GetTreasureMaps()
	{
		List<TreasureMapItemInfo> list = new List<TreasureMapItemInfo>();
		if (Player.m_localPlayer == null)
		{
			return list;
		}
		int currentInterval = GetCurrentInterval();
		AdventureSaveData adventureSaveData = Player.m_localPlayer.GetAdventureSaveData();
		foreach (Heightmap.Biome biome in BiomeDataManager.BiomesInOrder.Select((BiomeDefinition d) => d.Biome))
		{
			if (BiomeDataManager.IsDiscoveredBy(Player.m_localPlayer, biome) && LootRoller.GetLootTable("TreasureMapChest_" + BiomeDataManager.GetName(biome)).Count > 0)
			{
				bool alreadyPurchased = adventureSaveData.HasPurchasedTreasureMap(currentInterval, biome);
				TreasureMapBiomeInfoConfig treasureMapBiomeInfoConfig = AdventureDataManager.Config.TreasureMap.BiomeInfo.Find((TreasureMapBiomeInfoConfig x) => x.GetBiome() == biome);
				if (treasureMapBiomeInfoConfig != null && treasureMapBiomeInfoConfig.Cost > 0)
				{
					list.Add(new TreasureMapItemInfo
					{
						Biome = biome,
						Interval = currentInterval,
						Cost = treasureMapBiomeInfoConfig.Cost,
						AlreadyPurchased = alreadyPurchased
					});
				}
			}
		}
		return list.OrderBy((TreasureMapItemInfo x) => x.Cost).ToList();
	}

	public IEnumerator SpawnTreasureChest(Heightmap.Biome biome, Player player, int price, Action<int, bool, Vector3> callback)
	{
		player.Message(MessageHud.MessageType.Center, "$mod_epicloot_treasuremap_locatingmsg");
		AdventureSaveData saveData = player.GetAdventureSaveData();
		yield return BountyLocationEarlyCache.TryGetBiomePoint(biome, (bool success, Vector3 spawnPoint) =>
		{
			if (success && CreateTreasureSpawner(biome, spawnPoint, saveData))
			{
				callback?.Invoke(price, arg2: true, spawnPoint);
			}
			else
			{
				callback?.Invoke(0, arg2: false, Vector3.zero);
			}
		});
	}

	private bool CreateTreasureSpawner(Heightmap.Biome biome, Vector3 spawnPoint, AdventureSaveData saveData)
	{
		TreasureMapChestInfo treasureMapChestInfo = new TreasureMapChestInfo
		{
			Biome = biome,
			Interval = GetCurrentInterval(),
			Position = spawnPoint,
			PlayerID = Player.m_localPlayer.GetPlayerID()
		};
		if (!saveData.PurchasedTreasureMap(treasureMapChestInfo))
		{
			EpicLoot.LogWarningForce($"Treasure map purchase for {biome} was refused by the save data; no chest spawned.");
			return false;
		}
		PlayerExtensions_Adventure.PersistLocalPlayerAdventureData();
		AdventureSpawnController.CreateForTreasure(treasureMapChestInfo, spawnPoint);
		Vector2 vector = UnityEngine.Random.insideUnitCircle * (AdventureDataManager.Config.TreasureMap.MinimapAreaRadius * 0.8f);
		Vector3 vector2 = new Vector3(vector.x, 0f, vector.y);
		Minimap.instance.ShowPointOnMap(spawnPoint + vector2);
		return true;
	}
}
