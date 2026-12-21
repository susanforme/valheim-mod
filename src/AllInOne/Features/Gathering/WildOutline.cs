using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace AllInOne;

// Only submit enlarged back faces to the main camera. The scene depth hides
// the interior and intervening walls. Never edit a game's renderer or its block.
internal static class WildOutline
{
	private readonly struct Part(Renderer source, Mesh mesh, int submesh, Color color, bool rarity, float distance)
	{
		internal readonly Renderer Source = source;
		internal readonly Mesh Mesh = mesh;
		internal readonly int Submesh = submesh;
		internal readonly Color Color = color;
		internal readonly bool Rarity = rarity;
		internal readonly float Distance = distance;
	}

	private const int MaxDraws = 96;
	private const int MaxTriangles = 120000;
	private static readonly List<Part> Parts = new();
	private static readonly List<Renderer> Renderers = new();
	private static readonly List<Material> Materials = new();
	private static readonly List<Mesh> Baked = new();
	private static readonly Plane[] Planes = new Plane[6];
	private static int bakedCount;
	private static Material outline;
	private static MaterialPropertyBlock properties;
	private static bool unavailable;

	internal static void Clear()
	{
		Parts.Clear();
		bakedCount = 0;
	}

	internal static void Reset()
	{
		foreach (var mesh in Baked) Object.Destroy(mesh);
		Baked.Clear();
		if (outline) Object.Destroy(outline);
		outline = null;
		properties = null;
		unavailable = false;
	}

	internal static void Add(Behaviour target, float distance)
	{
		var color = target switch
		{
			Container => new Color(.51f, .79f, .89f),
			Pickable => new Color(.68f, .84f, .39f),
			_ => new Color(1f, .76f, .34f)
		};
		if (!WildRarity.Resolve(target, ref color, out var rarity)) return;

		// On berry bushes only the fruit disappears when harvested.
		Component root = target is Pickable plant && plant.m_hideWhenPicked && plant.m_hideWhenPicked.activeInHierarchy
			? plant.m_hideWhenPicked.transform : target;
		root.GetComponentsInChildren(false, Renderers);
		foreach (var source in Renderers)
		{
			if (!source || !source.enabled || source.forceRenderingOff || source.isPartOfStaticBatch) continue;
			Mesh mesh;
			if (source is MeshRenderer && source.TryGetComponent<MeshFilter>(out var filter)) mesh = filter.sharedMesh;
			else if (source is SkinnedMeshRenderer skin && skin.isVisible && skin.sharedMesh && bakedCount < 4)
			{
				// Rare animated loot: sample at scan cadence, never bake every frame.
				if (bakedCount == Baked.Count) Baked.Add(new Mesh { hideFlags = HideFlags.HideAndDontSave });
				mesh = Baked[bakedCount++];
				skin.BakeMesh(mesh);
			}
			else continue;
			if (!mesh) continue;
			source.GetSharedMaterials(Materials);
			int count = Mathf.Min(mesh.subMeshCount, Materials.Count);
			for (int i = 0; i < count; i++)
			{
				// Exclude transparent effects, including particle cards and additive glows.
				if (!Materials[i] || Materials[i].renderQueue > 2500 || mesh.GetTopology(i) != MeshTopology.Triangles) continue;
				Parts.Add(new Part(source, mesh, i, color, rarity, distance));
			}
		}
		Renderers.Clear();
		Materials.Clear();
	}

	internal static void Sort() => Parts.Sort(static (a, b) => a.Distance.CompareTo(b.Distance));

	private static bool PrepareMaterial()
	{
		if (outline) return true;
		var shader = Shader.Find("Hidden/Internal-Colored");
		if (!shader || !shader.isSupported)
		{
			unavailable = true;
			AllInOnePlugin.Log.LogWarning("Wild outlines unavailable: Hidden/Internal-Colored is not supported.");
			return false;
		}
		outline = new Material(shader) { hideFlags = HideFlags.HideAndDontSave, renderQueue = 2990 };
		outline.SetInt("_Cull", (int)CullMode.Front);
		outline.SetInt("_ZTest", (int)CompareFunction.LessEqual);
		outline.SetInt("_ZWrite", 0);
		outline.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
		outline.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
		properties = new MaterialPropertyBlock();
		return true;
	}

