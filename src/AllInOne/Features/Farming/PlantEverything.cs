// AllInOne support for targeting player-planted, already-harvested flora.
using System.Collections.Generic;

namespace AllInOne;

internal static class PlantEverything
{
	private static readonly HashSet<int> PlantedPrefabs = new();

	internal static void UpdateRemovalTargets(IEnumerable<Flora.PieceDB> pieces)
	{
		PlantedPrefabs.Clear();
		foreach (var piece in pieces) PlantedPrefabs.Add(piece.key.GetStableHashCode());
	}

	internal static bool IsPlantedZdo(ZDO zdo) =>
		zdo != null && zdo.IsValid() && PlantedPrefabs.Contains(zdo.GetPrefab()) && zdo.GetLong(ZDOVars.s_creator, 0L) != 0;
}
