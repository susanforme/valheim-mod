using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using Item = ItemDrop.ItemData;
using static AllInOne.MultiUser.ChestOrder;

namespace AllInOne.MultiUser.Client;

[HarmonyPatch]
internal static class ChestPatches
{
	private static bool Visible(Container container) => container.IsOwner() ||
		ChestModule.Enabled && ChestModule.Shareable(container) &&
		AllInOne.Storage.StorageTransfers.CanAccess(container, Player.m_localPlayer);

	[HarmonyTranspiler, HarmonyPatch(typeof(InventoryGui), "UpdateContainer")]
	private static IEnumerable<CodeInstruction> KeepOpen(IEnumerable<CodeInstruction> instructions) =>
		Replace(instructions, typeof(Container), "IsOwner", nameof(Visible));

	// Only rendering sees the projected contents. Click handlers and gamepad input
	// still refer to actual items in the inventory, never the preview clones.
	[HarmonyTranspiler, HarmonyPatch(typeof(InventoryGrid), "UpdateGui")]
	private static IEnumerable<CodeInstruction> Preview(IEnumerable<CodeInstruction> instructions) =>
		Replace(instructions, typeof(Inventory), "GetAllItems", nameof(Items));

	private static IEnumerable<CodeInstruction> Replace(IEnumerable<CodeInstruction> instructions,
		Type original, string name, string replacement)
	{
		var target = AccessTools.Method(original, name, Type.EmptyTypes);
		foreach (var instruction in instructions)
		{
			if (instruction.Calls(target))
			{
				instruction.opcode = OpCodes.Call;
				instruction.operand = AccessTools.Method(typeof(ChestPatches), replacement);
			}
			yield return instruction;
		}
	}

	private static List<Item> Items(Inventory inventory) =>
		(ChestTransfers.Preview(inventory) ?? inventory).GetAllItems();

	[HarmonyPrefix, HarmonyPatch(typeof(InventoryGui), "UpdateContainer")]
	private static void Refresh(InventoryGui __instance)
	{
		var box = __instance.m_currentContainer;
		if (!box || !ChestModule.Shareable(box) || box.m_nview.IsOwner()) return;
		// Losing ownership while open must not suppress Container.Load.
		box.m_inUse = false;
		if (!Visible(box)) { __instance.CloseContainer(); return; }
		box.CheckForChanges();
	}

