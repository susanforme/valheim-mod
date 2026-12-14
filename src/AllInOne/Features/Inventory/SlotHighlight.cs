// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne;

internal static class SlotHighlight
{
	private const string OverlayName = "AllInOne.RowTint";

	private static AccessTools.FieldRef<InventoryGrid, List<InventoryElement>> _elementsRef;

	internal static void Apply(InventoryGrid grid)
	{
		if (grid == null || AllInOnePlugin.HighlightRows == null)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return;
		}
		Inventory inventory = grid.GetInventory();
		if (inventory == null || inventory != localPlayer.GetInventory())
		{
			return;
		}
		bool value = AllInOnePlugin.HighlightRows.Value;
		Color color = ParseColor(AllInOnePlugin.QuickSlotTint.Value, new Color(0.29f, 0.64f, 1f, 0.25f));
		Color color2 = ParseColor(AllInOnePlugin.EquipmentTint.Value, new Color(1f, 0.82f, 0.29f, 0.25f));
		int row = QuickSlots.GetRow(inventory);
		bool value2 = AllInOnePlugin.QuickSlotsEnabled.Value;
		if (_elementsRef == null)
		{
			_elementsRef = AccessTools.FieldRefAccess<InventoryGrid, List<InventoryElement>>("m_elements");
		}
		if (_elementsRef == null)
		{
			return;
		}
		List<InventoryElement> list = _elementsRef(grid);
		if (list == null)
		{
			return;
		}
		foreach (InventoryElement item in list)
		{
			if (item == null)
			{
				continue;
			}
			Image overlay = GetOverlay(item);
			if (overlay == null)
			{
				continue;
			}
			if (!value)
			{
				overlay.enabled = false;
				continue;
			}
			int y = item.Position.y;
			if (value2 && y == row)
			{
				overlay.color = color;
				overlay.enabled = true;
			}
			else if (EquipmentRow.IsReserved(inventory, y))
			{
				overlay.color = color2;
				overlay.enabled = true;
			}
			else
			{
				overlay.enabled = false;
			}
		}
	}

	private static Image GetOverlay(InventoryElement element)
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

[HarmonyPatch(typeof(InventoryGrid), "UpdateGui")]
internal static class Patch_InventoryGrid_UpdateGui
{
	private static void Postfix(InventoryGrid __instance)
	{
		SlotHighlight.Apply(__instance);
	}
}
