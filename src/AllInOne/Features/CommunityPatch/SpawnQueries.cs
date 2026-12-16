using System.Collections.Generic;
using System.Diagnostics;
using SpawnTimer = AllInOne.FrameTrace.SpawnTimer;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

[HarmonyPatch]
internal static class SpawnQueries
{
	private static readonly SectorQueryCache Cache = new();
	private static readonly Dictionary<(int Prefab, bool Event), int> Counts = new();
	private static bool compatible, patched;
	private static int depth, version;
	private static List<ZDO> current;
	private static long peak;
	private static int peakFrame;
	private static string peakPrefab, reportedMode;

	internal static void ResetDiagnostics()
	{
		peak = peakFrame = 0;
		peakPrefab = reportedMode = null;
	}

	internal static void Report()
	{
		if (!PerformanceMetrics.Enabled || !AllInOnePlugin.Log.DebugEnabled) return;
		string mode = !Rules.SpawnQueries.Active() ? "CommunityPatch.spawn.disabled" :
			!compatible ? "CommunityPatch.spawn.fallback" :
			SectorChanges.CanQuery ? "CommunityPatch.spawn.full" : "CommunityPatch.spawn.countOnly";
		if (mode != reportedMode)
		{
			reportedMode = mode;
			AllInOnePlugin.Log.LogDebug(Loc.T("CommunityPatch.spawn.status", Loc.T(mode), patched, SectorChanges.Tracking,
				QueryHooks.Describe(typeof(SpawnSystem), "UpdateSpawning"), QueryHooks.Describe(typeof(SpawnSystem), "UpdateSpawnList"),
				QueryHooks.Describe(typeof(SpawnSystem), "Spawn"), QueryHooks.Describe(typeof(SpawnSystem), "GetNrOfZDOInstances"),
				QueryHooks.Describe(typeof(ZDOMan), "FindSectorObjects"), QueryHooks.Describe(typeof(ZDOMan), "FindObjects"),
				QueryHooks.Describe(typeof(ZDOMan), "FindDistantObjects")));
		}
		if (peakPrefab != null)
			AllInOnePlugin.Log.LogDebug(Loc.T("CommunityPatch.spawn.peak", peakPrefab, peakFrame, peak * 1000d / Stopwatch.Frequency));
		peak = 0;
		peakPrefab = null;
	}

	internal static void Check()
	{
		Clear();
		ResetDiagnostics();
		compatible = patched && SectorChanges.Tracking &&
			QueryHooks.Compatible(typeof(SpawnSystem), "UpdateSpawning", "GetNrOfZDOInstances") &&
			Compatible("UpdateSpawnList") && Compatible("Spawn");
	}

	// Only these callers can have additional patches. Never skip another
	// plugin's FindSectorObjects or GetNrOfZDOInstances hooks on a cache hit.
	private static bool Compatible(string name)
	{
		var method = QueryHooks.Unique(typeof(SpawnSystem), name);
		if (method == null) return false;
		var patches = Harmony.GetPatchInfo(method);
		if (patches == null) return true;
		foreach (var patch in patches.Prefixes)
			if (patch.owner != AllInOnePlugin.PluginGuid && !Known(name, patch.owner, patch.PatchMethod, "Prefix")) return false;
		foreach (var patch in patches.Transpilers)
			if (patch.owner != AllInOnePlugin.PluginGuid && !Known(name, patch.owner, patch.PatchMethod, "Transpiler")) return false;
		return true;
	}

	private static bool Known(string target, string owner, MethodInfo method, string kind)
	{
		var type = method?.DeclaringType;
		if (type == null || method.Name != kind) return false;
		if (owner == ModHooks.Levels)
			return target == "Spawn" && type.FullName == "CreatureLevelControl.CreatureLevelControl+PatchSpawnLevelSpawnSystem" &&
				ModHooks.Matches(owner, "5.0.7", type.Assembly);
		if (owner != ModHooks.Trader || kind != "Prefix" || !ModHooks.Matches(owner, "1.6.9", type.Assembly)) return false;
		return target == "Spawn" ? type.FullName == "HypnoCode.ItIsle.LevCastlePatches+NoSpawns" :
			target == "UpdateSpawnList" && type.FullName is "HypnoCode.Sea.SeaLabPatches+NoCreatures" or
				"HypnoCode.Sea.SeaTerrainPatches+NoSpawns";
	}

