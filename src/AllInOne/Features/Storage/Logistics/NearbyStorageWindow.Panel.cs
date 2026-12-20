using System;
using AllInOne.Storage;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.Logistics;

internal static partial class NearbyStorageWindow
{
	private const int Columns = StoragePage.Columns, Rows = StoragePage.Rows, PageSize = StoragePage.Size;
	private const float Width = StorageLayout.Width, HeaderHeight = StorageLayout.Header;
	private const float GridWidth = Width - 2 * StorageLayout.Inset;
	private static Vector3 lastLayout;
	private static readonly Cell[] cells = new Cell[PageSize];
	private static InventoryGui gui;
	private static InventoryGrid grid;
	private static Inventory view, dragSource;
	private static RectTransform frame, panel, tools, rail, footer, background, canvas;
	internal static RectTransform VisibleActions => IsOpen && rail && rail.childCount > 0 ? rail : null;
	private static TMP_Text title, empty, query, summary, status, pageLabel, destination;
	private static bool showTools;
	private static Button moreButton, boxButton, searchButton, clearButton, skipButton, renameButton,
		sortButton, tidyButton, singleButton, takeButton, storeButton,
		gatherButton, unloadButton, prevPage, nextPage, prevBox, nextBox;
	private static float noticeUntil;
	private static string hint, buttonHint, summaryText;
	private static InventoryElement hovered;
	private static Vector3 pointer;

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
		label.fontSharedMaterial = gui.m_containerName.fontSharedMaterial;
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

	private static void CopyStyle(Image source, Image image)
	{
		if (!source) return;
		image.sprite = source.sprite;
		image.type = source.type;
		image.material = source.material;
		image.color = source.color;
		image.pixelsPerUnitMultiplier = source.pixelsPerUnitMultiplier;
	}

	private static Button ActionButton(float x, float y, float w, Action click, string symbol = null,
		RectTransform parent = null, float height = 34, TMP_Text sideCaption = null)
	{
		var rect = Rect(parent ? parent : panel, "Action", x, y, w, height);
		var template = gui.m_takeAllButton;
		var source = template.targetGraphic as Image;
		var image = rect.gameObject.AddComponent<Image>();
		CopyStyle(source, image);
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
		if (sideCaption)
		{
			// Match the mini buttons' text bounds and scale as well as their font size.
			var copy = UnityEngine.Object.Instantiate(sideCaption, rect, false);
			copy.raycastTarget = false;
			copy.text = "";
			if (!copy.enableAutoSizing)
			{
				copy.fontSizeMax = copy.fontSize;
				copy.fontSizeMin = Mathf.Min(12, copy.fontSize);
				copy.enableAutoSizing = true;
			}
			return button;
		}
		var label = Label(rect, 4, 1, w - 8, height - 2, 18);
		var caption = template.GetComponentInChildren<TMP_Text>(true);
		if (caption)
		{
			label.font = caption.font;
			label.fontSharedMaterial = caption.fontSharedMaterial;
			label.color = caption.color;
		}
		label.text = symbol ?? "";
		return button;
	}

	private static void BuildFrame(InventoryGui instance)
	{
		ButtonRenderer.RestoreWarehouseButtons();
		if (frame) UnityEngine.Object.Destroy(frame.gameObject);
		panel = null;
		gui = instance;
		background = gui.m_player.Find("Bkg") as RectTransform ?? gui.m_player;
		canvas = (RectTransform)gui.m_player.GetComponentInParent<Canvas>().rootCanvas.transform;
		frame = Rect(gui.m_player, "NearbyStorage", 0, 0, Width, HeaderHeight);
		frame.gameObject.SetActive(false);
		var source = background.GetComponent<Image>() ?? gui.m_container.Find("Bkg")?.GetComponent<Image>();
		var image = frame.gameObject.AddComponent<Image>();
		image.raycastTarget = false;
		CopyStyle(source, image);
		title = Label(frame, 16, 7, 176, 32, 21);
		SetTitleLayout(false);
		empty = Label(frame, 194, 7, 376, 32, 17);
	}

	private static void SetTitleLayout(bool centered)
	{
		title.rectTransform.sizeDelta = new Vector2(centered ? Width - 32 : 176, 32);
		title.alignment = centered ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
	}

