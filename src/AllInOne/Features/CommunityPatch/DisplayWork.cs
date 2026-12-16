using UnityEngine;

namespace AllInOne.CommunityPatch.Client;

internal static class DisplayWork
{
	private static int lastLod = -1, lastGrass = -1;

	internal static void Reset() => lastLod = lastGrass = -1;

	internal static long Deadline(FrameBudget.Slice slice)
	{
		float ms = Rules.DisplayBudget.Value;
		return slice.Deadline(ms >= .25f && ms <= 10f ? ms : 2);
	}

	// Test only at work-unit boundaries. An already published mesh or GPU
	// request is indivisible and keeps its original cleanup path.
	internal static bool MayStart(long deadline, bool guarantee) =>
		guarantee || FrameBudget.Available(deadline);

	private static bool Due(int now, int last) => last == -1 || unchecked((uint)(now - last)) >= 4;

	// Even if the shared slice is empty, GeneratePatch must still refresh
	// live patches. Only a successful generation uses a slot.
	internal static int GrassSlots(FrameBudget.Slice slice, long deadline, int limit) =>
		slice.Start < deadline ? limit : Due(Time.frameCount, lastGrass) ? 1 : 0;

	internal static int GrassGenerated(int slots, long deadline)
	{
		lastGrass = Time.frameCount;
		return slots > 1 && FrameBudget.Available(deadline) ? slots - 1 : 0;
	}

	// A visual delay shares TileBudget's original wait timestamp. Upgrading
	// a paint request to collision work must bypass this additional gate.
	internal static bool WaitForPaint(int now, bool paintOnly, bool nearby, ref int? firstWait)
	{
		if (!paintOnly || nearby || Settings.Dedicated || FrameBudget.RemainingMs > 0) return false;
		firstWait ??= now;
		return unchecked((uint)(now - firstWait.Value)) < 4;
	}

	// The distant hook may run only intermittently. Count elapsed frames,
	// not a particular parity, to guarantee progress under sustained load.
	internal static bool AllowLod(long deadline, bool first)
	{
		int now = Time.frameCount;
		if (!MayStart(deadline, first && Due(now, lastLod))) return false;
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
