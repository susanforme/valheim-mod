// Adapted from Chistix Dry Pits 1.0.0 (plugin 0.3.0), with permission.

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

	internal bool IsSource(int i) => !Reclaimed[i] && Original[i] <= 0f;
	internal bool IsNode(int i) => !IsSource(i) && Ground[i] < 0f;
	internal static bool IsHome(int i) => i % Size < 64 && i / Size < 64;
}
