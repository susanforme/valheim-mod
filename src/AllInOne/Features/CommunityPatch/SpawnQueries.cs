using System.Collections.Generic;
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

	internal static void Check()
	{
		Clear();
		compatible = patched && SectorChanges.Ready && QueryHooks.Compatible(typeof(SpawnSystem),
			"UpdateSpawning", "UpdateSpawnList", "GetNrOfZDOInstances", "Spawn");
		if (!compatible) QueryHooks.Warn(typeof(SpawnSystem), "UpdateSpawnList");
	}

	internal static void Clear()
	{
		current = null;
		Cache.Clear();
		Counts.Clear();
	}

	[HarmonyPrefix, HarmonyPatch(typeof(SpawnSystem), "UpdateSpawning")]
	private static void Enter(out bool __state)
	{
		__state = true;
		++depth;
		Clear();
	}

	[HarmonyFinalizer, HarmonyPatch(typeof(SpawnSystem), "UpdateSpawning")]
	private static void Leave(bool __state)
	{
		if (!__state) return;
		--depth;
		Clear();
	}

	[HarmonyPrefix, HarmonyPatch(typeof(SpawnSystem), "Spawn")]
	private static void BeforeSpawn() => Clear();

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
		if (depth != 1 || !compatible || !Rules.SpawnQueries.Active() || near.Count != 0 || far != null)
		{
			Clear();
			source.FindSectorObjects(zone, distance, near, far);
			return;
		}
		bool hit = Cache.Read(source, zone, distance, near, null);
		if (!hit) Counts.Clear();
		version = SectorChanges.Version;
		current = near;
		PerformanceMetrics.Count(WorkKind.Spawn, near.Count, hit ? 1 : 0);
	}

	private static int Count(GameObject prefab, List<ZDO> objects, bool onlyEvents)
	{
		if (depth != 1 || current != objects || version != SectorChanges.Version || !prefab)
			return SpawnSystem.GetNrOfZDOInstances(prefab, objects, onlyEvents);
		var key = (prefab.name.GetStableHashCode(), onlyEvents);
		if (!Counts.TryGetValue(key, out int count))
			Counts.Add(key, count = SpawnSystem.GetNrOfZDOInstances(prefab, objects, onlyEvents));
		return count;
	}
}
