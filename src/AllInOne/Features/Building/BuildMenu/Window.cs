using BepInEx.Configuration;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AllInOne.BuildMenu;

// UI state is attached to the current HUD, so returning to the menu drops references
// to buttons, fonts, and hover targets together with the original build window.
internal sealed class Window : MonoBehaviour
{
	private static ConfigEntry<float> iconSize;
	private static ConfigEntry<Vector2> size, position;
	private static ConfigEntry<bool> draggable;
	private RectTransform bar;
	private Vector2 originalSize, originalPosition;
	private TMP_Text sortLabel;
	private Grip move, resize;
	private readonly Vector3[] corners = new Vector3[4];

	internal static void Initialize()
	{
		iconSize = MenuModule.Display("Icon Size", 64f, Loc.T("Window.Icon_scale"), Loc.T("config.Window.Icon_Size.help"), new AcceptableValueRange<float>(32, 128));
		draggable = MenuModule.Display("Resizable Window", true, Loc.T("Window.Resizable_Window"), Loc.T("config.Window.Resizable_Window.help"));
		size = MenuModule.Display("Window Size Offset", Vector2.zero, Loc.T("Window.Window_Size_Offset"), Loc.T("config.Window.Window_Size_Offset.help"));
		position = MenuModule.Display("Window Position Offset", Vector2.zero, Loc.T("Window.Window_Position_Offset"), Loc.T("config.Window.Window_Position_Offset.help"));
	}

	internal static void AddTab(BuildUi ui, IPieceList list)
	{
		var template = ui.m_tabButtons[0];
		var button = Instantiate(template, ui.m_tabContainer);
		button.gameObject.name = "AllInOne_" + list.DisplayName;
		button.onClick = new Button.ButtonClickedEvent();
		foreach (var key in button.GetComponentsInChildren<UIGamePad>(true))
		{
			key.m_zinputKey = "";
			key.m_keyCode = KeyCode.None;
			if (key.m_hint) key.m_hint.SetActive(false);
		}
		foreach (var label in button.GetComponentsInChildren<TMP_Text>(true)) label.text = list.DisplayName;
		int index = ui.m_pieceLists.Count;
		button.onClick.AddListener(() => ui.SelectPieceList(index));
		ui.m_pieceLists.Add(list);
		ui.m_tabButtons.Add(button);
		ui.m_tabHandler.m_tabs.Add(new TabHandler.Tab { m_button = button });
	}

	internal static void ShowHint(BuildUi ui, string text)
	{
		if (!ui.m_pieceView || !ui.m_searchField) return;
		const string name = "AllInOneEmpty";
		var previous = ui.m_pieceView.Find(name);
		if (string.IsNullOrEmpty(text))
		{
			if (previous) previous.gameObject.SetActive(false);
			return;
		}
		var label = previous ? previous.GetComponent<TMP_Text>() :
			new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
		if (!previous)
		{
			label.transform.SetParent(ui.m_pieceView, false);
			label.font = ui.m_searchField.textComponent.font;
			label.fontSize = 18f;
			label.alignment = TextAlignmentOptions.Center;
			label.color = new Color(.88f, .8f, .67f);
			label.rectTransform.anchorMin = Vector2.zero;
			label.rectTransform.anchorMax = Vector2.one;
			label.rectTransform.offsetMin = new Vector2(32, 0);
			label.rectTransform.offsetMax = new Vector2(-32, 0);
			label.raycastTarget = false;
		}
		label.text = text;
		label.gameObject.SetActive(true);
	}

	// Buttons are pooled. Hide the previous piece's marker on every reassignment.
	internal static void MarkPinned(BuildUiPieceButton button, bool visible)
	{
		const string name = "AllInOne_PinIndicator";
		var marker = button.transform.Find(name);
		if (marker)
		{
			marker.gameObject.SetActive(visible);
			return;
		}
		if (!visible) return;
		var icon = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
		icon.raycastTarget = false;
		icon.color = new Color(1f, 0.75f, 0.15f);
		var rect = icon.rectTransform;
		rect.SetParent(button.transform, false);
		rect.anchorMin = rect.anchorMax = Vector2.zero;
		rect.anchoredPosition = new Vector2(9f, 9f);
		rect.sizeDelta = new Vector2(9f, 9f);
		rect.localRotation = Quaternion.Euler(0f, 0f, 45f);
	}

	internal static void Apply(BuildUi ui)
	{
		if (!ui || !ui.isActiveAndEnabled || !ui.m_searchField || !ui.m_pieceButtonsContainer) return;
		if (!ui.TryGetComponent<Window>(out var layout))
		{
			layout = ui.gameObject.AddComponent<Window>();
			layout.Build(ui);
		}
		if (ui.m_pieceButtonsContainer.TryGetComponent<GridLayoutGroup>(out var grid))
			grid.cellSize = Vector2.one * iconSize.Value;
		if (layout.sortLabel)
			layout.sortLabel.text = MenuModule.SortIndex switch { 1 => Loc.T("Window.Name"), 2 => Loc.T("Window.Materials"), 3 => Loc.T("Window.Frequent"), _ => Loc.T("Window.Order") };
		if (!layout.bar) return;
		layout.move.gameObject.SetActive(draggable.Value);
		layout.resize.gameObject.SetActive(draggable.Value);
		layout.Place(draggable.Value ? size.Value : Vector2.zero, draggable.Value ? position.Value : Vector2.zero);
	}

