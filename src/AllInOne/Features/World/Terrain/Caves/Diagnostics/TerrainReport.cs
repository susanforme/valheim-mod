using System;
using System.Collections.Generic;
using HarmonyLib;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllInOne.Terrain.Caves.Diagnostics;

internal static class TerrainReport
{
	private static readonly (Type Type, string Method)[] Targets =
	{
		(typeof(TerrainOp), "Awake"), (typeof(TerrainComp), "ApplyOperation"),
		(typeof(TerrainComp), "InternalDoOperation"), (typeof(TerrainComp), "ApplyToHeightmap"),
		(typeof(TerrainModifier), "Awake"), (typeof(Attack), "SpawnOnHitTerrain"),
		(typeof(Heightmap), "ApplyModifiers"), (typeof(Heightmap), "RebuildCollisionMesh")
	};

	internal static IEnumerable<string> PatchesAt(Vector3 position)
	{
		yield return Loc.T("cave.report.here", VoxelWorld.IsCarvedZoneAt(position),
			VoxelWorld.IsCarvedGroundAt(position), VoxelWorld.HasSavedOpsAt(position));
		var others = new HashSet<string>();
		foreach (var (type, name) in Targets)
		{
			var target = AccessTools.Method(type, name);
			string id = type.Name + "." + name;
			if (target == null) { yield return Loc.T("cave.report.missing", id); continue; }
			var info = Harmony.GetPatchInfo(target);
			var labels = new List<string>();
			bool shared = false;
			void Collect(IEnumerable<Patch> patches, string kind)
			{
				foreach (var patch in patches)
				{
					labels.Add($"{patch.owner} ({kind})");
					if (patch.owner == AllInOnePlugin.PluginGuid) continue;
					shared = true;
					others.Add(patch.owner);
				}
			}
			if (info != null)
			{
				Collect(info.Prefixes, "Prefix");
				Collect(info.Postfixes, "Postfix");
				Collect(info.Transpilers, "Transpiler");
				Collect(info.Finalizers, "Finalizer");
			}
			yield return labels.Count == 0 ? Loc.T("cave.report.none", id) : id + "  " + string.Join(", ", labels);
			if (shared) yield return Loc.T("cave.report." + name);
		}
		yield return others.Count == 0 ? Loc.T("cave.report.alone") : Loc.T("cave.report.shared", string.Join(", ", others));
	}

	internal static IEnumerable<string> Meshes(Heightmap map)
	{
		if (!map) { yield return Loc.T("cave.command.noMap"); yield break; }
		yield return Loc.T("cave.report.map", map.transform.position, map.m_width, map.m_scale);
		yield return Describe(map.m_renderMesh);
		yield return Describe(map.m_meshRenderer);
		var material = map.m_materialInstance;
		if (material && material.shader)
		{
			yield return Loc.T("cave.report.material", material.name, material.shader.name);
			int count = 0;
			for (int i = 0; i < material.shader.GetPropertyCount() && count < 6; i++)
			{
				if (material.shader.GetPropertyType(i) != ShaderPropertyType.Texture) continue;
				var name = material.shader.GetPropertyName(i);
				var texture = material.GetTexture(name);
				if (!texture) continue;
				yield return Loc.T("cave.report.texture", name, texture.name, texture.wrapModeU, texture.wrapModeV);
				count++;
			}
		}
		var zone = VoxelWorld.GetZone(map);
		if (zone == null) { yield return Loc.T("cave.command.noZone"); yield break; }
		int shown = 0;
		foreach (var mesh in zone.DebugChunkMeshes())
		{
			yield return Describe(mesh);
			if (++shown == 2) break;
		}
		yield return Describe(zone.DebugFirstChunkRenderer());
		yield return zone.DebugSurfaceInfo();
	}

	private static string Describe(Mesh mesh) => mesh ? Loc.T("cave.report.mesh", mesh.name, mesh.vertexCount,
		mesh.triangles.Length / 3, mesh.normals.Length, mesh.colors32.Length, mesh.tangents.Length,
		mesh.uv.Length, mesh.uv2.Length) : Loc.T("cave.report.noMesh");

	private static string Describe(MeshRenderer renderer)
	{
		if (!renderer) return Loc.T("cave.report.noMesh");
		var block = new MaterialPropertyBlock();
		renderer.GetPropertyBlock(block);
		return Loc.T("cave.report.renderer", renderer.name, renderer.shadowCastingMode, renderer.receiveShadows,
			renderer.lightProbeUsage, renderer.reflectionProbeUsage, renderer.enabled, block.GetFloat(Shader.PropertyToID("_LodHideDistance")));
	}

	internal static void Seams(Vector3 position, float tolerance, Action<string> print)
	{
		SeamDiagnostics.WeldTolerance = Mathf.Clamp(tolerance, .00001f, 1f);
		var holes = SeamDiagnostics.Analyze(position, 24f, out int zones, out int edges);
		print(Loc.T("cave.report.seams", SeamDiagnostics.WeldTolerance, zones, edges, holes.Count));
		for (int i = 0; i < SeamDiagnostics.Zones.Count; i++)
			print(Loc.T("cave.report.zone", i, SeamDiagnostics.Zones[i]));
		for (int i = 0; i < holes.Count && (i < 8 || AllInOnePlugin.Log.InfoEnabled); i++)
		{
			var hole = holes[i];
			var indices = new List<int>();
			for (int j = 0; j < SeamDiagnostics.Zones.Count; j++)
				if ((hole.ZoneMask & (1 << j)) != 0) indices.Add(j);
			string line = Loc.T("cave.report.edge", hole.Uses, string.Join("+", indices), hole.Start, hole.End);
			AllInOnePlugin.Log.LogInfo(line);
			if (i < 8) print(line);
		}
	}
}
