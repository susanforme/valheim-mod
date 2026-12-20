using System;
using System.Collections.Generic;
using AllInOne.MultiUser;
using AllInOne.Storage;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using Item = ItemDrop.ItemData;

namespace AllInOne.Logistics;

[HarmonyPatch]
internal static partial class NearbyStorageWindow
{
	private const string Section = "Logistics - Nearby Storage";
	private static ConfigEntry<KeyboardShortcut> openKey, cargoKey;
	private static ConfigEntry<bool> autoShow;
	private static bool? manualVisibility;
	// Crafting stations also open the inventory without a container. Only an explicit toggle should show storage there.
	private static bool WantsPanel(Player player) => manualVisibility ?? (autoShow.Value && !player.GetCurrentCraftingStation());

	private sealed class Entry(StockBox box)
	{
		internal readonly StockBox Box = box;

		internal string Label;
		internal float Distance;
		internal int Width, Height;
		internal readonly List<Cell> Items = new();
	}

	// A page is a read-only projection. Store physical coordinates independently
	// of the inventory grid, even when the player changes pages mid-drag.
	private readonly struct Cell(Entry entry, Vector2i slot, Item item)
	{
		internal readonly Entry Origin = entry;
		internal readonly Vector2i Slot = slot;
		internal readonly Item Item = item;
		internal readonly int Count = item?.m_stack ?? 0;

		internal bool Current()
		{
			if (Origin == null || !LogisticsModule.Access(Origin.Box, owner)) return false;
			var actual = ChestOrder.At(Origin.Box.GetInventory(), Slot);
			return (actual?.m_stack ?? 0) == Count && actual?.m_equipped != true && ChestOrder.Equal(actual, Item);
		}
	}

	private static readonly Dictionary<StockBox, Entry> Cache = new();
	private static readonly List<Entry> Nearby = new();
	private static readonly List<Cell> Unified = new();
	private static readonly List<StockBox> Removed = new();
	private static readonly HashSet<StockBox> Seen = new();
	private static Player owner;
	private static Entry target;
	private static readonly StorageTotals totals = new();
	private static string search = "", language;
	private static bool boxNames;
	private static bool byBox, dirty, inBase;
	private static int page, pages;
	private static float nextScan;
	// An empty warehouse has a visible heading but must not intercept inventory actions.
	internal static RectTransform VisiblePanel => frame && frame.gameObject.activeSelf ? frame : null;
	internal static bool IsOpen => VisiblePanel && panel && panel.gameObject.activeSelf;

	internal static void Initialize()
	{
		string group = Loc.T("logistics.window.title");
		autoShow = Settings.Module(Section, "Auto show", true, group,
			Loc.T("logistics.window.autoShow"), Loc.T("logistics.window.autoShow.help"), local: true);
		autoShow.SettingChanged += (_, _) => manualVisibility = null;
		openKey = Settings.Module(Section, "Open key", new KeyboardShortcut(KeyCode.F9, KeyCode.LeftShift),
			group, Loc.T("logistics.window.openKey"), Loc.T("logistics.window.openKey.help"), local: true);
		cargoKey = Settings.Module(Section, "Unload key", new KeyboardShortcut(KeyCode.F9, KeyCode.LeftAlt),
			group, Loc.T("logistics.window.cargoKey"), Loc.T("logistics.window.cargoKey.help"), local: true);
	}

	internal static void Close()
	{
		manualVisibility = null;
		inBase = false;
		ClearPanel();
	}

	private static void ClearPanel()
	{
		ButtonRenderer.RestoreWarehouseButtons();
		if (IsOpen) GridSelection.Clear();
		if (gui && dragSource != null)
		{
			if (gui.m_dragInventory == dragSource) CancelDrag();
			if (gui.m_splitInventory == dragSource) gui.OnSplitCancel();
		}
		if (frame) frame.gameObject.SetActive(false);
		hovered = null;
		owner = null;
		target = null;
		Cache.Clear();
		Nearby.Clear();
		Seen.Clear();
		Removed.Clear();
		Unified.Clear();
		Array.Clear(cells, 0, cells.Length);
		view?.m_inventory.Clear();
		picked = default;
		totals.Clear();
		search = "";
		byBox = dirty = showTools = false;
		page = pages = 0;
		nextScan = noticeUntil = 0;
	}