	internal static void Clear()
	{
		current = null;
		Cache.Clear();
		Counts.Clear();
	}

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(SpawnSystem), "UpdateSpawning")]
	private static void Enter(out SpawnTimer __state)
	{
		__state = new SpawnTimer(Phase.UpdateSpawning);
		++depth;
		Clear();
	}

	[HarmonyFinalizer, HarmonyPatch(typeof(SpawnSystem), "UpdateSpawning")]
	private static void Leave(SpawnTimer __state)
	{
		if (__state.Start == 0) return;
		--depth;
		Clear();
		if (__state.Start > 0)
		{
			__state.Finish(out long elapsed);
			PerformanceMetrics.Merge(WorkKind.SpawnCycle, 1, elapsed, elapsed, 0);
		}
	}

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(SpawnSystem), "Spawn")]
	private static void BeforeSpawn(out SpawnTimer __state)
	{
		Clear();
		__state = new SpawnTimer(Phase.Spawn);
	}

	[HarmonyFinalizer, HarmonyPatch(typeof(SpawnSystem), "Spawn")]
	private static void AfterSpawn(SpawnTimer __state, SpawnSystem.SpawnData __0)
	{
		// CLLC can create extra creatures in its postfix, including nested calls.
		Clear();
		if (__state.Start <= 0 || !PerformanceMetrics.Enabled) return;
		string prefab = __0 != null && __0.m_prefab ? __0.m_prefab.name : null;
		if (__state.Finish(out long elapsed, prefab: prefab)) FrameTrace.Peak(Phase.Spawn, prefab);
		PerformanceMetrics.Merge(WorkKind.SpawnCreate, 1, elapsed, elapsed, 0);
		if (elapsed <= peak || prefab == null) return;
		peak = elapsed;
		peakPrefab = prefab;
		peakFrame = Time.frameCount;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(SpawnSystem), "IsSpawnPointGood")]
	private static void BeforePoint(out SpawnTimer __state) => __state = new SpawnTimer(Phase.IsSpawnPointGood);

	[HarmonyFinalizer, HarmonyPatch(typeof(SpawnSystem), "IsSpawnPointGood")]
	private static void AfterPoint(SpawnTimer __state, SpawnSystem.SpawnData __0)
	{
		if (__state.Start <= 0) return;
		if (__state.Finish(out long elapsed) && __0 != null && __0.m_prefab)
			FrameTrace.Peak(Phase.IsSpawnPointGood, __0.m_prefab.name);
		PerformanceMetrics.Merge(WorkKind.SpawnPoint, 1, elapsed, elapsed, 0);
	}

	[HarmonyTranspiler, HarmonyPatch(typeof(SpawnSystem), "UpdateSpawnList")]
	private static IEnumerable<CodeInstruction> Rewrite(IEnumerable<CodeInstruction> instructions)
	{
		var original = new List<CodeInstruction>(instructions);
		var code = original.ConvertAll(op => new CodeInstruction(op));
		patched = QueryHooks.Replace(code, QueryHooks.Unique(typeof(ZDOMan), "FindSectorObjects"), typeof(SpawnQueries), nameof(Find))
			&& QueryHooks.Replace(code, QueryHooks.Unique(typeof(SpawnSystem), "GetNrOfZDOInstances"), typeof(SpawnQueries), nameof(Count));
		return patched ? code : original;
	}

	private static void Find(ZDOMan source, Vector2s zone, SimulationDistance distance, List<ZDO> near, List<ZDO> far)
	{
		using var sample = PerformanceMetrics.Measure(WorkKind.Spawn);
		var trace = new SpawnTimer(Phase.SpawnSectors);
		bool reuse = depth == 1 && compatible && Rules.SpawnQueries.Active() && near.Count == 0 && far == null;
		bool hit = false;
		if (!reuse || !SectorChanges.CanQuery)
		{
			Clear();
			source.FindSectorObjects(zone, distance, near, far);
		}
		else hit = Cache.Read(source, zone, distance, near, null);
		if (reuse)
		{
			// Rooms can change even when the underlying sector did not.
			if (!hit || SectorChanges.Rooms) Counts.Clear();
			version = SectorChanges.Version;
			current = near;
		}
		PerformanceMetrics.Count(WorkKind.Spawn, near.Count, hit ? 1 : 0);
		if (trace.Finish(out _, near.Count, hit)) FrameTrace.Peak(Phase.SpawnSectors, null, zone.x, zone.y);
	}

	private static int Count(GameObject prefab, List<ZDO> objects, bool onlyEvents)
	{
		using var sample = PerformanceMetrics.Measure(WorkKind.SpawnCount);
		var trace = new SpawnTimer(Phase.SpawnCount);
		bool hit = false;
		int count;
		if (depth != 1 || current == null || current != objects || version != SectorChanges.Version || !prefab)
			count = SpawnSystem.GetNrOfZDOInstances(prefab, objects, onlyEvents);
		else
		{
			var key = (prefab.name.GetStableHashCode(), onlyEvents);
			hit = Counts.TryGetValue(key, out count);
			if (!hit) Counts.Add(key, count = SpawnSystem.GetNrOfZDOInstances(prefab, objects, onlyEvents));
		}
		int inspected = hit ? 0 : objects.Count;
		PerformanceMetrics.Count(WorkKind.SpawnCount, inspected, hit ? 1 : 0);
		if (trace.Finish(out _, inspected, hit) && prefab) FrameTrace.Peak(Phase.SpawnCount, prefab.name);
		return count;
	}
}
