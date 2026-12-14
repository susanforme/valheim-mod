using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace AllInOne.CommunityPatch.Client;

// When an old edit leaves a tall step, meet the lower edge with a vertical face
// rather than lifting the lower walking surface. No extra collider or ZNetView.
internal sealed class TerrainSkirt
{
	private readonly Mesh mesh;
	private readonly GameObject root;
	private static readonly List<Vector3> Positions = new();
	private static readonly List<Vector2> UV = new();
	private static readonly List<Color32> Colors = new();
	private static readonly List<int> Triangles = new();

	internal TerrainSkirt(Heightmap map)
	{
		root = new GameObject("AllInOne.TerrainEdge") { layer = map.gameObject.layer };
		root.transform.SetParent(map.transform, false);
		mesh = new Mesh();
		root.AddComponent<MeshFilter>().sharedMesh = mesh;
		var renderer = root.AddComponent<MeshRenderer>();
		renderer.sharedMaterial = map.m_materialInstance;
		renderer.shadowCastingMode = ShadowCastingMode.Off;
		renderer.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
		root.AddComponent<RenderGroupSubscriber>().Group = RenderGroup.Overworld;
	}

	internal void Destroy()
	{
		if (root) { root.SetActive(false); Object.Destroy(root); }
		if (mesh) Object.Destroy(mesh);
	}

	internal void Build(int w, List<Vector3> vertices, List<Color32> colors, float[] drops)
	{
		Positions.Clear();
		UV.Clear();
		Colors.Clear();
		Triangles.Clear();
		void Pair(int i)
		{
			TerrainEdges.Point(i, w, out int x, out int z);
			int index = z * (w + 1) + x;
			var top = vertices[index];
			var uv = new Vector2((float)x / w, (float)z / w);
			Positions.Add(top);
			Positions.Add(top - Vector3.up * drops[i]);
			UV.Add(uv);
			UV.Add(uv);
			Colors.Add(colors[index]);
			Colors.Add(colors[index]);
		}

		for (int i = 0; i < 4 * w; i++)
		{
			int next = (i + 1) % (4 * w);
			if (drops[i] <= 0 && drops[next] <= 0) continue;
			int a = Positions.Count;
			Pair(i);
			Pair(next);
			if (drops[i] > 0) { Triangles.Add(a); Triangles.Add(a + 2); Triangles.Add(a + 1); }
			if (drops[next] > 0) { Triangles.Add(a + 2); Triangles.Add(a + 3); Triangles.Add(a + 1); }
		}
		mesh.Clear();
		mesh.SetVertices(Positions);
		mesh.SetUVs(0, UV);
		mesh.SetColors(Colors);
		mesh.SetTriangles(Triangles, 0);
		mesh.RecalculateNormals();
		mesh.RecalculateTangents();
	}
}
