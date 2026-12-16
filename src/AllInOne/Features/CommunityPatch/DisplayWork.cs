using UnityEngine;

namespace AllInOne.CommunityPatch.Client;

internal static class DisplayWork
{
	private static int lastLod = -1;

	internal static void Reset() => lastLod = -1;

	internal static long Deadline(FrameBudget.Slice slice)
	{
		float ms = Rules.DisplayBudget.Value;
		return slice.Deadline(ms >= .25f && ms <= 10f ? ms : 2);
	}

	// The distant hook may run only intermittently. Count elapsed frames,
	// not a particular parity, to guarantee progress under sustained load.
	internal static bool AllowLod(long deadline, bool first)
	{
		int now = Time.frameCount;
		if (!FrameBudget.Available(deadline) && (!first || lastLod >= 0 && unchecked((uint)(now - lastLod)) < 4)) return false;
		lastLod = now;
		return true;
	}

	// Alternate first access. Even when earlier work has exhausted the frame,
	// allow one edge or building batch once every four frames. Visibility
	// validation still runs every frame, independent of the build quota.
	internal static void Tick()
	{
		using var slice = FrameBudget.Enter();
		long deadline = Deadline(slice);
		int turn = Time.frameCount & 3;
		bool terrainFirst = (turn & 1) == 0;
		if (terrainFirst) TerrainEdges.Tick(deadline, turn == 0);
		BuildingBatch.Tick(deadline, turn == 1);
		if (!terrainFirst) TerrainEdges.Tick(deadline, false);
	}
}
