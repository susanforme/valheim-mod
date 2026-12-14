using AdventureBackpacks.Assets;
using AdventureBackpacks.Components;
using Vapok.Common.Managers;

namespace AllInOne;

internal static partial class BackpackRuntime
{
	internal static float WithContents(ItemDrop.ItemData item, float weight)
	{
		// Capacity changes are handled on equip, upgrade and config refresh.
		// A weight query can also target an item belonging to another player.
		if (!item.TryGetBackpackItem(out var backpack) || !Settings.Ready) return weight;
		var contents = item.Data().GetOrCreate<BackpackComponent>().GetInventory();
		return weight + (contents?.GetTotalWeight() ?? 0f) * backpack.WeightMultiplier.Value;
	}
}
