// Adapted from Chistix Dry Pits 1.0.0 (plugin 0.3.0), with permission.

using System.Collections.Generic;

namespace AllInOne.Terrain.Water;

internal sealed class FloodPage
{
	internal const int Size = 65;
	internal const int Count = Size * Size;

	internal readonly int Zx;
	internal readonly int Zz;

	internal readonly int OriginX;
	internal readonly int OriginZ;

	internal readonly float[] Original = new float[FloodPage.Count];
	internal readonly float[] Ground = new float[FloodPage.Count];

	internal readonly float[] Depth = new float[FloodPage.Count];
	internal readonly bool[] Reclaimed = new bool[FloodPage.Count];

	// Heights relative to the sea. Missing samples are negative infinity.
	internal float[] River;

	internal bool HasGround;
	internal bool Authority;

	internal bool Custom;
	internal float Peak;
	internal bool PersistDirty;

	internal bool Dungeon;
	internal bool Loaded;

	internal ZoneState Pending;
	internal int Revision;

	internal FloodPage(int zx, int zz)
	{
		Zx = zx;
		Zz = zz;
		OriginX = zx * 64 - 32;
		OriginZ = zz * 64 - 32;
	}

	// Always index excavated seabed. Dry upland cuts are discovered from
	// their wet neighbours instead of scanning every flattened building site.
	private readonly List<ushort> candidates = new();
	private bool changed = true;
	private bool[] tracked;
	internal float RiverPeak { get; private set; }
	internal readonly List<ushort> RiverCells = new();

	// Only pages participating in the solver need this lookup. Zero is
	// unoccupied so a new tile can be used without a separate fill pass.
	private int[] nodeIndices;
	internal int NodeAt(int i) => nodeIndices == null ? -1 : nodeIndices[i] - 1;
	internal void IndexNode(int i, int index) => (nodeIndices ??= new int[Count])[i] = index + 1;
	internal void ResetNodes()
	{
		if (nodeIndices != null) System.Array.Clear(nodeIndices, 0, Count);
	}

	internal void GroundChanged()
	{
		changed = true;
		RiverPeak = 0f;
		RiverCells.Clear();
		if (River == null) return;
		for (int i = 0; i < Count; i++)
			if (IsRiver(i))
			{
				RiverCells.Add((ushort)i);
				if (River[i] > RiverPeak) RiverPeak = River[i];
			}
	}

	internal void TrackWater(int i)
	{
		if (Ground[i] < 0f || changed) return;
		tracked ??= new bool[Count];
		if (tracked[i]) return;
		tracked[i] = true;
		candidates.Add((ushort)i);
	}

	internal void Reclaim(int index)
	{
		if (Reclaimed[index]) return;
		Reclaimed[index] = true;
		changed = true;
	}

	internal List<ushort> Candidates
	{
		get
		{
			if (changed)
			{
				candidates.Clear();
				if (tracked != null) System.Array.Clear(tracked, 0, Count);
				changed = false;
				for (int i = 0; i < Count; ++i)
				{
					if (Ground[i] < 0f && IsNode(i)) candidates.Add((ushort)i);
					else if (Depth[i] > 0f && IsNode(i)) TrackWater(i);
				}
			}
			return candidates;
		}
	}

	internal bool IsSource(int i) => !Reclaimed[i] && Original[i] <= 0f;
	internal bool IsRiver(int i) => River != null && River[i] > Ground[i];
	internal bool Supply(int i, out float level)
	{
		bool river = IsRiver(i);
		level = river ? River[i] : 0f;
		return river || (IsSource(i) && Ground[i] < 0f);
	}

	// A breach through a built-up bank can still sit above the old terrain.
	// The current height, not the sign of the edit, decides whether it passes water.
	internal bool IsChannel(int i) => Ground[i] < 0f || System.Math.Abs(Ground[i] - Original[i]) > .0005f;
	internal bool CanHold(int i) => !IsSource(i) && !IsRiver(i);
	internal bool IsNode(int i) => CanHold(i) && (IsChannel(i) || Depth[i] > 0f);
	internal static bool IsHome(int i) => i % Size < 64 && i / Size < 64;
}
