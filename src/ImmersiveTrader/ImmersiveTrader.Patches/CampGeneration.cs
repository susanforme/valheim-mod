using System;
using System.Collections;
using System.Diagnostics;
using System.Reflection;
using HarmonyLib;

namespace ImmersiveTrader.Patches;

[HarmonyPatch]
internal static class CampGeneration
{
	private static readonly MethodInfo? Search = AccessTools.Method(typeof(ZoneSystem), "GenerateLocationsTimeSliced", new Type[3]
	{
		typeof(ZoneSystem.ZoneLocation),
		typeof(Stopwatch),
		typeof(ZPackage)
	});

	private static ZoneSystem.ZoneLocation? _current;

	private static ZoneSystem? _world;

	private static bool _again;

	internal static ZoneSystem.ZoneLocation? Asking
	{
		get
		{
			if (_current == null || !(_world != null) || !(ZoneSystem.instance == _world) || _world.LocationsGenerated)
			{
				return null;
			}
			return _current;
		}
	}

	private static bool Prepare()
	{
		return Search != null;
	}

	private static MethodBase TargetMethod()
	{
		return Search;
	}

	private static void Postfix(ZoneSystem __instance, ZoneSystem.ZoneLocation location, Stopwatch timeSliceStopwatch, ref IEnumerator __result)
	{
		if (!_again && __result != null && location != null)
		{
			__result = Follow(__instance, location, timeSliceStopwatch, __result);
		}
	}

	private static IEnumerator Follow(ZoneSystem zones, ZoneSystem.ZoneLocation location, Stopwatch watch, IEnumerator first)
	{
		_current = location;
		_world = zones;
		try
		{
			while (first.MoveNext())
			{
				yield return first.Current;
			}
			if (!TraderPlacementCheck.IsStarter(location) || Stands(zones, location) || !OtherStarterStands(zones, location))
			{
				yield break;
			}
			float full = location.m_minDistanceFromSimilar;
			try
			{
				for (float apart = full - 100f; apart >= 599.5f; apart -= 100f)
				{
					location.m_minDistanceFromSimilar = apart;
					_again = true;
					IEnumerator next;
					try
					{
						next = (IEnumerator)Search.Invoke(zones, new object[3]
						{
							location,
							watch,
							new ZPackage()
						});
					}
					finally
					{
						_again = false;
					}
					while (next.MoveNext())
					{
						yield return next.Current;
					}
					if (Stands(zones, location))
					{
						Plugin.Log.LogInfo($"Camps: {location.m_prefabName} found no place {full:0} m from the other starter camp; placed {apart:0} m or more from it.");
						break;
					}
				}
			}
			finally
			{
				location.m_minDistanceFromSimilar = full;
			}
		}
		finally
		{
			if (_current == location)
			{
				_current = null;
				_world = null;
			}
		}
	}

	private static bool Stands(ZoneSystem zones, ZoneSystem.ZoneLocation location)
	{
		foreach (ZoneSystem.LocationInstance value in zones.m_locationInstances.Values)
		{
			if (value.m_location == location || string.Equals(value.m_location?.m_prefabName, location.m_prefabName, StringComparison.Ordinal))
			{
				return true;
			}
		}
		return false;
	}

	private static bool OtherStarterStands(ZoneSystem zones, ZoneSystem.ZoneLocation location)
	{
		foreach (ZoneSystem.LocationInstance value in zones.m_locationInstances.Values)
		{
			ZoneSystem.ZoneLocation location2 = value.m_location;
			if (location2 != null && TraderPlacementCheck.IsStarter(location2) && !string.Equals(location2.m_prefabName, location.m_prefabName, StringComparison.Ordinal))
			{
				return true;
			}
		}
		return false;
	}
}
