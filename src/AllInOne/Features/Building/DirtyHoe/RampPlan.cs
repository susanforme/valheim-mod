using System.Collections.Generic;

namespace AllInOne.DirtyHoe;

internal sealed class RampPlan
{
	public RampShape Shape;

	public ITerrainPath Path;

	public MainConfig.RampPaint Paint;

	public readonly List<RampHeightmapEdit> Edits = new List<RampHeightmapEdit>();

	public int VertexCount;

	public bool IsValid;

	public string Reason = string.Empty;
}
