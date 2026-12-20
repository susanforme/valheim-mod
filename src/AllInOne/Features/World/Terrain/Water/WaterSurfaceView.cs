// Adapted from Chistix Dry Pits 1.0.0 (plugin 0.3.0), with permission.
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Terrain.Water;

internal sealed class WaterSurfaceView
{
	private static readonly List<Vector3> vertices = new();

	private static readonly List<Vector3> normals = new();

	private static readonly List<Vector4> tangents = new();

	private static readonly List<Vector2> uvs = new();

	private static readonly List<int> triangles = new();
	private static readonly bool[] excluded = new bool[FloodPage.Count];
	private static readonly int[] vertexIndex = new int[FloodPage.Count];

	private static readonly float[] levels = new float[FloodPage.Count];
	private readonly Transform surface;

	private readonly MeshFilter filter;
	private readonly Mesh original;
	private readonly Vector2 uvOrigin, uvX, uvZ;
	private readonly Vector4 tangent = new(1f, 0f, 0f, -1f);

	private readonly BoxCollider[] boxes;
	private readonly bool[] boxEnabled;

	private Mesh mesh;
	private MeshCollider collider;

	private bool shown;
	private bool cookPending;

	private float nextCook;
	internal bool Shown => shown;

	internal bool CookDue(float now) => shown && cookPending && now >= nextCook && collider;

	internal int TriangleCount { get; private set; }

	private WaterSurfaceView(Transform surface, MeshFilter filter)
	{
		this.surface = surface;
		this.filter = filter;
		original = filter.sharedMesh;
		// Keep the ocean shader's depth lookup and normal map orientation at
		// tile seams. The source plane may be scaled or have flipped UVs.
		uvX = Vector2.right;
		uvZ = Vector2.up;
		if (original && original.isReadable)
		{
			var positions = original.vertices;
			var uv = original.uv;
			var tangents = original.tangents;
			int sw = 0, se = 0, nw = 0;
			for (int i = 1; i < positions.Length; i++)
			{
				var v = positions[i];
				if (v.x + v.z < positions[sw].x + positions[sw].z) sw = i;
				if (v.x - v.z > positions[se].x - positions[se].z) se = i;
				if (v.z - v.x > positions[nw].z - positions[nw].x) nw = i;
			}
			if (uv.Length == positions.Length && sw != se && sw != nw)
			{
				uvOrigin = uv[sw];
				uvX = uv[se] - uvOrigin;
				uvZ = uv[nw] - uvOrigin;
			}
			if (tangents.Length > 0) tangent = tangents[0];
		}
		boxes = surface.GetComponents<BoxCollider>();
		boxEnabled = new bool[boxes.Length];
	}

	internal static WaterSurfaceView Find(Heightmap hm)
	{
		Transform parent = hm.transform.parent;
		if (parent == null)
		{
			return null;
		}
		WaterVolume componentInChildren = parent.GetComponentInChildren<WaterVolume>(includeInactive: true);
		if (componentInChildren == null || componentInChildren.m_waterSurface == null || componentInChildren.m_heightmap != hm)
		{
			return null;
		}
		MeshFilter component = componentInChildren.m_waterSurface.GetComponent<MeshFilter>();
		if (!(component == null))
		{
			return new WaterSurfaceView(componentInChildren.m_waterSurface.transform, component);
		}
		return null;
	}

	internal void Show(FloodPage p, float now)
	{
		if (surface == null || !filter)
		{
			return;
		}
		if (!shown) Diving.DiveVisuals.RestoreIfMoved(surface.GetComponent<Renderer>());
		Build(p);
		if (mesh == null)
		{
			mesh = new Mesh
			{
				name = "AllInOne.Terrain.Water.Water"
			};
			mesh.MarkDynamic();
		}
		mesh.Clear();
		mesh.SetVertices(vertices);
		mesh.SetNormals(normals);
		mesh.SetTangents(tangents);
		mesh.SetUVs(0, uvs);
		mesh.SetTriangles(triangles, 0, calculateBounds: false);
		mesh.RecalculateBounds();
		var bounds = mesh.bounds;
		bounds.size += new Vector3(.2f, 44f, .2f);
		mesh.bounds = bounds;
		TriangleCount = triangles.Count / 3;
		if (!shown)
		{
			shown = true;
			filter.sharedMesh = mesh;
			for (int i = 0; i < boxes.Length; i++)
			{
				if (!boxes[i]) continue;
				boxEnabled[i] = boxes[i].enabled;
				boxes[i].enabled = false;
			}
			collider = surface.gameObject.AddComponent<MeshCollider>();
			collider.convex = false;
			collider.excludeLayers = -1;
			nextCook = 0f;
		}
		cookPending = true;
		Update(now);
	}

