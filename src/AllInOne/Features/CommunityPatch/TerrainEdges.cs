using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;
using static AllInOne.CommunityPatch.Client.MeshEdits;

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
		internal Color32[] Colors, PaintedRing;
		internal Texture2D PaintSource;
		internal uint SourceRevision, OverlayRevision;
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
	private static readonly Color32[] PaintRing = new Color32[4 * 256];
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
		tile.PaintedRing = null;
		tile.PaintSource = null;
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

	internal static void Tick(long deadline, bool guarantee)
	{
		if (Work.Count == 0 || !DisplayWork.MayStart(deadline, guarantee)) return;
		using var sample = PerformanceMetrics.Measure(WorkKind.Terrain);
		for (int i = 0; i < 4 && Work.Count > 0; i++)
		{
			var tile = Work.Dequeue();
			if (!tile.Map) continue;
			try
			{
				bool capturedMesh = tile.Geometry;
				if (capturedMesh || tile.Paint) Capture(tile);
				tile.Queued = false;
				Apply(tile, capturedMesh);
			}
			catch (Exception e)
			{
				tile.Failed = true;
				tile.Skirt?.Destroy();
				Release(tile);
				if (!reported) AllInOnePlugin.Log.LogWarning(string.Format("Could not blend this terrain tile. Keeping its original appearance. Reason: {0}", e.Message));
				reported = true;
			}
			if (PerformanceMetrics.Enabled) PerformanceMetrics.Count(WorkKind.Terrain, 1, pending: Work.Count);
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
		// A regeneration may have changed interior pixels even with an identical ring.
		t.PaintSource = null;
		t.Captured = true;
		t.Geometry = t.Paint = false;
		if (geometryChanged || paintChanged) Nearby(t, true, geometryChanged);
	}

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

	private static void Apply(Tile t, bool capturedMesh)
	{
		if (!t.Mesh || !t.Map.m_materialInstance || !t.Map.m_paintMask) return;
		var texture = t.Map.m_materialInstance.GetTexture(Heightmap.s_shaderPropertyClearedMaskTex);
		bool canPaint = texture == t.Map.m_paintMask || texture == t.Overlay;
		if (t.Tint) { Tint(t); t.Tint = false; }
		Nearby(t, false);
		int w = t.Width;
		bool geometry = false, paint = false, skirt = false, adjusted = false;
		MeshEdits edits = default;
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
				if (!geometry && !capturedMesh)
				{
					t.Mesh.GetVertices(Vertices);
					t.Mesh.GetNormals(Normals);
					t.Mesh.GetTangents(Tangents);
				}
				geometry = true;
				edits.Write(Vertices, Normals, Tangents, z * (w + 1) + x, value.Y, value.Normal, value.Tangent);
			}
			PaintRing[i] = value.Paint;
			paint |= canPaint && !Same(raw.Paint, value.Paint);
		}
		if (geometry)
		{
			if (edits.Positions) t.Mesh.SetVertices(Vertices);
			if (edits.Normals) t.Mesh.SetNormals(Normals);
			if (edits.Tangents) t.Mesh.SetTangents(Tangents);
			t.Adjusted = adjusted;
		}
		if (t.Reconcile && skirt)
		{
			if (!geometry && !capturedMesh) t.Mesh.GetVertices(Vertices);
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
			var source = t.Map.m_paintMask;
			// Only a neighbour notification can reuse the previous upload.
			if (t.Overlay && texture == t.Overlay && source == t.PaintSource &&
				source.updateCount == t.SourceRevision && t.Overlay.updateCount == t.OverlayRevision &&
				Matches(t.PaintedRing, PaintRing, t.Raw.Length)) return;
			if (!t.Overlay) t.Overlay = Object.Instantiate(source);
			else t.Overlay.SetPixels32(source.GetPixels32());
			for (int i = 0; i < t.Raw.Length; ++i)
			{
				if (Same(t.Raw[i].Paint, PaintRing[i])) continue;
				Point(i, w, out int x, out int z);
				t.Overlay.SetPixel(x, z, PaintRing[i]);
			}
			t.Overlay.Apply();
			if (texture != t.Overlay) t.Map.m_materialInstance.SetTexture(Heightmap.s_shaderPropertyClearedMaskTex, t.Overlay);
			t.PaintedRing ??= new Color32[t.Raw.Length];
			Array.Copy(PaintRing, t.PaintedRing, t.Raw.Length);
			t.PaintSource = source;
			t.SourceRevision = source.updateCount;
			t.OverlayRevision = t.Overlay.updateCount;
		}
	}

	private static void Tint(Tile t)
	{
		var original = t.Colors;
		bool shine = Rules.Shine.Value, coast = Rules.Shore.Value;
		if (!coast && !shine)
		{
			if (original != null) t.Mesh.colors32 = original;
			t.Colors = null;
			return;
		}
		t.Mesh.GetColors(Colors);
		if (MeshEdits.Tint(Colors, ref t.Colors, t.Width, shine, coast, Rules.ShoreWidth.Value,
			Rules.ForestWidth.Value, Rules.Ground.Value == ShoreGround.Ashlands))
			t.Mesh.SetColors(Colors);
	}
}
