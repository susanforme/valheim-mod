using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

// Share only the current pass's bounds. Leave all ownership operations,
// including every remote peer lookup and its active-area test, in the game.
[HarmonyPatch(typeof(ZDOMan), "ReleaseNearbyZDOS")]
internal static class ActiveAreas
{
	private static readonly MethodInfo InArea = typeof(ZNetScene).GetMethod("InActiveArea",
		BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null,
		new[] { typeof(Vector3), typeof(Vector2s) }, null);
	private static bool patched, compatible;

	internal static void Reset() => compatible = false;

	internal static void Check()
	{
		var inside = QueryHooks.Unique(typeof(ZNetScene), "PointInsideActiveArea");
		compatible = patched && InArea?.GetMethodBody()?.GetILAsByteArray().Length == 8 &&
			inside?.GetMethodBody()?.GetILAsByteArray().Length == 141 &&
			QueryHooks.Exclusive(InArea) && QueryHooks.Exclusive(inside) &&
			QueryHooks.Exclusive(QueryHooks.Unique(typeof(ZDOMan), "ReleaseNearbyZDOS")) &&
			QueryHooks.Exclusive(QueryHooks.Unique(typeof(ZoneSystem), "GetZonePos")) &&
			QueryHooks.Exclusive(QueryHooks.Unique(typeof(ZNet), "GetSyncedSimulationDistance")) &&
			QueryHooks.Exclusive(QueryHooks.Unique(typeof(ZNet), "GetDesiredSimulationDistance")) &&
			QueryHooks.Exclusive(QueryHooks.Unique(typeof(GraphicsSettingsManager), "GetSimulationDistance")) &&
			QueryHooks.Exclusive(QueryHooks.Unique(typeof(SimulationDistance), "GetSimulationDistance"));
		if (!compatible) QueryHooks.Warn(typeof(ZDOMan), "ReleaseNearbyZDOS");
	}

	internal readonly struct Bounds
	{
		private readonly Vector3 center;
		private readonly float halfWidth, radiusSquared;
		private readonly bool clipCorners;

		internal Bounds(Vector2s zone, SimulationDistance distance, float size)
		{
			center = ZoneSystem.GetZonePos(zone);
			halfWidth = (distance.NearSimulationDistance == 1 ? 1f : 1.5f) * size;
			clipCorners = distance.NearSimulationDistance == 2 && !distance.IsClassic;
			float radius = size * 1.75f;
			radiusSquared = radius * radius;
		}

		internal bool Contains(Vector3 point)
		{
			point.y = 0f;
			return Utils.ChebyshevDistance(center, point) <= halfWidth &&
				(!clipCorners || (center - point).sqrMagnitude < radiusSquared);
		}
	}

	private struct Cache
	{
		internal bool Initialized, Enabled;
		internal Bounds Area;
	}

	private static bool Contains(Vector3 point, Vector2s zone, ref Cache cache)
	{
		if (!cache.Initialized)
		{
			cache.Enabled = compatible && Rules.ActiveAreas.Active();
			if (cache.Enabled)
				cache.Area = new Bounds(zone, ZNet.instance.GetSyncedSimulationDistance(), ZoneSystem.instance.m_zoneSize);
			cache.Initialized = true;
		}
		return cache.Enabled ? cache.Area.Contains(point) : ZNetScene.InActiveArea(point, zone);
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
		ILGenerator generator, MethodBase original)
	{
		var code = new List<CodeInstruction>(instructions);
		var body = original.GetMethodBody();
		patched = body is { InitLocals: true } && body.GetILAsByteArray().Length == 208 &&
			QueryHooks.WithCache<Cache>(code, generator, InArea, QueryHooks.Unique(typeof(ActiveAreas), nameof(Contains)), 2);
		return code;
	}
}
