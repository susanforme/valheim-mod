using System.Collections.Generic;

namespace AllInOne.TerrainTools;

internal sealed class RampHeightmapEdit
{
	public Heightmap Heightmap;

	public readonly List<RampVertex> Vertices = new List<RampVertex>();

	public readonly List<RampPaintPixel> Paint = new List<RampPaintPixel>();
}
