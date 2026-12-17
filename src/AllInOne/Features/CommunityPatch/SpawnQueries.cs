using System.Collections.Generic;
using System.Diagnostics;
using SpawnTimer = AllInOne.FrameTrace.SpawnTimer;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

[HarmonyPatch]
internal static partial class SpawnQueries
{
	private static readonly SectorQueryCache Cache = new();
	private static readonly Dictionary<(int Prefab, bool Event), int> Counts = new();
	private static readonly Dictionary<(string Salt, string Name, int Slot), int> IntervalKeys = new();
	private static MethodInfo stableHash;
	private static bool compatible, patched, cacheKeys;
	private static bool Active => depth == 1 && compatible && Rules.SpawnQueries.Active();
	static partial void CheckRange();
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
		string mode = !Rules.SpawnQueries.Active() ? "query reuse disabled by configuration" :
			!compatible ? "compatibility check failed, using original queries" :
			SectorChanges.CanQuery ? "reusing sector queries and creature counts" : "running every sector query and reusing creature counts only within each result";
		if (mode != reportedMode)
		{
			reportedMode = mode;
			AllInOnePlugin.Log.LogDebug(string.Format("Spawn diagnostics, {0}. Query patch applied {1}, sector tracking available {2}. Methods and patch owners are {3} | {4} | {5} | {6} | {7} | {8} | {9}", mode, patched, SectorChanges.Tracking,
				QueryHooks.Describe(typeof(SpawnSystem), "UpdateSpawning"), QueryHooks.Describe(typeof(SpawnSystem), "UpdateSpawnList"),
				QueryHooks.Describe(typeof(SpawnSystem), "Spawn"), QueryHooks.Describe(typeof(SpawnSystem), "GetNrOfZDOInstances"),
				QueryHooks.Describe(typeof(ZDOMan), "FindSectorObjects"), QueryHooks.Describe(typeof(ZDOMan), "FindObjects"),
				QueryHooks.Describe(typeof(ZDOMan), "FindDistantObjects")));
		}
		if (peakPrefab != null)
			AllInOnePlugin.Log.LogDebug(string.Format("Slowest spawn call in this interval was {0} on frame {1}, taking {2:F2} ms including mod hooks.", peakPrefab, peakFrame, peak * 1000d / Stopwatch.Frequency));
		peak = 0;
		peakPrefab = null;
	}

	internal static void Check()
	{
		Clear();
		ResetDiagnostics();
		cacheKeys = stableHash != null && QueryHooks.Exclusive(stableHash);
		CheckRange();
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
		if (owner != ModHooks.Trader || kind != "Prefix" || !QueryHooks.KnownTrader(type.Assembly)) return false;
		return target == "Spawn" ? type.FullName == "HypnoCode.ItIsle.LevCastlePatches+NoSpawns" :
			target == "UpdateSpawnList" && type.FullName is "HypnoCode.Sea.SeaLabPatches+NoCreatures" or
				"HypnoCode.Sea.SeaTerrainPatches+NoSpawns";
	}

	internal static void Clear()
	{
		IntervalKeys.Clear();
		ClearList();
	}

	private static void ClearList()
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
		ClearList();
	}

	[HarmonyFinalizer, HarmonyPatch(typeof(SpawnSystem), "UpdateSpawning")]
	private static void Leave(SpawnTimer __state)
	{
		if (__state.Start == 0) return;
		--depth;
		ClearList();
		__state.Dispose();
	}

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(SpawnSystem), "Spawn")]
	private static void BeforeSpawn(out SpawnTimer __state)
	{
		ClearList();
		__state = new SpawnTimer(Phase.Spawn);
	}

	[HarmonyFinalizer, HarmonyPatch(typeof(SpawnSystem), "Spawn")]
	private static void AfterSpawn(SpawnTimer __state, SpawnSystem.SpawnData __0)
	{
		// CLLC can create extra creatures in its postfix, including nested calls.
		ClearList();
		if (__state.Start <= 0 || !PerformanceMetrics.Enabled) return;
		string prefab = __0 != null && __0.m_prefab ? __0.m_prefab.name : null;
		if (__state.Finish(out long elapsed, prefab: prefab)) FrameTrace.Peak(Phase.Spawn, prefab);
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
		if (__state.Finish(out _) && __0 != null && __0.m_prefab)
			FrameTrace.Peak(Phase.IsSpawnPointGood, __0.m_prefab.name);
	}

	[HarmonyTranspiler, HarmonyPatch(typeof(SpawnSystem), "UpdateSpawnList")]
	private static IEnumerable<CodeInstruction> Rewrite(IEnumerable<CodeInstruction> instructions)
	{
		var original = new List<CodeInstruction>(instructions);
		var code = original.ConvertAll(op => new CodeInstruction(op));
		patched = QueryHooks.Replace(code, QueryHooks.Unique(typeof(ZDOMan), "FindSectorObjects"), typeof(SpawnQueries), nameof(Find))
			&& QueryHooks.Replace(code, QueryHooks.Unique(typeof(SpawnSystem), "GetNrOfZDOInstances"), typeof(SpawnQueries), nameof(Count));
		stableHash = patched ? RewriteIntervalKey(code) : null;
		return patched ? code : original;
	}

	// The original game still reads the live prefab name and advances its own
	// counter. Replace only Int32.ToString + Concat + the stable hash call.
	private static MethodInfo RewriteIntervalKey(List<CodeInstruction> code)
	{
		var format = typeof(int).GetMethod(nameof(int.ToString), System.Type.EmptyTypes);
		var concat = typeof(string).GetMethod(nameof(string.Concat), new[] { typeof(string), typeof(string), typeof(string) });
		int at = code.FindIndex(op => op.operand is MethodInfo { Name: "GetStableHashCode" });
		if (at < 4 || at != code.FindLastIndex(op => op.operand is MethodInfo { Name: "GetStableHashCode" }) ||
			code[at].opcode != OpCodes.Call || code[at].operand is not MethodInfo hash ||
			hash.DeclaringType?.Name != "StringExtensionMethods" || !hash.IsStatic || hash.ReturnType != typeof(int) ||
			hash.GetParameters().Length != 1 || hash.GetParameters()[0].ParameterType != typeof(string) ||
			!code[at - 1].Calls(concat) || !code[at - 2].Calls(format) ||
			code[at - 3].opcode != OpCodes.Ldloca_S && code[at - 3].opcode != OpCodes.Ldloca ||
			code[at - 4].operand is not MethodInfo { Name: "get_name" }) return null;
		for (int i = at - 2; i <= at; i++)
			if (code[i].labels.Count != 0 || code[i].blocks.Count != 0) return null;
		code[at - 2] = new CodeInstruction(OpCodes.Call, QueryHooks.Unique(typeof(SpawnQueries), nameof(IntervalKey)));
		code.RemoveRange(at - 1, 2);
		return hash;
	}

	private static int IntervalKey(string salt, string name, in int slot)
	{
		bool reuse = cacheKeys && Active;
		var key = (salt, name, slot);
		if (reuse && IntervalKeys.TryGetValue(key, out int known)) return known;
		int hash = string.Concat(salt, name, slot.ToString()).GetStableHashCode();
		if (reuse && IntervalKeys.Count < 4096) IntervalKeys[key] = hash;
		return hash;
	}

	private static void Find(ZDOMan source, Vector2s zone, SimulationDistance distance, List<ZDO> near, List<ZDO> far)
	{
		var trace = new SpawnTimer(Phase.SpawnSectors);
		bool reuse = Active && near.Count == 0 && far == null;
		bool hit = false;
		if (!reuse || !SectorChanges.CanQuery)
		{
			ClearList();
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
		if (!PerformanceMetrics.Enabled) return;
		if (trace.Finish(out _, near.Count, hit)) FrameTrace.Peak(Phase.SpawnSectors, null, zone.x, zone.y);
	}

	private static int Count(GameObject prefab, List<ZDO> objects, bool onlyEvents)
	{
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
		if (!PerformanceMetrics.Enabled) return count;
		int inspected = hit ? 0 : objects.Count;
		if (trace.Finish(out _, inspected, hit) && prefab) FrameTrace.Peak(Phase.SpawnCount, prefab.name);
		return count;
	}
}
