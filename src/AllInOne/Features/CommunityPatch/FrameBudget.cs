using System.Diagnostics;
using UnityEngine;

namespace AllInOne.CommunityPatch.Client;

// Rotate first access, even when a single mesh consumes the entire budget.
// BuildingBatch runs its visibility checks even after the deadline.
internal static class FrameBudget
{
	internal static bool Available(long deadline) => Stopwatch.GetTimestamp() < deadline;

	internal static void Tick()
	{
		float ms = Rules.DisplayBudget.Value;
		if (!(ms >= .25f && ms <= 10f)) ms = 2f;
		long deadline = Stopwatch.GetTimestamp() + (long)(ms * Stopwatch.Frequency / 1000d);
		bool terrainFirst = (Time.frameCount & 1) == 0;
		if (terrainFirst) TerrainEdges.Tick(deadline);
		BuildingBatch.Tick(deadline);
		if (!terrainFirst) TerrainEdges.Tick(deadline);
	}
}
