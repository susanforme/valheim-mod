using System;
using System.Collections.Generic;
using HarmonyLib;

namespace AllInOne.CommunityPatch;

// After the first plain lookup, resume a single traversal for all further
// candidates. No visibility, ownership or sector assumptions across ticks.
internal sealed class OccupiedZones<TKey, TView>(Func<TView, Vector2s?> locate)
{
	private readonly HashSet<Vector2s> seen = new();
	private Dictionary<TKey, TView> source;
	private Dictionary<TKey, TView>.Enumerator cursor;
	private int count;
	private Vector2s? last;
	internal int Inspected { get; private set; }

	internal void Clear()
	{
		if (source == null) return;
		cursor.Dispose();
		cursor = default;
		source = null;
		last = null;
		seen.Clear();
		Inspected = 0;
	}

	internal bool Contains(Dictionary<TKey, TView> objects, Vector2s zone)
	{
		if (objects != source || count != objects.Count)
		{
			Clear();
			source = objects;
			count = objects.Count;
			cursor = objects.GetEnumerator();
		}
		if (seen.Contains(zone)) return true;
		bool measure = PerformanceMetrics.Enabled;
		while (cursor.MoveNext())
		{
			if (measure) ++Inspected;
			var key = locate(cursor.Current.Value);
			if (!key.HasValue || last.HasValue && last.Value == key.Value) continue;
			last = key;
			seen.Add(key.Value);
			if (key.Value == zone) return true;
		}
		return false;
	}
}

[HarmonyPatch(typeof(ZoneSystem), "UpdateTTL")]
internal static class ZoneOccupancy
{
	private static readonly OccupiedZones<ZDO, ZNetView> Index = new(static view =>
		view && !view.m_distant ? ZoneSystem.GetZone(view.transform.position) : null);

	private static bool patched, compatible, queried;
	private static int depth;

	internal static void Reset()
	{
		compatible = false;
		Index.Clear();
	}

	internal static void Check()
	{
		Reset();
		var lookup = QueryHooks.Unique(typeof(ZNetScene), "HaveInstanceInSector");
		compatible = patched && lookup?.GetMethodBody()?.GetILAsByteArray().Length == 113 &&
			QueryHooks.Exclusive(lookup) && QueryHooks.Exclusive(QueryHooks.Unique(typeof(ZoneSystem), "UpdateTTL")) &&
			QueryHooks.Exclusive(QueryHooks.Unique(typeof(ZoneSystem), "GetZone"));
		if (!compatible) QueryHooks.Warn(typeof(ZoneSystem), "UpdateTTL");
	}

	private static void Prefix(out bool __state)
	{
		__state = true;
		++depth;
		queried = false;
	}

	private static void Finalizer(bool __state)
	{
		if (!__state) return;
		--depth;
		Index.Clear();
	}

	private static bool Occupied(ZNetScene scene, Vector2s zone)
	{
		// Most passes either expire nothing or immediately find an empty zone.
		if (!queried)
		{
			queried = true;
			return scene.HaveInstanceInSector(zone);
		}
		if (!compatible || depth != 1 || !Rules.ZoneOccupancy.Active())
			return scene.HaveInstanceInSector(zone);
		using var sample = PerformanceMetrics.Measure(WorkKind.Zones);
		if (!PerformanceMetrics.Enabled) return Index.Contains(scene.m_instances, zone);
		int previous = Index.Inspected;
		bool found = Index.Contains(scene.m_instances, zone);
		int inspected = Index.Inspected - previous;
		PerformanceMetrics.Count(WorkKind.Zones, inspected, inspected == 0 && found ? 1 : 0);
		return found;
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		var code = new List<CodeInstruction>(instructions);
		patched = QueryHooks.Unique(typeof(ZoneSystem), "UpdateTTL")?.GetMethodBody()?.GetILAsByteArray().Length == 192 &&
			QueryHooks.Replace(code, QueryHooks.Unique(typeof(ZNetScene), "HaveInstanceInSector"),
				typeof(ZoneOccupancy), nameof(Occupied));
		return code;
	}
}
