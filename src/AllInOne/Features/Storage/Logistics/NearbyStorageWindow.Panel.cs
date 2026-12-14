using System;
using AllInOne.Storage;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.Logistics;

internal static partial class NearbyStorageWindow
{
	private const int Columns = StoragePage.Columns, Rows = StoragePage.Rows, PageSize = StoragePage.Size;
	private const float Width = 760, Height = 410;
	private static readonly Cell[] cells = new Cell[PageSize];
	private static InventoryGui gui;
	private static InventoryGrid grid;
	private static Inventory view, dragSource;
	private static RectTransform panel, background, canvas;
	private static TMP_Text title, summary, status, pageLabel, destination;
	private static Button unifiedButton, boxButton, searchButton, clearButton, skipButton, renameButton,
		depositButton, refillButton, bagButton, sortButton, tidyButton, singleButton, takeButton, storeButton,
		gatherButton, unloadButton, prevPage, nextPage, prevBox, nextBox;
	private static float noticeUntil;
	private static string hint, buttonHint;
	private static InventoryElement hovered;
	private static Vector3 pointer;
	private static float depositRange, refillRange;

	private static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
	{
		var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
		rect.gameObject.layer = parent.gameObject.layer;
		rect.SetParent(parent, false);
		rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
		rect.anchoredPosition = new Vector2(x, -y);
		rect.sizeDelta = new Vector2(w, h);
		return rect;
	}

