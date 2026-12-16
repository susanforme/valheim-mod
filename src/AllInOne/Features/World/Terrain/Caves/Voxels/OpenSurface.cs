namespace AllInOne.Terrain.Caves.Voxels;

// A water page represents one outdoor surface. Find the first air-to-solid
// crossing from above, interpolating signed density at the same 1 m spacing
// as the terrain mesh. Do not mistake a closed cavity for an open channel.
internal static class OpenSurface
{
	internal static float Height(float[] field, int column, int layer, int levels, float bottom)
	{
		int index = column + layer * (levels - 1);
		float upper = field[index];
		for (int y = levels - 2; y >= 0; --y)
		{
			index -= layer;
			float lower = field[index];
			if (lower > 0f) return bottom + y + (upper > 0f ? 1f : lower / (lower - upper));
			upper = lower;
		}
		return bottom;
	}
}
