using System.Collections.Generic;
using System.Diagnostics;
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
			SectorChanges.Ready ? "CommunityPatch.spawn.full" : "CommunityPatch.spawn.countOnly";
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

	[HarmonyPrefix, HarmonyPatch(typeof(SpawnSystem), "UpdateSpawning")]
	private static void Enter(out long __state)
	{
		__state = PerformanceMetrics.Enabled ? Stopwatch.GetTimestamp() : -1;
		++depth;
		Clear();
	}

	[HarmonyFinalizer, HarmonyPatch(typeof(SpawnSystem), "UpdateSpawning")]
	private static void Leave(long __state)
	{
		if (__state == 0) return;
		--depth;
		Clear();
		if (__state > 0)
		{
			long elapsed = Stopwatch.GetTimestamp() - __state;
			PerformanceMetrics.Merge(WorkKind.SpawnCycle, 1, elapsed, elapsed, 0);
		}
	}

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(SpawnSystem), "Spawn")]
	private static void BeforeSpawn(out long __state)
	{
		Clear();
		__state = PerformanceMetrics.Enabled ? Stopwatch.GetTimestamp() : 0;
	}

	[HarmonyFinalizer, HarmonyPatch(typeof(SpawnSystem), "Spawn")]
	private static void AfterSpawn(long __state, SpawnSystem.SpawnData __0)
	{
		// CLLC can create extra creatures in its postfix, including nested calls.
		Clear();
		if (__state == 0 || !PerformanceMetrics.Enabled) return;
		long elapsed = Stopwatch.GetTimestamp() - __state;
		PerformanceMetrics.Merge(WorkKind.SpawnCreate, 1, elapsed, elapsed, 0);
		if (elapsed <= peak || __0 == null || !__0.m_prefab) return;
		peak = elapsed;
		peakPrefab = __0.m_prefab.name;
		peakFrame = Time.frameCount;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(SpawnSystem), "IsSpawnPointGood")]
	private static void BeforePoint(out PerformanceMetrics.Scope __state) =>
		__state = PerformanceMetrics.Measure(WorkKind.SpawnPoint);

	[HarmonyFinalizer, HarmonyPatch(typeof(SpawnSystem), "IsSpawnPointGood")]
	private static void AfterPoint(PerformanceMetrics.Scope __state) => __state.Dispose();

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
		bool reuse = depth == 1 && compatible && Rules.SpawnQueries.Active() && near.Count == 0 && far == null;
		bool hit = false;
		if (!reuse || !SectorChanges.Ready)
		{
			Clear();
			source.FindSectorObjects(zone, distance, near, far);
		}
		else hit = Cache.Read(source, zone, distance, near, null);
		if (reuse)
		{
			if (!hit) Counts.Clear();
			version = SectorChanges.Version;
			current = near;
		}
		PerformanceMetrics.Count(WorkKind.Spawn, near.Count, hit ? 1 : 0);
	}

	private static int Count(GameObject prefab, List<ZDO> objects, bool onlyEvents)
	{
		using var sample = PerformanceMetrics.Measure(WorkKind.SpawnCount);
		if (depth != 1 || current == null || current != objects || version != SectorChanges.Version || !prefab)
		{
			PerformanceMetrics.Count(WorkKind.SpawnCount, objects.Count);
			return SpawnSystem.GetNrOfZDOInstances(prefab, objects, onlyEvents);
		}
		var key = (prefab.name.GetStableHashCode(), onlyEvents);
		bool hit = Counts.TryGetValue(key, out int count);
		if (!hit) Counts.Add(key, count = SpawnSystem.GetNrOfZDOInstances(prefab, objects, onlyEvents));
		PerformanceMetrics.Count(WorkKind.SpawnCount, hit ? 0 : objects.Count, hit ? 1 : 0);
		return count;
	}
}