	private static void ShowFrame(bool hasBoxes)
	{
		if (!VisiblePanel || hasBoxes != IsOpen)
		{
			if (hasBoxes && !panel) BuildPanel();
			if (panel) panel.gameObject.SetActive(hasBoxes);
			empty.gameObject.SetActive(!hasBoxes);
			if (!hasBoxes) frame.sizeDelta = new Vector2(Width, HeaderHeight);
			lastLayout = default;
			frame.gameObject.SetActive(true);
			dirty = true;
		}
		if (!hasBoxes && dirty)
		{
			SetTitleLayout(false);
			title.text = Loc.T("logistics.window.title");
			empty.text = inBase ? Loc.T("logistics.window.noSources") : Loc.T("logistics.window.outside");
			dirty = false;
		}
		if (!hasBoxes) Fit();
	}

	private static void BuildPanel()
	{
		panel = Rect(frame, "Controls", 0, 0, Width, HeaderHeight);
		panel.gameObject.SetActive(false);
		// Keep the target for cross-container drops on the controls, never on the empty heading.
		panel.gameObject.AddComponent<Image>().color = Color.clear;
		query = Label(panel, 194, 7, 306, 32, 17);
		query.alignment = TextAlignmentOptions.MidlineRight;
		clearButton = ActionButton(510, 6, 62, () => FilterBy(""));

		// The upper three positions belong to the existing inventory buttons.
		rail = Rect(panel, "InventoryActions", StorageLayout.ActionsLeft, StorageLayout.ActionMargin,
			StorageLayout.ActionWidth, StorageLayout.ActionsHeight);
		var mini = ButtonRenderer.sortInventoryButton ? ButtonRenderer.sortInventoryButton : gui.m_takeAllButton;
		var sideCaption = mini.transform.Find("Text")?.GetComponent<TMP_Text>();
		Button SideButton(int index, Action click) => ActionButton(0, StorageLayout.ActionTop(index),
			StorageLayout.ActionWidth, click, parent: rail, height: StorageLayout.ActionHeight, sideCaption: sideCaption);
		boxButton = SideButton(3, () => Switch(!byBox));
		searchButton = SideButton(4, Search);
		moreButton = SideButton(5, () =>
		{
			GridSelection.Clear();
			showTools = !showTools;
			dirty = true;
		});

		// Reuse the native slot template and keep the cells square.
		var native = gui.m_playerGrid;
		float pitch = native.m_elementSpace;
		var viewport = Rect(panel, "WarehouseGrid", 12, HeaderHeight, Columns * pitch, Rows * pitch);
		grid = viewport.gameObject.AddComponent<InventoryGrid>();
		// InventoryGrid starts with 4x4 cached dimensions but no instantiated
		// elements. Force the first UpdateGui to build its slots and input handlers.
		grid.m_width = grid.m_height = 0;
		grid.m_gridRoot = Rect(viewport, "Grid", 0, 0, Columns * pitch, Rows * pitch);
		grid.m_elementPrefab = native.m_elementPrefab;
		grid.m_elementSpace = pitch;
		grid.m_uiGroup = gui.m_containerGrid.m_uiGroup;
		grid.m_tooltipAnchor = gui.m_playerGrid.m_tooltipAnchor;
		grid.CanDropDragOntoItem = gui.m_containerGrid.CanDropDragOntoItem;
		grid.m_onSelected = Click;
		grid.m_onRightClick = FindSimilar;
		grid.m_onReleased = gui.OnReleasedItem;
		view = new Inventory("NearbyStorage", null, Columns, Rows);
		// An empty drag inventory prevents vanilla drop, trash or recycling
		// handlers from consuming display copies as if they were real items.
		dragSource = new Inventory("NearbyDrag", null, 1, 1);

		footer = Rect(panel, "Footer", 0, 0, Width, 34);
		prevBox = ActionButton(12, 0, 36, () => Cycle(-1), "‹", footer);
		destination = Label(footer, 50, 0, 320, 34, 18);
		status = Label(footer, 50, 0, 320, 34, 17);
		nextBox = ActionButton(372, 0, 36, () => Cycle(1), "›", footer);
		prevPage = ActionButton(426, 0, 36, () => ChangePage(-1), "‹", footer);
		pageLabel = Label(footer, 463, 0, 72, 34, 18);
		nextPage = ActionButton(536, 0, 36, () => ChangePage(1), "›", footer);

		tools = Rect(panel, "Tools", 12, HeaderHeight, GridWidth, 226);
		summary = Label(tools, 0, 0, GridWidth, 34, 17);
		Button Tool(int column, int row, Action action) =>
			ActionButton(column * 284, 42 + row * 50, 276, action, parent: tools);
		storeButton = Tool(0, 0, () => Submit(LogisticsModule.RequestAll(target.Box, false)));
		takeButton = Tool(1, 0, () => Submit(LogisticsModule.RequestAll(target.Box, true)));
		singleButton = Tool(0, 1, () =>
		{
			bool accepted = LogisticsModule.RequestSort(target.Box);
			Submit(accepted);
			if (accepted) Switch(true);
		});
		renameButton = Tool(0, 2, Rename);
		skipButton = Tool(1, 2, () => { StoragePreferences.Toggle(target.Box); dirty = true; });
		gatherButton = Tool(1, 3, Gather);
		unloadButton = Tool(1, 3, () => Submit(LogisticsModule.RequestUnload(target.Box.Live)));
		sortButton = Tool(1, 1, () => Submit(LogisticsModule.RequestSortAll()));
		tidyButton = Tool(0, 3, () => Submit(LogisticsModule.RequestTidy()));
	}

