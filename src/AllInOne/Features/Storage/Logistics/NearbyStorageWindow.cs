using System;
using System.Collections.Generic;
using System.Linq;
using AllInOne.MultiUser.Client;
using BepInEx.Configuration;
using HarmonyLib;
using AllInOne.Storage;
using UnityEngine;
using Item = ItemDrop.ItemData;

namespace AllInOne.Logistics;

internal static partial class NearbyStorageWindow
{
	private const int WindowId = 22126;
	private const float Cell = 54f;
	private const float Header = 30f;
	private const string SearchField = "AllInOne.NearbySearch";
	private const string Section = "Logistics - Nearby Storage";

	private sealed class Entry
	{
		internal readonly Container Box;
		internal readonly string Name;
		internal readonly float Distance;
		internal readonly int Width, Height;
		internal readonly Row[] Rows;
		internal readonly Dictionary<Vector2i, Row> Slots = new();
		internal string Label;
		internal int MatchIndex = -1;
		internal float Top;

		internal Entry(Container box, string name, float distance, Inventory inventory)
		{
			Box = box;
			Label = Name = name;
			Distance = distance;
			Width = Math.Max(1, inventory.GetWidth());
			Height = Math.Max(1, inventory.GetHeight());
			Rows = inventory.GetAllItemsInGridOrder().Where(item => item?.m_shared != null && item.m_stack > 0)
				.Select(item => new Row(this, item)).ToArray();
			foreach (var row in Rows)
			{
				Slots[row.Slot] = row;
				Width = Math.Max(Width, row.Slot.x + 1);
				Height = Math.Max(Height, row.Slot.y + 1);
			}
		}
	}

	// Preserve every physical stack. Never mutate, combine or manufacture an
	// inventory while building the unified view, even when two stacks match.
	private sealed class Row(Entry entry, Item item)
	{
		internal readonly Entry Origin = entry;
		internal readonly Item Item = item;
		internal readonly Vector2i Slot = item.m_gridPos;
		internal readonly string Name = Loc.GameText(item.m_shared.m_name);
		internal readonly string Prefab = item.m_dropPrefab ? item.m_dropPrefab.name : "";
		internal readonly int Count = item.m_stack;
		internal bool Matched;
	}

	private static ConfigEntry<KeyboardShortcut> openKey, cargoKey;
	private static Rect bounds;
	private static Vector2 sourcesScroll, itemsScroll, bagScroll;
	private static bool split, hideBag;
	private static Row selected;
	private static Entry backpack, target;
	private static readonly List<Row> Unified = new();
	private static float groupedHeight, groupedWidth;
	private static string hover;
	private static GUIStyle numberStyle, labelStyle, detailStyle, textStyle;
	private static Player owner;
	private static ZNet session;
	private static readonly List<Entry> Nearby = new();
	private static readonly List<Entry> Matches = new();
	private static StorageTotals totals;
	private static string searchInput = "", search = "", quantity = "";
	private static float nextScan, nextAction;
	private static bool closeRequested, hasIdleChest;
	private static int closedFrame = -1;
	internal static bool IsOpen { get; private set; }

	internal static void Initialize()
	{
		string group = Loc.T("logistics.window.title");
		openKey = Settings.Module(Section, "Open key", new KeyboardShortcut(KeyCode.F9, KeyCode.LeftShift),
			group, Loc.T("logistics.window.openKey"), Loc.T("logistics.window.openKey.help"), local: true);
		cargoKey = Settings.Module(Section, "Unload key", new KeyboardShortcut(KeyCode.F9, KeyCode.LeftAlt),
			group, Loc.T("logistics.window.cargoKey"), Loc.T("logistics.window.cargoKey.help"), local: true);
	}

