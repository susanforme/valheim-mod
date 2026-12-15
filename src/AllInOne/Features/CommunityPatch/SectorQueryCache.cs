using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

// Only cache the ordered input to the game's loops. Created, ownership, zone
// readiness, missing prefabs and unload budgets are still evaluated each tick.
internal sealed class SectorQueryCache
{
	private readonly List<ZDO> near = new(), distant = new();
	private ZDOMan manager;
	private Vector2s center;
	private SimulationDistance simulation;
	private int revision;
	private bool split;
	private float deadline;

	internal void Clear()
	{
		manager = null;
		near.Clear();
		distant.Clear();
	}

	internal bool Read(ZDOMan source, Vector2s zone, SimulationDistance distance,
		List<ZDO> local, List<ZDO> far)
	{
		float now = Time.unscaledTime;
		int version = SectorChanges.Version;
		if (manager == source && split == (far != null) && revision == version && center.Equals(zone) &&
			simulation.Equals(distance) && now < deadline)
		{
			local.AddRange(near);
			far?.AddRange(distant);
			return true;
		}

		Clear();
		source.FindSectorObjects(zone, distance, local, far);
		if (version != SectorChanges.Version) return false;
		split = far != null;
		near.AddRange(local);
		if (far != null) distant.AddRange(far);
		center = zone;
		simulation = distance;
		revision = version;
		deadline = now + .25f;
		manager = source;
		return false;
	}
}

[HarmonyPatch]
internal static class SectorChanges
{
	internal static int Version;
	internal static bool Tracking, Ready;

	private static readonly string[] Membership = { "AddToSector", "InitialAddToSector", "RemoveFromSector", "HandleDestroyedZDO", "AddIfPortal" };

	internal static void Changed() => System.Threading.Interlocked.Increment(ref Version);

	[HarmonyTargetMethods]
	internal static IEnumerable<System.Reflection.MethodBase> Targets()
	{
		foreach (var method in Membership) yield return QueryHooks.Unique(typeof(ZDOMan), method);
		yield return QueryHooks.Unique(typeof(ZDO), "SetPrefab");
	}

	private static void Postfix() => Changed();

	internal static void Check()
	{
		Tracking = true;
		foreach (var method in Targets()) Tracking &= Hooked(method, typeof(SectorChanges));
		foreach (var method in DistantChanges.Targets()) Tracking &= Hooked(method, typeof(DistantChanges));
		Ready = Tracking && QueryHooks.Compatible(typeof(ZDOMan), "FindSectorObjects", "FindObjects", "FindDistantObjects");
	}

	private static bool Hooked(System.Reflection.MethodBase method, System.Type type)
	{
		if (method == null) return false;
		var patches = Harmony.GetPatchInfo(method);
		if (patches == null) return false;
		foreach (var patch in patches.Postfixes)
			if (patch.PatchMethod.DeclaringType == type) return true;
		return false;
	}
}

[HarmonyPatch]
internal static class DistantChanges
{
	[HarmonyTargetMethods]
	internal static IEnumerable<System.Reflection.MethodBase> Targets()
	{
		yield return QueryHooks.Unique(typeof(ZDO), "SetDistant");
		yield return QueryHooks.Unique(typeof(ZDO), "Deserialize");
	}

	private static void Prefix(ZDO __instance, out bool __state) => __state = __instance.Distant;

	private static void Postfix(ZDO __instance, bool __state)
	{
		if (__instance.Distant != __state) SectorChanges.Changed();
	}
}

[HarmonyPatch(typeof(ZNetScene), "CreateDestroyObjects")]
internal static class SceneQueries
{
	private static readonly SectorQueryCache Cache = new();
	private static bool compatible, patched;

	internal static void Check()
	{
		Cache.Clear();
		compatible = patched && SectorChanges.Ready && QueryHooks.Compatible(typeof(ZNetScene), "CreateDestroyObjects");
		if (!compatible) QueryHooks.Warn(typeof(ZNetScene), "CreateDestroyObjects");
	}

	internal static void Clear() => Cache.Clear();

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		var code = new List<CodeInstruction>(instructions);
		patched = QueryHooks.Replace(code, QueryHooks.Unique(typeof(ZDOMan), "FindSectorObjects"), typeof(SceneQueries), nameof(Find));
		return code;
	}

	private static void Find(ZDOMan source, Vector2s zone, SimulationDistance distance, List<ZDO> near, List<ZDO> far)
	{
		using var sample = PerformanceMetrics.Measure(WorkKind.Scene);
		bool hit = false;
		if (!compatible || !Rules.SceneQueries.Active() || near.Count != 0 || far == null || far.Count != 0)
		{
			Cache.Clear();
			source.FindSectorObjects(zone, distance, near, far);
		}
		else hit = Cache.Read(source, zone, distance, near, far);
		PerformanceMetrics.Count(WorkKind.Scene, near.Count + (far?.Count ?? 0), hit ? 1 : 0);
	}
}