	private static void Fit()
	{
		var parent = gui.m_player;
		var edge = background.rect;
		var left = parent.InverseTransformPoint(background.TransformPoint(new Vector3(edge.xMin, edge.yMin)));
		var right = parent.InverseTransformPoint(background.TransformPoint(new Vector3(edge.xMax, edge.yMin)));
		float scale = (right.x - left.x) / Width;
		if (scale <= 0) return;
		frame.localScale = Vector3.one * scale;
		frame.localPosition = left - Vector3.up * 6;
		if (!IsOpen) return;

		// Read the fixed hotbar, which stays aligned when the lower rows scroll.
		var native = gui.m_playerGrid.m_elements;
		float Center(int index)
		{
			var cell = (RectTransform)native[index].transform;
			return frame.InverseTransformPoint(cell.TransformPoint(cell.rect.center)).x;
		}
		float bottom = parent.InverseTransformPoint(canvas.TransformPoint(new Vector3(0, canvas.rect.yMin))).y;
		bool measured = native.Count >= Columns && native[0] && native[Columns - 1];
		var layout = new StorageLayout(measured ? Center(0) : 0, measured ? Center(Columns - 1) : 0,
			(left.y - bottom - 12) / scale);
		var geometry = new Vector3(layout.First, layout.Step, layout.Row);
		if (lastLayout == geometry) return;
		lastLayout = geometry;
		frame.sizeDelta = panel.sizeDelta = new Vector2(Width, layout.Height);
		rail.localScale = Vector3.one * layout.ActionsScale;
		footer.anchoredPosition = new Vector2(0, 40 - layout.Height);
		float body = Rows * layout.Row;
		float toolScale = Mathf.Min(1, body / tools.rect.height);
		tools.localScale = Vector3.one * toolScale;
		tools.anchoredPosition = new Vector2((Width - GridWidth * toolScale) / 2, -HeaderHeight);
		var viewport = (RectTransform)grid.transform;
		viewport.sizeDelta = grid.m_gridRoot.sizeDelta = new Vector2(GridWidth, body);
		// Keep hit testing on the same native RectTransforms as the icons.
		float size = layout.Row / grid.m_elementSpace;
		for (int i = 0; i < grid.m_elements.Count; i++)
		{
			var cell = (RectTransform)grid.m_elements[i].transform;
			cell.localScale = Vector3.one * size;
			cell.localPosition = new Vector3(layout.X(i % Columns) - StorageLayout.Inset,
				-(i / Columns + .5f) * layout.Row) - (Vector3)cell.rect.center * size;
		}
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
		tools.gameObject.SetActive(showTools);
		grid.gameObject.SetActive(!showTools);
		if (!showTools)
		{
			grid.UpdateInventory(view, null, null);
			lastLayout = default;
		}
		for (int i = 0; i < grid.m_elements.Count; i++)
			grid.m_elements[i].gameObject.SetActive(!byBox || cells[i].Origin != null);

		SetTitleLayout(search.Length == 0);
		title.text = byBox ? Loc.T("logistics.window.split") : Loc.T("logistics.window.titleCount", Nearby.Count);
		Caption(moreButton, showTools ? Loc.T("logistics.window.back") : Loc.T("logistics.window.more"));
		Caption(boxButton, byBox ? Loc.T("logistics.window.unified") : Loc.T("logistics.window.split"));
		Caption(searchButton, Loc.T("logistics.window.search"));
		query.text = search;
		clearButton.gameObject.SetActive(search.Length > 0);
		Caption(clearButton, Loc.T("logistics.window.clearSearchButton"));
		Caption(renameButton, Loc.T("logistics.window.rename"));
		Caption(skipButton, StoragePreferences.IsSkipped(target.Box) ? Loc.T("logistics.window.unskip") : Loc.T("logistics.window.skip"));
		Caption(sortButton, Loc.T("logistics.window.sortAll"));
		Caption(tidyButton, Loc.T("logistics.window.tidy"));
		Caption(storeButton, Loc.T("logistics.window.storeAll"));
		Caption(takeButton, Loc.T("logistics.window.takeAll"));
		Caption(singleButton, Loc.T("logistics.window.sort"));
		Caption(gatherButton, Loc.T("logistics.window.gather"));
		Caption(unloadButton, Loc.T("logistics.window.unload"));
		UpdateDestination();
		summaryText = totals.Visible ? Loc.T("logistics.window.total", totals.Name, totals.Total, totals.Containers) :
			Loc.T("logistics.window.summary", Nearby.Count, Unified.Count);
		pageLabel.text = $"{page + 1} / {pages}";
		prevPage.gameObject.SetActive(pages > 1 && !showTools);
		nextPage.gameObject.SetActive(pages > 1 && !showTools);
		pageLabel.gameObject.SetActive(pages > 1 && !showTools);
		prevPage.interactable = page > 0;
		nextPage.interactable = page + 1 < pages;
		prevBox.gameObject.SetActive(Nearby.Count > 1);
		nextBox.gameObject.SetActive(Nearby.Count > 1);

		bool cargo = LogisticsModule.CargoEnabled && LogisticsModule.CargoSource(target.Box.Prefab);
		unloadButton.gameObject.SetActive(cargo);
		gatherButton.gameObject.SetActive(!cargo);
		hint = DefaultHint();
	}

