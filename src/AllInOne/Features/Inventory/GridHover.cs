// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class GridHover
{
	private static readonly AccessTools.FieldRef<InventoryGrid, List<InventoryElement>> _elements = AccessTools.FieldRefAccess<InventoryGrid, List<InventoryElement>>("m_elements");

	internal static Vector2i? Cell(InventoryGrid grid)
	{
		if (grid == null || !grid.gameObject.activeInHierarchy)
		{
			return null;
		}
		List<InventoryElement> list = _elements(grid);
		if (list == null)
		{
			return null;
		}
		Vector3 pointerPosition = ZInput.pointerPosition;
		for (int i = 0; i < list.Count; i++)
		{
			InventoryElement inventoryElement = list[i];
			if (!(inventoryElement == null))
			{
				RectTransform elementRectTransform = inventoryElement.GetElementRectTransform();
				if (!(elementRectTransform == null) && elementRectTransform.rect.Contains(elementRectTransform.InverseTransformPoint(pointerPosition)))
				{
					return inventoryElement.Position;
				}
			}
		}
		return null;
	}

	internal static bool Over(InventoryGrid grid)
	{
		return Cell(grid).HasValue;
	}
}
