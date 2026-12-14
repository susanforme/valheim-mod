// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne;

internal static class SlotHighlight
{
	private const string OverlayName = "AllInOne.RowTint";

	private static readonly Color LockColor = new Color(0.95f, 0.35f, 0.3f, 0.32f);

	internal static void Apply(InventoryGrid grid, Player player)
	{
		if (!player || player != Player.m_localPlayer || grid.m_inventory != player.GetInventory()) return;
		bool highlight = AllInOnePlugin.HighlightRows?.Value == true;
		bool locks = SlotLock.AnyLocked;
		var layout = highlight ? EquipmentRow.Layout(grid.m_inventory) : default;
		Color quick = highlight ? ParseColor(AllInOnePlugin.QuickSlotTint.Value, new Color(0.29f, 0.64f, 1f, 0.25f)) : default;
		Color gear = highlight ? ParseColor(AllInOnePlugin.EquipmentTint.Value, new Color(1f, 0.82f, 0.29f, 0.25f)) : default;
		bool queued = player.m_actionQueue.Count > 0;
		foreach (var cell in grid.m_elements)
		{
			if (cell == null) continue;
			if (queued) InventoryFeatures.QueuedEquipIndicator.Apply(grid.m_inventory, player, cell);
			bool locked = locks && SlotLock.IsLocked(cell.Position);
			bool tinted = highlight && layout.IsReserved(cell.Position.y);
			var overlay = GetOverlay(cell, locked || tinted);
			if (!overlay) continue;
			overlay.enabled = locked || tinted;
			if (overlay.enabled)
				overlay.color = locked ? LockColor : cell.Position.y == layout.QuickRow ? quick : gear;
		}
	}

	private static Image GetOverlay(InventoryElement element, bool create)
	{
		RectTransform elementRectTransform = element.GetElementRectTransform();
		if (elementRectTransform == null)
		{
			return null;
		}
		Transform transform = elementRectTransform.Find(OverlayName);
		if (transform != null)
		{
			return transform.GetComponent<Image>();
		}
		if (!create) return null;
		GameObject gameObject = new GameObject(OverlayName, typeof(RectTransform), typeof(Image));
		RectTransform component = gameObject.GetComponent<RectTransform>();
		component.SetParent(elementRectTransform, worldPositionStays: false);
		component.anchorMin = Vector2.zero;
		component.anchorMax = Vector2.one;
		component.offsetMin = Vector2.zero;
		component.offsetMax = Vector2.zero;
		component.SetAsFirstSibling();
		Image component2 = gameObject.GetComponent<Image>();
		component2.raycastTarget = false;
		return component2;
	}

	private static Color ParseColor(string html, Color fallback)
	{
		if (!string.IsNullOrEmpty(html) && ColorUtility.TryParseHtmlString(html, out var color))
		{
			return color;
		}
		return fallback;
	}
}
