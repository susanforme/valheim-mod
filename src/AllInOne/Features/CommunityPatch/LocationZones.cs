using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

// Preserve the first match in Location.s_allLocations, including multiple
// locations in one zone. Moving objects compete in the same original order.
internal sealed class LocationIndex<T, TPosition>(Func<T, TPosition> position,
	Func<TPosition, Vector2s> zoneOf, Predicate<TPosition> stationary) where T : class
{
	private readonly Dictionary<Vector2s, int> first = new();
	private readonly List<(int Slot, TPosition Position)> mobile = new();
	private List<T> source;
	private int frame, length, scanned;

	internal void Clear()
	{
		first.Clear();
		mobile.Clear();
		source = null;
		scanned = 0;
	}

	// When most markers encountered are mobile the index has to recheck
	// nearly the entire prefix. Stop paying for it until the next frame.
	internal bool PreferLinear(List<T> locations, int now) =>
		frame == now && locations == source && length == locations.Count &&
		scanned >= 8 && mobile.Count * 4 >= scanned * 3;

	internal T Find(List<T> locations, Vector2s zone, int now, out int reads)
	{
		bool measure = PerformanceMetrics.Enabled;
		reads = 0;
		if (locations != source || frame != now || length != locations.Count)
		{
			Clear();
			source = locations;
			frame = now;
			length = locations.Count;
		}
		int limit = first.TryGetValue(zone, out int slot) ? slot : scanned;
		foreach (var entry in mobile)
		{
			if (entry.Slot >= limit) break;
			if (measure) ++reads;
			if (zoneOf(entry.Position) == zone) return locations[entry.Slot];
		}
		if (limit < scanned)
		{
			// Even a static marker may be moved by a world editor.
			if (measure) ++reads;
			if (zoneOf(position(locations[limit])) == zone) return locations[limit];
			Clear();
			return Find(locations, zone, now, out reads);
		}
		while (scanned < length)
		{
			int index = scanned;
			var current = locations[index];
			var handle = position(current);
			var key = zoneOf(handle);
			if (measure) ++reads;
			if (!stationary(handle)) mobile.Add((index, handle));
			else if (!first.ContainsKey(key)) first.Add(key, index);
			++scanned;
			if (key == zone) return current;
		}
		return null;
	}
}

[HarmonyPatch(typeof(Location))]
internal static class LocationZones
{
	private static readonly LocationIndex<Location, Transform> Index = new(static l => l.transform,
		static t => ZoneSystem.GetZone(t.position), static t => t.gameObject.isStatic);
	private static bool compatible;
	private static int lastQueryFrame = -1;

	internal static void Reset()
	{
		compatible = false;
		lastQueryFrame = -1;
		Index.Clear();
	}

	internal static void Check()
	{
		Reset();
		const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
		var zone = typeof(Location).GetMethod("GetZoneLocation", flags, null, new[] { typeof(Vector2s) }, null);
		var point = typeof(Location).GetMethod("GetZoneLocation", flags, null, new[] { typeof(Vector3) }, null);
		compatible = zone?.GetMethodBody()?.GetILAsByteArray().Length == 78 &&
			point?.GetMethodBody()?.GetILAsByteArray().Length == 85 &&
			QueryHooks.Exclusive(zone) && QueryHooks.Exclusive(point) &&
			QueryHooks.Exclusive(QueryHooks.Unique(typeof(ZoneSystem), "GetZone"));
		if (!compatible) QueryHooks.Warn(typeof(Location), "GetZoneLocation");
	}

	[HarmonyPostfix, HarmonyPatch("Awake")]
	private static void Added() => Index.Clear();

	[HarmonyPostfix, HarmonyPatch("OnDestroy")]
	private static void Removed() => Index.Clear();

	private static bool UseIndex(bool run)
	{
		if (!run || !compatible || Location.s_allLocations.Count < 8 || !Rules.LocationZones.Active()) return false;
		// Avoid classifying markers for a single request.
		int frame = Time.frameCount;
		if (frame == lastQueryFrame) return !Index.PreferLinear(Location.s_allLocations, frame);
		lastQueryFrame = frame;
		return false;
	}

	[HarmonyPrefix, HarmonyPriority(Priority.Last), HarmonyPatch("GetZoneLocation", typeof(Vector2s))]
	private static bool ByZone(Vector2s __0, ref Location __result, bool __runOriginal)
	{
		if (!UseIndex(__runOriginal)) return true;
		__result = Lookup(__0);
		return false;
	}

	[HarmonyPrefix, HarmonyPriority(Priority.Last), HarmonyPatch("GetZoneLocation", typeof(Vector3))]
	private static bool ByPoint(Vector3 __0, ref Location __result, bool __runOriginal)
	{
		if (!UseIndex(__runOriginal)) return true;
		__result = Lookup(ZoneSystem.GetZone(__0));
		return false;
	}

	private static Location Lookup(Vector2s zone)
	{
		using var sample = PerformanceMetrics.Measure(WorkKind.Locations);
		var result = Index.Find(Location.s_allLocations, zone, lastQueryFrame, out int reads);
		PerformanceMetrics.Count(WorkKind.Locations, reads, reads <= 1 ? 1 : 0);
		return result;
	}
}
