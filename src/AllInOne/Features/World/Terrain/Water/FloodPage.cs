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

	internal bool HasGround;
	internal bool Authority;

	internal bool Custom;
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

	// Node eligibility depends on geometry and reclaimed seabed, never
	// current depth. Most pages have no nodes. Include the shared border
	// for surface classification but only integrate each cell on its owner.
	private readonly List<ushort> candidates = new();
	private bool changed = true;

	internal void GroundChanged() => changed = true;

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
				for (int i = 0; i < Count; ++i)
					if (IsNode(i)) candidates.Add((ushort)i);
				changed = false;
			}
			return candidates;
		}
	}

	internal bool IsSource(int i) => !Reclaimed[i] && Original[i] <= 0f;
	internal bool IsNode(int i) => !IsSource(i) && Ground[i] < 0f;
	internal static bool IsHome(int i) => i % Size < 64 && i / Size < 64;
}
