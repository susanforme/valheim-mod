// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using UnityEngine;

namespace AllInOne;

internal static class SlotHighlight
{
	private static readonly SlotOverlay Tint = new("AllInOne.RowTint", background: true);

	private static readonly Color LockColor = new Color(0.95f, 0.35f, 0.3f, 0.32f);

	internal static void Apply(InventoryGrid grid, Player player)
	{
		if (!player || player != Player.m_localPlayer || grid.m_inventory != player.GetInventory()) return;
		bool highlight = AllInOnePlugin.HighlightRows?.Value == true;
		bool locks = SlotLock.AnyLocked;
		bool queued = player.m_actionQueue.Count > 0;
		if (!queued && !highlight && !locks)
		{
			Tint.Clear();
			return;
		}
		var layout = highlight ? EquipmentRow.Layout(grid.m_inventory) : default;
		Color quick = highlight ? ParseColor(AllInOnePlugin.QuickSlotTint.Value, new Color(0.29f, 0.64f, 1f, 0.25f)) : default;
		Color gear = highlight ? ParseColor(AllInOnePlugin.EquipmentTint.Value, new Color(1f, 0.82f, 0.29f, 0.25f)) : default;
		foreach (var cell in grid.m_elements)
		{
			if (cell == null) continue;
			if (queued) InventoryFeatures.QueuedEquipIndicator.Apply(grid.m_inventory, player, cell);
			bool locked = locks && SlotLock.IsLocked(cell.Position);
			bool tinted = highlight && layout.IsReserved(cell.Position.y);
			if (locked || tinted)
				Tint.Mark(cell, locked ? LockColor : cell.Position.y == layout.QuickRow ? quick : gear);
		}
		Tint.Apply();
	}

	internal static void Clear() => Tint.Clear();

	private static Color ParseColor(string html, Color fallback)
	{
		if (!string.IsNullOrEmpty(html) && ColorUtility.TryParseHtmlString(html, out var color))
		{
			return color;
		}
		return fallback;
	}
}