	internal static void Tick()
	{
		var player = Player.m_localPlayer;
		if (!Settings.Ready || !ZNet.instance || !player || player.IsDead() || player.IsTeleporting() || !InventoryGui.instance)
		{
			if (owner || VisiblePanel || manualVisibility.HasValue) Close();
			return;
		}
		if (owner && (owner != player || !LogisticsModule.Enabled || !InventoryGui.IsVisible())) Close();
		if (!Application.isFocused || ConfigActions.ManagerOpen || Menu.IsVisible() || Console.IsVisible() ||
			TextInput.IsVisible() || Chat.instance && Chat.instance.HasFocus() || GameplayWindows.AnyOpen || BuildCamera.IsActive) return;
		if (InventoryGui.IsVisible())
		{
			if (!LogisticsModule.Enabled || InventoryGui.instance.m_currentContainer || InventoryGui.instance.m_splitDialog.IsActive) return;
			if (Ready && Input.GetKeyDown(KeyCode.F) && gui.m_dragItem == null) Search();
			if (openKey.Value.IsDown())
			{
				manualVisibility = !VisiblePanel;
				if (!WantsPanel(player)) ClearPanel();
			}
			return;
		}
		if (LogisticsModule.CargoEnabled && cargoKey.Value.IsDown())
		{
			var cargo = HoveredCargo(player);
			if (cargo) Submit(LogisticsModule.RequestUnload(cargo));
			else Notify(Loc.T("logistics.window.noCargo"));
		}
		else if (LogisticsModule.Enabled && openKey.Value.IsDown() && !KeybindChecker.InputBlocked())
		{
			InventoryGui.instance.Show(null);
			if (InventoryGui.instance.m_animator.GetBool("visible")) manualVisibility = true;
		}
	}

