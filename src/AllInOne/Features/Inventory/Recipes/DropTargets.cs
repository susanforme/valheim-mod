using System.Collections.Generic;

namespace Vapok.ItemManager;

internal class DropTargets
{
	public readonly List<DropTarget> Drops = new List<DropTarget>();

	public void Add(string creatureName, float chance, int min = 1, int? max = null, bool levelMultiplier = true, bool dontScale = false)
	{
		Drops.Add(new DropTarget
		{
			creature = creatureName,
			chance = chance,
			min = min,
			max = (max ?? min),
			levelMultiplier = levelMultiplier,
			dontScale = dontScale
		});
	}
}
