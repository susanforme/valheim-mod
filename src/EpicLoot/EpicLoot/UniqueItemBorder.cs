using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot;

public class UniqueItemBorder : UniqueCellEffect
{
	protected override void OnPopulateMesh(VertexHelper vh)
	{
		vh.Clear();
		Rect pixelAdjustedRect = GetPixelAdjustedRect();
		UniqueCellEffect.BuildRoundedRect(pixelAdjustedRect.width * 0.5f, pixelAdjustedRect.height * 0.5f, 5f);
		Vector2 center = pixelAdjustedRect.center;
		foreach (Sample sample in UniqueCellEffect.Samples)
		{
			vh.AddVert(center + sample.Point, Tint, Vector2.zero);
			vh.AddVert(center + sample.Point + sample.Inward * 2f, Tint, Vector2.zero);
		}
		UniqueCellEffect.AddRingTriangles(vh, 2);
	}
}
