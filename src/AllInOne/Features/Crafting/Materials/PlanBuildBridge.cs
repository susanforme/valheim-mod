using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using PlanBuild.Plans;
using UnityEngine;

namespace AllInOne;

// Use the same base, handoff, hotkey and reserve rules as hammer placement.
[HarmonyPatch(typeof(PlanPiece), nameof(PlanPiece.GetInventories))]
internal static class PlanBuildBridge
{
	private sealed class Chest(Container box) : PlanPiece.IInventory
	{
		public int CountItems(string resource) => CraftFromContainers.GetPullAmount(box.GetInventory(), resource, int.MaxValue, building: true);
		public bool HaveItem(string resource) => CountItems(resource) > 0;
		public void RemoveItem(string resource, int amount)
		{
			var player = Player.m_localPlayer;
			if (!player || amount <= 0 || !CraftFromContainers.TryAcquire(box, player.transform.position, MaterialUse.Build) ||
				CountItems(resource) < amount) return;
			box.GetInventory().RemoveItem(resource, amount);
			box.Save();
		}
	}

	[HarmonyPostfix]
	private static void AllInOne_BuildSources(Humanoid player, List<PlanPiece.IInventory> __result)
	{
		if (player == null || player != Player.m_localPlayer ||
			!CraftFromContainers.Enabled || !CraftFromContainers.AllowByKey()) return;
		foreach (var container in CraftFromContainers.GetNearbyContainers(player.transform.position, ordered: true, use: MaterialUse.Build))
			__result.Add(new Chest(container));
		// CraftyBoxes also exposes drawers that are not regular Valheim containers.
		if (Chainloader.PluginInfos.ContainsKey(PlanBuild.Patches.AzuCraftyBoxesGUID))
			CraftyBoxes.Add(player, __result);
	}

	private sealed class CraftyBoxes(object container) : PlanPiece.IInventory
	{
		private static readonly Type Plugin = AccessTools.TypeByName("AzuCraftyBoxes.AzuCraftyBoxesPlugin");
		private static readonly Type Api = AccessTools.TypeByName("AzuCraftyBoxes.API");
		private static readonly Type Interface = AccessTools.TypeByName("AzuCraftyBoxes.IContainers.IContainer");
		private static readonly MethodInfo Position = Interface?.GetMethod("GetPosition", Type.EmptyTypes);
		private static readonly MethodInfo Transform = Interface?.GetMethod("GetTransform", Type.EmptyTypes);
		private static readonly MethodInfo Count = Interface?.GetMethod("ItemCount");
		private static readonly MethodInfo Remove = Interface?.GetMethod("RemoveItem");
		private static readonly MethodInfo Name = Interface?.GetMethod("GetPrefabName");
		private static readonly MethodInfo Pull = Api?.GetMethod("CanItemBePulled");
		private static readonly MethodInfo Nearby = Api?.GetMethods().FirstOrDefault(m =>
			m.Name == "GetNearbyContainers" && m.IsGenericMethodDefinition && m.GetParameters().Length == 2)?.MakeGenericMethod(typeof(Humanoid));
		private static readonly ConfigEntryBase Enabled = Plugin?.GetField("ModEnabled")?.GetValue(null) as ConfigEntryBase;
		private static readonly ConfigEntryBase Range = Plugin?.GetField("mRange")?.GetValue(null) as ConfigEntryBase;

		internal static void Add(Humanoid player, List<PlanPiece.IInventory> inventories)
		{
			if (Nearby == null || Count == null || Remove == null || Name == null || Pull == null ||
				Range == null || Enabled == null || Convert.ToInt32(Enabled.BoxedValue) != 1) return;
			float range = Convert.ToSingle(Range.BoxedValue);
			var search = new MaterialSearch(player.transform.position, MaterialUse.Build);
			if (!(search.Reach > 0)) return;
			range = range > 0 ? Mathf.Min(range, search.Reach) : search.Reach;
			if (Nearby.Invoke(null, new object[] { player, range }) is not IEnumerable containers) return;
			foreach (var box in containers)
				if (Interface.IsInstanceOfType(box) && Name.Invoke(box, null) is string prefab &&
					prefab.IndexOf("drawer", StringComparison.OrdinalIgnoreCase) >= 0 && InBase(box, search))
					inventories.Add(new CraftyBoxes(box));
		}

		private static bool InBase(object box, MaterialSearch search)
		{
			if (Position?.Invoke(box, null) is Vector3 point) return search.Contains(point);
			var component = box as Component ?? Transform?.Invoke(box, null) as Component;
			return component && search.Contains(component.transform.position);
		}

		public bool HaveItem(string resource)
		{
			var item = ObjectDB.instance.m_items.FirstOrDefault(x => x && x.GetComponent<ItemDrop>()?.m_itemData?.m_shared?.m_name == resource);
			return item && (bool)Pull.Invoke(null, new object[] { Name.Invoke(container, null), item.name }) && CountItems(resource) > 0;
		}

		public int CountItems(string resource) =>
			Player.m_localPlayer && InBase(container, new MaterialSearch(Player.m_localPlayer.transform.position, MaterialUse.Build))
				? Math.Max(0, (int)Count.Invoke(container, new object[] { resource }) - (CraftFromContainers.Reserve(true) ? 1 : 0)) : 0;

		public void RemoveItem(string resource, int amount)
		{
			if (HaveItem(resource)) Remove.Invoke(container, new object[] { resource, Math.Min(CountItems(resource), amount) });
		}
	}
}
