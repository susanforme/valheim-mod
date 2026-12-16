using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using Biome = Heightmap.Biome;
using Tile = HeightmapBuilder.HMBuildData;

namespace AllInOne.CommunityPatch;

[HarmonyPatch(typeof(HeightmapBuilder), "Build")]
internal static class TerrainJobs
{
	private sealed class Session(WorldGenerator source, TraderTerrain islands)
	{
		internal readonly WorldGenerator Source = source;
		internal readonly TraderTerrain Islands = islands;
		internal volatile bool Failed;
		internal int MetricsSession = PerformanceMetrics.Session;
		internal long Calls, Total, Peak, Points;
		// CpuWork grants exclusive use. Each tile gets its own List copy and mask.
		internal float[] NearHeights, FarHeights;
	}

	private static volatile Session current;
	private static TraderTerrain trader;
	private static bool patched, compatible;

	internal static void Reset()
	{
		current = null;
		trader = null;
		compatible = false;
	}

	internal static void Check()
	{
		Reset();
		if (CpuWork.Limit < 2) return;
		var build = QueryHooks.Unique(typeof(HeightmapBuilder), "Build");
		compatible = patched && build != null && BiomeMap.CompatibleSamplers(build,
			(method, patches) => TraderTerrain.Compatible(method, patches, ref trader));
		if (!compatible) QueryHooks.Warn(typeof(HeightmapBuilder), "Build");
	}

	// Read synchronized configuration and Unity session state only on the main thread.
	internal static void Poll()
	{
		if (!compatible || !Rules.TerrainJobs.Active()) { current = null; return; }
		var source = WorldGenerator.instance;
		if (source?.m_world == null || source.m_world.m_menu) { current = null; return; }
		var session = current;
		if (session == null || session.Source != source) current = new Session(source, trader);
		else if (session.Failed)
		{
			Reset();
			CpuWork.ReportFailure("HeightmapBuilder.Build");
		}
		else
		{
			int token = PerformanceMetrics.Session;
			if (token == 0 && session.MetricsSession == 0) return;
			lock (session)
			{
				if (token != 0 && session.MetricsSession == token)
					PerformanceMetrics.Merge(WorkKind.Grid, session.Calls, session.Total, session.Peak, session.Points);
				session.MetricsSession = token;
				session.Calls = session.Total = session.Peak = session.Points = 0;
			}
		}
	}

	private static bool Fill(Tile data, Vector3 origin, Biome a, Biome b, Biome c, Biome d)
	{
		var session = current;
		if (session == null || session.Failed || data.m_worldGen != session.Source ||
			data.m_width < 32 || data.m_width > 256 || !CpuWork.TryEnter()) return false;
		try
		{
			var timer = PerformanceMetrics.Start();
			var source = session.Source;
			var map = source.m_world.m_biomeData;
			if (map != null && !map.IsReady) return false;
			var islands = session.Islands;
			if (islands != null && !islands.Outside(origin, data.m_width, data.m_scale)) return false;
			ref var heights = ref (data.m_distantLod ? ref session.FarHeights : ref session.NearHeights);
			var grid = new TerrainGrid(data.m_width, data.m_scale, origin, data.m_distantLod, a, b, c, d, ref heights);
			var workers = BiomeMap.CreateWorkers(source, CpuWork.Limit);
			try { CpuWork.Run(workers.Length, i => grid.Fill(workers[i], i, workers.Length)); }
			finally { foreach (var worker in workers) worker.m_riverCacheLock.Dispose(); }
			if (session != current || map != source.m_world.m_biomeData ||
				islands != null && !islands.Unchanged()) return false;
			data.m_baseHeights = new List<float>(grid.Heights);
			data.m_baseMask = grid.Masks;
			if (timer.Active)
			{
				long ticks = timer.ElapsedTicks;
				lock (session)
				{
					if (!timer.Active || timer.Session != session.MetricsSession) return true;
					session.Calls++;
					session.Total += ticks;
					session.Peak = Math.Max(session.Peak, ticks);
					session.Points += grid.Heights.Length;
				}
			}
			return true;
		}
		catch (Exception)
		{
			session.Failed = true;
			return false;
		}
		finally { CpuWork.Leave(); }
	}

	// Keep the game's corner selection, queue and distant smoothing verbatim.
	// Only jump over the grid loop after all rows were successfully computed.
	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
		ILGenerator generator, MethodBase original)
	{
		var code = new List<CodeInstruction>(instructions);
		patched = false;
		var body = original.GetMethodBody();
		if (body?.GetILAsByteArray().Length != 1376 || body.LocalVariables.Count < 8 ||
			body.LocalVariables[2].LocalType != typeof(Vector3) || body.ExceptionHandlingClauses.Count != 0) return code;
		var lookups = code.FindAll(op => op.operand is MethodInfo m && m.DeclaringType == typeof(WorldGenerator) && m.Name == "GetBiome");
		if (lookups.Count != 5) return code;
		var loads = new List<CodeInstruction> { new(OpCodes.Ldarg_1), new(OpCodes.Ldloc_2) };
		for (int i = 0; i < 4; i++)
		{
			int at = code.IndexOf(lookups[i]) + 1;
			if (at >= code.Count || !code[at].IsStloc() || code[at].operand is not LocalBuilder local ||
				local.LocalIndex != i + 4 || local.LocalType != typeof(Biome)) return code;
			loads.Add(new CodeInstruction(OpCodes.Ldloc, local));
		}
		int start = code.IndexOf(lookups[3]) + 2;
		var distant = typeof(Tile).GetField("m_distantLod", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
		int end = code.FindLastIndex(op => op.LoadsField(distant)) - 1;
		if (end <= start || code[start].opcode != OpCodes.Ldarg_1 || code[end].opcode != OpCodes.Ldarg_1 ||
			code.GetRange(start, end - start).FindAll(op => op.operand is MethodInfo m &&
				m.DeclaringType == typeof(WorldGenerator) && m.Name == "GetBiomeHeight").Count != 6) return code;
		var completed = generator.DefineLabel();
		code[end].labels.Add(completed);
		loads.Add(new CodeInstruction(OpCodes.Call, QueryHooks.Unique(typeof(TerrainJobs), nameof(Fill))));
		loads.Add(new CodeInstruction(OpCodes.Brtrue, completed));
		code.InsertRange(start, loads);
		patched = true;
		return code;
	}
}