	internal static void Close()
	{
		if (IsOpen) closedFrame = Time.frameCount;
		IsOpen = false;
		closeRequested = false;
		owner = null;
		session = null;
		selected = null;
		EndGesture();
		editing = null;
		backpack = target = null;
		split = hideBag = false;
		bagScroll = Vector2.zero;
		Unified.Clear();
		Nearby.Clear();
		Matches.Clear();
		totals = null;
		sourcesScroll = itemsScroll = Vector2.zero;
		searchInput = search = quantity = "";
		nextScan = nextAction = 0f;
	}

	internal static void Tick()
	{
		var player = Player.m_localPlayer;
		if (!Settings.Ready || !ZNet.instance || !player || player.IsDead() || player.IsTeleporting())
		{
			if (IsOpen) Close();
			return;
		}
		if (IsOpen && (closeRequested || owner != player || session != ZNet.instance || !LogisticsModule.Enabled))
			Close();
		if (IsOpen && (Input.GetKeyDown(KeyCode.Escape) || ZInput.GetButtonDown("JoyButtonB")))
		{
			if (pressed != null) EndGesture();
			else if (editing) editing = null;
			else Close();
			return;
		}
		if (!Application.isFocused || ConfigActions.ManagerOpen || Menu.IsVisible() ||
			Console.IsVisible() || TextInput.IsVisible() || Chat.instance && Chat.instance.HasFocus())
		{
			EndGesture();
			return;
		}

		if (IsOpen)
		{
			if (openKey.Value.IsDown())
				Close();
			return;
		}

		if (GameplayWindows.AnyOpen || InventoryGui.IsVisible() || BuildCamera.IsActive) return;
		if (LogisticsModule.CargoEnabled && cargoKey.Value.IsDown() && Time.unscaledTime >= nextAction)
		{
			var cargo = HoveredCargo(player);
			if (cargo) Submit(LogisticsModule.RequestUnload(cargo));
			else Notify(Loc.T("logistics.window.noCargo"));
		}
		else if (LogisticsModule.Enabled && openKey.Value.IsDown())
		{
			owner = player;
			session = ZNet.instance;
			IsOpen = true;
			if (bounds.width <= 0f) bounds = new Rect((UiScale.Width - 1040f) / 2f, (UiScale.Height - 680f) / 2f, 1040f, 680f);
		}
	}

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

	internal static void Draw()
	{
		// Closing, cancelling or losing focus can end a gesture in Update, outside
		// OnGUI. Release only the pointer capture originally acquired by this grid.
		if (releasePointer)
		{
			if (GUIUtility.hotControl == pointerControl) GUIUtility.hotControl = 0;
			releasePointer = false;
		}
		if (!IsOpen || !owner || ConfigActions.ManagerOpen) return;
		// Even a very large UI scale must leave the quantity and transfer controls on screen.
		float fit = Mathf.Min(1f, Mathf.Min(UiScale.Width / 860f, UiScale.Height / 550f));
		if (fit <= 0) return;
		if (Event.current.type == EventType.Layout)
		{
			UpdateView();
			float width = UiScale.Width / fit, height = UiScale.Height / fit;
			bounds.width = Mathf.Min(1040f, width - 20f);
			bounds.height = Mathf.Min(680f, height - 20f);
			bounds.x = Mathf.Clamp(bounds.x, 10f, Mathf.Max(10f, width - bounds.width - 10f));
			bounds.y = Mathf.Clamp(bounds.y, 10f, Mathf.Max(10f, height - bounds.height - 10f));
		}
		if (backpack == null) return;
		GameplayWindows.EnsureStyles();
		if (labelStyle == null || labelStyle.font != GameplayWindows.LabelStyle.font)
		{
			labelStyle = new GUIStyle(GameplayWindows.LabelStyle) { alignment = TextAnchor.MiddleLeft, wordWrap = false, richText = false };
			detailStyle = new GUIStyle(GameplayWindows.DescStyle) { alignment = TextAnchor.MiddleLeft, wordWrap = false, richText = false };
			numberStyle = new GUIStyle(labelStyle) { alignment = TextAnchor.LowerRight, fontStyle = FontStyle.Bold };
			textStyle = new GUIStyle(GUI.skin.textField) { font = labelStyle.font, fontSize = 13, alignment = TextAnchor.MiddleLeft };
		}
		var matrix = GUI.matrix;
		try
		{
			if (fit < 1) GUI.matrix = matrix * Matrix4x4.Scale(new Vector3(fit, fit, 1));
			bounds = GUI.Window(WindowId, bounds, DrawContents, Loc.T("logistics.window.title"), GameplayWindows.WindowStyle);
		}
		finally { GUI.matrix = matrix; }
	}

