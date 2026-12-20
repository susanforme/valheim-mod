using System;

namespace EpicLoot;

public static class Rarities
{
	public static readonly ItemRarity[] All = (ItemRarity[])Enum.GetValues(typeof(ItemRarity));

	public static readonly int Count = All.Length;

	public static readonly ItemRarity Highest = All[All.Length - 1];
}
