using System.Collections.Generic;

namespace AllInOne.Terrain.Caves.Voxels;

internal partial class VoxelZone
{
	private readonly List<int> _surfaceColumns = new();
	private bool[] _changes;

	internal void ProjectSurface(float[] heights, float seaLevel)
	{
		int width = NX - 2;
		if (width * (NZ - 2) != heights.Length || HorizontalSpacing != 1f) return;
		if (Density != null)
			foreach (int column in _surfaceColumns)
			{
				int x = column % NX - 1, z = column / NX - 1;
				heights[z * width + x] = OpenSurface.Height(Density, column, NX * NZ, NY, Origin.y - seaLevel);
			}
		// The last row/column are owned by the adjacent voxel zone.
		for (int i = 1; i <= width; ++i)
		{
			Edge(i, width);
			if (i < width) Edge(width, i);
		}

		void Edge(int x, int z)
		{
			var owner = OwnerOf(x, z, out int localX, out int localZ);
			if (owner?.Density == null) return;
			int column = localZ * owner.NX + localX;
			if (!owner._changes[column]) return;
			heights[(z - 1) * width + x - 1] = OpenSurface.Height(owner.Density, column,
				owner.NX * owner.NZ, owner.NY, owner.Origin.y - seaLevel);
		}
	}
}