	private void Build(BuildUi ui)
	{
		var search = ui.m_searchField;
		var sort = CreateControl(search.transform.parent, "AllInOneSort", search.textComponent.font, new Vector2(46, 38), out sortLabel);
		sort.SetSiblingIndex(search.transform.GetSiblingIndex() + 1);
		var space = sort.gameObject.AddComponent<LayoutElement>();
		space.minWidth = space.preferredWidth = 46;
		space.minHeight = space.preferredHeight = 38;
		var button = sort.gameObject.AddComponent<Button>();
		button.targetGraphic = sort.GetComponent<Image>();
		button.onClick.AddListener(MenuModule.Cycle);
		bar = ui.transform.Find("bar") as RectTransform;
		if (!bar) return;
		originalSize = bar.sizeDelta;
		originalPosition = bar.anchoredPosition;
		var tags = ui.m_tagListContainer;
		while (tags && tags.parent is RectTransform parent && parent != bar && tags.anchorMin.x != .5f) tags = parent;
		if (tags && tags.anchorMin.x == .5f && tags.anchorMax.x == .5f)
		{
			tags.anchorMin = new Vector2(0, tags.anchorMin.y);
			tags.anchorMax = new Vector2(0, tags.anchorMax.y);
			tags.anchoredPosition = new Vector2(0, tags.anchoredPosition.y);
			if (search.transform.parent is RectTransform row && row.parent == tags && row.anchorMin.y == .5f)
			{
				row.anchorMin = new Vector2(row.anchorMin.x, 1);
				row.anchorMax = new Vector2(row.anchorMax.x, 1);
				row.pivot = new Vector2(row.pivot.x, 1);
				row.anchoredPosition = new Vector2(row.anchoredPosition.x, 0);
			}
		}
		move = Handle(false, search.textComponent.font);
		resize = Handle(true, search.textComponent.font);
	}

	private Grip Handle(bool scale, TMP_FontAsset font)
	{
		var rect = CreateControl(bar, scale ? "AllInOneResize" : "AllInOneMove", font, new Vector2(44, 26), out var label);
		label.text = scale ? Loc.T("Window.Resize") : Loc.T("Window.Move");
		rect.anchorMin = rect.anchorMax = new Vector2(scale ? 1 : 0, 0);
		rect.pivot = new Vector2(scale ? 1 : 0, 1);
		rect.anchoredPosition = Vector2.zero;
		var grip = rect.gameObject.AddComponent<Grip>();
		grip.Layout = this;
		grip.Scale = scale;
		return grip;
	}

	private static RectTransform CreateControl(Transform parent, string name, TMP_FontAsset font, Vector2 dimensions, out TMP_Text label)
	{
		var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
		rect.SetParent(parent, false);
		rect.sizeDelta = dimensions;
		rect.gameObject.AddComponent<Image>().color = new Color(.15f, .10f, .065f, .95f);
		label = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
		label.transform.SetParent(rect, false);
		label.font = font;
		label.alignment = TextAlignmentOptions.Center;
		label.fontSize = 15;
		label.color = new Color(1f, .82f, .5f);
		label.raycastTarget = false;
		label.rectTransform.anchorMin = Vector2.zero;
		label.rectTransform.anchorMax = Vector2.one;
		label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
		return rect;
	}

	internal void Place(Vector2 extra, Vector2 offset)
	{
		bar.sizeDelta = originalSize + new Vector2(Mathf.Clamp(extra.x, -200, 900), Mathf.Clamp(extra.y, -120, 600));
		var canvas = bar.GetComponentInParent<Canvas>();
		if (!canvas) return;
		var root = (RectTransform)canvas.rootCanvas.transform;
		bar.sizeDelta -= Vector2.Max(Vector2.zero, bar.rect.size - root.rect.size + new Vector2(16, 68));
		var delta = bar.sizeDelta - originalSize;
		bar.anchoredPosition = originalPosition + offset + new Vector2(delta.x, -delta.y) * .5f;
		bar.GetWorldCorners(corners);
		Vector2 low = root.InverseTransformPoint(corners[0]);
		Vector2 high = root.InverseTransformPoint(corners[2]);
		bar.anchoredPosition += Vector2.Max(Vector2.zero, root.rect.min + new Vector2(8, 34) - low)
			+ Vector2.Min(Vector2.zero, root.rect.max - Vector2.one * 8 - high);
	}

	internal void Save()
	{
		var extra = bar.sizeDelta - originalSize;
		var offset = bar.anchoredPosition - originalPosition - new Vector2(extra.x, -extra.y) * .5f;
		size.Value = extra;
		position.Value = offset;
	}

	internal sealed class Grip : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
	{
		internal Window Layout;
		internal bool Scale;
		private Vector2 start, initialSize, initialPosition;
		public void OnBeginDrag(PointerEventData e)
		{
			start = e.position;
			initialSize = Layout.bar.sizeDelta - Layout.originalSize;
			initialPosition = Layout.bar.anchoredPosition - Layout.originalPosition - new Vector2(initialSize.x, -initialSize.y) * .5f;
		}
		public void OnDrag(PointerEventData e)
		{
			var delta = (e.position - start) / GetComponentInParent<Canvas>().rootCanvas.scaleFactor;
			if (Scale) Layout.Place(initialSize + new Vector2(delta.x, -delta.y), initialPosition);
			else Layout.Place(initialSize, initialPosition + delta);
		}
		public void OnEndDrag(PointerEventData e) => Layout.Save();
	}
}
