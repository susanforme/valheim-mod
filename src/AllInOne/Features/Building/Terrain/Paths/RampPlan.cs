using System.Collections.Generic;

namespace AllInOne.TerrainTools;

internal sealed class RampPlan
{
	public RampShape Shape;

	public ITerrainPath Path;

	public LandscapeSettings.RampPaint Paint;

	public readonly List<RampHeightmapEdit> Edits = new List<RampHeightmapEdit>();

	public int VertexCount;

	public bool IsValid;

	public string Reason = string.Empty;
}
