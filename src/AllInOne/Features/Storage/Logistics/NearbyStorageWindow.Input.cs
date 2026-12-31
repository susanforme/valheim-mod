using System;
using System.Collections.Generic;
using System.Linq;
using AllInOne.MultiUser;
using AllInOne.MultiUser.Client;
using AllInOne.Storage;
using HarmonyLib;
using UnityEngine;
using Item = ItemDrop.ItemData;

namespace AllInOne.Logistics;

internal static partial class NearbyStorageWindow
{
	internal static bool IsStorageGrid(InventoryGrid candidate) => IsOpen && candidate == grid;

	internal static SelectedStack StackAt(int index)
	{
		var cell = cells[index];
		return cell.Origin == null ? default : new SelectedStack(cell.Origin.Box, cell.Slot, cell.Item, cell.Count);
	}

	internal static bool DestinationAt(ref Vector2i slot, out StockBox box)
	{
		box = null;
		if (!Ready || !ChestOrder.Valid(view, slot)) return false;
		var cell = cells[slot.y * Columns + slot.x];
		if (cell.Origin != null && !cell.Current() || cell.Origin == null && byBox) return false;
		box = (cell.Origin ?? target).Box;
		slot = cell.Origin == null ? ChestOrder.Any : cell.Slot;
		return box;
	}

	internal static bool OverDestination(GameObject hit, out StockBox box)
	{
		box = null;
		if (!Ready || hit != panel.gameObject || !destination.rectTransform.rect.Contains(
			destination.rectTransform.InverseTransformPoint(ZInput.pointerPosition))) return false;
		box = target.Box;
		return box;
	}

	private static Cell picked;
	private static Item confirmedSplit;
	private static bool Active => IsOpen && gui && gui == InventoryGui.instance && !gui.m_currentContainer &&
		LogisticsModule.Enabled && owner && owner == Player.m_localPlayer && !owner.IsDead() && !owner.IsTeleporting();
	private static bool Ready => Active && !LogisticsAuthority.AwaitingResult && !ChestTransfers.Busy && !StorageTransfers.WaitingForOwner &&
		!gui.m_splitDialog.IsActive && !TextInput.IsVisible();

	internal static void Notify(string text)
	{
		if (IsOpen)
		{
			destination.enabled = false;
			status.text = text;
			noticeUntil = Time.unscaledTime + 3;
			nextScan = 0;
		}
		else if (Player.m_localPlayer) Player.m_localPlayer.Message(MessageHud.MessageType.Center, text);
	}

	private static void Submit(bool accepted)
	{
		if (!accepted) Notify(Loc.T("logistics.window.rejected"));
		else if (LogisticsAuthority.AwaitingResult) Notify(Loc.T("logistics.window.pending"));
		else nextScan = 0;
	}

	private static void Switch(bool split)
	{
		GridSelection.Clear();
		showTools = false;
		byBox = split;
		page = 0;
		dirty = true;
	}

	private static void Cycle(int delta)
	{
		target = Nearby[(Nearby.IndexOf(target) + delta + Nearby.Count) % Nearby.Count];
		if (byBox) { GridSelection.Clear(); page = 0; }
		dirty = true;
	}

	private static void ChangePage(int delta)
	{
		GridSelection.Clear();
		page = Mathf.Clamp(page + delta, 0, pages - 1);
		dirty = true;
	}

	private static void FilterBy(string text)
	{
		search = text.Trim();
		Switch(false);
		Filter();
	}

	private sealed class Prompt(string original, Action<string> apply) : TextReceiver
	{
		public string GetText() => original;
		public void SetText(string text)
		{
			if (Active) apply(text.Trim());
		}
	}

	private static void Search()
	{
		if (TextInput.instance) TextInput.instance.RequestText(new Prompt(search, FilterBy), Loc.T("logistics.window.search"), 80);
	}

	private static void Rename()
	{
		var box = target.Box;
		if (!LogisticsModule.CanRename(box)) { Notify(Loc.T("logistics.window.renameHint")); return; }
		var original = box.Label;
		TextInput.instance.RequestText(new Prompt(original, text => Submit(LogisticsModule.RequestRename(box, original, text))),
			Loc.T("logistics.window.rename"), 32);
	}