	[HarmonyPostfix, HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.Hide))]
	private static void HideWindow(InventoryGui __instance, bool __runOriginal)
	{
		if (!__runOriginal || __instance.m_animator.GetBool("visible")) return;
		GridSelection.Clear();
		if (owner || VisiblePanel || manualVisibility.HasValue) Close();
	}

	[HarmonyPrefix, HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.Show))]
	private static void ResetWindow() { GridSelection.Clear(); Close(); }

	[HarmonyPrefix, HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.UpdateContainer))]
	private static bool UpdateWarehouse(InventoryGui __instance, Player player)
	{
		if (__instance.m_currentContainer || !LogisticsModule.Enabled || !ZNet.instance || ZNet.instance.HaveStopped ||
			!player || player != Player.m_localPlayer || player.IsDead() || player.IsTeleporting() ||
			!__instance.m_animator.GetBool("visible") || !WantsPanel(player))
		{
			if (owner || VisiblePanel) Close();
			return true;
		}
		owner = player;
		if ((stockGeneration != BaseStock.Generation || Time.unscaledTime >= nextScan) &&
			!LogisticsAuthority.AwaitingResult || target != null && !target.Box)
		{
			nextScan = Time.unscaledTime + .6f;
			Scan();
		}
		if (Nearby.Count == 0 && IsOpen)
		{
			ClearPanel();
			owner = player;
			nextScan = Time.unscaledTime + .6f;
		}
		if (!inBase && manualVisibility != true)
		{
			if (frame && frame.gameObject.activeSelf) frame.gameObject.SetActive(false);
			return true;
		}
		if (!frame || gui != __instance) BuildFrame(__instance);
		ShowFrame(Nearby.Count > 0);
		if (!IsOpen) return true;
		if (gui.m_container.gameObject.activeSelf) gui.m_container.gameObject.SetActive(false);
		if (dirty) RefreshPage();
		Fit();
		UpdatePanel();
		// The vanilla no-container branch clears a drag from any non-player inventory.
		return false;
	}

	private static int stockGeneration;
	private static Vector3 stockPosition;
	private static void Scan()
	{
		var center = owner.transform.position;
		if (stockGeneration == BaseStock.Generation && inBase == BaseStock.Inside &&
			target != null && target.Box && stockPosition == center &&
			language == Loc.CurrentLanguage && boxNames == PieceLabel.BoxNames) return;
		stockGeneration = BaseStock.Generation;
		stockPosition = center;
		bool contentsChanged = false, distanceChanged = false;
		bool relabel = language != Loc.CurrentLanguage || boxNames != PieceLabel.BoxNames;
		boxNames = PieceLabel.BoxNames;
		language = Loc.CurrentLanguage;
		Seen.Clear();
		BaseStock.Demand();
		if (BaseStock.Inside != inBase || relabel) dirty = true;
		inBase = BaseStock.Inside;
		if (!inBase)
		{
			Nearby.Clear();
			Cache.Clear();
			return;
		}
		foreach (var box in BaseStock.Read())
		{
			Seen.Add(box);
			var inventory = box.GetInventory();
			float distance = Vector3.Distance(center, box.Position);
			bool added = !Cache.TryGetValue(box, out var entry);
			if (added)
			{
				Cache.Add(box, entry = new Entry(box));
				Nearby.Add(entry);
				if (target?.Box.Id == box.Id) target = entry;
				contentsChanged = true;
			}
			if (Mathf.Abs(entry.Distance - distance) >= .1f)
			{
				entry.Distance = distance;
				distanceChanged = true;
			}
			if (!relabel && !added) continue;
			contentsChanged = true;
			entry.Distance = distance;
			entry.Width = inventory.GetWidth();
			entry.Height = inventory.GetHeight();
			entry.Label = PieceLabel.Format(Loc.GameText(box.Prefab.m_name), boxNames ? box.Label : "");
			entry.Items.Clear();
			foreach (var item in inventory.GetAllItems())
				if (item?.m_shared != null && item.m_stack > 0) entry.Items.Add(new Cell(entry, item.m_gridPos, item));
			entry.Items.Sort(static (a, b) => a.Slot.y != b.Slot.y ? a.Slot.y.CompareTo(b.Slot.y) : a.Slot.x.CompareTo(b.Slot.x));
			dirty = true;
		}
		if (Cache.Count != Seen.Count)
		{
			foreach (var box in Cache.Keys) if (!Seen.Contains(box)) Removed.Add(box);
			foreach (var box in Removed) Cache.Remove(box);
			Removed.Clear();
			Nearby.RemoveAll(static entry => !Seen.Contains(entry.Box));
			contentsChanged = true;
		}
		if (Nearby.Count == 0 || !contentsChanged && !distanceChanged) return;
		// Movement normally changes distances without changing the display order.
		// Keep the existing cell projection, drag source and per-box totals then.
		bool reorder = false;
		for (int i = 1; i < Nearby.Count; i++)
			if (CompareEntries(Nearby[i - 1], Nearby[i]) > 0) { reorder = true; break; }
		if (reorder) Nearby.Sort(CompareEntries);
		else if (!contentsChanged)
		{
			if (!dirty && IsOpen) UpdateDestination();
			return;
		}
		if (target == null || !Seen.Contains(target.Box))
		{
			target = Nearby.Find(static entry => !StoragePreferences.IsSkipped(entry.Box)) ??
				(Nearby.Count > 0 ? Nearby[0] : null);
			page = 0;
		}
		Filter();
	}

	private static int CompareEntries(Entry a, Entry b) => a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance) :
		a.Box.Id.CompareTo(b.Box.Id);

	private static void Filter()
	{
		Unified.Clear();
		totals.Clear();
		for (int i = 0; i < Nearby.Count; i++)
		{
			var entry = Nearby[i];
			if (search.Length == 0) { Unified.AddRange(entry.Items); continue; }
			bool all = Matches(entry.Label);
			foreach (var cell in entry.Items)
			{
				var name = Loc.GameText(cell.Item.m_shared.m_name);
				var prefab = cell.Item.m_dropPrefab ? cell.Item.m_dropPrefab.name : "";
				if (Matches(name) || Matches(prefab)) totals.Add(search, i, name, prefab, cell.Count);
				else if (!all) continue;
				Unified.Add(cell);
			}
		}
		dirty = true;
	}

	private static bool Matches(string text) => text.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;

	private static Container HoveredCargo(Player player)
	{
		var hovered = player.GetHoverObject();
		if (!hovered) return null;
		var box = hovered.GetComponentInParent<Container>();
		if (!box && hovered.GetComponentInParent<Vagon>() is Vagon cart && cart)
			box = cart.m_container;
		if (!box && hovered.GetComponentInParent<Ship>() is Ship ship && ship)
			box = ship.GetComponentInChildren<Container>();
		return box && LogisticsModule.CargoSource(box) ? box : null;
	}

	[HarmonyPatch(typeof(Container), nameof(Container.GetHoverText))]
	private static class CargoHover
	{
		private static void Postfix(Container __instance, ref string __result)
		{
			if (!LogisticsModule.CargoEnabled || !LogisticsModule.CargoSource(__instance) ||
				cargoKey.Value.MainKey == KeyCode.None || string.IsNullOrEmpty(__result) ||
				!LogisticsModule.CanUnload(__instance, Player.m_localPlayer)) return;
			__result += "\n" + Loc.T("logistics.window.unloadHint", cargoKey.Value);
		}
	}
}
