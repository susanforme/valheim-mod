using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace AllInOne;

// All visible arcs share one mesh. Only short chest guides move with the cursor.
internal sealed class RangeDrawing
{
	private readonly GameObject root;
	private readonly Material material;
	private readonly Mesh mesh;
	private readonly List<Vector3> points = new();
	private readonly List<Color32> colors = new();
	private readonly List<int> indices = new();
	private readonly List<LineRenderer> guides = new();
	private readonly int floorMask = LayerMask.GetMask("terrain", "piece");
	private int nextSample, guideCount;
	private const float Lift = .04f;

	internal RangeDrawing(Shader shader)
	{
		root = new GameObject("AllInOne.AutomationRanges");
		material = new Material(shader);
		mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
		mesh.MarkDynamic();
		root.AddComponent<MeshFilter>().sharedMesh = mesh;
		Setup(root.AddComponent<MeshRenderer>());
	}

	private void Setup(Renderer renderer)
	{
		renderer.sharedMaterial = material;
		renderer.shadowCastingMode = ShadowCastingMode.Off;
		renderer.receiveShadows = false;
	}

	internal void Begin()
	{
		root.SetActive(true);
		points.Clear();
		colors.Clear();
		indices.Clear();
		nextSample = 0;
	}

	internal void Arc(RangeCircle circle, float height, float from, float to, Color color)
	{
		// Paired strokes with a short break, like the workbench placement marker.
		int full = Mathf.Clamp(Mathf.CeilToInt(circle.Radius * 5), 12, 96) * 4;
		int steps = Mathf.Max(1, Mathf.CeilToInt(full * (to - from) / RangeCircle.Turn));
		var clear = new Color(color.r, color.g, color.b, 0);
		for (int i = 0; i <= steps; ++i)
		{
			float angle = Mathf.Lerp(from, to, (float)i / steps);
			var normal = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
			var p = new Vector3(circle.X, height + Lift, circle.Z) + normal * circle.Radius;
			int n = points.Count;
			points.Add(p + normal * .018f);
			points.Add(p - normal * .014f);
			points.Add(p - normal * .085f);
			colors.Add(color);
			colors.Add(color);
			colors.Add(clear);
			if (i == 0 || i % 4 == 0) continue;
			for (int edge = n; edge <= n + 1; ++edge)
			{
				indices.Add(edge - 3);
				indices.Add(edge - 2);
				indices.Add(edge);
				indices.Add(edge);
				indices.Add(edge - 2);
				indices.Add(edge + 1);
			}
		}
	}

	internal void Commit()
	{
		mesh.Clear();
		mesh.SetVertices(points);
		mesh.SetColors(colors);
		mesh.SetTriangles(indices, 0);
	}

	// Probe near the displayed storey, never down from the roof. Only adjust the
	// visual Y coordinate, keeping the horizontal slice and distance tests intact.
	internal void FitFloor()
	{
		int stop = Mathf.Min(points.Count, nextSample + 3 * 48);
		bool changed = false;
		for (; nextSample < stop; nextSample += 3)
		{
			var p = points[nextSample];
			if (!Physics.Raycast(p + Vector3.up * .38f, Vector3.down, out var hit, 1f, floorMask,
				QueryTriggerInteraction.Ignore) || hit.normal.y < .65f) continue;
			float offset = hit.point.y + Lift - p.y;
			if (Mathf.Abs(offset) < .005f) continue;
			for (int i = nextSample; i < nextSample + 3; ++i) points[i] += Vector3.up * offset;
			changed = true;
		}
		if (changed)
		{
			mesh.SetVertices(points);
			mesh.RecalculateBounds();
		}
	}

	internal void Guide(Vector3 chest, Vector3 station, Color color)
	{
		if (guideCount == guides.Count)
		{
			var obj = new GameObject("ChestGuide");
			obj.transform.SetParent(root.transform, false);
			var line = obj.AddComponent<LineRenderer>();
			Setup(line);
			line.useWorldSpace = true;
			line.positionCount = 2;
			line.widthMultiplier = .022f;
			guides.Add(line);
		}
		var guide = guides[guideCount++];
		guide.enabled = true;
		guide.startColor = guide.endColor = color;
		guide.SetPosition(0, chest + Vector3.up * .12f);
		guide.SetPosition(1, station + Vector3.up * .12f);
	}

	internal void EndGuides()
	{
		for (int i = guideCount; i < guides.Count; ++i) guides[i].enabled = false;
		guideCount = 0;
	}

	internal void Hide() => root.SetActive(false);

	internal void Destroy()
	{
		Object.Destroy(root);
		Object.Destroy(mesh);
		Object.Destroy(material);
	}
}
