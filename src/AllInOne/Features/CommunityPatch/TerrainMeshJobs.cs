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
	internal static bool ColorsCompatible => colors;
	internal static bool BakeCompatible => bake;
	private static VertexGrid near, far;
	private static bool serialDistant;
	private static VertexGrid.EdgeColor edge;

	internal static void Reset()
	{
		bake = colors = serialDistant = false;
		edge = null;
		near = far = null;
	}

	// These outer hooks still execute in Harmony's original order. Only the
	// numeric loop inside RebuildRenderMesh and the collider handoff change.
	internal static bool KnownWrapper(string target, string owner, MethodInfo method)
	{
		var type = method?.DeclaringType;
		if (type == null) return false;
		return (target, owner, type.FullName, method.Name) switch
		{
			("RebuildRenderMesh", "shudnal.Seasons", "Seasons.Heightmap_RebuildRenderMesh_TerrainColor", "Prefix" or "Finalizer") or
			("RebuildRenderMesh", "shudnal.Seasons", "Seasons.Heightmap_RebuildRenderMesh_UpdateProtectedHmap", "Postfix")
				=> ModHooks.Matches(owner, "1.11.0", type.Assembly),
			("RebuildRenderMesh", ModHooks.Trader, "ImmersiveTrader.Components.MokraGroundColours", "Postfix") or
			("RebuildCollisionMesh", ModHooks.Trader, "HypnoCode.ItIsle.LevPatches+Cut", "Postfix")
				=> QueryHooks.KnownTrader(type.Assembly),
			_ => false
		};
	}

	private static bool Wrappers(MethodInfo method)
	{
		if (method == null) return false;
		var info = Harmony.GetPatchInfo(method);
		if (info == null) return true;
		foreach (var patch in info.Transpilers)
			if (patch.owner != AllInOnePlugin.PluginGuid) return false;
		foreach (var group in new[] { info.Prefixes, info.Postfixes, info.Finalizers })
			foreach (var patch in group)
				if (patch.owner != AllInOnePlugin.PluginGuid && !KnownWrapper(method.Name, patch.owner, patch.PatchMethod)) return false;
		return info.ILManipulators.Count == 0;
	}

	internal static bool SeasonColors(Patches info, bool interpolated, out VertexGrid.EdgeColor callback)
	{
		callback = null;
		if (info == null) return true;
		if (info.Transpilers.Count != 0 || info.ILManipulators.Count != 0 || info.Finalizers.Count != 0) return false;
		// Harmony can retain a method entry after the last patch is removed.
		if (info.Prefixes.Count == 0 && info.Postfixes.Count == 0) return true;
		if (info.Prefixes.Count != (interpolated ? 0 : 1) || info.Postfixes.Count != 1) return false;
		var patch = info.Postfixes[0];
		var method = patch.PatchMethod;
		var type = method?.DeclaringType;
		if (patch.owner != "shudnal.Seasons" || type == null || method.Name != "Postfix" ||
			!ModHooks.Matches(patch.owner, "1.11.0", type.Assembly)) return false;
		if (!interpolated)
			return type.FullName == "Seasons.Heightmap_GetBiomeColor_TerrainColor" &&
				info.Prefixes[0].owner == patch.owner && info.Prefixes[0].PatchMethod.DeclaringType == type &&
				info.Prefixes[0].PatchMethod.Name == "Prefix";
		if (type.FullName != "Seasons.Heightmap_GetBiomeColor_BiomesEdgeFix") return false;
		callback = Delegate.CreateDelegate(typeof(VertexGrid.EdgeColor), method, false) as VertexGrid.EdgeColor;
		return callback != null;
	}

	internal static void Check()
	{
		Reset();
		if (CpuWork.Limit < 2) return;
		var render = QueryHooks.Unique(typeof(Heightmap), "RebuildRenderMesh");
		const BindingFlags flags = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static |
			BindingFlags.Public | BindingFlags.NonPublic;
		MethodInfo ColorMethod(params Type[] args) => typeof(Heightmap).GetMethod("GetBiomeColor", flags, null, args, null);
		var blend = ColorMethod(typeof(float), typeof(float));
		var sector = ColorMethod(typeof(BiomeSector));
		var biome = ColorMethod(typeof(Heightmap.Biome));
		// Identify the failed guard. Reporting every wrapper on the render method
		// alone also implicates unrelated mods when only a helper has changed.
		string rejected = null;
		if (!colorHook) rejected = nameof(AllInOne_Render);
		else if (!Wrappers(render)) rejected = nameof(Wrappers);
		else if (blend?.GetMethodBody()?.GetILAsByteArray().Length != 157 ||
			!SeasonColors(Harmony.GetPatchInfo(blend), true, out edge)) rejected = "GetBiomeColor(float,float)";
		else if (sector?.GetMethodBody()?.GetILAsByteArray().Length != 83 ||
			!QueryHooks.Exclusive(sector)) rejected = "GetBiomeColor(BiomeSector)";
		else if (biome?.GetMethodBody()?.GetILAsByteArray().Length != 176 ||
			!SeasonColors(Harmony.GetPatchInfo(biome), false, out _)) rejected = "GetBiomeColor(Biome)";
		else if (!QueryHooks.Exclusive(typeof(DUtils).GetMethod("SmoothStep", flags, null,
			new[] { typeof(float), typeof(float), typeof(float) }, null))) rejected = "DUtils.SmoothStep";
		colors = rejected == null;
		serialDistant = colors && (!QueryHooks.Exclusive(biome) || !BiomeMap.CompatibleSamplers(render));
		bake = colors && bakeHook && Wrappers(QueryHooks.Unique(typeof(Heightmap), "RebuildCollisionMesh")) &&
			Wrappers(QueryHooks.Unique(typeof(Heightmap), "Regenerate"));
		if (!colors) QueryHooks.Warn(typeof(Heightmap), "RebuildRenderMesh", rejected);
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

	// HarmonyX treats a method named Prepare as the registration guard for
	// both transpilers. This callback needs a live tile and runs inside the loop.
	private static bool AllInOne_TryFillVertices(Heightmap tile, WorldGenerator source, Vector3 origin)
	{
		if (!Eligible(tile)) return false;
		VertexGrid grid;
		Color32[] output;
		bool entered = false;
		try
		{
			int width = tile.m_width;
			if (tile.m_isDistantLod)
			{
				var map = source?.m_world?.m_biomeData;
				if (map == null || !map.IsReady) return false;
				if (!serialDistant && !CpuWork.TryEnter()) return false;
				entered = !serialDistant;
				grid = Grid(ref far, width);
				grid.Distant(source, origin, tile.m_scale, serialDistant ? 1 : CpuWork.Limit);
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
			output = edge != null && !tile.m_isDistantLod ? grid.SeasonColors(tile, edge) : grid.Colors;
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
		Heightmap.s_tempColors.AddRange(output);
		return true;
	}

	[HarmonyTranspiler, HarmonyPatch("RebuildCollisionMesh")]
	private static IEnumerable<CodeInstruction> AllInOne_Collision(IEnumerable<CodeInstruction> instructions, MethodBase original)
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
	private static IEnumerable<CodeInstruction> AllInOne_Render(IEnumerable<CodeInstruction> instructions,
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
			new(OpCodes.Call, QueryHooks.Unique(typeof(TerrainMeshJobs), nameof(AllInOne_TryFillVertices))), new(OpCodes.Brtrue, done)
		});
		colorHook = true;
		return code;
	}
}
