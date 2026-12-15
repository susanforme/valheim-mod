using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Threading.Tasks;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

[HarmonyPatch(typeof(Heightmap))]
internal static class TerrainMeshJobs
{
	private static bool bakeHook, colorHook, bake, colors;
	private static VertexGrid near, far;

	internal static void Reset()
	{
		bake = colors = false;
		near = far = null;
	}

	internal static void Check()
	{
		Reset();
		if (CpuWork.Limit < 2) return;
		var render = QueryHooks.Unique(typeof(Heightmap), "RebuildRenderMesh");
		colors = colorHook && QueryHooks.Exclusive(render) && BiomeMap.CompatibleSamplers(render);
		const BindingFlags flags = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static |
			BindingFlags.Public | BindingFlags.NonPublic;
		bool SafeColor(int size, params Type[] args)
		{
			var method = typeof(Heightmap).GetMethod("GetBiomeColor", flags, null, args, null);
			return method?.GetMethodBody()?.GetILAsByteArray().Length == size && QueryHooks.Exclusive(method);
		}
		colors &= SafeColor(157, typeof(float), typeof(float)) && SafeColor(83, typeof(BiomeSector)) &&
			SafeColor(176, typeof(Heightmap.Biome));
		bake = colors && bakeHook && QueryHooks.Exclusive(QueryHooks.Unique(typeof(Heightmap), "RebuildCollisionMesh")) &&
			QueryHooks.Exclusive(QueryHooks.Unique(typeof(Heightmap), "Regenerate"));
		if (!colors) QueryHooks.Warn(typeof(Heightmap), "RebuildRenderMesh");
		else if (!bake) QueryHooks.Warn(typeof(Heightmap), "RebuildCollisionMesh");
	}

	// The worker never owns a Unity object. Always join, even if preparing colors
	// fails, before assigning, reusing or releasing the collision mesh.
	internal static void Overlap(Action cook, Action prepare)
	{
		var task = Task.Run(cook);
		try { prepare(); }
		finally { task.GetAwaiter().GetResult(); }
	}

	private static bool Eligible(Heightmap tile) =>
		colors && tile.m_width is >= 32 and <= 256 && Rules.VertexColors.Active();

	private static VertexGrid Grid(ref VertexGrid grid, int width) =>
		grid != null && grid.Width == width ? grid : grid = new VertexGrid(width);

	// On small grids and flat palettes there is little CPU work to overlap
	// with baking. Assign the original mesh directly in those cases.
	internal static bool CanOverlap(int width, VertexPalette palette, VertexGrid previous) =>
		width >= 64 && !palette.Uniform &&
		(previous == null || previous.Width != width || !previous.Ready(palette));

	private static void Cook(int id, MeshColliderCookingOptions options, int width, VertexPalette palette) =>
		Overlap(() => Physics.BakeMesh(id, false, options),
			() => Grid(ref near, width).Nearby(palette, CpuWork.Limit - 1));

	private static void Assign(MeshCollider collider, Mesh mesh, Heightmap tile)
	{
		if (bake && tile.m_width >= 64 && !tile.m_isDistantLod && Eligible(tile) && Rules.MeshBake.Active() &&
			mesh.isReadable && !collider.convex && CpuWork.TryEnter())
		{
			try
			{
				var palette = VertexPalette.Capture(tile.m_cornerBiomes);
				int width = tile.m_width;
				if (CanOverlap(width, palette, near))
					Cook(mesh.GetInstanceID(), collider.cookingOptions, width, palette);
			}
			catch (Exception)
			{
				bake = false;
				CpuWork.ReportFailure("Physics.BakeMesh");
			}
			finally { CpuWork.Leave(); }
		}
		collider.sharedMesh = mesh;
	}