	[HarmonyPostfix, HarmonyPatch(typeof(Inventory), "Load", typeof(ZPackage))]
	internal static void RefreshDrag(Inventory __instance)
	{
		var gui = InventoryGui.instance;
		if (!ChestModule.Enabled || !gui || gui.m_dragInventory != __instance || gui.m_dragItem == null ||
			!gui.m_currentContainer || gui.m_currentContainer.GetInventory() != __instance) return;
		var item = At(__instance, gui.m_dragItem.m_gridPos);
		int amount = DragAmount(item, gui.m_dragItem, gui.m_dragAmount);
		if (amount == 0)
			gui.SetupDragItem(null, null, 1);
		else
		{
			gui.m_dragAmount = amount;
			gui.m_dragItem = item;
		}
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Humanoid), "Pickup")]
	private static bool Pickup(Humanoid __instance) => __instance != Player.m_localPlayer || !ChestTransfers.ReservingSlot;

	[HarmonyPrefix, HarmonyPatch(typeof(InventoryGui), "OnRightClickItem")]
	private static bool Eat(InventoryGrid grid, Item item)
	{
		if (!ChestModule.Remote(grid.GetInventory(), out var box)) return true;
		ChestTransfers.Start(box, null, ActionKind.Eat, item, 1, Any);
		return false;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Humanoid), "DropItem", typeof(Inventory), typeof(Item), typeof(int))]
	private static bool Drop(Humanoid __instance, Inventory inventory, Item item, int amount, ref bool __result)
	{
		if (__instance != Player.m_localPlayer || !ChestModule.Remote(inventory, out var box)) return true;
		__result = ChestTransfers.Start(box, null, ActionKind.Drop, item, amount, Any);
		return false;
	}

	// Intercept before the game's swap path removes a whole stack and performs two
	// independent moves. A drag between two occupied slots is one transaction.
	[HarmonyPrefix, HarmonyPatch(typeof(InventoryGrid), "DropItem")]
	[HarmonyPriority(Priority.Last)]
	private static bool Drag(InventoryGrid __instance, Inventory fromInventory, Item item, int amount,
		Vector2i pos, ref bool __result) =>
		Transfer(fromInventory, __instance.GetInventory(), item, amount, pos, true, ref __result);

	[HarmonyPrefix, HarmonyPatch(typeof(Inventory), "MoveItemToThis", typeof(Inventory), typeof(Item), typeof(int), typeof(int), typeof(int))]
	private static bool Move(Inventory __instance, Inventory fromInventory, Item item, int amount, int x, int y,
		ref bool __result) => Transfer(fromInventory, __instance, item, amount, new Vector2i(x, y), false, ref __result);

	[HarmonyPrefix, HarmonyPatch(typeof(Inventory), "MoveItemToThis", typeof(Inventory), typeof(Item))]
	private static bool MoveAny(Inventory __instance, Inventory fromInventory, Item item)
	{
		bool result = false;
		return Transfer(fromInventory, __instance, item, item.m_stack, Any, false, ref result);
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Inventory), "AddItem", typeof(Item))]
	[HarmonyPriority(Priority.Last)]
	private static bool Add(Inventory __instance, Item item, ref bool __result) =>
		Transfer(ChestModule.Source(item), __instance, item, item.m_stack, Any, false, ref __result);

	[HarmonyPrefix, HarmonyPatch(typeof(Inventory), "AddItem", typeof(Item), typeof(int), typeof(int), typeof(int), typeof(bool))]
	[HarmonyPriority(Priority.Last)]
	private static bool AddAt(Inventory __instance, Item item, int amount, int x, int y, ref bool __result) =>
		Transfer(ChestModule.Source(item), __instance, item, amount, new Vector2i(x, y), false, ref __result);

	private static bool Transfer(Inventory from, Inventory to, Item item, int amount, Vector2i slot,
		bool swap, ref bool result)
	{
		if (ChestModule.Remote(from, out var source))
		{
			if (from == to) result = slot == item.m_gridPos ||
				ChestTransfers.Start(source, null, ActionKind.Move, item, amount, slot, swap);
			else if (Player.m_localPlayer && to == Player.m_localPlayer.GetInventory())
				result = ChestTransfers.Start(source, to, ActionKind.Take, item, amount, slot, swap);
			return false;
		}
		if (!ChestModule.Remote(to, out var target)) return true;
		var bag = ChestTransfers.PlayerBag(item);
		if (bag != null) result = ChestTransfers.Start(target, bag, ActionKind.Put, item, amount, slot, swap);
		return false;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Inventory), "MoveAll")]
	private static bool AllInOne_MoveAll(Inventory __instance, Inventory fromInventory)
	{
		if (!ChestModule.Remote(fromInventory, out _) && !ChestModule.Remote(__instance, out _)) return true;
		foreach (var item in fromInventory.GetAllItems().ToArray())
		{
			if (AllInOne.Storage.KeptItems.Protects(fromInventory, item)) continue;
			bool result = false;
			Transfer(fromInventory, __instance, item, item.m_stack, Any, false, ref result);
		}
		return false;
	}

	// StackTools and vanilla StackAll call RemoveItem after a successful AddItem.
	// The owner already accounted for that debit. Never edit the replica.
	[HarmonyPrefix, HarmonyPatch(typeof(Inventory), "RemoveItem", typeof(Item))]
	[HarmonyPatch(typeof(Inventory), "RemoveItem", typeof(Item), typeof(int))]
	[HarmonyPatch(typeof(Inventory), "RemoveOneItem", typeof(Item))]
	private static bool Remove(Inventory __instance) => !ChestModule.Remote(__instance, out _);
}
