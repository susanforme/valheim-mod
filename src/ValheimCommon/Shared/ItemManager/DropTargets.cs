using System.Collections.Generic;
using JetBrains.Annotations;

namespace ValheimCommon.ItemManager;

[PublicAPI]
public class DropTargets
{
	public readonly List<DropTarget> Drops = new List<DropTarget>();
	public void Add(string creatureName, float chance, int min = 1, int? max = null, bool levelMultiplier = true)
	{
		Drops.Add(new DropTarget
		{
			creature = creatureName,
			chance = chance,
			min = min,
			max = (max ?? min),
			levelMultiplier = levelMultiplier
		});
	}
}
