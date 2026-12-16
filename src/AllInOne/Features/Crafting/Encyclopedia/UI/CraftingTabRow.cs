using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VNEI.UI;

// Only the buttons on the crafting tab strip participate. Keep the original
// dimensions so repeated refreshes never use last frame's compressed widths.
internal sealed class CraftingTabRow
{
	private sealed class Tab
	{
		internal readonly Button Button;
		internal readonly RectTransform Rect;
		private readonly float offset, size;
		private readonly TMP_Text title;
		private readonly bool autoSize, matchCraft;
		private readonly float fontSize, minSize, maxSize;

		internal Tab(Button button, bool matchCraft = false)
		{
			this.matchCraft = matchCraft;
			Button = button;
			Rect = (RectTransform)button.transform;
			offset = Rect.anchoredPosition.x;
			size = Rect.sizeDelta.x;
			title = button.GetComponentInChildren<TMP_Text>(true);
			if (!title) return;
			autoSize = title.enableAutoSizing;
			fontSize = title.fontSize;
			minSize = title.fontSizeMin;
			maxSize = title.fontSizeMax;
		}

		internal float Width => (Rect.rect.width - Rect.sizeDelta.x + size) * Rect.localScale.x;
		internal float TitleWidth => title ? (title.preferredWidth + 8) * Rect.localScale.x : 0;
		internal float Left => Rect.localPosition.x - Rect.anchoredPosition.x + offset - Width * Rect.pivot.x;

		internal void Place(float left, float ratio)
		{
			float width = Width * ratio;
			if (!Mathf.Approximately(Rect.rect.width * Rect.localScale.x, width))
				Rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width / Rect.localScale.x);
			var position = Rect.localPosition;
			float x = left + width * Rect.pivot.x;
			if (!Mathf.Approximately(position.x, x)) Rect.localPosition = new Vector3(x, position.y, position.z);
			FitTitle(ratio < 1);
		}

		private void FitTitle(bool compact)
		{
			if (matchCraft || !title || autoSize || title.enableAutoSizing == compact) return;
			title.fontSizeMin = compact ? Mathf.Min(10, fontSize) : minSize;
			title.fontSizeMax = compact ? fontSize : maxSize;
			title.enableAutoSizing = compact;
			if (!compact) title.fontSize = fontSize;
		}

		internal void Restore()
		{
			if (!Rect) return;
			var delta = Rect.sizeDelta;
			if (!Mathf.Approximately(delta.x, size)) Rect.sizeDelta = new Vector2(size, delta.y);
			var position = Rect.anchoredPosition;
			if (!Mathf.Approximately(position.x, offset)) Rect.anchoredPosition = new Vector2(offset, position.y);
			FitTitle(false);
		}
	}

	private readonly List<Tab> tabs = new();
	private RectTransform canvas;
	private Transform parent;
	private int childCount;

	internal void Clear()
	{
		foreach (var tab in tabs)
		{
			tab.Restore();
			if (tab.Button) tab.Button.onClick.RemoveListener(MainVneiHandler.Instance.SetTabInactive);
		}
		tabs.Clear();
		parent = canvas = null;
	}

	private void Collect(InventoryGui gui, Button encyclopedia)
	{
		Clear();
		parent = encyclopedia.transform.parent;
		childCount = parent.childCount;
		var host = parent.GetComponentInParent<Canvas>(true);
		if (!host) return;
		canvas = (RectTransform)host.rootCanvas.transform;
		var craft = (RectTransform)gui.m_tabCraft.transform;
		float tolerance = Mathf.Max(2f, craft.rect.height * .5f);
		foreach (Transform child in parent)
		{
			if (child == encyclopedia.transform || !child.TryGetComponent(out Button button)) continue;
			if (button != gui.m_tabCraft && button != gui.m_tabUpgrade && child.name != "RECLAIM" &&
				Mathf.Abs(child.localPosition.y - craft.localPosition.y) > tolerance) continue;
			tabs.Add(new Tab(button));
			button.onClick.AddListener(MainVneiHandler.Instance.SetTabInactive);
		}
		tabs.Sort((a, b) => a.Left.CompareTo(b.Left));
		tabs.Add(new Tab(encyclopedia, matchCraft: true));
	}

	internal void Fit(InventoryGui gui, Button encyclopedia)
	{
		if (!parent || parent != encyclopedia.transform.parent || childCount != parent.childCount || !canvas)
			Collect(gui, encyclopedia);
		if (!canvas || !gui.m_crafting) return;
		var panel = gui.m_crafting;
		// The canvas, tab strip and crafting panel may have different pivots and scales.
		float Edge(RectTransform rect, float x) => parent.InverseTransformPoint(rect.TransformPoint(new Vector3(x, 0))).x;
		float left = Mathf.Max(Edge(panel, panel.rect.xMin), Edge(canvas, canvas.rect.xMin));
		float right = Mathf.Min(Edge(panel, panel.rect.xMax), Edge(canvas, canvas.rect.xMax));
		if (right <= left) return;

		float width = 0;
		int count = 0;
		foreach (var tab in tabs)
		{
			if (!tab.Button) { childCount = -1; return; }
			if (!tab.Button.gameObject.activeSelf || tab.Width <= 0) { tab.Restore(); continue; }
			width += tab.Width;
			count++;
		}
		var book = tabs[tabs.Count - 1];
		var (x, ratio, gap, bookRatio) = PanelLayout.CraftingTabs(left, right, tabs[0].Left, width, count,
			encyclopedia.gameObject.activeSelf ? book.Width : 0, book.TitleWidth);
		if (ratio <= 0) return;
		foreach (var tab in tabs)
		{
			if (!tab.Button.gameObject.activeSelf || tab.Width <= 0) continue;
			float scale = tab == book ? bookRatio : ratio;
			tab.Place(x, scale);
			x += tab.Width * scale + gap;
		}
	}
}