	private static void UpdateDestination()
	{
		int boxIndex = Nearby.IndexOf(target);
		string name = Loc.T("logistics.window.boxLabel", boxIndex + 1, Loc.T("logistics.window.sourceDistance", target.Label, target.Distance));
		if (totals.InBox(boxIndex) > 0) name = Loc.T("logistics.window.stack", name, totals.InBox(boxIndex));
		destination.text = Loc.T("logistics.window.destination", name);
	}

	private static string DefaultHint() => !showTools && totals.Visible ? summaryText : "";

	private static string ButtonHint(Vector3 point)
	{
		bool Over(Button button)
		{
			if (!button) return false;
			var rect = (RectTransform)button.transform;
			return button.gameObject.activeInHierarchy && rect.rect.Contains(rect.InverseTransformPoint(point));
		}
		if (Over(searchButton) && search.Length > 0) return Loc.T("logistics.window.filterHint");
		if (Over(ButtonRenderer.quickStackAreaButton)) return Loc.T("logistics.window.depositHint");
		if (!LogisticsModule.Idle(target.Box) &&
			(Over(singleButton) || Over(renameButton) || Over(gatherButton) || Over(unloadButton)))
			return Loc.T("logistics.window.shared");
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
		bool ready = Ready && gui.m_dragItem == null;
		ButtonRenderer.DockWarehouseButtons(rail, ready && !GridSelection.Dragging);
		bool exclusive = !LogisticsAuthority.CoolingDown && LogisticsModule.Idle(target.Box);
		sortButton.interactable = tidyButton.interactable = ready && !LogisticsAuthority.CoolingDown;
		storeButton.interactable = takeButton.interactable = ready && search.Length == 0;
		skipButton.interactable = ready;
		singleButton.interactable = renameButton.interactable = unloadButton.interactable = ready && exclusive;
		gatherButton.interactable = Ready && exclusive && gui.m_dragInventory == dragSource;
		var current = (Vector3)ZInput.pointerPosition;
		var element = hovered;
		if (current != pointer)
		{
			pointer = current;
			var root = grid.m_gridRoot;
			element = !showTools && root.rect.Contains(root.InverseTransformPoint(pointer)) ? grid.GetHoveredElement() : null;
			buttonHint = !element ? ButtonHint(pointer) : null;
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
		// Use the full tools header for long hints and keep the target chest visible below.
		if (showTools) summary.text = buttonHint ?? summaryText;
		bool dragging = gui.m_dragItem != null || GridSelection.Dragging;
		var text = dragging || showTools ? "" : buttonHint ?? hint;
		if (dragging) noticeUntil = 0;
		if (Time.unscaledTime >= noticeUntil && status.text != text) status.text = text;
		destination.enabled = string.IsNullOrEmpty(status.text);
	}
}
