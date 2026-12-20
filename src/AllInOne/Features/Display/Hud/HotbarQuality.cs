using TMPro;
using UnityEngine;

namespace AllInOne.Display;

// Lifetime and refresh are shared with the existing per-cell HUD decorations.
internal struct HotbarQuality
{
	private const string LabelName = "AllInOne_Quality";
	private TMP_Text label, binding;
	private RectTransform slot;
	private (int level, int revision, Vector2 size, float keyWidth, float keyHeight, bool mead) last;

	internal void Update(GameObject cell, ItemDrop.ItemData item, bool mead)
	{
		if (!ItemIcon.ShowHotbarQuality(item))
		{
			Hide();
			return;
		}
		if (!label && !Create(cell)) return;
		var size = slot.rect.size;
		// Reserve a digit even when the use-on-target shortcut temporarily hides it.
		float reserved = Mathf.Max(14f, binding.preferredWidth + binding.margin.x);
		if (binding.horizontalAlignment != HorizontalAlignmentOptions.Left && !string.IsNullOrEmpty(binding.text))
			reserved = Mathf.Max(reserved, binding.rectTransform.rect.width);
		float keyHeight = binding.preferredHeight + binding.margin.y;
		var state = (item.m_quality, ItemIcon.Symbols.Revision, size, reserved, keyHeight, mead);
		if (state == last) return;

		var area = new QualityArea(size.x, size.y, reserved, keyHeight, mead);
		if (!label.gameObject.activeSelf) label.gameObject.SetActive(true);
		ItemIcon.UpdateItemQuality(label, item.m_quality);
		float scale = area.Scale(label.preferredWidth, label.preferredHeight);
		if (scale < .75f && item.m_quality > 1 && ItemIcon.Symbols.Stars(item.m_quality) != null)
		{
			ItemIcon.UpdateItemQuality(label, item.m_quality, compact: true);
			scale = area.Scale(label.preferredWidth, label.preferredHeight);
		}
		var rect = label.rectTransform;
		rect.anchoredPosition = new Vector2(area.Right - size.x, -area.Top);
		rect.sizeDelta = new Vector2(label.preferredWidth, label.preferredHeight);
		rect.localScale = Vector3.one * scale;
		last = state;
	}

	private bool Create(GameObject cell)
	{
		slot = cell.transform as RectTransform;
		binding = cell.transform.Find("binding")?.GetComponent<TMP_Text>();
		if (!slot || !binding) return false;
		label = slot.Find(LabelName)?.GetComponent<TMP_Text>();
		if (!label)
		{
			// Use the prefab so the backpack need never have been opened.
			var gui = InventoryGui.instance;
			if (!gui || !gui.m_playerGrid || !gui.m_playerGrid.m_elementPrefab) return false;
			var template = gui.m_playerGrid.m_elementPrefab.GetComponent<InventoryElement>();
			if (!template || !template.m_quality) return false;
			label = Object.Instantiate(template.m_quality, slot, false);
			label.name = LabelName;
		}
		label.raycastTarget = false;
		label.enabled = true;
		label.enableAutoSizing = false;
		label.margin = Vector4.zero;
		label.alignment = TextAlignmentOptions.TopRight;
		var rect = label.rectTransform;
		rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
		last = default;
		return true;
	}

	internal void Hide()
	{
		if (last.level == 0) return;
		if (label) label.gameObject.SetActive(false);
		last = default;
	}

	internal void Dispose()
	{
		if (label) Object.Destroy(label.gameObject);
		this = default;
	}
}
