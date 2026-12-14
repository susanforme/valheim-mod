using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.InventoryFeatures;

[HarmonyPatch(typeof(InventoryGrid))]
internal static class BagScroll
{
	private static InventoryGrid grid;
	private static InventoryElement first;
	private static RectTransform viewport, content;
	private static Scrollbar bar;
	private static BagRows rows;
	private static float pitch, offset;
	private static int wheelFrame;

	internal static void Clear()
	{
		grid = null;
		first = null;
		viewport = content = null;
		bar = null;
		rows = default;
		offset = 0;
	}

	internal static bool Visible(int row) => rows.Visible(offset, row);

	internal static void Top()
	{
		if (bar) bar.value = 0;
	}

	private static RectTransform Layer(string name, RectTransform parent)
	{
		var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
		rect.gameObject.layer = parent.gameObject.layer;
		rect.SetParent(parent, false);
		rect.anchorMin = rect.pivot = Vector2.up;
		rect.anchorMax = Vector2.one;
		rect.anchoredPosition = Vector2.zero;
		return rect;
	}

	private static void Build(InventoryGui gui)
	{
		var root = grid.m_gridRoot;
		viewport = Layer("BagViewport", root);
		viewport.gameObject.AddComponent<RectMask2D>();
		content = Layer("BagRows", viewport);
		var template = gui.m_containerGrid.m_scrollbar ? gui.m_containerGrid.m_scrollbar : gui.m_recipeListScroll;
		bar = Object.Instantiate(template, root, false);
		bar.name = "BagScrollbar";
		bar.onValueChanged = new Scrollbar.ScrollEvent();
		bar.navigation = new Navigation { mode = Navigation.Mode.None };
		bar.direction = Scrollbar.Direction.TopToBottom;
		bar.numberOfSteps = 0;
		bar.interactable = true;
	}

	private static void Layout(InventoryGui gui)
	{
		if (!viewport) Build(gui);
		viewport.anchorMax = Vector2.up;
		viewport.anchoredPosition = new Vector2(0, -pitch);
		float width = ((RectTransform)grid.transform).rect.width;
		viewport.sizeDelta = new Vector2(width, (rows.Height - 1) * pitch);
		content.sizeDelta = new Vector2(0, (rows.Count - 1) * pitch);
		viewport.gameObject.SetActive(true);
		var track = (RectTransform)bar.transform;
		track.anchorMin = track.anchorMax = Vector2.up;
		track.pivot = Vector2.up;
		track.anchoredPosition = new Vector2((width + grid.m_width * pitch) / 2 + 2, 0);
		track.sizeDelta = new Vector2(10, rows.Height * pitch);
		bar.gameObject.SetActive(true);
	}

	internal static void Update(InventoryGui gui, BagRows layout)
	{
		var playerGrid = gui.m_playerGrid;
		if (playerGrid.m_elements.Count == 0) return;
		if (grid != playerGrid) Clear();
		grid = playerGrid;
		if (first != grid.m_elements[0] || rows.Count != layout.Count || pitch != grid.m_elementSpace)
		{
			// The grid may keep the same elements when the slot layout changes.
			if (rows.Scrollable && viewport && first == grid.m_elements[0])
			{
				for (int i = grid.m_width; i < Mathf.Min(rows.Count * grid.m_width, grid.m_elements.Count); i++)
				{
					var cell = (RectTransform)grid.m_elements[i].transform;
					cell.SetParent(grid.m_gridRoot, false);
					cell.anchoredPosition -= Vector2.up * pitch;
				}
				EquipmentPanel.MarkDirty();
			}
			first = grid.m_elements[0];
			rows = layout;
			pitch = grid.m_elementSpace;
			if (!rows.Scrollable)
			{
				if (viewport) viewport.gameObject.SetActive(false);
				if (bar) bar.gameObject.SetActive(false);
				return;
			}
			Layout(gui);
			// Keep each vanilla InventoryElement and its real inventory coordinate.
			// Equipment and quick slots share the grid but stay outside the mask.
			int end = Mathf.Min(grid.m_elements.Count, grid.m_width * rows.Count);
			for (int i = grid.m_width; i < end; ++i)
			{
				var cell = (RectTransform)grid.m_elements[i].transform;
				cell.SetParent(content, false);
				cell.anchoredPosition += Vector2.up * pitch;
			}
			bar.size = (rows.Height - 1) / (rows.Count - 1);
			offset = -1;
			Top();
		}
		if (!rows.Scrollable || !grid.gameObject.activeInHierarchy) return;

		float next = bar.value * rows.Travel;
		if (grid.m_uiGroup.IsActive && ZInput.IsExclusiveGamepadActive())
			next = rows.Follow(next, grid.m_selected.y);
		else if (wheelFrame != Time.frameCount && !gui.m_splitDialog.IsActive && !TextInput.IsVisible())
		{
			wheelFrame = Time.frameCount;
			float wheel = ZInput.GetMouseScrollWheel();
			if (wheel != 0 && (Contains(grid.m_gridRoot, ZInput.pointerPosition) ||
				Contains(viewport, ZInput.pointerPosition) || Contains((RectTransform)bar.transform, ZInput.pointerPosition)))
				next = rows.Step(next, wheel < 0 ? 1 : -1);
		}
		if (Mathf.Approximately(offset, next)) return;
		offset = next;
		content.anchoredPosition = new Vector2(0, offset * pitch);
		bar.value = offset / rows.Travel;
	}

	private static bool Contains(RectTransform rect, Vector3 point) => rect.rect.Contains(rect.InverseTransformPoint(point));

	// The game's direct hover tests bypass RectMask2D. Skip clipped rows even
	// when their transforms overlap the hotbar, equipment or container below.
	private static InventoryElement Hit(Vector3 point)
	{
		int width = grid.m_width;
		// Only test the row under the pointer, then the independently placed slots.
		var local = viewport.InverseTransformPoint(point);
		int row = viewport.rect.Contains(local) ? Mathf.Min(rows.Count - 1, 1 + Mathf.FloorToInt(offset - local.y / pitch)) : 0;
		int end = Mathf.Min(grid.m_elements.Count, (row + 1) * width);
		for (int i = row * width; i < end; i++)
		{
			var cell = grid.m_elements[i];
			if (Contains(cell.GetElementRectTransform(), point)) return cell;
		}
		for (int i = rows.Count * width; i < grid.m_elements.Count; i++)
		{
			var cell = grid.m_elements[i];
			if (cell.gameObject.activeSelf && Contains(cell.GetElementRectTransform(), point)) return cell;
		}
		return null;
	}

	private static bool Scrolling(InventoryGrid instance) => instance == grid && rows.Scrollable && viewport &&
		grid.m_elements.Count > 0 && first == grid.m_elements[0];

	[HarmonyPrefix, HarmonyPatch(nameof(InventoryGrid.GetHoveredElement))]
	private static bool Hover(InventoryGrid __instance, ref InventoryElement __result)
	{
		if (!Scrolling(__instance)) return true;
		__result = Hit(ZInput.pointerPosition);
		return false;
	}

	[HarmonyPrefix, HarmonyPatch(nameof(InventoryGrid.GetItem))]
	private static bool Item(InventoryGrid __instance, Vector2i cursorPosition, ref ItemDrop.ItemData __result)
	{
		if (!Scrolling(__instance)) return true;
		var cell = Hit(cursorPosition.ToVector2());
		__result = cell ? grid.m_inventory.GetItemAt(cell.Position.x, cell.Position.y) : null;
		return false;
	}
}
