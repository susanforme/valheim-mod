using System;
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

	internal static bool DestinationAt(ref Vector2i slot, out Container box)
	{
		box = null;
		if (!Ready || !ChestOrder.Valid(view, slot)) return false;
		var cell = cells[slot.y * Columns + slot.x];
		if (cell.Origin != null && !cell.Current() || cell.Origin == null && byBox) return false;
		box = (cell.Origin ?? target).Box;
		slot = cell.Origin == null ? ChestOrder.Any : cell.Slot;
		return box;
	}

	internal static bool OverDestination(GameObject hit, out Container box)
	{
		box = null;
		if (!Ready || hit != panel.gameObject || !destination.rectTransform.rect.Contains(
			destination.rectTransform.InverseTransformPoint(ZInput.pointerPosition))) return false;
		box = target.Box;
		return box;
	}

	private static Cell picked;
	private static bool Active => IsOpen && gui && gui == InventoryGui.instance && !gui.m_currentContainer &&
		LogisticsModule.Enabled && owner && owner == Player.m_localPlayer && !owner.IsDead() && !owner.IsTeleporting();
	private static bool Ready => Active && !LogisticsAuthority.AwaitingResult && !ChestTransfers.Busy && !StorageTransfers.WaitingForOwner &&
		!gui.m_splitDialog.IsActive && !TextInput.IsVisible();

	internal static void Notify(string text)
	{
		if (IsOpen)
		{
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
		var original = LogisticsModule.Label(box.m_nview.GetZDO());
		TextInput.instance.RequestText(new Prompt(original, text => Submit(LogisticsModule.RequestRename(box, original, text))),
			Loc.T("logistics.window.rename"), 32);
	}

	// Don't let the inventory's Use binding close it while entering a name.
	[HarmonyPrefix, HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.Update))]
	private static bool Typing() => !IsOpen || !TextInput.instance ||
		!(TextInput.instance.m_queuedSign is Prompt && TextInput.instance.m_panel.activeSelf);

	private static void SortBag()
	{
		if (!Ready) return;
		int moved = SortModule.SortInternal(owner.GetInventory(), UserConfig.GetPlayerConfig(owner.GetPlayerID()), protectBar: true);
		Notify(moved < 0 ? Loc.T("logistics.window.rejected") : moved == 0 ?
			Loc.T("logistics.window.sorted") : Loc.T("logistics.changed", moved));
	}

	private static void Gather()
	{
		if (!Ready || gui.m_dragInventory != dragSource || !picked.Current()) return;
		Submit(LogisticsModule.RequestGather(target.Box, picked.Origin.Box, picked.Slot));
		CancelDrag();
	}

	private static void FindSimilar(InventoryGrid _, Item item, Vector2i pos)
	{
		if (!Active || item == null || gui.m_dragItem != null) return;
		FilterBy(item.m_dropPrefab ? item.m_dropPrefab.name : Loc.GameText(item.m_shared.m_name));
	}

	private static void CancelDrag()
	{
		gui.SetupDragItem(null, null, 0);
		gui.IsSplitDropping = false;
		picked = default;
	}

	private static void Click(InventoryGrid _, Item item, Vector2i pos, InventoryGrid.Modifier mod)
	{
		if (!Ready || !ChestOrder.Valid(view, pos)) return;
		var cell = cells[pos.y * Columns + pos.x];
		if (cell.Origin != null && !cell.Current()) { Notify(Loc.T("logistics.window.changed")); return; }
		if (gui.m_dragItem != null)
		{
			bool fromBox = gui.m_dragInventory == dragSource;
			if (!fromBox && gui.m_dragInventory != owner.GetInventory()) return;
			if (fromBox && !picked.Current()) { CancelDrag(); Notify(Loc.T("logistics.window.changed")); return; }
			var source = fromBox ? picked.Origin.Box : null;
			var from = fromBox ? picked.Slot : gui.m_dragItem.m_gridPos;
			if (!fromBox && !ReferenceEquals(ChestOrder.At(owner.GetInventory(), from), gui.m_dragItem)) return;
			if (cell.Origin == null)
			{
				if (byBox) return;
				Submit(fromBox ? LogisticsModule.RequestMove(source, from, target.Box, gui.m_dragAmount) :
					LogisticsModule.RequestStore(target.Box, from, gui.m_dragAmount));
			}
			else if (source != cell.Origin.Box || from != cell.Slot)
				Submit(LogisticsModule.RequestDrop(source, from, cell.Origin.Box, cell.Slot, gui.m_dragAmount));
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
	private static bool Select(InventoryGui __instance, InventoryGrid grid, Item item, Vector2i pos, InventoryGrid.Modifier mod)
	{
		if (!IsOpen || __instance != gui) return true;
		if (grid == NearbyStorageWindow.grid) { Click(grid, item, pos, mod); return false; }
		if (gui.m_dragInventory == dragSource)
		{
			if (Ready && grid == gui.m_playerGrid && picked.Current())
				Submit(LogisticsModule.RequestDrop(picked.Origin.Box, picked.Slot, null, pos, gui.m_dragAmount));
			else Notify(Loc.T("logistics.window.changed"));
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
		if (mod != InventoryGrid.Modifier.Move) return true;
		// With m_currentContainer == null vanilla Ctrl-click drops items on the ground.
		if (Ready && item != null && ReferenceEquals(ChestOrder.At(owner.GetInventory(), pos), item))
			Submit(LogisticsModule.RequestStore(target.Box, pos, item.m_stack));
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
