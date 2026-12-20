using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne;

// Each marker owns only the images currently in use. Resolve overlapping
// slot and item preferences before touching Unity's canvas.
internal sealed class SlotOverlay(string name, bool background = false, bool corner = false)
{
	private readonly Dictionary<InventoryElement, Color> requested = new();
	private readonly Dictionary<InventoryElement, Image> visible = new();
	private readonly List<InventoryElement> hidden = new();

	internal void Mark(InventoryElement cell, Color color)
	{
		if (cell) requested[cell] = color;
	}

	internal void Apply(Sprite sprite = null)
	{
		foreach (var pair in visible)
		{
			if (requested.ContainsKey(pair.Key)) continue;
			if (pair.Value) pair.Value.enabled = false;
			hidden.Add(pair.Key);
		}
		foreach (var cell in hidden) visible.Remove(cell);
		hidden.Clear();

		foreach (var pair in requested)
		{
			var cell = pair.Key;
			if (!visible.TryGetValue(cell, out var image) || !image)
			{
				var parent = background ? cell.GetElementRectTransform() : cell.m_queued?.transform;
				if (!parent) continue;
				image = Child(parent, name);
				if (background) image.transform.SetAsFirstSibling();
				if (corner)
				{
					var rect = image.rectTransform;
					rect.anchorMin = rect.anchorMax = new Vector2(1, 1);
					rect.sizeDelta = new Vector2(8, 8);
					rect.anchoredPosition = new Vector2(-9, -9);
					rect.localRotation = Quaternion.Euler(0, 0, 45);
				}
				visible[cell] = image;
			}
			image.sprite = sprite;
			image.color = pair.Value;
			if (!image.enabled) image.enabled = true;
		}
		requested.Clear();
	}

	internal void Clear()
	{
		requested.Clear();
		foreach (var image in visible.Values)
			if (image) image.enabled = false;
		visible.Clear();
	}

	internal static Image Child(Transform parent, string name)
	{
		var existing = parent.Find(name);
		if (existing) return existing.GetComponent<Image>();
		var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
		obj.layer = parent.gameObject.layer;
		var rect = (RectTransform)obj.transform;
		rect.SetParent(parent, false);
		rect.anchorMin = Vector2.zero;
		rect.anchorMax = Vector2.one;
		rect.offsetMin = rect.offsetMax = Vector2.zero;
		var image = obj.GetComponent<Image>();
		image.raycastTarget = false;
		return image;
	}
}