	internal static void Draw()
	{
		if (Parts.Count == 0 || unavailable) return;
		var camera = Utils.GetMainCamera();
		if (!camera || camera.pixelHeight <= 0 || !PrepareMaterial()) return;
		GeometryUtility.CalculateFrustumPlanes(camera, Planes);
		var view = camera.worldToCameraMatrix;
		float pixel = 2f / (camera.pixelHeight * Mathf.Abs(camera.projectionMatrix.m11));
		float breath = .5f + .5f * Mathf.Sin(Time.unscaledTime * (2f * Mathf.PI / 2.8f));
		var parameters = new RenderParams(outline)
		{
			camera = camera, matProps = properties, shadowCastingMode = ShadowCastingMode.Off,
			receiveShadows = false, lightProbeUsage = LightProbeUsage.Off, reflectionProbeUsage = ReflectionProbeUsage.Off
		};
		// In a crowd reserve a draw for each contour before spending two on its halo.
		int draws = 0, triangles = 0, spare = MaxDraws - Parts.Count;
		foreach (var part in Parts)
		{
			var source = part.Source;
			if (!source || !source.enabled || !source.isVisible || source.forceRenderingOff ||
				!source.gameObject.activeInHierarchy || !part.Mesh || part.Submesh >= part.Mesh.subMeshCount) continue;
			var bounds = source.bounds;
			if (!GeometryUtility.TestPlanesAABB(Planes, bounds)) continue;
			float depth = -view.MultiplyPoint3x4(bounds.center).z;
			if (depth <= camera.nearClipPlane) continue;
			int cost = (int)(part.Mesh.GetIndexCount(part.Submesh) / 3);
			if (cost <= 0 || triangles + cost > MaxTriangles) continue;
			parameters.layer = source.gameObject.layer;
			parameters.worldBounds = bounds;
			var matrix = source.localToWorldMatrix;
			var local = part.Mesh.bounds;
			var size = matrix.lossyScale;
			float unit = pixel * (camera.orthographic ? 1f : depth);
			// One quiet rim for Epic Loot. Its own beam and particles supply the glow.
			int layers = !part.Rarity && spare >= 2 && triangles + cost * 3 <= MaxTriangles ? 3 : 1;
			spare -= layers - 1;
			for (int layer = 0; layer < layers; layer++)
			{
				float pixels = layer == 0 ? (part.Rarity ? 1f : 1.25f) : layer == 1 ? 2.25f : 3.6f;
				var color = part.Color;
				color.a = layer == 0 ? (part.Rarity ? .48f : .70f) : (layer == 1 ? .12f : .055f) * (.65f + .7f * breath);
				properties.SetColor(ShaderProps._Color, color);
				var shell = Expand(local, size, unit * pixels);
				Graphics.RenderMesh(parameters, part.Mesh, part.Submesh, matrix * shell);
			}
			triangles += cost * layers;
			draws += layers;
			if (draws == MaxDraws || triangles == MaxTriangles) break;
		}
	}

	// Scale around the mesh centre, not the prefab pivot. Correct each axis for
	// world scale and cap expansion on wafer-thin meshes and distant tiny drops.
	private static Matrix4x4 Expand(Bounds bounds, Vector3 scale, float width)
	{
		var e = Vector3.Scale(bounds.extents, scale);
		float Factor(float extent) => 1f + Mathf.Min(.75f, width / Mathf.Max(.001f, Mathf.Abs(extent)));
		var expansion = new Vector3(Factor(e.x), Factor(e.y), Factor(e.z));
		var result = Matrix4x4.Scale(expansion);
		var offset = bounds.center - Vector3.Scale(bounds.center, expansion);
		result.m03 = offset.x;
		result.m13 = offset.y;
		result.m23 = offset.z;
		return result;
	}
}
