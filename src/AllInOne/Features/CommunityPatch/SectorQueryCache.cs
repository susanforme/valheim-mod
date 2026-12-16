using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

// Only cache the ordered input to the game's loops. Created, ownership, zone
// readiness, missing prefabs and unload budgets are still evaluated each tick.
[HarmonyPatch(typeof(ZDOMan), "FindSectorObjects")]
internal sealed class SectorQueryCache
{
	private readonly List<ZDO> near = new(), distant = new();
	private ZDOMan manager;
	private Vector2s center;
	private SimulationDistance simulation;
	private int revision;
	private bool split;
	private float deadline;
	[System.ThreadStatic] private static SectorQueryCache pending;
	private List<ZDO> requested;
	private bool captured;

	// KeepRoomsAlive appends rooms according to the player's current position.
	// Enter the real method even on hits, caching only the list before its postfix.
	internal static bool SupportsRooms(Patches info)
	{
		if (info == null || info.Transpilers.Count != 0 || info.Finalizers.Count != 0 ||
			info.ILManipulators.Count != 0 || info.Prefixes.Count != 1 || info.Prefixes[0].owner != AllInOnePlugin.PluginGuid ||
			info.Prefixes[0].PatchMethod.DeclaringType != typeof(SectorQueryCache) ||
			info.Postfixes.Count != 2) return false;
		bool capture = false, rooms = false;
		foreach (var patch in info.Postfixes)
		{
			var method = patch.PatchMethod;
			if (patch.owner == AllInOnePlugin.PluginGuid && method.DeclaringType == typeof(SectorQueryCache)) capture = true;
			else if (patch.owner == ModHooks.Trader && method.Name == "Postfix" &&
				method.DeclaringType?.FullName == "HypnoCode.Dungeons.KeepRoomsAlive" &&
				ModHooks.Matches(patch.owner, "1.6.9", method.DeclaringType.Assembly)) rooms = true;
		}
		return capture && rooms;
	}

	internal static bool Prefix(List<ZDO> __2, List<ZDO> __3, out SectorQueryCache __state)
	{
		__state = null;
		var cache = pending;
		if (cache == null || cache.requested != __2) return true;
		pending = null;
		if (cache.manager == null) { __state = cache; return true; }
		__2.AddRange(cache.near);
		__3?.AddRange(cache.distant);
		return false;
	}

	[HarmonyBefore(ModHooks.Trader)]
	internal static void Postfix(List<ZDO> __2, List<ZDO> __3, SectorQueryCache __state)
	{
		if (__state == null) return;
		__state.near.AddRange(__2);
		if (__3 != null) __state.distant.AddRange(__3);
		__state.captured = true;
	}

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
		bool hit = manager == source && split == (far != null) && revision == version && center.Equals(zone) &&
			simulation.Equals(distance) && now < deadline;
		if (!hit) Clear();
		if (SectorChanges.Rooms)
		{
			requested = local;
			captured = false;
			pending = this;
			try { source.FindSectorObjects(zone, distance, local, far); }
			finally { pending = null; requested = null; }
			if (hit || !captured) return hit;
		}
		else if (hit)
		{
			local.AddRange(near);
			far?.AddRange(distant);
			return true;
		}
		else
		{
			source.FindSectorObjects(zone, distance, local, far);
			near.AddRange(local);
			if (far != null) distant.AddRange(far);
		}
		if (version != SectorChanges.Version) { Clear(); return false; }
		split = far != null;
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
	internal static bool Tracking, Ready, Rooms;
	internal static bool CanQuery => Ready || Rooms;
	internal static void Reset() => Tracking = Ready = Rooms = false;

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
		bool stable = Tracking && QueryHooks.Compatible(typeof(ZDOMan), "FindObjects", "FindDistantObjects");
		Ready = stable && QueryHooks.Compatible(typeof(ZDOMan), "FindSectorObjects");
		var sector = QueryHooks.Unique(typeof(ZDOMan), "FindSectorObjects");
		Rooms = stable && !Ready && sector != null && SectorQueryCache.SupportsRooms(Harmony.GetPatchInfo(sector));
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
		compatible = patched && SectorChanges.CanQuery && QueryHooks.Compatible(typeof(ZNetScene), "CreateDestroyObjects");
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
		using var frameTrace = FrameTrace.Measure(Phase.FindSectorObjects);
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
