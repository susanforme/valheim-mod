// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
namespace AllInOne;

internal static class GridHover
{
	internal static Vector2i? Cell(InventoryGrid grid)
	{
		if (!grid || !grid.gameObject.activeInHierarchy) return null;
		var element = grid.GetHoveredElement();
		return element ? element.Position : null;
	}

	internal static bool Over(InventoryGrid grid)
	{
		return Cell(grid).HasValue;
	}
}
