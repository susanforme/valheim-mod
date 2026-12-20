using System.Collections.Generic;
using AllInOne.Logistics;
using AllInOne.MultiUser;
using AllInOne.MultiUser.Client;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Item = ItemDrop.ItemData;

namespace AllInOne.Storage;

[HarmonyPatch(typeof(InventoryGrid))]
internal static class GridSelection
{
	private enum Mode { Idle, Selecting, Dragging }
	private static Mode mode;
	internal static bool Dragging => mode == Mode.Dragging;
	private static readonly SelectionArea Area = new();
	private static readonly Dictionary<int, SelectedStack> Items = new();
	private static readonly Dictionary<int, Image> Marks = new();
	private static readonly List<RaycastResult> Hits = new();
	private static readonly System.Func<int, bool> Selectable = Items.ContainsKey;
	private static InventoryGrid source;
	private static InventoryElement first;
	private static Inventory inventory;
	private static Container opened;
	private static Player player;
	private static Image cursor, rectangle;
	private static Vector3 anchor;
	private static int grabbed;
	private static TMP_Text count;
	private static int cancelFrame = -1;

	private static bool Ready(InventoryGui gui) => Settings.Ready && ZNet.instance && !ZNet.instance.HaveStopped &&
		gui && InventoryGui.IsVisible() && gui.m_dragItem == null && !gui.m_splitDialog.IsActive &&
		Player.m_localPlayer && !Player.m_localPlayer.IsDead() && !Player.m_localPlayer.IsTeleporting() &&
		Application.isFocused && !TextInput.IsVisible() && !Menu.IsVisible() && !Console.IsVisible() &&
		!GameplayWindows.AnyOpen && !ConfigActions.ManagerOpen && !(Chat.instance && Chat.instance.HasFocus()) &&
		!ChestTransfers.Busy && !StorageTransfers.WaitingForOwner && !LogisticsAuthority.AwaitingResult;

	private static bool Supported(InventoryGui gui, InventoryGrid grid) =>
		grid && grid.m_inventory != null && grid.m_elements.Count > 0 &&
		(grid == gui.m_playerGrid && grid.m_inventory == Player.m_localPlayer.GetInventory() ||
		 grid == gui.m_containerGrid && ChestModule.Shareable(gui.m_currentContainer) &&
		 grid.m_inventory == gui.m_currentContainer.GetInventory() && LogisticsModule.StorageType(gui.m_currentContainer) ||
		 NearbyStorageWindow.IsStorageGrid(grid));

	internal static void Clear()
	{
		foreach (var mark in Marks.Values) if (mark) mark.enabled = false;
		Marks.Clear();
		Items.Clear();
		Area.Clear();
		mode = Mode.Idle;
		if (cursor) cursor.enabled = false;
		if (rectangle) rectangle.enabled = false;
		if (count) count.enabled = false;
		source = null;
		first = null;
		inventory = null;
		opened = null;
		player = null;
	}