	private static bool Prepare(Heightmap tile, WorldGenerator source, Vector3 origin)
	{
		if (!Eligible(tile)) return false;
		VertexGrid grid;
		bool entered = false;
		try
		{
			int width = tile.m_width;
			if (tile.m_isDistantLod)
			{
				var map = source?.m_world?.m_biomeData;
				if (map == null || !map.IsReady || !CpuWork.TryEnter()) return false;
				entered = true;
				grid = Grid(ref far, width);
				grid.Distant(source, origin, tile.m_scale, CpuWork.Limit);
				if (source.m_world.m_biomeData != map || !map.IsReady) return false;
			}
			else
			{
				var palette = VertexPalette.Capture(tile.m_cornerBiomes);
				grid = near;
				if (grid == null || grid.Width != width || !grid.Ready(palette))
				{
					if (!CpuWork.TryEnter()) return false;
					entered = true;
					grid = Grid(ref near, width);
					grid.Nearby(palette, CpuWork.Limit);
				}
			}
		}
		catch (Exception)
		{
			Reset();
			CpuWork.ReportFailure("Heightmap.RebuildRenderMesh");
			return false;
		}
		finally { if (entered) CpuWork.Leave(); }

		// The original method has cleared both lists. Publish only a complete grid.
		Heightmap.s_tempUVs.AddRange(grid.UVs);
		Heightmap.s_tempColors.AddRange(grid.Colors);
		return true;
	}

	[HarmonyTranspiler, HarmonyPatch("RebuildCollisionMesh")]
	private static IEnumerable<CodeInstruction> Collision(IEnumerable<CodeInstruction> instructions, MethodBase original)
	{
		var code = new List<CodeInstruction>(instructions);
		bakeHook = false;
		var setter = typeof(MeshCollider).GetProperty(nameof(MeshCollider.sharedMesh)).SetMethod;
		int at = code.FindIndex(op => op.Calls(setter));
		if (original.GetMethodBody()?.GetILAsByteArray().Length != 582 || at < 4 ||
			code.FindLastIndex(op => op.Calls(setter)) != at || code[at].labels.Count != 0 || code[at].blocks.Count != 0 ||
			code[at - 1].operand is not FieldInfo { Name: "m_collisionMesh" } ||
			code[at - 3].operand is not FieldInfo { Name: "m_collider" }) return code;
		code[at] = new CodeInstruction(OpCodes.Call, QueryHooks.Unique(typeof(TerrainMeshJobs), nameof(Assign)));
		code.Insert(at, new CodeInstruction(OpCodes.Ldarg_0));
		bakeHook = true;
		return code;
	}

	[HarmonyTranspiler, HarmonyPatch("RebuildRenderMesh")]
	private static IEnumerable<CodeInstruction> Render(IEnumerable<CodeInstruction> instructions,
		ILGenerator generator, MethodBase original)
	{
		var code = new List<CodeInstruction>(instructions);
		colorHook = false;
		var body = original.GetMethodBody();
		if (body?.GetILAsByteArray().Length != 582 || body.LocalVariables.Count < 3 ||
			body.LocalVariables[0].LocalType != typeof(WorldGenerator) || body.LocalVariables[2].LocalType != typeof(Vector3) ||
			body.ExceptionHandlingClauses.Count != 0) return code;
		int begin = code.FindIndex(op => op.operand is FieldInfo { Name: "s_tempColors" }) + 2;
		int end = code.FindIndex(op => op.operand is MethodInfo { Name: "GetVertices" }) - 3;
		if (begin < 2 || end <= begin || code[begin - 1].operand is not MethodInfo { Name: "Clear" } ||
			code[begin].opcode != OpCodes.Ldc_I4_0 || code[end].opcode != OpCodes.Ldarg_0 ||
			code[end + 1].operand is not FieldInfo { Name: "m_collisionMesh" } ||
			code.GetRange(begin, end - begin).FindAll(op => op.operand is MethodInfo { Name: "GetBiomeColor" }).Count != 2)
			return code;
		var done = generator.DefineLabel();
		code[end].labels.Add(done);
		code.InsertRange(begin, new CodeInstruction[] {
			new(OpCodes.Ldarg_0), new(OpCodes.Ldloc_0), new(OpCodes.Ldloc_2),
			new(OpCodes.Call, QueryHooks.Unique(typeof(TerrainMeshJobs), nameof(Prepare))), new(OpCodes.Brtrue, done)
		});
		colorHook = true;
		return code;
	}
}