	internal void Update(float now)
	{
		if (CookDue(now))
		{
			cookPending = false;
			nextCook = now + 1.5f;
			collider.sharedMesh = null;
			collider.enabled = TriangleCount > 0;
			if (TriangleCount > 0)
			{
				collider.sharedMesh = mesh;
			}
		}
	}

	internal void Restore()
	{
		if (!shown)
		{
			return;
		}
		shown = false;
		TriangleCount = 0;
		cookPending = false;
		if (filter != null)
		{
			filter.sharedMesh = original;
		}
		for (int i = 0; i < boxes.Length; i++)
		{
			if (boxes[i] != null)
			{
				boxes[i].enabled = boxEnabled[i];
			}
		}
		if (collider != null)
		{
			collider.enabled = false;
			UnityEngine.Object.Destroy(collider);
		}
		collider = null;
	}

	internal void Dispose()
	{
		Restore();
		if (mesh != null)
		{
			UnityEngine.Object.Destroy(mesh);
		}
		mesh = null;
	}

	private void Build(FloodPage p)
	{
		vertices.Clear();
		normals.Clear();
		tangents.Clear();
		uvs.Clear();
		triangles.Clear();
		float waterLevel = ZoneSystem.instance.m_waterLevel;
		for (int i = 0; i < FloodPage.Count; i++)
		{
			vertexIndex[i] = -1;
			levels[i] = FloodGrid.Surface(p, i);
			excluded[i] = p.Dungeon && !float.IsNegativeInfinity(levels[i]) && DungeonVolumes.Contains(new Vector3(
				p.OriginX + i % FloodPage.Size, waterLevel + levels[i], p.OriginZ + i / FloodPage.Size), .3f);
		}
		Matrix4x4 worldToLocalMatrix = surface.worldToLocalMatrix;
		for (int j = 0; j < 64; j++)
		{
			for (int k = 0; k < 64; k++)
			{
				int southWest = j * 65 + k;
				int southEast = southWest + 1;
				int northWest = southWest + 65;
				int northEast = northWest + 1;
				Triangle(p, worldToLocalMatrix, waterLevel, southWest, northWest, southEast);
				Triangle(p, worldToLocalMatrix, waterLevel, southEast, northWest, northEast);
			}
		}
	}

	private void Triangle(FloodPage p, Matrix4x4 toLocal, float sea, int a, int b, int c)
	{
		if (excluded[a] || excluded[b] || excluded[c]) return;
		float top = Mathf.Max(levels[a], Mathf.Max(levels[b], levels[c]));
		if (float.IsNegativeInfinity(top)) return;
		// Leave the upper channel to the flowing river shader. At the mouth
		// the river fades out over the very same mesh/material as the ocean.
		if (p.River != null && RiverOnly(a) && RiverOnly(b) && RiverOnly(c)) return;
		Vertex(p, toLocal, sea, a, top);
		Vertex(p, toLocal, sea, b, top);
		Vertex(p, toLocal, sea, c, top);

		bool RiverOnly(int i) => float.IsNegativeInfinity(levels[i])
			? p.Ground[i] >= top
			: p.IsRiver(i) && levels[i] >= TerrainTools.RiverWater.SeaBlend;
	}

	private void Vertex(FloodPage p, Matrix4x4 toLocal, float sea, int i, float top)
	{
		// Wet corners have one height across all triangles. A dry corner can
		// border two different water levels and must be clipped separately.
		if (vertexIndex[i] >= 0)
		{
			triangles.Add(vertexIndex[i]);
			return;
		}
		if (!float.IsNegativeInfinity(levels[i])) vertexIndex[i] = vertices.Count;
		float level = FloodGrid.Shore(p.Ground[i], levels[i], top);
		int x = i % FloodPage.Size, z = i / FloodPage.Size;
		Vector3 item = toLocal.MultiplyPoint3x4(new Vector3(p.OriginX + x, sea + level, p.OriginZ + z));
		triangles.Add(vertices.Count);
		vertices.Add(item);
		normals.Add(Vector3.up);
		tangents.Add(tangent);
		uvs.Add(uvOrigin + uvX * (x / 64f) + uvZ * (z / 64f));
	}
}
