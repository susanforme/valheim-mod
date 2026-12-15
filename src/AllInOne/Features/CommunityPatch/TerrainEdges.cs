using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AllInOne.CommunityPatch.Client;

// Keep an unmodified ring for each tile. No writes to TerrainComp, collision meshes,
// m_heights or m_paintMask. Tools and world saves continue to see the original data.
[HarmonyPatch(typeof(Heightmap))]
internal static class TerrainEdges
{
	private struct Edge
	{
		internal float Y;
		internal Vector3 Normal;
		internal Vector4 Tangent;
		internal Color32 Paint;
	}

	private sealed class Tile
	{
		internal Heightmap Map;
		internal Mesh Mesh;
		internal Vector2Int Center;
		internal int Width, Span;
		internal Edge[] Raw;
		internal Color32[] Colors;
		internal Texture2D Overlay;
		internal TerrainSkirt Skirt;
		internal bool Captured, Failed;
		internal bool Queued, Geometry, Paint, Tint, Adjusted, Reconcile;
	}

	private static readonly Dictionary<Vector2Int, Tile> Tiles = new();
	private static readonly Dictionary<Heightmap, Tile> Instances = new();
	private static readonly Queue<Tile> Work = new();
	private static readonly Tile[] Neighbours = new Tile[9];
	private static readonly List<Vector3> Vertices = new(), Normals = new();
	private static readonly List<Vector4> Tangents = new();
	private static readonly List<Color32> Colors = new();
	private static readonly float[] Drops = new float[4 * 256];
	private static bool reported;

	internal static void Configure()
	{
		Rules.HeightEdges.SettingChanged += Changed;
		Rules.PaintEdges.SettingChanged += Changed;
		Rules.Normals.SettingChanged += Changed;
		Rules.Shore.SettingChanged += Changed;
		Rules.Shine.SettingChanged += Changed;
		Rules.ShoreWidth.SettingChanged += Changed;
		Rules.ForestWidth.SettingChanged += Changed;
		Rules.Ground.SettingChanged += Changed;
	}

	private static void Changed(object sender, EventArgs args)
	{
		foreach (var tile in Tiles.Values)
		{
			tile.Tint = tile.Reconcile = true;
			Enqueue(tile);
		}
	}

	private static void Enqueue(Tile tile)
	{
		if (tile.Queued || tile.Failed) return;
		tile.Queued = true;
		Work.Enqueue(tile);
	}

	private static void Nearby(Tile tile, bool notify, bool geometry = false)
	{
		int n = 0;
		for (int z = -1; z <= 1; z++)
		for (int x = -1; x <= 1; x++)
		{
			var pos = tile.Center + new Vector2Int(x * tile.Span, z * tile.Span);
			if (Tiles.TryGetValue(pos, out var other) && other.Width == tile.Width && other.Span == tile.Span)
			{
				if (notify)
				{
					other.Reconcile |= geometry;
					Enqueue(other);
				}
				Neighbours[n] = other;
			}
			else Neighbours[n] = null;
			n++;
		}
	}