	// Don't let the inventory's Use binding close it while entering a name.
	[HarmonyPrefix, HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.Update))]
	private static bool Typing() => !IsOpen || !TextInput.instance ||
		!(TextInput.instance.m_queuedSign is Prompt && TextInput.instance.m_panel.activeSelf);

	private static void Gather()
	{
		if (!Ready || gui.m_dragInventory != dragSource || !RefreshPicked()) return;
		Submit(LogisticsModule.RequestGather(target.Box, picked.Origin.Box, picked.Slot));
		CancelDrag();
	}

	private static bool RefreshPicked()
	{
		var box = picked.Origin?.Box;
		if (LogisticsModule.Access(box, owner))
		{
			var actual = ChestOrder.At(box.GetInventory(), picked.Slot);
			// The cursor retains the original display copy, even if another user
			// changes the order of the visible page while we are dragging.
			int amount = ChestOrder.DragAmount(actual, gui.m_dragItem, gui.m_dragAmount);
			if (amount > 0)
			{
				gui.m_dragAmount = amount;
				return true;
			}
		}
		CancelDrag();
		Notify(Loc.T("logistics.window.changed"));
		return false;
	}

	private static void FindSimilar(InventoryGrid _, Item item, Vector2i pos)
	{
		if (!Active || item == null || gui.m_dragItem != null) return;
		if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
		{
			if (!Ready || !ChestOrder.Valid(view, pos)) return;
			var cell = cells[pos.y * Columns + pos.x];
			if (cell.Origin == null || !cell.Current() || !LogisticsModule.Access(cell.Origin.Box, owner)) return;
			var box = cell.Origin.Box;
			var wear = box.Live ? box.Live.GetComponentInParent<WearNTear>() : null;
			if (wear) wear.Highlight();
			Notify(Loc.T("storage.locate", cell.Origin.Label, Mathf.RoundToInt(Vector3.Distance(owner.transform.position, box.Position))));
			return;
		}
		FilterBy(item.m_dropPrefab ? item.m_dropPrefab.name : Loc.GameText(item.m_shared.m_name));
	}

	[HarmonyPrefix, HarmonyPriority(Priority.First + 50), HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnSplitOk))]
	private static bool AllInOne_TakeSplit(InventoryGui __instance)
	{
		if (__instance != gui || dragSource == null) return true;
		if (gui.m_splitInventory != dragSource)
		{
			// Vanilla creates a cursor stack and hides the dialog before UpdateItemDrag.
			// Its confirmation release can now hit the warehouse underneath.
			if (IsOpen && owner && gui.m_splitInventory == owner.GetInventory())
				confirmedSplit = gui.m_splitItem;
			return true;
		}
		int amount = (int)gui.m_splitDialog.m_splitSlider.value;
		var cell = picked;
		bool valid = IsOpen && cell.Origin != null && cell.Current() && amount > 0 && amount <= cell.Count &&
			ChestOrder.Equal(gui.m_splitItem, cell.Item) && LogisticsModule.Access(cell.Origin.Box, owner);
		gui.OnSplitCancel();
		picked = default;
		if (valid && Ready) Submit(LogisticsModule.RequestTake(cell.Origin.Box, cell.Slot, amount));
		else Notify(Loc.T("logistics.window.changed"));
		return false;
	}

	private static void CancelDrag()
	{
		gui.SetupDragItem(null, null, 0);
		gui.IsSplitDropping = false;
		picked = default;
	}

	// Vanilla only dispatches OnReleasedOn for touch. For mouse drags route
	// the release through the same checked operations as click-to-place.
	[HarmonyPostfix, HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.UpdateItemDrag))]
	private static void AllInOne_ReleaseDrag(InventoryGui __instance)
	{
		if (__instance != gui || !IsOpen) return;
		if (confirmedSplit != null)
		{
			if (gui.m_dragItem == confirmedSplit && !ZInput.GetMouseButton(0)) return;
			confirmedSplit = null;
		}
		if (!gui.m_dragGo || gui.m_dragItem == null ||
			!ZInput.IsMouseActive() || ZInput.IsTouchActive() || !ZInput.GetMouseButtonUp(0) ||
			!Application.isFocused || Menu.IsVisible() || Console.IsVisible() || GameplayWindows.AnyOpen ||
			ConfigActions.ManagerOpen || Chat.instance && Chat.instance.HasFocus() || !Ready) return;
		bool fromBox = gui.m_dragInventory == dragSource;
		if (!fromBox && gui.m_dragInventory != owner.GetInventory()) return;
		var hit = GridSelection.PointerTarget(gui, out var destinationGrid, out var pos);
		if (destinationGrid == grid && ChestOrder.Valid(view, pos))
		{
			var cell = cells[pos.y * Columns + pos.x];
			// Releasing on the stack just picked up keeps it on the cursor.
			if (fromBox && cell.Origin == picked.Origin && cell.Slot == picked.Slot) return;
			Click(grid, view.GetItemAt(pos.x, pos.y), pos, InventoryGrid.Modifier.Select);
		}
		else if (fromBox && destinationGrid == gui.m_playerGrid && ChestOrder.Valid(owner.GetInventory(), pos))
			AllInOne_Select(gui, destinationGrid, null, pos, InventoryGrid.Modifier.Select);
		else if (!fromBox && !showTools && hit == panel.gameObject &&
			grid.m_gridRoot.rect.Contains(grid.m_gridRoot.InverseTransformPoint(ZInput.pointerPosition)))
			StoreDrag();
		else if (OverDestination(hit, out var box))
			DropIntoBox(box);
	}

	private static IEnumerable<StockBox> DepositTargets(Item item, bool singleBox)
	{
		// The selected chest wins ties. Skip personal exclusions only during
		// automatic placement. An explicit box drop remains a manual action.
		IEnumerable<Entry> candidates = singleBox ? new[] { target } :
			Nearby.OrderBy(e => e == target ? -1f : e.Distance);
		foreach (var entry in candidates)
		{
			var box = entry.Box;
			if (!LogisticsModule.Access(box, owner) || !DrawerRules.Accepts(box.Live, item)) continue;
			if (!singleBox && (StoragePreferences.IsSkipped(box) || !GroundStorage.Allows(box, item))) continue;
			yield return box;
		}
	}

	private static void StoreDrag(bool explicitTarget = false)
	{
		var item = gui.m_dragItem;
		var slot = item.m_gridPos;
		int amount = gui.m_dragAmount;
		var bag = owner.GetInventory();
		if (gui.m_dragInventory != bag || !ReferenceEquals(ChestOrder.At(bag, slot), item) ||
			amount < 1 || amount > item.m_stack)
		{
			CancelDrag();
			Notify(Loc.T("logistics.window.changed"));
			return;
		}
		if (item.m_shared.m_questItem || LogisticsModule.ProtectedSlot(owner, bag, slot, item))
		{
			CancelDrag();
			Notify(Loc.T("logistics.window.protected"));
			return;
		}
		// A split drag must never debit the remainder of the original stack.
		var plan = WarehouseDeposit.Plan(DepositTargets(item, byBox || explicitTarget), item, amount, static box => box.GetInventory());
		CancelDrag();
		if (plan.Count == 0) { Notify(Loc.T("logistics.window.noFit")); return; }
		int sent = 0;
		foreach (var part in plan)
		{
			if (!ReferenceEquals(ChestOrder.At(bag, slot), item) || item.m_stack < part.Amount) break;
			if (LogisticsModule.RequestStore(part.Box, slot, part.Amount)) sent += part.Amount;
		}
		Submit(sent > 0);
		if (sent > 0 && sent < amount) Notify(Loc.T("storage.selection.partial"));
	}

	private static void DropIntoBox(StockBox box)
	{
		if (gui.m_dragInventory != dragSource) { StoreDrag(explicitTarget: true); return; }
		if (!RefreshPicked()) return;
		if (picked.Origin.Box != box)
			Submit(LogisticsModule.RequestMove(picked.Origin.Box, picked.Slot, box, gui.m_dragAmount));
		CancelDrag();
	}

	private static void Click(InventoryGrid _, Item item, Vector2i pos, InventoryGrid.Modifier mod)
	{
		if (!Ready || !ChestOrder.Valid(view, pos)) return;
		var cell = cells[pos.y * Columns + pos.x];
		if (gui.m_dragItem != null && gui.m_dragInventory == owner.GetInventory())
		{
			StoreDrag();
			return;
		}
		if (cell.Origin != null && !cell.Current()) { Notify(Loc.T("logistics.window.changed")); return; }
		if (gui.m_dragItem != null)
		{
			if (gui.m_dragInventory != dragSource) return;
			if (cell.Origin == null)
			{
				if (!byBox) DropIntoBox(target.Box);
				return;
			}
			if (!RefreshPicked()) return;
			if (picked.Origin.Box != cell.Origin.Box || picked.Slot != cell.Slot)
				Submit(LogisticsModule.RequestDrop(picked.Origin.Box, picked.Slot, cell.Origin.Box, cell.Slot, gui.m_dragAmount));
			CancelDrag();
			return;
		}
		if (item == null || cell.Item == null || !ChestOrder.Equal(item, cell.Item)) return;
		if (mod == InventoryGrid.Modifier.Move)
		{
			Submit(LogisticsModule.RequestTake(cell.Origin.Box, cell.Slot, cell.Count));
			return;
		}
		picked = cell;
		if (mod == InventoryGrid.Modifier.Split && cell.Count > 1) gui.ShowSplitDialog(item, dragSource);
		else gui.SetupDragItem(item, dragSource, cell.Count);
	}

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnSelectedItem))]
	private static bool AllInOne_Select(InventoryGui __instance, InventoryGrid grid, Item item, Vector2i pos, InventoryGrid.Modifier mod)
	{
		if (!IsOpen || __instance != gui) return true;
		if (grid == NearbyStorageWindow.grid) { Click(grid, item, pos, mod); return false; }
		if (gui.m_dragInventory == dragSource)
		{
			if (!Ready || grid != gui.m_playerGrid) return false;
			if (!RefreshPicked()) return false;
			var bag = owner.GetInventory();
			if (LogisticsModule.ProtectedSlot(owner, bag, pos, ChestOrder.At(bag, pos)))
				Notify(Loc.T("logistics.window.protected"));
			else Submit(LogisticsModule.RequestDrop(picked.Origin.Box, picked.Slot, null, pos, gui.m_dragAmount));
			CancelDrag();
			return false;
		}
		if (grid != gui.m_playerGrid || gui.m_dragItem != null) return true;
		if (SlotLock.Enabled && Input.GetKey(KeyCode.LeftAlt) && Ready)
		{
			SlotLock.Toggle(pos);
			Notify(SlotLock.IsLocked(pos) ? Loc.T("slot_locked") : Loc.T("slot_unlocked"));
			return false;
		}
		// Epic Loot uses the same Ctrl-click for QuickSocket while its shard panel owns the bag.
		if (mod != InventoryGrid.Modifier.Move || InventoryFeatures.EpicLootCompat.SocketsOpen) return true;
		// With m_currentContainer == null vanilla Ctrl-click drops items on the ground.
		if (Ready && item != null && ReferenceEquals(ChestOrder.At(owner.GetInventory(), pos), item))
		{
			if (item.m_shared.m_questItem || LogisticsModule.ProtectedSlot(owner, owner.GetInventory(), pos, item))
				Notify(Loc.T("logistics.window.protected"));
			else Submit(LogisticsModule.RequestStore(target.Box, pos, item.m_stack));
		}
		return false;
	}

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnDropOutside))]
	private static bool DropOutside(InventoryGui __instance)
	{
		if (!IsOpen || __instance != gui || gui.m_dragInventory != dragSource) return true;
		CancelDrag();
		return false;
	}
}
