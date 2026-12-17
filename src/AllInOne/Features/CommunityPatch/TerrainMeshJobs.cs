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
	private static bool bakeHook, colorHook, bake, colors, cacheIndices;
	internal static bool ColorsCompatible => colors;
	internal static bool BakeCompatible => bake;
	private static VertexGrid near, far;
	private static int[] nearIndices, farIndices;
	private static bool serialDistant;
	private static VertexGrid.EdgeColor edge;

	internal static void Reset()
	{
		bake = colors = serialDistant = cacheIndices = false;
		edge = null;
		near = far = null;
		nearIndices = farIndices = null;
	}

	// These outer hooks still execute in Harmony's original order. Only the
	// numeric loop inside RebuildRenderMesh and the collider handoff change.
	internal static bool KnownWrapper(string target, string owner, MethodInfo method)
	{
		var type = method?.DeclaringType;
		if (type == null) return false;
		return (target, owner, type.FullName, method.Name) switch
		{
			// Seasons finds this target via TargetMethods. It invalidates snow
			// after Assign has joined the bake and published the original mesh.
			("RebuildCollisionMesh", "shudnal.Seasons", "Seasons.Heightmap_Geometry_SnowCover", "Postfix")
				=> ModHooks.Matches(owner, "1.11.0", type.Assembly) && method.IsStatic &&
					method.ReturnType == typeof(void) && method.GetParameters() is { Length: 1 } args &&
					args[0].ParameterType == typeof(Heightmap),
			("RebuildRenderMesh", "shudnal.Seasons", "Seasons.Heightmap_RebuildRenderMesh_TerrainColor", "Prefix" or "Finalizer") or
			("RebuildRenderMesh", "shudnal.Seasons", "Seasons.Heightmap_RebuildRenderMesh_UpdateProtectedHmap", "Postfix")
				=> ModHooks.Matches(owner, "1.11.0", type.Assembly),
			("RebuildRenderMesh", ModHooks.Trader, "ImmersiveTrader.Components.MokraGroundColours", "Postfix") or
			("RebuildCollisionMesh", ModHooks.Trader, "HypnoCode.ItIsle.LevPatches+Cut", "Postfix")
				=> QueryHooks.KnownTrader(type.Assembly),
			_ => false
		};
	}

	private static string RejectedHook(MethodInfo method) =>
		method == null ? "MethodCount!=1" : RejectedHook(method.Name, Harmony.GetPatchInfo(method));

	internal static string RejectedHook(string target, Patches info)
	{
		if (info == null) return null;
		foreach (var (stage, group) in new[] {
			(HarmonyPatchType.Prefix, info.Prefixes), (HarmonyPatchType.Postfix, info.Postfixes),
			(HarmonyPatchType.Finalizer, info.Finalizers), (HarmonyPatchType.Transpiler, info.Transpilers),
			(HarmonyPatchType.ILManipulator, info.ILManipulators) })
		foreach (var patch in group)
		{
			if (patch.owner == AllInOnePlugin.PluginGuid && stage != HarmonyPatchType.ILManipulator) continue;
			var hook = patch.PatchMethod;
			if (stage is HarmonyPatchType.Prefix or HarmonyPatchType.Postfix or HarmonyPatchType.Finalizer &&
				hook?.Name == stage.ToString() && KnownWrapper(target, patch.owner, hook)) continue;
			return $"{stage} {patch.owner} {hook?.DeclaringType?.FullName}.{hook?.Name}";
		}
		return null;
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
		else if (RejectedHook(render) is { } renderHook) rejected = renderHook;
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
		if (!colors) QueryHooks.Warn(typeof(Heightmap), "RebuildRenderMesh", rejected);
		else if (!bakeHook) QueryHooks.Warn(typeof(Heightmap), "RebuildCollisionMesh", nameof(AllInOne_Collision));
		else if (RejectedHook(QueryHooks.Unique(typeof(Heightmap), "RebuildCollisionMesh")) is { } collision)
			QueryHooks.Warn(typeof(Heightmap), "RebuildCollisionMesh", collision);
		else if (RejectedHook(QueryHooks.Unique(typeof(Heightmap), "Regenerate")) is { } regenerate)
			QueryHooks.Warn(typeof(Heightmap), "Regenerate", regenerate);
		else
		{
			bake = true;
			// A mod intercepting SetIndices may retain or modify the array.
			// In that case let the game's original ToArray produce a fresh copy.
			cacheIndices = true;
			foreach (var method in typeof(Mesh).GetMethods(BindingFlags.Public | BindingFlags.Instance))
				if (method.Name == "SetIndices" && !QueryHooks.Exclusive(method)) { cacheIndices = false; break; }
		}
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
				entered = !serialDistant && CpuWork.TryEnter();
				grid = Grid(ref far, width);
				grid.Distant(source, origin, tile.m_scale, entered ? CpuWork.Limit : 1);
				if (source.m_world.m_biomeData != map || !map.IsReady) return false;
			}
			else
			{
				var palette = VertexPalette.Capture(tile.m_cornerBiomes);
				grid = near;
				if (grid == null || grid.Width != width || !grid.Ready(palette))
				{
					entered = !palette.Uniform && CpuWork.TryEnter();
					grid = Grid(ref near, width);
					grid.Nearby(palette, entered ? CpuWork.Limit : 1);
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

	// Only connectivity is constant. Heights, bounds, colliders and all outer
	// Harmony callbacks still run on each rebuild. Keep one width per LOD.
	internal static int[] Indices(int width, bool distant)
	{
		ref var cached = ref (distant ? ref farIndices : ref nearIndices);
		int size = width * width * 6;
		if (cached?.Length == size) return cached;
		var result = new int[size];
		int side = width + 1, at = 0;
		for (int z = 0; z < width; ++z)
		for (int x = 0; x < width; ++x)
		{
			int a = z * side + x;
			result[at++] = a;
			result[at++] = a + side;
			result[at++] = a + 1;
			result[at++] = a + 1;
			result[at++] = a + side;
			result[at++] = a + side + 1;
		}
		return cached = result;
	}

	private static bool AllInOne_TryIndices(Heightmap tile)
	{
		if (!bake || !cacheIndices || !Eligible(tile) || !Rules.MeshBake.Active()) return false;
		var timer = PerformanceMetrics.Start();
		var previous = tile.m_isDistantLod ? farIndices : nearIndices;
		var indices = Indices(tile.m_width, tile.m_isDistantLod);
		Heightmap.s_tempIndices.AddRange(indices);
		if (timer.Active) PerformanceMetrics.Record(WorkKind.CollisionIndices, timer.ElapsedTicks, indices.Length, previous == indices);
		tile.m_collisionMesh.SetIndices(indices, MeshTopology.Triangles, 0);
		return true;
	}

	private static void CacheIndices(List<CodeInstruction> code)
	{
		int start = code.FindIndex(op => op.operand is FieldInfo { Name: "s_tempIndices" });
		int end = code.FindIndex(op => op.operand is MethodInfo { Name: "SetIndices" });
		if (start < 1 || end < start + 22 || end + 1 >= code.Count ||
			code[start - 1].opcode != OpCodes.Beq || code[start - 1].operand is not Label done ||
			!code[end + 1].labels.Contains(done) || code[start + 1].operand is not MethodInfo { Name: "Clear" } ||
			code[start + 2].opcode != OpCodes.Ldc_I4_0 || code[end - 3].operand is not MethodInfo { Name: "ToArray" } ||
			code[end - 2].opcode != OpCodes.Ldc_I4_0 || code[end - 1].opcode != OpCodes.Ldc_I4_0) return;
		int[] winding = { 10, 13, 11, 11, 13, 12 };
		int count = 0;
		for (int i = start + 2; i < end; ++i)
		{
			if (code[i].operand is not MethodInfo { Name: "Add" }) continue;
			if (count >= winding.Length || code[i - 2].operand is not FieldInfo { Name: "s_tempIndices" } ||
				code[i - 1].operand is not LocalVariableInfo local || local.LocalIndex != winding[count++]) return;
		}
		if (count != winding.Length) return;
		code.InsertRange(start + 2, new CodeInstruction[] {
			new(OpCodes.Ldarg_0), new(OpCodes.Call, QueryHooks.Unique(typeof(TerrainMeshJobs), nameof(AllInOne_TryIndices))),
			new(OpCodes.Brtrue, done)
		});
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
		CacheIndices(code);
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
