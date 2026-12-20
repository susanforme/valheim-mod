using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Item = ItemDrop.ItemData;

namespace AllInOne.Storage;

// A character's selection, separate from permanent QuickStack favorites.
// Only the inventory owner makes a selection. No item or RPC data is changed.
[HarmonyPatch]
internal static class KeptItems
{
	private static readonly HashSet<string> names = new(StringComparer.Ordinal);
	private static Player owner;
	private static int moving;

	internal static bool Any => names.Count != 0;
	internal static bool Contains(string name) => Any && names.Contains(name);
	internal static bool Protects(Inventory inventory, Item item) =>
		item?.m_shared != null && Contains(item.m_shared.m_name) && IsBag(inventory);
	internal static bool IsBag(Inventory inventory) =>
		owner && owner == Player.m_localPlayer && owner.GetInventory() == inventory;

	internal static void Clear()
	{
		owner = null;
		moving = 0;
		names.Clear();
	}

	[HarmonyPostfix, HarmonyPatch(typeof(Player), "Start")]
	internal static void AllInOne_LoadKeptItems(Player __instance)
	{
		if (__instance == Player.m_localPlayer) Load(__instance);
	}

	private static void Load(Player player)
	{
		Clear();
		owner = player;
		if (!owner.m_customData.TryGetValue(SaveKeys.KeptItems, out string data)) return;
		foreach (string line in data.Split('\n'))
			if (line.Length > 0) names.Add(Uri.UnescapeDataString(line));
		Prune();
	}

	internal static void Toggle(Player player, Item item)
	{
		if (!player || player != Player.m_localPlayer || !player.GetInventory().ContainsItem(item)) return;
		if (owner != player) Load(player);
		string name = item.m_shared.m_name;
		if (!names.Add(name)) names.Remove(name);
		Save();
	}

	// Rejected deposits and upgrades can remove the last stack temporarily.
	internal static void Restore(Inventory bag, string name)
	{
		if (IsBag(bag) && !Contains(name) && !Missing(name) && names.Add(name)) Save();
	}

	private static void Save()
	{
		if (names.Count == 0) owner.m_customData.Remove(SaveKeys.KeptItems);
		else owner.m_customData[SaveKeys.KeptItems] = string.Join("\n", names.Select(Uri.EscapeDataString));
	}

	private static bool Missing(string name)
	{
		foreach (var item in owner.GetInventory().m_inventory)
			if (item?.m_stack > 0 && item.m_shared?.m_name == name) return false;
		return true;
	}

	private static void Prune()
	{
		if (names.Count > 0 && names.RemoveWhere(Missing) > 0) Save();
	}

	[HarmonyPostfix, HarmonyPatch(typeof(Player), "OnInventoryChanged")]
	internal static void AllInOne_InventoryChanged(Player __instance)
	{
		if (moving == 0 && __instance == owner && !__instance.m_isLoading) Prune();
	}

	// A swap temporarily removes the source before cloning it into its new slot.
	[HarmonyPrefix, HarmonyPatch(typeof(InventoryGrid), nameof(InventoryGrid.DropItem))]
	internal static void AllInOne_BeginSwap(InventoryGrid __instance, Inventory fromInventory, out bool __state)
	{
		__state = names.Count > 0 && fromInventory == __instance.m_inventory && IsBag(fromInventory);
		if (__state) ++moving;
	}

	[HarmonyFinalizer, HarmonyPatch(typeof(InventoryGrid), nameof(InventoryGrid.DropItem))]
	internal static void AllInOne_EndSwap(bool __state)
	{
		if (__state && moving > 0 && --moving == 0) Prune();
	}
}
