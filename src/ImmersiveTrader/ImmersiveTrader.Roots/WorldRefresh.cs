using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Roots;

internal static class WorldRefresh
{
	[HarmonyPatch(typeof(SpawnSystem), "Awake")]
	private static class ZonePatch
	{
		[HarmonyPostfix]
		private static void Postfix(SpawnSystem __instance)
		{
			if ((bool)__instance && !__instance.GetComponent<RnrZoneRefresh>())
			{
				__instance.gameObject.AddComponent<RnrZoneRefresh>();
			}
		}
	}

	[HarmonyPatch(typeof(Container), "Awake")]
	private static class ChestPatch
	{
		[HarmonyPostfix]
		private static void Postfix(Container __instance)
		{
			if ((bool)__instance && WorldSpawn.IsLootChest(__instance) && !__instance.GetComponent<RnrChestRefresh>())
			{
				__instance.gameObject.AddComponent<RnrChestRefresh>();
			}
		}
	}

	private const string WorldKey = "rnr_worldrefresh";

	private const string ZoneKey = "rnr_refresh";

	private const string ChestKey = "rnr_loot";

	private static readonly MethodInfo Place = AccessTools.Method(typeof(ZoneSystem), "PlaceVegetation");

	private static readonly Type ClearArea = AccessTools.Inner(typeof(ZoneSystem), "ClearArea");

	internal static int Generation
	{
		get
		{
			ZoneSystem instance = ZoneSystem.instance;
			if (!(instance != null) || !instance.GetGlobalKey("rnr_worldrefresh", out var value) || !int.TryParse(value, out var result))
			{
				return 0;
			}
			return result;
		}
	}

	internal static bool Command(string[] args, Terminal context)
	{
		if (args.Length < 1 || args[0] != "world")
		{
			return false;
		}
		if (args.Length < 2 || args[1] != "refresh" || ZoneSystem.instance == null)
		{
			context.AddString("it world force - explored land gets the seed plants, wild bushes, mushrooms and chest items of this mod (refreshes so far: " + Generation + ")");
			return true;
		}
		int num = Generation + 1;
		ZoneSystem.instance.SetGlobalKey("rnr_worldrefresh " + num);
		context.AddString("World refresh " + num + " started. Every explored zone catches up when a player comes near it: seed plants, wild bushes and mushrooms appear, chests that still hold their loot get one roll" + (ItemSources.WorldItems ? "." : " (chest items are off: ItemSource takes them from quests)."));
		return true;
	}

	internal static void Stamp(Container chest)
	{
		int generation = Generation;
		if (generation > 0)
		{
			ZNetView component = chest.GetComponent<ZNetView>();
			if ((bool)component && component.IsValid())
			{
				component.GetZDO().Set("rnr_loot", generation);
			}
		}
	}

	internal static void Zone(ZNetView view, Vector3 position)
	{
		int generation = Generation;
		if (generation <= 0 || !view || !view.IsValid() || !view.IsOwner())
		{
			return;
		}
		ZDO zDO = view.GetZDO();
		if (zDO.GetInt("rnr_refresh") >= generation || !ZNetScene.instance || !ZNetScene.instance.IsAreaReady(position))
		{
			return;
		}
		try
		{
			if (!Seeds(position))
			{
				return;
			}
		}
		catch (Exception ex)
		{
			RootsModule.Log("World refresh failed in zone " + ZoneSystem.GetZone(position).ToString() + ": " + (ex.InnerException ?? ex).Message);
		}
		zDO.Set("rnr_refresh", generation);
	}

	private static bool Seeds(Vector3 position)
	{
		ZoneSystem instance = ZoneSystem.instance;
		if (instance == null || Place == null || ClearArea == null)
		{
			return true;
		}
		Vector2s zone = ZoneSystem.GetZone(position);
		Vector3 zonePos = ZoneSystem.GetZonePos(zone);
		Heightmap heightmap = Heightmap.FindHeightmap(zonePos);
		if (!heightmap)
		{
			return false;
		}
		List<Piece> list = new List<Piece>();
		Piece.GetAllPiecesInRadius(zonePos, 46f, list);
		if (list.Any((Piece p) => (bool)p && p.IsPlacedByPlayer()))
		{
			return true;
		}
		HashSet<string> ours = WorldSpawn.VegetationPrefabs();
		HashSet<string> standing = new HashSet<string>();
		foreach (Pickable item in Alive<Pickable>.All())
		{
			if ((bool)item && !(ZoneSystem.GetZone(item.transform.position) != zone))
			{
				string prefabName = Utils.GetPrefabName(item.gameObject);
				if (ours.Contains(prefabName))
				{
					standing.Add(prefabName);
				}
			}
		}
		List<ZoneSystem.ZoneVegetation> list2 = instance.m_vegetation.Where((ZoneSystem.ZoneVegetation v) => v != null && (bool)v.m_prefab && ours.Contains(v.m_prefab.name) && !standing.Contains(v.m_prefab.name)).ToList();
		if (list2.Count == 0)
		{
			return true;
		}
		IList list3 = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(ClearArea));
		if (instance.m_locationInstances.TryGetValue(zone, out var value) && value.m_placed && value.m_location != null && value.m_location.m_clearArea)
		{
			list3.Add(Activator.CreateInstance(ClearArea, value.m_position, value.m_location.m_exteriorRadius));
		}
		List<ZoneSystem.ZoneVegetation> vegetation = instance.m_vegetation;
		try
		{
			instance.m_vegetation = list2;
			Place.Invoke(instance, new object[7]
			{
				zone,
				zonePos,
				null,
				heightmap,
				list3,
				ZoneSystem.SpawnMode.Full,
				new List<GameObject>()
			});
		}
		finally
		{
			instance.m_vegetation = vegetation;
		}
		return true;
	}

	internal static void Chest(Container chest)
	{
		int generation = Generation;
		if (generation <= 0 || !chest)
		{
			return;
		}
		ZNetView component = chest.GetComponent<ZNetView>();
		if (!component || !component.IsValid() || !component.IsOwner())
		{
			return;
		}
		ZDO zDO = component.GetZDO();
		if (zDO.GetInt("rnr_loot") >= generation || !zDO.GetBool(ZDOVars.s_addedDefaultItems))
		{
			return;
		}
		zDO.Set("rnr_loot", generation);
		if (!ItemSources.WorldItems)
		{
			return;
		}
		Inventory inventory = chest.GetInventory();
		if (inventory == null || inventory.NrOfItems() == 0)
		{
			return;
		}
		Piece component2 = chest.GetComponent<Piece>();
		if (((bool)component2 && component2.IsPlacedByPlayer()) || inventory.GetAllItems().Any((ItemDrop.ItemData i) => (bool)i.m_dropPrefab && RootsModule.Own(i.m_dropPrefab.name)))
		{
			return;
		}
		try
		{
			WorldSpawn.Roll(chest);
		}
		catch (Exception ex)
		{
			RootsModule.Log("World refresh failed in a chest: " + ex.Message);
		}
	}
}
