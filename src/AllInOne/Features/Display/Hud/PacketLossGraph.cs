using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.Display;

// One mesh for all bars and the backdrop. No per-column objects or layout passes.
internal sealed class PacketLossGraph : Graphic
{
	private readonly LossHistory history = new();

	internal void Sample(int loss)
	{
		if (history.Push(loss)) SetVerticesDirty();
	}

	internal void Clear()
	{
		history.Clear();
		SetVerticesDirty();
	}

	protected override void OnPopulateMesh(VertexHelper mesh)
	{
		mesh.Clear();
		var rect = rectTransform.rect;
		Quad(mesh, rect.xMin, rect.yMin, rect.width, rect.height, new Color32(20, 18, 15, 156));
		float step = (rect.width - 4) / LossHistory.Capacity;
		for (int i = 0; i < LossHistory.Capacity; i++)
		{
			int loss = history[i];
			if (loss < 0) continue;
			// Fixed 0–10% scale. The number next to the graph retains the full range.
			float height = loss == 0 ? 1.5f : Mathf.Max(3f, (rect.height - 4) * Mathf.Min(1f, loss / 100f));
			var tint = loss >= 50 ? new Color32(246, 100, 74, 255) :
				loss >= 10 ? new Color32(255, 193, 83, 255) : new Color32(152, 214, 165, 255);
			Quad(mesh, rect.xMin + 2 + i * step, rect.yMin + 2, step - 1, height, tint);
		}
	}

	private static void Quad(VertexHelper mesh, float x, float y, float w, float h, Color32 tint)
	{
		int first = mesh.currentVertCount;
		mesh.AddVert(new Vector3(x, y), tint, Vector2.zero);
		mesh.AddVert(new Vector3(x, y + h), tint, Vector2.zero);
		mesh.AddVert(new Vector3(x + w, y + h), tint, Vector2.zero);
		mesh.AddVert(new Vector3(x + w, y), tint, Vector2.zero);
		mesh.AddTriangle(first, first + 1, first + 2);
		mesh.AddTriangle(first + 2, first + 3, first);
	}
}
