using System.Collections.Generic;
using System.Reflection;
using AllInOne.InventoryFeatures.Recipes;
using HarmonyLib;
using Item = ItemDrop.ItemData;

namespace AllInOne.Storage;

// Limit by-name filtering to automatic selection. Explicit stacks, player
// transfers, inventory capacity and container stock keep vanilla semantics.
internal static class AutomaticItems
{
	private static bool station;

	[HarmonyPatch]
	internal static class StationScope
	{
		[HarmonyTargetMethods]
		private static IEnumerable<MethodBase> AllInOne_Stations()
		{
			yield return AccessTools.Method(typeof(Fireplace), nameof(Fireplace.Interact));
			yield return AccessTools.Method(typeof(Smelter), "OnAddOre");
			yield return AccessTools.Method(typeof(Smelter), "OnAddFuel");
			yield return AccessTools.Method(typeof(CookingStation), "OnInteract");
			yield return AccessTools.Method(typeof(CookingStation), "OnAddFuelSwitch");
			yield return AccessTools.Method(typeof(ShieldGenerator), "OnAddFuel");
			yield return AccessTools.Method(typeof(Fermenter), nameof(Fermenter.Interact));
			yield return AccessTools.Method(typeof(Turret), nameof(Turret.UseItem));
			yield return AccessTools.Method(typeof(LongshipUpgrades.ShipTurret), nameof(LongshipUpgrades.ShipTurret.UseItem));
		}

		[HarmonyPrefix, HarmonyPriority(Priority.First + 100)]
		internal static void AllInOne_StartStation(Humanoid user, object[] __args, out bool __state)
		{
			__state = station;
			station = user && user == Player.m_localPlayer && Settings.Ready && __args[__args.Length - 1] is not Item;
		}

		[HarmonyFinalizer]
		internal static void AllInOne_EndStation(bool __state) => station = __state;
	}

	[HarmonyPatch]
	private static class MaterialScope
	{
		[HarmonyTargetMethods]
		private static IEnumerable<MethodBase> AllInOne_MaterialMethods()
		{
			yield return AccessTools.Method(typeof(Player), nameof(Player.GetFirstRequiredItem));
			yield return AccessTools.Method(typeof(Player), nameof(Player.ConsumeResources));
		}

		[HarmonyPrefix]
		private static void AllInOne_StartMaterials(Player __instance, out CraftingContext.Scope? __state)
		{
			__state = KeptItems.Any && __instance == Player.m_localPlayer && !CraftingContext.IsActive ? CraftingContext.Enter() : null;
		}

		[HarmonyFinalizer]
		private static void AllInOne_EndMaterials(CraftingContext.Scope? __state) => __state?.Dispose();
	}

	internal static bool Skip(Inventory bag, string name) =>
		KeptItems.Contains(name) && (station || CraftingContext.IsActive) && KeptItems.IsBag(bag);

	[HarmonyPatch(typeof(Inventory))]
	private static class InventoryQueries
	{
		[HarmonyPostfix, HarmonyPatch(nameof(Inventory.GetItem), typeof(string), typeof(int), typeof(bool))]
		private static void AllInOne_SelectMaterial(Inventory __instance, ref Item __result)
		{
			if (__result != null && Skip(__instance, __result.m_shared.m_name)) __result = null;
		}

		[HarmonyPostfix, HarmonyPatch(nameof(Inventory.GetAmmoItem))]
		private static void AllInOne_SelectAmmo(Inventory __instance, string ammoName, string matchPrefabName, ref Item __result)
		{
			if (!station || !KeptItems.Protects(__instance, __result)) return;
			__result = null;
			foreach (var item in __instance.m_inventory)
			{
				if (KeptItems.Contains(item.m_shared.m_name) || item.m_shared.m_itemType is not
					(Item.ItemType.Ammo or Item.ItemType.AmmoNonEquipable or Item.ItemType.Consumable) ||
					item.m_shared.m_ammoType != ammoName || matchPrefabName != null && item.m_dropPrefab?.name != matchPrefabName) continue;
				if (__result == null || item.GridVectorToGridIndex(__instance.GetWidth()) < __result.GridVectorToGridIndex(__instance.GetWidth()))
					__result = item;
			}
		}

		// Hide only carried stock before CraftFromBackpack adds its own supply.
		[HarmonyPrefix, HarmonyPriority(Priority.First)]
		[HarmonyPatch(nameof(Inventory.HaveItem), typeof(string), typeof(bool))]
		private static bool AllInOne_HaveMaterial(Inventory __instance, string name) => !Skip(__instance, name);

		[HarmonyPrefix, HarmonyPriority(Priority.First)]
		[HarmonyPatch(nameof(Inventory.CountItems), typeof(string), typeof(int), typeof(bool))]
		private static bool AllInOne_CountMaterials(Inventory __instance, string name) => !Skip(__instance, name);

		// Let the backpack pay its share first. Only the remainder would be
		// taken from the character inventory by the original method.
		[HarmonyPrefix, HarmonyPriority(Priority.Last)]
		[HarmonyPatch(nameof(Inventory.RemoveItem), typeof(string), typeof(int), typeof(int), typeof(bool))]
		private static bool AllInOne_SpendMaterials(Inventory __instance, string name) => !Skip(__instance, name);
	}
}
