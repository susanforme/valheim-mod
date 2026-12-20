using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace AllInOne;

// Batch all arcs and chest links into one mesh, even in a large warehouse.
internal sealed class RangeDrawing
{
	private readonly GameObject root;
	private readonly Material material;
	private readonly Mesh mesh;
	private readonly List<Vector3> points = new();
	private readonly List<Color32> colors = new();
	private readonly List<int> indices = new();
	private readonly int floorMask = LayerMask.GetMask("terrain", "piece");
	private int nextSample, floorVertices;
	private const float Lift = .04f;
	internal bool Valid => root && mesh && material;

	internal RangeDrawing(Shader shader, string name = "AllInOne.AutomationRanges")
	{
		root = new GameObject(name);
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
		nextSample = floorVertices = 0;
	}

	internal void Arc(RangeCircle circle, float from, float to, Color color, bool outlet)
	{
		// Keep the workbench-style short gaps, doubling the gap for kiln outlets.
		int stroke = outlet ? 2 : 3;
		int full = Mathf.Clamp(Mathf.CeilToInt(circle.Radius * 5), 12, 96) * 4;
		int steps = Mathf.Max(1, Mathf.CeilToInt(full * (to - from) / RangeCircle.Turn));
		var clear = new Color(color.r, color.g, color.b, 0);
		for (int i = 0; i <= steps; ++i)
		{
			float angle = Mathf.Lerp(from, to, (float)i / steps);
			var normal = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
			var p = new Vector3(circle.X, circle.Floor + Lift, circle.Z) + normal * circle.Radius;
			int n = points.Count;
			points.Add(p + normal * .018f);
			points.Add(p - normal * .014f);
			points.Add(p - normal * .085f);
			colors.Add(color);
			colors.Add(color);
			colors.Add(clear);
			if (i == 0 || (i - 1) % 4 >= stroke) continue;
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
		floorVertices = points.Count;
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
		int stop = Mathf.Min(floorVertices, nextSample + 3 * 48);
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

	internal void Guide(Vector3 chest, Vector3 station, Color color, bool arrow = false)
	{
		// Two crossed strips stay visible from above and from the side. Keep the
		// arch above the chest lid and out of the floor sampling pass.
		var delta = station - chest;
		var side = new Vector3(-delta.z, 0, delta.x);
		side = side.sqrMagnitude < .0001f ? Vector3.right : side.normalized;
		var across = Vector3.Cross(side, delta).normalized;
		const float halfWidth = .024f;
		for (int i = 0; i <= 4; ++i)
		{
			float t = i * .25f;
			var p = chest + delta * t;
			p.y += .8f + 2.4f * t * (1 - t);
			int n = points.Count;
			points.Add(p - side * halfWidth);
			points.Add(p + side * halfWidth);
			points.Add(p - across * halfWidth);
			points.Add(p + across * halfWidth);
			for (int j = 0; j < 4; ++j) colors.Add(color);
			if (i == 0) continue;
			for (int edge = n; edge <= n + 2; edge += 2)
			{
				indices.Add(edge - 4);
				indices.Add(edge - 3);
				indices.Add(edge);
				indices.Add(edge);
				indices.Add(edge - 3);
				indices.Add(edge + 1);
			}
		}
		if (!arrow) return;
		// Keep the arrow clear of building meshes and visible from two angles.
		var middle = chest + delta * .5f + Vector3.up * 1.4f;
		float scale = Mathf.Min(.42f, delta.magnitude * .18f);
		ArrowHead(middle, delta.normalized * scale, side * (.5f * scale), color);
		ArrowHead(middle, delta.normalized * scale, across * (.5f * scale), color);
	}

	private void ArrowHead(Vector3 center, Vector3 forward, Vector3 side, Color color)
	{
		int n = points.Count;
		points.Add(center + forward);
		points.Add(center - forward * .4f + side);
		points.Add(center - forward * .4f - side);
		for (int i = 0; i < 3; ++i)
		{
			indices.Add(n + i);
			colors.Add(color);
		}
	}

	internal void ShowAt(Vector3 center)
	{
		root.transform.position = center;
		if (!root.activeSelf) root.SetActive(true);
	}

	internal void Hide() => root.SetActive(false);

	internal void Destroy()
	{
		Object.Destroy(root);
		Object.Destroy(mesh);
		Object.Destroy(material);
	}
}