	// Full rebuilds and paint-only edits both run through Regenerate, including
	// DirtyHoe, terrain operations and pasted blueprint terrain. Coalesce by tile.
	[HarmonyPostfix, HarmonyPatch("Regenerate")]
	private static void Updated(Heightmap __instance, bool __runOriginal)
	{
		var map = __instance;
		if (!__runOriginal || map.IsDistantLod || !map.isActiveAndEnabled || !map.m_renderMesh || !map.m_paintMask) return;
		int w = map.m_width;
		if (w < 2 || w > 256 || map.m_renderMesh == map.m_collisionMesh ||
			map.m_renderMesh.vertexCount != (w + 1) * (w + 1) ||
			map.m_paintMask.width != w + 1 || map.m_paintMask.height != w + 1) return;
		var p = map.transform.position;
		var center = new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.z));
		int span = Mathf.RoundToInt(w * map.m_scale);
		if (span < 1 || Mathf.Abs(w * map.m_scale - span) > 0.001f) return;
		if (Instances.TryGetValue(map, out var tile) && (tile.Width != w || tile.Center != center ||
			tile.Mesh != map.m_renderMesh || tile.Span != span))
		{
			Remove(map);
			tile = null;
		}
		if (tile == null)
		{
			if (Tiles.ContainsKey(center)) return;
			tile = new Tile { Map = map, Mesh = map.m_renderMesh, Width = w, Center = center, Span = span,
				Raw = new Edge[4 * w], Geometry = true };
			Instances.Add(map, tile);
			Tiles.Add(center, tile);
		}
		tile.Geometry |= map.m_regenRequest == Heightmap.RegenRequest.Full;
		tile.Paint = true;
		Enqueue(tile);
	}

	[HarmonyPrefix, HarmonyPatch("OnDisable")]
	private static void Remove(Heightmap __instance)
	{
		if (!Instances.TryGetValue(__instance, out var tile)) return;
		Instances.Remove(__instance);
		Tiles.Remove(tile.Center);
		tile.Skirt?.Destroy();
		Release(tile);
		Nearby(tile, true, true);
		tile.Map = null;
	}

	private static void Release(Tile tile)
	{
		if (!tile.Overlay) return;
		var material = tile.Map ? tile.Map.m_materialInstance : null;
		if (material && material.GetTexture(Heightmap.s_shaderPropertyClearedMaskTex) == tile.Overlay)
			material.SetTexture(Heightmap.s_shaderPropertyClearedMaskTex, tile.Map.m_paintMask);
		Object.Destroy(tile.Overlay);
		tile.Overlay = null;
	}

	internal static void Reset()
	{
		foreach (var tile in Tiles.Values)
		{
			tile.Skirt?.Destroy();
			Release(tile);
		}
		Instances.Clear();
		Tiles.Clear();
		Work.Clear();
		Array.Clear(Neighbours, 0, 9);
		reported = false;
	}

	// Each corner occurs once. Opposite edges of neighbouring tiles run in reverse.
	internal static int Index(int x, int z, int w) =>
		z == 0 ? x : x == w ? w + z : z == w ? 3 * w - x : 4 * w - z;

	internal static void Point(int i, int w, out int x, out int z)
	{
		x = i < w ? i : i < 2 * w ? w : i < 3 * w ? 3 * w - i : 0;
		z = i < w ? 0 : i < 2 * w ? i - w : i < 3 * w ? w : 4 * w - i;
	}

	internal static void Tick(long deadline)
	{
		if (Work.Count == 0 || !FrameBudget.Available(deadline)) return;
		using var sample = PerformanceMetrics.Measure(WorkKind.Terrain);
		for (int i = 0; i < 4 && Work.Count > 0; i++)
		{
			var tile = Work.Dequeue();
			if (!tile.Map) continue;
			try
			{
				if (tile.Geometry || tile.Paint) Capture(tile);
				tile.Queued = false;
				Apply(tile);
			}
			catch (Exception e)
			{
				tile.Failed = true;
				tile.Skirt?.Destroy();
				Release(tile);
				if (!reported) AllInOnePlugin.Log.LogWarning(Loc.T("CommunityPatch.edges.fallback", e.Message));
				reported = true;
			}
			PerformanceMetrics.Count(WorkKind.Terrain, 1, pending: Work.Count);
			if (!FrameBudget.Available(deadline)) break;
		}
	}

	private static void Capture(Tile t)
	{
		int w = t.Width;
		if (t.Geometry)
		{
			t.Mesh.GetVertices(Vertices);
			t.Mesh.GetNormals(Normals);
			t.Mesh.GetTangents(Tangents);
			t.Colors = null;
			t.Adjusted = false;
			t.Reconcile = true;
			t.Tint = true;
		}
		bool geometryChanged = !t.Captured, paintChanged = false;
		for (int i = 0; i < t.Raw.Length; ++i)
		{
			Point(i, w, out int x, out int z);
			int v = z * (w + 1) + x;
			ref var edge = ref t.Raw[i];
			if (t.Geometry)
			{
				geometryChanged |= edge.Y != Vertices[v].y || edge.Normal != Normals[v] || edge.Tangent != Tangents[v];
				edge.Y = Vertices[v].y;
				edge.Normal = Normals[v];
				edge.Tangent = Tangents[v];
			}
			Color32 pixel = t.Map.m_paintMask.GetPixel(x, z);
			paintChanged |= !Same(edge.Paint, pixel);
			edge.Paint = pixel;
		}
		t.Captured = true;
		t.Geometry = t.Paint = false;
		if (geometryChanged || paintChanged) Nearby(t, true, geometryChanged);
	}

	private static bool Same(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;

	private static Edge Shared(Edge raw, int x, int z, int w, out float drop)
	{
		drop = 0;
		var normal = Vector3.zero;
		int count = 0;
		float sum = 0, min = float.MaxValue, max = float.MinValue;
		int r = 0, g = 0, b = 0, a = 0;
		// Visit the two or four contributors in the same world order from every tile.
		for (int dz = z == 0 ? -1 : 0; dz <= (z == w ? 1 : 0); ++dz)
		for (int dx = x == 0 ? -1 : 0; dx <= (x == w ? 1 : 0); ++dx)
		{
			var other = Neighbours[(dz + 1) * 3 + dx + 1];
			if (other == null || !other.Captured || other.Failed) continue;
			var edge = other.Raw[Index(x - dx * w, z - dz * w, w)];
			normal += edge.Normal;
			sum += edge.Y;
			min = Math.Min(min, edge.Y);
			max = Math.Max(max, edge.Y);
			r += edge.Paint.r;
			g += edge.Paint.g;
			b += edge.Paint.b;
			a += edge.Paint.a;
			count++;
		}
		if (count < 2) return raw;
		// A large step may be deliberate. Do not draw a new floor far from its collider.
		if (Rules.HeightEdges.Value)
		{
			if (max - min <= 0.25f) raw.Y = sum / count;
			else drop = raw.Y - min;
		}
		if (Rules.Normals.Value && normal.sqrMagnitude > 0.001f)
		{
			raw.Normal = normal.normalized;
			var tangent = new Vector3(raw.Normal.y, -raw.Normal.x, 0).normalized;
			raw.Tangent = new Vector4(tangent.x, tangent.y, tangent.z, raw.Tangent.w);
		}
		if (Rules.PaintEdges.Value) raw.Paint = new Color32((byte)(r / count), (byte)(g / count), (byte)(b / count), (byte)(a / count));
		return raw;
	}

	private static void Apply(Tile t)
	{
		if (!t.Mesh || !t.Map.m_materialInstance || !t.Map.m_paintMask) return;
		var texture = t.Map.m_materialInstance.GetTexture(Heightmap.s_shaderPropertyClearedMaskTex);
		bool canPaint = texture == t.Map.m_paintMask || texture == t.Overlay;
		if (t.Tint) { Tint(t); t.Tint = false; }
		Nearby(t, false);
		int w = t.Width;
		bool geometry = false, paint = false, skirt = false, adjusted = false;
		for (int i = 0; i < t.Raw.Length; ++i)
		{
			Point(i, w, out int x, out int z);
			var raw = t.Raw[i];
			var value = Shared(raw, x, z, w, out Drops[i]);
			skirt |= Drops[i] > 0;
			bool different = value.Y != raw.Y || value.Normal != raw.Normal || value.Tangent != raw.Tangent;
			adjusted |= different;
			if (t.Reconcile && (t.Adjusted || different))
			{
				if (!geometry)
				{
					t.Mesh.GetVertices(Vertices);
					t.Mesh.GetNormals(Normals);
					t.Mesh.GetTangents(Tangents);
					geometry = true;
				}
				int index = z * (w + 1) + x;
				var pos = Vertices[index];
				pos.y = value.Y;
				Vertices[index] = pos;
				Normals[index] = value.Normal;
				Tangents[index] = value.Tangent;
			}
			if (!canPaint || Same(raw.Paint, value.Paint)) continue;
			if (!paint)
			{
				if (!t.Overlay) t.Overlay = Object.Instantiate(t.Map.m_paintMask);
				else t.Overlay.SetPixels32(t.Map.m_paintMask.GetPixels32());
				paint = true;
			}
			t.Overlay.SetPixel(x, z, value.Paint);
		}
		if (geometry)
		{
			t.Mesh.SetVertices(Vertices);
			t.Mesh.SetNormals(Normals);
			t.Mesh.SetTangents(Tangents);
			t.Adjusted = adjusted;
		}
		if (t.Reconcile && skirt)
		{
			if (!geometry) t.Mesh.GetVertices(Vertices);
			t.Mesh.GetColors(Colors);
			t.Skirt ??= new TerrainSkirt(t.Map);
			t.Skirt.Build(w, Vertices, Colors, Drops);
		}
		else if (t.Reconcile && t.Skirt != null)
		{
			t.Skirt.Destroy();
			t.Skirt = null;
		}
		t.Reconcile = false;
		if (!paint) Release(t);
		else
		{
			t.Overlay.Apply();
			t.Map.m_materialInstance.SetTexture(Heightmap.s_shaderPropertyClearedMaskTex, t.Overlay);
		}
	}

	private static void Tint(Tile t)
	{
		if (t.Colors != null)
		{
			t.Mesh.colors32 = t.Colors;
			t.Colors = null;
		}
		if (!Rules.Shore.Value && !Rules.Shine.Value) return;
		t.Mesh.GetColors(Colors);
		int w = t.Width, last = Colors.Count - 1;
		if (last != (w + 1) * (w + 1) - 1) return;
		// True Ashlands and Mistlands encode multiple channels at one corner.
		// Do not reinterpret those biomes or a custom mod's packed texture IDs.
		int swamps = 0, plains = 0, forests = 0, protect = 0;
		for (int i = 0; i < 4; i++)
		{
			var c = Colors[(i & 1) * w + (i >> 1) * w * (w + 1)];
			int bit = 1 << i;
			if (c.r + c.g + c.b + c.a > 255) protect |= bit;
			else if (c.r == 255) swamps |= bit;
			else if (c.a == 255) plains |= bit;
			else if (c.b == 255) forests |= bit;
		}
		if (plains == 0 || (swamps | forests) == 0) return;
		float shore = Rules.ShoreWidth.Value, forest = Rules.ForestWidth.Value;
		bool ash = Rules.Ground.Value == ShoreGround.Ashlands;
		bool shine = Rules.Shine.Value, coast = Rules.Shore.Value;
		for (int z = 0; z <= w; z++)
		for (int x = 0; x <= w; x++)
		{
			int mask = (x == 0 ? 5 : x == w ? 10 : 15) & (z == 0 ? 3 : z == w ? 12 : 15);
			if ((mask & protect) != 0 || (mask & plains) == 0) continue;
			int index = z * (w + 1) + x;
			Color c = Colors[index];
			if (shine && (mask & forests) != 0) Blend(ref c.b, ref c.a, forest);
			if (coast && (mask & swamps) != 0)
			{
				float strip = Blend(ref c.r, ref c.a, shore);
				if (ash) { c.r += strip; c.a += strip; }
				else c.b += strip;
			}
			Color32 output = c;
			if (Same(output, Colors[index])) continue;
			t.Colors ??= Colors.ToArray();
			Colors[index] = output;
		}
		if (t.Colors != null) t.Mesh.SetColors(Colors);
	}

	internal static float Blend(ref float left, ref float right, float sharpness)
	{
		float total = left + right;
		float delta = (left - right) * sharpness;
		left = Mathf.Clamp(delta, 0, total);
		right = Mathf.Clamp(-delta, 0, total);
		return total - left - right;
	}
}
