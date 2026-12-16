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
	private static readonly int[] kinds = new int[FloodPage.Count];

	private static readonly float[] levels = new float[FloodPage.Count];
	private readonly Transform surface;

	private readonly MeshFilter filter;
	private readonly Mesh original;

	private readonly BoxCollider[] boxes;
	private readonly bool[] boxEnabled;

	private Mesh mesh;
	private MeshCollider collider;

	private bool shown;
	private bool cookPending;

	private float nextCook;
	internal bool Shown => shown;

	// Materialize the initial surface and any collider due for a recook on
	// time. Between cooks only the displayed triangles are changing.
	internal bool Due(float now) => !shown || now >= nextCook;

	internal int TriangleCount { get; private set; }

	private WaterSurfaceView(Transform surface, MeshFilter filter)
	{
		this.surface = surface;
		this.filter = filter;
		original = filter.sharedMesh;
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
		mesh.bounds = new Bounds(Vector3.zero, new Vector3(2.2f, 44f, 2.2f));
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
		if (shown && cookPending && !(now < nextCook) && !(collider == null))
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
			kinds[i] = FloodGrid.Classify(p, i, out levels[i]);
			if (p.Dungeon && kinds[i] == 1 && DungeonVolumes.Contains(new Vector3(
				p.OriginX + i % FloodPage.Size, waterLevel + levels[i], p.OriginZ + i / FloodPage.Size), .3f))
				kinds[i] = 3;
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
		int first = kinds[a];
		int second = kinds[b];
		int third = kinds[c];
		if (first == 3 || second == 3 || third == 3) return;
		if (first == 1 || second == 1 || third == 1)
		{
			float top = float.MinValue;
			if (first == 1)
			{
				top = Mathf.Max(top, levels[a]);
			}
			if (second == 1)
			{
				top = Mathf.Max(top, levels[b]);
			}
			if (third == 1)
			{
				top = Mathf.Max(top, levels[c]);
			}
			if (!Deep(p, a, first, top) && !Deep(p, b, second, top) && !Deep(p, c, third, top))
			{
				Vertex(p, toLocal, sea, a, (first == 1) ? levels[a] : top);
				Vertex(p, toLocal, sea, b, (second == 1) ? levels[b] : top);
				Vertex(p, toLocal, sea, c, (third == 1) ? levels[c] : top);
			}
		}
	}

	private static bool Deep(FloodPage p, int i, int kind, float top)
	{
		if (kind == 2)
		{
			return p.Ground[i] < top - 0.25f;
		}
		return false;
	}

	private static void Vertex(FloodPage p, Matrix4x4 toLocal, float sea, int i, float level)
	{
		Vector3 item = toLocal.MultiplyPoint3x4(new Vector3(p.OriginX + i % 65, sea + level, p.OriginZ + i / 65));
		triangles.Add(vertices.Count);
		vertices.Add(item);
		normals.Add(Vector3.up);
		tangents.Add(new Vector4(1f, 0f, 0f, -1f));
		uvs.Add(new Vector2((item.x + 1f) * 0.5f, (item.z + 1f) * 0.5f));
	}
}
