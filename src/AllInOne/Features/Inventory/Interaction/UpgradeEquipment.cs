using System;
using System.Collections.Generic;
using AllInOne.Storage;
using ExtraSlots;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

// Vanilla unequips and removes the original, then creates a different item.
// Harmony's per-call state also handles nested crafts and remote retries.
[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.DoCrafting))]
internal static class UpgradeEquipment
{
	internal sealed class Snapshot
	{
		internal Inventory Inventory;
		internal ItemDrop.ItemData Original;
		internal Vector2i Position;
		internal string Prefab;
		internal string KeptName;
		internal bool Worn;
		internal HashSet<ItemDrop.ItemData> Before;
	}

	[HarmonyPrefix, HarmonyPriority(Priority.Last)]
	internal static void AllInOne_CaptureUpgrade(InventoryGui __instance, Player player, bool __runOriginal, out Snapshot __state)
	{
		__state = null;
		var original = __instance.m_craftUpgradeItem;
		if (!__runOriginal || !Settings.Ready || !player || player != Player.m_localPlayer ||
			original == null || !original.m_dropPrefab) return;
		var inventory = player.GetInventory();
		if (inventory == null || inventory != Slots.PlayerInventory || !inventory.ContainsItem(original)) return;
		bool worn = player.IsItemEquiped(original);
		bool restoreSlot = worn || Slots.GetSlotInGrid(original.m_gridPos) is { IsEmptySlot: false };
		string kept = KeptItems.Protects(inventory, original) ? original.m_shared.m_name : null;
		if (!restoreSlot && kept == null) return;
		__state = new Snapshot
		{
			Inventory = inventory, Original = original, Position = original.m_gridPos,
			Prefab = original.m_dropPrefab.name, Worn = worn, KeptName = kept,
			Before = restoreSlot ? new HashSet<ItemDrop.ItemData>(inventory.m_inventory, PlayerInventoryOperations.ItemReferenceComparer.Instance) : null
		};
	}

	// Run after backpack data and forging modifiers have been transferred.
	[HarmonyFinalizer, HarmonyPriority(Priority.Last)]
	internal static void AllInOne_RestoreUpgrade(Player player, Snapshot __state, Exception __exception)
	{
		if (__state == null || __exception != null || !Settings.Ready || !player || player != Player.m_localPlayer ||
			player.IsDead() || player.GetInventory() != __state.Inventory || Slots.PlayerInventory != __state.Inventory) return;
		var inventory = __state.Inventory;
		// Removing the only stack triggers OnInventoryChanged before vanilla
		// adds its replacement. Restore only if the type actually survived.
		if (__state.KeptName != null) KeptItems.Restore(inventory, __state.KeptName);
		if (__state.Before == null) return;
		ItemDrop.ItemData replacement = null;
		foreach (var item in inventory.m_inventory)
		{
			if (item == __state.Original) return;
			if (item == null || __state.Before.Contains(item) || !item.m_dropPrefab ||
				!string.Equals(item.m_dropPrefab.name, __state.Prefab, StringComparison.Ordinal)) continue;
			if (replacement != null) return;
			replacement = item;
		}
		// A broken upgrade may return ingredients. Never equip an existing
		// duplicate, or create a replacement for a destroyed item.
		if (replacement == null) return;
		try
		{
			if (replacement.m_gridPos != __state.Position)
				PlayerInventoryOperations.Move(replacement, __state.Position);
			if (__state.Worn && !player.IsItemEquiped(replacement) && inventory.ContainsItem(replacement))
				player.EquipItem(replacement, triggerEquipEffects: false);
		}
		catch (Exception error)
		{
			// Crafting is already committed. Never retry it after an equipment hook fails.
			ExtraSlots.ExtraSlots.LogWarning($"Failed to restore upgraded {__state.Prefab}: {error}");
		}
	}
}