	private static bool Current(InventoryGui gui) => Ready(gui) && player == Player.m_localPlayer &&
		ReferenceEquals(opened, gui.m_currentContainer) && source && source.gameObject.activeInHierarchy &&
		source.m_inventory == inventory && source.m_elements.Count > 0 && first == source.m_elements[0];

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(nameof(InventoryGrid.OnLeftDown))]
	private static bool Press(InventoryGrid __instance, UIInputHandler clickHandler, bool __runOriginal)
	{
		if (!__runOriginal || ZInput.IsTouchActive() || !clickHandler) return true;
		var gui = InventoryGui.instance;
		bool shift = ZInput.GetKey(KeyCode.LeftShift) || ZInput.GetKey(KeyCode.RightShift);
		bool ctrl = ZInput.GetKey(KeyCode.LeftControl) || ZInput.GetKey(KeyCode.RightControl);
		bool add = shift && ctrl;
		if (shift != ctrl || ZInput.GetKey(KeyCode.LeftAlt) || ZInput.GetKey(KeyCode.RightAlt) ||
			!Ready(gui) || !Supported(gui, __instance))
		{
			if (source) Clear();
			return true;
		}
		var pos = __instance.GetButtonPos(clickHandler.gameObject);
		if (!ChestOrder.Valid(__instance.m_inventory, pos) ||
			__instance == gui.m_playerGrid && pos.y >= ExtraSlots.Slots.InventoryHeightPlayer)
		{
			if (source) Clear();
			return !add;
		}
		int index = pos.y * __instance.m_width + pos.x;
		if (source && (source != __instance || !Current(gui))) Clear();
		if (!add && Area.Selected.Contains(index))
		{
			mode = Mode.Dragging;
			grabbed = index;
			ShowCursor(gui, Items[index].Item);
			return false;
		}
		if (!add && ChestOrder.At(__instance.m_inventory, pos) != null)
		{
			if (source) Clear();
			return true;
		}
		if (!source)
		{
			source = __instance;
			inventory = source.m_inventory;
			first = source.m_elements[0];
			player = Player.m_localPlayer;
			opened = gui.m_currentContainer;
			var direct = source == gui.m_playerGrid ? null : StockBox.Open(opened);
			foreach (var item in inventory.GetAllItems())
			{
				var p = item.m_gridPos;
				if (!ChestOrder.Valid(inventory, p)) continue;
				int i = p.y * source.m_width + p.x;
				var entry = NearbyStorageWindow.IsStorageGrid(source) ? NearbyStorageWindow.StackAt(i) :
					new SelectedStack(direct, p, item);
				if (entry.Allowed(player)) Items[i] = entry;
			}
		}
		mode = Mode.Selecting;
		anchor = ZInput.pointerPosition;
		if (!rectangle || rectangle.transform.parent != gui.transform)
		{
			rectangle = Overlay(gui.transform);
			rectangle.color = new Color(.12f, .82f, 1f, .16f);
		}
		rectangle.enabled = false;
		Area.Begin(index, source.m_width, add);
		Extend(index);
		return false;
	}

	[HarmonyPostfix, HarmonyPatch(nameof(InventoryGrid.OnPointerEnter))]
	private static void Enter(InventoryGrid __instance, UIInputHandler clickHandler)
	{
		if (mode != Mode.Selecting || source != __instance || !clickHandler) return;
		var cell = clickHandler.GetComponentInParent<InventoryElement>();
		if (!cell || source == InventoryGui.instance.m_playerGrid &&
			cell.Position.y >= ExtraSlots.Slots.InventoryHeightPlayer) return;
		Extend(cell.Position.y * source.m_width + cell.Position.x);
	}

	private static void Extend(int index)
	{
		if (!Area.Extend(index, Selectable)) return;
		foreach (var pair in Marks)
			if (pair.Value && !Area.Selected.Contains(pair.Key)) pair.Value.enabled = false;
		foreach (int i in Area.Selected)
		{
			if (i >= source.m_elements.Count) continue;
			if (!Marks.TryGetValue(i, out var mark) || !mark)
			{
				var cell = source.m_elements[i].transform;
				mark = cell.Find("AIOSelection")?.GetComponent<Image>();
				if (!mark)
				{
					mark = Overlay(cell);
					mark.sprite = BorderRenderer.border;
					mark.color = new Color(.24f, .92f, 1f, 1f);
					mark.rectTransform.anchorMin = Vector2.zero;
					mark.rectTransform.anchorMax = Vector2.one;
					mark.rectTransform.sizeDelta = new Vector2(-4, -4);
				}
				Marks[i] = mark;
			}
			if (!mark.enabled) mark.enabled = true;
		}
	}

	private static Image Overlay(Transform parent)
	{
		var obj = new GameObject("AIOSelection", typeof(RectTransform));
		obj.layer = parent.gameObject.layer;
		obj.transform.SetParent(parent, false);
		var image = obj.AddComponent<Image>();
		image.raycastTarget = false;
		return image;
	}

	private static void ShowCursor(InventoryGui gui, Item item)
	{
		if (!cursor || cursor.transform.parent != gui.transform)
		{
			cursor = Overlay(gui.transform);
			cursor.rectTransform.sizeDelta = new Vector2(48, 48);
			count = new GameObject("Count", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
			count.gameObject.layer = cursor.gameObject.layer;
			count.transform.SetParent(cursor.transform, false);
			count.font = gui.m_containerName.font;
			count.fontSize = 22;
			count.raycastTarget = false;
			count.alignment = TextAlignmentOptions.BottomRight;
			count.rectTransform.sizeDelta = new Vector2(62, 60);
		}
		cursor.transform.SetAsLastSibling();
		cursor.transform.position = ZInput.pointerPosition;
		cursor.sprite = item.GetIcon();
		count.text = Area.Selected.Count.ToString();
		count.enabled = cursor.enabled = true;
	}

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(nameof(InventoryGrid.OnRightDown))]
	private static bool Cancel()
	{
		if (!source) return cancelFrame != Time.frameCount;
		cancelFrame = Time.frameCount;
		Clear();
		return false;
	}

	internal static void Tick()
	{
		if (ReferenceEquals(source, null)) return;
		var gui = InventoryGui.instance;
		if (!Current(gui)) { Clear(); return; }
		if (Input.GetKeyDown(KeyCode.Mouse1)) { Cancel(); return; }
		if (mode == Mode.Idle) return;
		if (mode == Mode.Dragging) cursor.transform.position = ZInput.pointerPosition;
		if (ZInput.GetMouseButton(0))
		{
			if (mode == Mode.Selecting)
			{
				var point = (Vector3)ZInput.pointerPosition;
				var delta = gui.transform.InverseTransformVector(point - anchor);
				rectangle.rectTransform.sizeDelta = new Vector2(Mathf.Abs(delta.x), Mathf.Abs(delta.y));
				rectangle.transform.position = (anchor + point) * .5f;
				rectangle.enabled = delta.sqrMagnitude > 16;
			}
			return;
		}
		if (mode == Mode.Selecting)
		{
			rectangle.enabled = false;
			mode = Mode.Idle;
			if (Area.Selected.Count == 0) Clear();
			return;
		}
		try { Release(gui); }
		finally { Clear(); }
	}

	private static InventoryGrid GridAt(InventoryGui gui, InventoryElement element)
	{
		// Some layouts parent the slot root under a separate scroll viewport.
		bool Owns(InventoryGrid grid)
		{
			if (!grid || !grid.gameObject.activeInHierarchy) return false;
			int index = element.Position.y * grid.m_width + element.Position.x;
			return (uint)index < grid.m_elements.Count && grid.m_elements[index] == element;
		}
		if (Owns(gui.m_playerGrid)) return gui.m_playerGrid;
		if (Owns(gui.m_containerGrid)) return gui.m_containerGrid;
		return element.GetComponentInParent<InventoryGrid>();
	}

	internal static GameObject PointerTarget(InventoryGui gui, out InventoryGrid grid, out Vector2i slot)
	{
		grid = null;
		slot = ChestOrder.Any;
		var events = EventSystem.current;
		if (!events) return null;
		// Respect scroll masks and windows over the grid. Only ignore the drag icon itself.
		events.RaycastAll(new PointerEventData(events) { position = ZInput.pointerPosition }, Hits);
		GameObject hit = null;
		foreach (var result in Hits)
		{
			if (gui.m_dragGo && result.gameObject.transform.IsChildOf(gui.m_dragGo.transform)) continue;
			hit = result.gameObject;
			break;
		}
		Hits.Clear();
		if (!hit) return null;
		var element = hit.GetComponentInParent<InventoryElement>();
		if (element)
		{
			grid = GridAt(gui, element);
			slot = element.Position;
		}
		return hit;
	}

	private static void Release(InventoryGui gui)
	{
		var hit = PointerTarget(gui, out var grid, out var slot);
		StockBox box;
		bool trash = source == gui.m_playerGrid && hit && TrashModule.trashRoot && hit.transform.IsChildOf(TrashModule.trashRoot);
		if (trash) box = null;
		else if (Supported(gui, grid))
		{
			if (grid == source && Area.Selected.Contains(slot.y * source.m_width + slot.x)) return;
			if (NearbyStorageWindow.IsStorageGrid(grid))
			{
				if (!NearbyStorageWindow.DestinationAt(ref slot, out box)) return;
			}
			else box = grid == gui.m_playerGrid ? null : StockBox.Open(opened);
		}
		else if (!NearbyStorageWindow.OverDestination(hit, out box)) return;

		var list = new List<SelectedStack>(Area.Selected.Count);
		var indices = new List<int>(Area.Selected);
		indices.Sort();
		indices.Remove(grabbed);
		indices.Insert(0, grabbed);
		foreach (var i in indices)
		{
			var entry = Items[i];
			if (!entry.Current(player) || NearbyStorageWindow.IsStorageGrid(source) && !entry.Matches(NearbyStorageWindow.StackAt(i)))
			{
				NearbyStorageWindow.Notify(Loc.T("logistics.window.changed"));
				return;
			}
			list.Add(entry);
		}
		if (trash)
		{
			Clear();
			TrashModule.TrashSelection(gui, list);
			return;
		}
		if (!StorageTransfers.MoveSelection(player, list, box, slot,
			NearbyStorageWindow.IsStorageGrid(source) || box && box != opened))
			NearbyStorageWindow.Notify(Loc.T("logistics.window.rejected"));
	}
}