	private static TMP_Text Label(RectTransform parent, float x, float y, float w, float h, float size)
	{
		var label = Rect(parent, "Text", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
		label.font = gui.m_containerName.font;
		label.color = gui.m_containerName.color;
		label.alignment = TextAlignmentOptions.Center;
		label.enableAutoSizing = true;
		label.fontSizeMin = 12;
		label.fontSizeMax = size;
		label.overflowMode = TextOverflowModes.Ellipsis;
		label.richText = false;
		label.raycastTarget = false;
		return label;
	}

	private static Button ActionButton(float x, float y, float w, Action click, string symbol = null)
	{
		var rect = Rect(panel, "Action", x, y, w, 34);
		var template = gui.m_takeAllButton;
		var source = template.targetGraphic as Image;
		var image = rect.gameObject.AddComponent<Image>();
		if (source) { image.sprite = source.sprite; image.type = source.type; image.color = source.color; }
		var button = rect.gameObject.AddComponent<Button>();
		button.targetGraphic = image;
		button.colors = template.colors;
		button.spriteState = template.spriteState;
		button.transition = template.transition;
		button.navigation = new Navigation { mode = Navigation.Mode.None };
		button.onClick.AddListener(() =>
		{
			if (Active && !gui.m_splitDialog.IsActive && !TextInput.IsVisible()) click();
		});
		var label = Label(rect, 4, 1, w - 8, 32, 18);
		label.color = template.GetComponentInChildren<TMP_Text>(true).color;
		label.text = symbol ?? "";
		return button;
	}

	private static void BuildPanel(InventoryGui instance)
	{
		if (panel) UnityEngine.Object.Destroy(panel.gameObject);
		gui = instance;
		background = gui.m_player.Find("Bkg") as RectTransform ?? gui.m_player;
		canvas = (RectTransform)gui.m_player.GetComponentInParent<Canvas>().rootCanvas.transform;
		panel = Rect(gui.m_player, "NearbyStorage", 0, 0, Width, Height);
		panel.gameObject.SetActive(false);
		var source = gui.m_container.Find("Bkg")?.GetComponent<Image>() ?? background.GetComponent<Image>();
		var image = panel.gameObject.AddComponent<Image>();
		if (source) { image.sprite = source.sprite; image.type = source.type; image.color = source.color; }

		title = Label(panel, 14, 10, 165, 34, 24);
		unifiedButton = ActionButton(182, 10, 120, () => Switch(false));
		boxButton = ActionButton(305, 10, 110, () => Switch(true));
		searchButton = ActionButton(420, 10, 248, Search);
		clearButton = ActionButton(671, 10, 74, () => FilterBy(""));
		prevBox = ActionButton(16, 50, 38, () => Cycle(-1), "‹");
		destination = Label(panel, 56, 50, 324, 34, 18);
		nextBox = ActionButton(382, 50, 38, () => Cycle(1), "›");
		renameButton = ActionButton(428, 50, 127, Rename);
		skipButton = ActionButton(562, 50, 182, () => { StoragePreferences.Toggle(target.Box); dirty = true; });

		var native = gui.m_containerGrid;
		float pitch = native.m_elementSpace;
		var viewport = Rect(panel, "WarehouseGrid", 16, 91, Columns * pitch, Rows * pitch);
		viewport.localScale = Vector3.one * (67f / pitch);
		grid = viewport.gameObject.AddComponent<InventoryGrid>();
		grid.m_gridRoot = Rect(viewport, "Grid", 0, 0, Columns * pitch, Rows * pitch);
		grid.m_elementPrefab = native.m_elementPrefab;
		grid.m_elementSpace = pitch;
		grid.m_uiGroup = native.m_uiGroup;
		grid.m_tooltipAnchor = gui.m_playerGrid.m_tooltipAnchor;
		grid.CanDropDragOntoItem = native.CanDropDragOntoItem;
		grid.m_onSelected = Click;
		grid.m_onRightClick = FindSimilar;
		grid.m_onReleased = gui.OnReleasedItem;
		view = new Inventory("NearbyStorage", null, Columns, Rows);
		// An empty drag inventory prevents vanilla drop, trash or recycling
		// handlers from consuming display copies as if they were real items.
		dragSource = new Inventory("NearbyDrag", null, 1, 1);

		depositButton = ActionButton(562, 94, 182, () => StorageTransfers.DoQuickStack(owner));
		refillButton = ActionButton(562, 134, 182, () => StorageTransfers.DoRestock(owner));
		bagButton = ActionButton(562, 174, 182, SortBag);
		sortButton = ActionButton(562, 214, 182, () => Submit(LogisticsModule.RequestSortAll()));
		tidyButton = ActionButton(562, 254, 182, () => Submit(LogisticsModule.RequestTidy()));

		prevPage = ActionButton(16, 295, 38, () => ChangePage(-1), "‹");
		pageLabel = Label(panel, 55, 295, 90, 34, 18);
		nextPage = ActionButton(146, 295, 38, () => ChangePage(1), "›");
		summary = Label(panel, 188, 295, 556, 34, 18);
		storeButton = ActionButton(16, 332, 197, () => Submit(LogisticsModule.RequestAll(target.Box, false)));
		takeButton = ActionButton(217, 332, 126, () => Submit(LogisticsModule.RequestAll(target.Box, true)));
		singleButton = ActionButton(347, 332, 142, () =>
		{
			bool accepted = LogisticsModule.RequestSort(target.Box);
			Submit(accepted);
			if (accepted) Switch(true);
		});
		gatherButton = ActionButton(493, 332, 251, Gather);
		unloadButton = ActionButton(493, 332, 251, () => Submit(LogisticsModule.RequestUnload(target.Box)));
		status = Label(panel, 16, 369, 728, 33, 17);
	}

	private static void Fit()
	{
		// Follow the visible inventory background, including the partial row.
		var bottom = background.TransformPoint(new Vector3(background.rect.xMin, background.rect.yMin));
		var parent = gui.m_player;
		var available = parent.InverseTransformPoint(bottom).y -
			parent.InverseTransformPoint(canvas.TransformPoint(new Vector3(0, canvas.rect.yMin))).y;
		float scale = Mathf.Min(background.rect.width / Width, Mathf.Max(.1f, (available - 12) / Height));
		if (!Mathf.Approximately(panel.localScale.x, scale)) panel.localScale = Vector3.one * scale;
		var position = bottom - parent.up * (6 * parent.lossyScale.y);
		if (panel.position != position) panel.position = position;
	}

	private static void Caption(Button button, string text) => button.GetComponentInChildren<TMP_Text>(true).text = text;

	private static void RefreshPage()
	{
		dirty = false;
		hovered = null;
		pointer = Vector3.positiveInfinity;
		view.m_inventory.Clear();
		Array.Clear(cells, 0, PageSize);
		var physical = new StoragePage(target.Width, target.Height);
		pages = byBox ? physical.Count : Math.Max(1, (Unified.Count + PageSize - 1) / PageSize);
		page = Mathf.Clamp(page, 0, pages - 1);
		for (int i = 0; i < PageSize; i++)
		{
			int index = page * PageSize + i;
			if (byBox)
			{
				var (x, y) = physical.Slot(page, i);
				if (x < 0) continue;
				cells[i] = new Cell(target, new Vector2i(x, y), target.Box.GetInventory().GetItemAt(x, y));
			}
			else if (index < Unified.Count) cells[i] = Unified[index];
			if (cells[i].Item == null) continue;
			var display = cells[i].Item.Clone();
			display.m_gridPos = new Vector2i(i % Columns, i / Columns);
			view.m_inventory.Add(display);
		}
		grid.UpdateInventory(view, null, null);
		for (int i = 0; i < grid.m_elements.Count; i++)
			grid.m_elements[i].gameObject.SetActive(!byBox || cells[i].Origin != null);

		title.text = Loc.T("logistics.window.title");
		Caption(unifiedButton, Loc.T("logistics.window.unified"));
		Caption(boxButton, Loc.T("logistics.window.split"));
		Caption(searchButton, search.Length == 0 ? Loc.T("logistics.window.search") : search);
		Caption(clearButton, Loc.T("logistics.window.clearSearchButton"));
		Caption(renameButton, Loc.T("logistics.window.rename"));
		Caption(skipButton, StoragePreferences.IsSkipped(target.Box) ? Loc.T("logistics.window.unskip") : Loc.T("logistics.window.skip"));
		depositRange = Mathf.Min(LogisticsModule.Range, StorageSettings.QuickStackConfig.QuickStackToNearbyRange.Value);
		refillRange = StorageSettings.RestockConfig.RestockFromNearbyRange.Value;
		Caption(depositButton, Loc.T("logistics.window.quickStack", depositRange));
		Caption(refillButton, Loc.T("logistics.window.restock", refillRange));
		Caption(bagButton, Loc.T("logistics.window.sortBag"));
		Caption(sortButton, Loc.T("logistics.window.sortAll"));
		Caption(tidyButton, Loc.T("logistics.window.tidy"));
		Caption(storeButton, Loc.T("logistics.window.storeAll"));
		Caption(takeButton, Loc.T("logistics.window.takeAll"));
		Caption(singleButton, Loc.T("logistics.window.sort"));
		Caption(gatherButton, Loc.T("logistics.window.gather"));
		Caption(unloadButton, Loc.T("logistics.window.unload"));
		int boxIndex = Nearby.IndexOf(target);
		string name = Loc.T("logistics.window.boxLabel", boxIndex + 1, Loc.T("logistics.window.sourceDistance", target.Label, target.Distance));
		if (totals.InBox(boxIndex) > 0) name = Loc.T("logistics.window.stack", name, totals.InBox(boxIndex));
		destination.text = Loc.T("logistics.window.destination", name);
		summary.text = totals.Visible ? Loc.T("logistics.window.total", totals.Name, totals.Total, totals.Containers) :
			Loc.T("logistics.window.summary", Nearby.Count, Unified.Count);
		pageLabel.text = $"{page + 1} / {pages}";
		unifiedButton.interactable = byBox;
		boxButton.interactable = !byBox;
		prevPage.interactable = page > 0;
		nextPage.interactable = page + 1 < pages;
		prevBox.interactable = nextBox.interactable = Nearby.Count > 1;
		clearButton.interactable = search.Length > 0;
		bool cargo = LogisticsModule.CargoEnabled && LogisticsModule.CargoSource(target.Box);
		unloadButton.gameObject.SetActive(cargo);
		gatherButton.gameObject.SetActive(!cargo);
		hint = DefaultHint();
	}

	private static string DefaultHint() => search.Length > 0 ? Loc.T("logistics.window.filterHint") :
			Loc.T("logistics.window.selectHint");

	private static string ButtonHint(Vector3 point)
	{
		bool Over(Button button)
		{
			var rect = (RectTransform)button.transform;
			return button.gameObject.activeSelf && rect.rect.Contains(rect.InverseTransformPoint(point));
		}
		if (Over(depositButton)) return Loc.T("logistics.window.depositHint");
		if (Over(sortButton)) return Loc.T("logistics.window.sortAllHint", LogisticsModule.MaxWarehouse);
		if (Over(tidyButton)) return Loc.T("logistics.window.tidyHint", LogisticsModule.MaxWarehouse);
		if (Over(gatherButton)) return Loc.T("logistics.window.gatherHint", LogisticsModule.MaxWarehouse);
		if (Over(renameButton)) return Loc.T("logistics.window.renameHint");
		if (Over(skipButton)) return Loc.T("logistics.window.skipHint");
		if (search.Length > 0 && (Over(storeButton) || Over(takeButton))) return Loc.T("logistics.window.clearSearch");
		return null;
	}

	private static void UpdatePanel()
	{
		Fit();
		bool ready = Ready && gui.m_dragItem == null;
		bool area = ready && CompatibilitySupport.AllowAreaStackingRestocking();
		depositButton.interactable = area && StorageSettings.QuickStackConfig.QuickStackToNearbyRange.Value > 0;
		refillButton.interactable = area && StorageSettings.RestockConfig.RestockFromNearbyRange.Value > 0;
		bagButton.interactable = sortButton.interactable = tidyButton.interactable = ready;
		storeButton.interactable = takeButton.interactable = ready && search.Length == 0;
		singleButton.interactable = skipButton.interactable = renameButton.interactable = unloadButton.interactable = ready;
		gatherButton.interactable = Ready && gui.m_dragInventory == dragSource;
		var current = (Vector3)ZInput.pointerPosition;
		var element = hovered;
		if (current != pointer)
		{
			pointer = current;
			var root = grid.m_gridRoot;
			element = root.rect.Contains(root.InverseTransformPoint(pointer)) ? grid.GetHoveredElement() : null;
			buttonHint = !element && panel.rect.Contains(panel.InverseTransformPoint(pointer)) ? ButtonHint(pointer) : null;
		}
		if (element != hovered)
		{
			hovered = element;
			if (element && element.m_used)
			{
				var pos = element.Position;
				var cell = cells[pos.y * Columns + pos.x];
				var display = view.GetItemAt(pos.x, pos.y);
				grid.CreateItemTooltip(display, element.m_tooltip);
				hint = Loc.T("logistics.window.stackOrigin",
					Loc.T("logistics.window.stack", Loc.GameText(display.m_shared.m_name), cell.Count),
					cell.Origin.Label, cell.Slot.y + 1, cell.Slot.x + 1);
			}
			else hint = DefaultHint();
		}
		var text = buttonHint ?? hint;
		if (Time.unscaledTime >= noticeUntil && status.text != text) status.text = text;
	}
}
