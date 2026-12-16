using HarmonyLib;
using ImmersiveTrader.Components;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader;

public static class LegendaryMietegRegistry
{
	private static bool _prefabRegistered;

	private static bool _locationsRegistered;

	public static void RegisterPrefab()
	{
		if (_prefabRegistered)
		{
			return;
		}
		GameObject gameObject = ((PrefabManager.Instance.GetPrefab("Wraith") != null) ? PrefabManager.Instance.CreateClonedPrefab("ImmersiveTrader_NPC_legendary_mieteg", "Wraith") : null);
		if (gameObject != null)
		{
			NpcPrefabRegistry.MakePassive(gameObject);
			MonsterAI component = gameObject.GetComponent<MonsterAI>();
			if (component != null)
			{
				Traverse traverse = Traverse.Create(component);
				traverse.Field("m_despawnInDay").SetValue(false);
				traverse.Field("m_randomMoveRange").SetValue(0f);
				traverse.Field("m_enableHuntPlayer").SetValue(false);
				traverse.Field("m_afraidOfFire").SetValue(false);
				traverse.Field("m_avoidFire").SetValue(false);
			}
			ZNetView component2 = gameObject.GetComponent<ZNetView>();
			if (component2 != null)
			{
				component2.m_persistent = false;
			}
			TraderNpc traderNpc = gameObject.GetComponent<TraderNpc>() ?? gameObject.AddComponent<TraderNpc>();
			traderNpc.TraderId = "legendary_mieteg";
			NpcPrefabRegistry.PrepareCreatureTrader(gameObject, traderNpc);
		}
		else
		{
			Plugin.Log.LogWarning("Legendary Mieteg: Wraith unavailable, using the human trader shell.");
			gameObject = PrefabManager.Instance.CreateClonedPrefab("ImmersiveTrader_NPC_legendary_mieteg", "Hildir");
			if (gameObject == null)
			{
				Plugin.Log.LogError("Legendary Mieteg: no base prefab (Wraith/Hildir); Mieteg disabled.");
				return;
			}
			Trader component3 = gameObject.GetComponent<Trader>();
			if (component3 != null)
			{
				Object.DestroyImmediate(component3);
			}
			MonoBehaviour[] componentsInChildren = gameObject.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
			foreach (MonoBehaviour monoBehaviour in componentsInChildren)
			{
				if (monoBehaviour != null && (monoBehaviour.GetType().Name == "NpcTalk" || monoBehaviour.GetType().Name == "RandomSpeak"))
				{
					Object.DestroyImmediate(monoBehaviour);
				}
			}
			ZNetView component4 = gameObject.GetComponent<ZNetView>();
			if (component4 != null)
			{
				component4.m_persistent = false;
			}
			(gameObject.GetComponent<TraderNpc>() ?? gameObject.AddComponent<TraderNpc>()).TraderId = "legendary_mieteg";
			(gameObject.GetComponent<PlayerLikeNpcVisual>() ?? gameObject.AddComponent<PlayerLikeNpcVisual>()).TraderId = "legendary_mieteg";
		}
		if (gameObject.GetComponent<MietegGlow>() == null)
		{
			gameObject.AddComponent<MietegGlow>();
		}
		PrefabManager.Instance.AddPrefab(gameObject);
		_prefabRegistered = true;
		Plugin.Log.LogDebug("Legendary Mieteg prefab registered.");
	}

	public static void RegisterLocations()
	{
		if (!_locationsRegistered)
		{
			Heightmap.Biome[] array = new Heightmap.Biome[16]
			{
				Heightmap.Biome.BlackForest,
				Heightmap.Biome.BlackForest,
				Heightmap.Biome.Swamp,
				Heightmap.Biome.Swamp,
				Heightmap.Biome.Mountain,
				Heightmap.Biome.Mountain,
				Heightmap.Biome.Plains,
				Heightmap.Biome.Plains,
				Heightmap.Biome.BlackForest,
				Heightmap.Biome.Swamp,
				Heightmap.Biome.Mountain,
				Heightmap.Biome.Plains,
				Heightmap.Biome.BlackForest,
				Heightmap.Biome.Swamp,
				Heightmap.Biome.Mountain,
				Heightmap.Biome.Plains
			};
			for (int i = 0; i < array.Length; i++)
			{
				Heightmap.Biome biome = array[i];
				GameObject gameObject = ZoneManager.Instance.CreateLocationContainer(string.Format("{0}{1}_{2}", "ImmersiveTrader_MietegSite_", i, biome));
				GameObject gameObject2 = new GameObject("ImmersiveTrader_MietegAnchor");
				gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
				gameObject2.transform.localPosition = Vector3.zero;
				gameObject2.AddComponent<LegendaryMietegSiteAnchor>();
				LocationConfig locationConfig = new LocationConfig
				{
					Biome = biome,
					Quantity = 1,
					Unique = false,
					Priotized = false,
					ClearArea = false,
					ExteriorRadius = 5f,
					MinAltitude = 3f,
					MinDistance = 1500f,
					MaxDistance = 9000f,
					MinDistanceFromSimilar = 1500f,
					Group = "ImmersiveTrader_LegendaryMieteg",
					IconPlaced = false,
					IconAlways = false
				};
				ZoneManager.Instance.AddCustomLocation(new CustomLocation(gameObject, fixReference: false, locationConfig));
			}
			_locationsRegistered = true;
		}
	}
}