	private static void UpdateView()
	{
		// Keep the exact source and target snapshots stable during a pointer gesture.
		// Both inventories are revalidated immediately before submitting a drop.
		if (pressed != null) return;
		string term = searchInput.Trim();
		bool filterChanged = search != term;
		if (filterChanged)
		{
			search = term;
			sourcesScroll = itemsScroll = Vector2.zero;
		}
		bool refresh = backpack == null || Time.unscaledTime >= nextScan;
		if (refresh)
		{
			nextScan = Time.unscaledTime + .4f;
			backpack = new Entry(null, Loc.T("logistics.window.inventory"), 0, owner.GetInventory());
			Nearby.Clear();
			foreach (var box in ContainerScanner.GetNearbyWithOpen(owner.transform.position, LogisticsModule.Range))
			{
				if (!LogisticsModule.Access(box, owner)) continue;
				if (!box.m_nview.IsOwner()) box.Load();
				string name = LogisticsModule.Label(box.m_nview.GetZDO());
				if (string.IsNullOrWhiteSpace(name)) name = box.m_nview.GetZDO().GetString(SaveKeys.LegacyStorageLabel);
				if (string.IsNullOrWhiteSpace(name)) name = Loc.GameText(box.m_name);
				Nearby.Add(new Entry(box, name.Replace('\r', ' ').Replace('\n', ' '),
					Vector3.Distance(owner.transform.position, box.transform.position), box.GetInventory()));
			}
			Nearby.Sort((a, b) => a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance) :
				a.Box.GetInstanceID().CompareTo(b.Box.GetInstanceID()));
			hasIdleChest = Nearby.Any(entry => Stationary(entry.Box));
			if (target != null) target = Nearby.Find(entry => entry.Box == target.Box);
			if (selected != null)
			{
				// Never transfer a different stack that moved into a previously selected slot.
				var origin = selected.Origin.Box is null ? backpack : Nearby.Find(entry => entry.Box == selected.Origin.Box);
				if (origin == null || !origin.Slots.TryGetValue(selected.Slot, out var current) ||
					!ReferenceEquals(current.Item, selected.Item) || current.Count != selected.Count)
					Select(null);
				else selected = current;
			}
		}
		if (!refresh && !filterChanged) return;
		Matches.Clear();
		Unified.Clear();
		groupedHeight = groupedWidth = 0;
		totals = new StorageTotals();
		for (int i = 0; i < Nearby.Count; i++)
		{
			var entry = Nearby[i];
			entry.Label = Loc.T("logistics.window.boxLabel", i + 1, Loc.T("logistics.window.sourceDistance", entry.Name, entry.Distance));
			entry.MatchIndex = -1;
			bool matchName = MatchesSearch(entry.Name);
			int first = Unified.Count;
			foreach (var row in entry.Rows)
			{
				bool itemMatch = search.Length != 0 && (MatchesSearch(row.Name) || MatchesSearch(row.Prefab));
				row.Matched = matchName || itemMatch;
				if (row.Matched) Unified.Add(row);
				if (itemMatch) totals.Add(search, Matches.Count, row.Name, row.Prefab, row.Count);
			}
			if (!matchName && Unified.Count == first) continue;
			entry.MatchIndex = Matches.Count;
			entry.Top = groupedHeight;
			groupedHeight += Header + entry.Height * Cell + 8;
			groupedWidth = Math.Max(groupedWidth, entry.Width * Cell);
			Matches.Add(entry);
		}
		if (selected != null && selected.Origin != backpack && !selected.Matched) Select(null);
		// LINQ's stable sort keeps equally named stacks in box distance / slot order.
		var ordered = Unified.OrderBy(row => row.Name, StringComparer.OrdinalIgnoreCase).ThenBy(row => row.Prefab).ToArray();
		Unified.Clear();
		Unified.AddRange(ordered);
	}

	private static bool MatchesSearch(string text) => text.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
	private static bool ReadyForAction => Time.unscaledTime >= nextAction && !ChestTransfers.Busy &&
		!StorageTransfers.WaitingForOwner && LogisticsModule.Enabled;

	private static bool Idle(Container box) => box && box.m_nview && box.m_nview.IsValid() && LogisticsModule.Idle(box);
	private static bool Stationary(Container box) => Idle(box) && !LogisticsModule.CargoSource(box) &&
		!StoragePreferences.IsSkipped(box);

	private static bool Button(Rect rect, string title, bool enabled = true, string hint = null, bool active = false)
	{
		var previous = GUI.enabled;
		var background = GUI.backgroundColor;
		if (active) GUI.backgroundColor = new Color(1f, .69f, .26f);
		GUI.enabled = previous && enabled;
		bool pressed = GUI.Button(rect, title, GameplayWindows.ButtonStyle);
		GUI.enabled = previous;
		GUI.backgroundColor = background;
		if (hint != null && rect.Contains(Event.current.mousePosition)) hover = hint;
		return pressed;
	}

	private static void DrawContents(int id)
	{
		hover = null;
		BeginGestureFrame();
		float width = bounds.width - 28f;
		float side = Mathf.Min(336f, width * .35f);
		float gridX = 14 + side + 12;
		float gridWidth = width - side - 12;
		float gridHeight = Mathf.Max(72f, bounds.height - 278f);
		DrawToolbar(width);
		var bagHeight = hideBag ? 0f : Mathf.Min(gridHeight * .53f, 26 + backpack.Height * 39f);
		if (!hideBag) DrawBag(new Rect(14, 116, side, bagHeight));
		DrawTargets(new Rect(14, 116 + bagHeight, side, gridHeight - bagHeight));
		DrawWarehouse(new Rect(gridX, 116, gridWidth, gridHeight));
		HandleRelease();
		DrawTargetActions(width, 124 + gridHeight);
		DrawSelection(width, 185 + gridHeight);
		GUI.Label(new Rect(14, bounds.height - 30, width, 22), hover ?? Loc.T("logistics.window.selectHint"), detailStyle);
		if (dragging && Event.current.type == EventType.Repaint)
			DrawIcon(new Rect(pointer.x + 6, pointer.y + 6, 48, 48), pressed, dragAmount);
		GUI.DragWindow(new Rect(0, 0, bounds.width, 22));
	}

	private static void DrawToolbar(float width)
	{
		var key = Event.current;
		if (key.type == EventType.KeyDown && key.keyCode == KeyCode.F && GUI.GetNameOfFocusedControl().Length == 0)
		{
			GUI.FocusControl(SearchField);
			key.Use();
		}
		float tab = Mathf.Min(126f, width * .145f);
		bool unifiedPressed = Button(new Rect(14, 26, tab, 28), Loc.T("logistics.window.unified"), active: !split);
		bool splitPressed = Button(new Rect(18 + tab, 26, tab, 28), Loc.T("logistics.window.split"), active: split);
		if (unifiedPressed && split || splitPressed && !split)
		{
			split = !split;
			itemsScroll = Vector2.zero;
		}
		if (Button(new Rect(22 + tab * 2, 26, tab, 28), hideBag ? Loc.T("logistics.window.showBag") : Loc.T("logistics.window.hideBag")))
			hideBag = !hideBag;
		float searchX = 30 + tab * 3;
		GUI.SetNextControlName(SearchField);
		var field = new Rect(searchX, 26, width - searchX - 125, 28);
		searchInput = GUI.TextField(field, searchInput, 80, textStyle);
		if (searchInput.Length == 0 && GUI.GetNameOfFocusedControl() != SearchField)
			GUI.Label(new Rect(field.x + 6, field.y, field.width - 7, field.height), Loc.T("logistics.window.search"), detailStyle);
		if (Button(new Rect(width - 106, 26, 56, 28), Loc.T("logistics.window.clearSearchButton"), searchInput.Length != 0))
			searchInput = "";
		if (Button(new Rect(width - 46, 26, 60, 28), Loc.T("close_2"))) closeRequested = true;

		var gui = InventoryGui.instance;
		bool ready = ReadyForAction && gui && gui.m_container && !gui.m_currentContainer &&
			!InventoryGui.IsVisible() && !KeybindChecker.InputBlocked();
		bool area = ready && CompatibilitySupport.AllowAreaStackingRestocking();
		float deposit = StorageSettings.QuickStackConfig.QuickStackToNearbyRange.Value;
		float restock = StorageSettings.RestockConfig.RestockFromNearbyRange.Value;
		float w = (width + 4) / 5;
		Rect At(int i) => new(14 + w * i, 59, w - 4, 28);
		if (Button(At(0), Loc.T("logistics.window.quickStack", deposit), area && deposit > 0))
		{
			StorageTransfers.DoQuickStack(owner);
			Submit(true);
		}
		if (Button(At(1), Loc.T("logistics.window.restock", restock), area && restock > 0))
		{
			StorageTransfers.DoRestock(owner);
			Submit(true);
		}
		if (Button(At(2), Loc.T("logistics.window.sortBag"), ready))
		{
			SortModule.DoSort(owner);
			Submit(true);
		}
		if (Button(At(3), Loc.T("logistics.window.sortAll"), ReadyForAction && hasIdleChest))
			Submit(LogisticsModule.RequestSortAll());
		if (Button(At(4), Loc.T("logistics.window.tidy"), ReadyForAction && hasIdleChest,
			Loc.T("logistics.window.tidyHint", LogisticsModule.MaxWarehouse)))
			Submit(LogisticsModule.RequestTidy());
		GUI.Label(new Rect(14, 89, width * .5f, 24), totals.Visible ?
			Loc.T("logistics.window.total", totals.Name, totals.Total, totals.Containers) :
			Loc.T("logistics.window.summary", Matches.Count, Unified.Count), labelStyle);
		if (search.Length != 0)
			GUI.Label(new Rect(14 + width * .5f, 89, width * .5f, 24), Loc.T("logistics.window.filterHint"), detailStyle);
	}

	private static void DrawBag(Rect view)
	{
		GUI.Label(new Rect(view.x, view.y, view.width, 24), SlotLock.Enabled ?
			Loc.T("logistics.window.lockHint", backpack.Name) : backpack.Name, labelStyle);
		view.yMin += 25;
		float size = Mathf.Clamp((view.width - 20) / backpack.Width, 34f, 48f);
		bool over = view.Contains(Event.current.mousePosition);
		var content = new Rect(0, 0, size * backpack.Width, size * backpack.Height);
		ScrollDuringDrag(view, content, ref bagScroll);
		bagScroll = GUI.BeginScrollView(view, bagScroll, content);
		DrawPhysicalGrid(backpack, 0, size, bagScroll.y, view.height, over);
		GUI.EndScrollView();
	}

	private static void DrawTargets(Rect view)
	{
		GUI.Label(new Rect(view.x, view.y, view.width, 24), Loc.T("logistics.window.targetHint"), labelStyle);
		view.yMin += 25;
		float width = view.width - 20;
		sourcesScroll = GUI.BeginScrollView(view, sourcesScroll, new Rect(0, 0, width, Header * Nearby.Count));
		int first = Mathf.Max(0, Mathf.FloorToInt(sourcesScroll.y / Header));
		int end = Mathf.Min(Nearby.Count, first + Mathf.CeilToInt(view.height / Header) + 1);
		// Keep empty and nonmatching boxes selectable as destinations during a search.
		for (int i = first; i < end; i++)
		{
			var entry = Nearby[i];
			if (Button(new Rect(0, i * Header, width, Header - 3), BoxLabel(entry), active: target == entry))
				target = entry;
		}
		GUI.EndScrollView();
	}

	private static string BoxLabel(Entry entry)
	{
		long count = entry.MatchIndex >= 0 ? totals.InBox(entry.MatchIndex) : 0;
		var label = count > 0 ? Loc.T("logistics.window.stack", entry.Label, count) : entry.Label;
		if (entry.Box && StoragePreferences.IsSkipped(entry.Box)) label = Loc.T("logistics.window.skipped", label);
		return target == entry ? Loc.T("logistics.window.markedDestination", label) : label;
	}

	private static void DrawWarehouse(Rect view)
	{
		if (Matches.Count == 0 || !split && Unified.Count == 0)
		{
			GUI.Label(view, Matches.Count == 0 ? Loc.T("logistics.window.noSources") : Loc.T("logistics.window.noItems"), labelStyle);
			return;
		}
		float width = view.width - 20;
		int columns = Mathf.Max(1, Mathf.FloorToInt(width / Cell));
		var content = split ? new Rect(0, 0, Mathf.Max(width, groupedWidth), groupedHeight) :
			new Rect(0, 0, width, Cell * Mathf.CeilToInt(Unified.Count / (float)columns));
		bool over = view.Contains(Event.current.mousePosition);
		ScrollDuringDrag(view, content, ref itemsScroll);
		itemsScroll = GUI.BeginScrollView(view, itemsScroll, content);
		float top = itemsScroll.y;
		if (!split)
		{
			// Build controls for the visible rows only. There is no box or stack limit.
			int first = Mathf.Max(0, Mathf.FloorToInt(top / Cell)) * columns;
			int end = Mathf.Min(Unified.Count, first + (Mathf.CeilToInt(view.height / Cell) + 1) * columns);
			for (int i = first; i < end; i++)
				DrawCell(new Rect(i % columns * Cell, i / columns * Cell, Cell - 3, Cell - 3), Unified[i], over);
		}
		else
		{
			foreach (var entry in Matches)
			{
				if (entry.Top > top + view.height) break;
				if (entry.Top + Header + entry.Height * Cell <= top) continue;
				if (Button(new Rect(0, entry.Top, width, Header - 3), BoxLabel(entry), active: target == entry))
					target = entry;
				DrawPhysicalGrid(entry, entry.Top + Header, Cell, top, view.height, over);
			}
		}
		GUI.EndScrollView();
	}

	private static void DrawPhysicalGrid(Entry entry, float y, float size, float top, float height, bool over)
	{
		int start = Mathf.Max(0, Mathf.FloorToInt((top - y) / size));
		int end = Mathf.Min(entry.Height, Mathf.CeilToInt((top + height - y) / size));
		for (int j = start; j < end; j++)
		for (int i = 0; i < entry.Width; i++)
		{
			var rect = new Rect(i * size, y + j * size, size - 3, size - 3);
			var slot = new Vector2i(i, j);
			var ev = Event.current;
			if (entry == backpack && SlotLock.Enabled && over && rect.Contains(ev.mousePosition) &&
				ev.type == EventType.MouseDown && ev.button == 0 && ev.alt && ReadyForAction)
			{
				EndGesture();
				SlotLock.Toggle(slot);
				ev.Use();
			}
			if (entry.Slots.TryGetValue(slot, out var row)) DrawCell(rect, row, over);
			else
			{
				GUI.Box(rect, GUIContent.none);
				if (dragging && over && rect.Contains(ev.mousePosition)) MarkDrop(rect, entry, slot);
			}
			if (entry == backpack && SlotLock.IsLocked(slot) && ev.type == EventType.Repaint)
			{
				var color = GUI.color;
				GUI.color = new Color(.95f, .35f, .30f);
				GUI.DrawTexture(new Rect(rect.x + 2, rect.y + 2, rect.width - 4, 3), Texture2D.whiteTexture);
				GUI.color = color;
			}
		}
	}

	private static void DrawCell(Rect rect, Row row, bool insideView)
	{
		bool bag = row.Origin == backpack;
		bool locked = bag && Protected(row);
		var ev = Event.current;
		var color = GUI.color;
		if (!bag && !row.Matched) GUI.color = new Color(1f, 1f, 1f, .32f);
		bool over = insideView && rect.Contains(ev.mousePosition);
		if (over)
		{
			hover = Describe(row);
			if (ev.type == EventType.MouseDown && ev.button == 0 && GUIUtility.hotControl == 0)
				Press(row);
			if (ev.type == EventType.MouseDown && ev.button == 1 && pressed == null)
			{
				Select(row);
				searchInput = string.IsNullOrEmpty(row.Prefab) ? row.Name : row.Prefab;
				ev.Use();
			}
		}
		var bg = GUI.backgroundColor;
		if (selected == row || pressed == row) GUI.backgroundColor = new Color(1f, .68f, .23f);
		else if (locked) GUI.backgroundColor = new Color(.58f, .64f, .72f);
		GUI.Box(rect, GUIContent.none, GameplayWindows.ButtonStyle);
		GUI.backgroundColor = bg;
		if (ev.type == EventType.Repaint) DrawIcon(rect, row, row.Count);
		if (over && pressed != null) MarkDrop(rect, row.Origin, row.Slot);
		GUI.color = color;
	}

	private static void DrawIcon(Rect rect, Row row, int amount)
	{
		var color = GUI.color;
		var icons = row.Item.m_shared.m_icons;
		var icon = icons != null && row.Item.m_variant >= 0 && row.Item.m_variant < icons.Length ? row.Item.GetIcon() : null;
		if (icon && icon.texture)
		{
			var uv = icon.textureRect;
			var image = icon.texture;
			GUI.DrawTextureWithTexCoords(new Rect(rect.x + 4, rect.y + 2, rect.width - 8, rect.height - 8), image,
				new Rect(uv.x / image.width, uv.y / image.height, uv.width / image.width, uv.height / image.height));
		}
		else GUI.Label(rect, row.Name, detailStyle);
		string count = amount.ToString();
		GUI.color = Color.black;
		GUI.Label(new Rect(rect.x + 1, rect.y + 1, rect.width, rect.height), count, numberStyle);
		GUI.color = selected == row ? new Color(1f, .84f, .36f) : color;
		GUI.Label(rect, count, numberStyle);
		GUI.color = color;
	}

	private static void DrawTargetActions(float width, float y)
	{
		var box = target?.Box;
		bool cargo = LogisticsModule.CargoEnabled && LogisticsModule.CargoSource(box);
		bool available = box && ReadyForAction;
		bool all = available && search.Length == 0 && searchInput.Trim().Length == 0;
		DrawBoxSettings(width, y, box);
		if (box && (!Idle(box) || search.Length != 0) && hover == null)
			hover = !Idle(box) ? Loc.T("logistics.window.shared") : Loc.T("logistics.window.clearSearch");
		float w = (width + 4) / (cargo ? 4 : 3);
		Rect At(int i) => new(14 + i * w, y + 25, w - 4, 27);
		if (Button(At(0), Loc.T("logistics.window.storeAll"), all))
			Submit(LogisticsModule.RequestAll(box, take: false));
		if (Button(At(1), Loc.T("logistics.window.takeAll"), all))
			Submit(LogisticsModule.RequestAll(box, take: true));
		if (Button(At(2), Loc.T("logistics.window.sort"), available && Idle(box)))
			Submit(LogisticsModule.RequestSort(box));
		if (cargo && Button(At(3), Loc.T("logistics.window.unload"), available && LogisticsModule.CanUnload(box, owner)))
			Submit(LogisticsModule.RequestUnload(box));
	}

	private static void DrawSelection(float width, float y)
	{
		var source = selected?.Origin.Box;
		var destination = target?.Box;
		bool bag = selected?.Origin == backpack;
		bool ready = ReadyForAction && selected != null && !selected.Item.m_shared.m_questItem;
		GUI.Label(new Rect(14, y, width, 24), selected != null ? Describe(selected) : Loc.T("logistics.window.dragHint"), labelStyle);
		float label = Mathf.Min(195f, width * .28f);
		GUI.Label(new Rect(14, y + 25, label, 28), Loc.T("logistics.window.quantity"), detailStyle);
		quantity = GUI.TextField(new Rect(14 + label, y + 25, 60, 28), quantity, 5, textStyle);
		float w = (width - label - 66) / 3;
		Rect At(int i) => new(84 + label + i * w, y + 25, w - 4, 28);
		if (Button(At(0), Loc.T("logistics.window.take"), ready && source)) Move(true);
		bool canMove = ready && destination && (bag ? !Protected(selected) :
			source != destination && Idle(source) && Idle(destination));
		if (Button(At(1), bag ? Loc.T("logistics.window.store") : Loc.T("logistics.window.move"), canMove))
			Move(false);
		if (Button(At(2), Loc.T("logistics.window.gather"), ready && Stationary(source) && Stationary(destination),
			Loc.T("logistics.window.gatherHint", LogisticsModule.MaxWarehouse)) && Current(selected))
			Submit(LogisticsModule.RequestGather(destination, source, selected.Slot));
	}

	private static string Describe(Row row)
	{
		string name = row.Item.m_quality > 1 ? Loc.T("logistics.window.quality", row.Name, row.Item.m_quality) : row.Name;
		var description = Loc.T("logistics.window.stackOrigin", Loc.T("logistics.window.stack", name, row.Count),
			row.Origin.Label, row.Slot.y + 1, row.Slot.x + 1);
		return row.Origin == backpack && Protected(row) ? Loc.T("logistics.window.protected", description) : description;
	}

	private static bool Protected(Row row) => LogisticsModule.ProtectedSlot(owner, owner.GetInventory(), row.Slot, row.Item);

	private static void Select(Row row)
	{
		selected = row;
		quantity = "";
	}

	private static bool Current(Row row)
	{
		var box = row.Origin.Box;
		var inventory = row.Origin == backpack ? owner.GetInventory() : box ? box.GetInventory() : null;
		var item = inventory?.GetItemAt(row.Slot.x, row.Slot.y);
		if (ReferenceEquals(item, row.Item) && item.m_stack == row.Count) return true;
		nextScan = 0;
		Select(null);
		Notify(Loc.T("logistics.window.changed"));
		return false;
	}

	private static void Move(bool take)
	{
		var row = selected;
		if (!ReadyForAction || row == null || !Current(row) || row.Origin == backpack && Protected(row)) return;
		int amount = row.Count;
		if (!string.IsNullOrWhiteSpace(quantity) && (!int.TryParse(quantity, out amount) || amount <= 0 || amount > row.Count))
		{
			Notify(Loc.T("logistics.window.invalidQuantity", row.Count));
			return;
		}
		var source = row.Origin.Box;
		var destination = target?.Box;
		bool queued = take ? LogisticsModule.RequestTake(source, row.Slot, amount) :
			row.Origin == backpack ? LogisticsModule.RequestStore(destination, row.Slot, amount) :
			LogisticsModule.RequestMove(source, row.Slot, destination, amount);
		Submit(queued);
	}

	private static void Submit(bool accepted)
	{
		nextAction = Time.unscaledTime + .25f;
		nextScan = 0f;
		if (!accepted) Notify(Loc.T("logistics.window.rejected"));
	}

	private static void Notify(string text)
	{
		if (Player.m_localPlayer)
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, text);
	}

	[HarmonyPatch(typeof(Menu), nameof(Menu.Show))]
	private static class KeepMenuClosed
	{
		private static bool Prefix() => !IsOpen && closedFrame != Time.frameCount;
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
