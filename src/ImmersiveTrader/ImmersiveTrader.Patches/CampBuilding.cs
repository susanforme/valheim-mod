using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using ImmersiveTrader.Components;
using UnityEngine;

namespace ImmersiveTrader.Patches;

internal static class CampBuilding
{
	internal const string Key = "it_camp_build";

	private static readonly FieldInfo Locations = AccessTools.Field(typeof(Location), "s_allLocations");

	internal const float BeyondDome = 10f;

	private static readonly List<TraderSafeZone> Zones = new List<TraderSafeZone>();

	internal static bool Allowed
	{
		get
		{
			if (ZoneSystem.instance != null)
			{
				return ZoneSystem.instance.GetGlobalKey("it_camp_build");
			}
			return false;
		}
	}

	internal static bool IsCamp(Location location)
	{
		return location.gameObject.name.StartsWith("ImmersiveTrader_", StringComparison.Ordinal);
	}

	internal static bool OtherNoBuildZone(Vector3 point)
	{
		if (!(Locations?.GetValue(null) is IEnumerable enumerable))
		{
			return false;
		}
		foreach (object item in enumerable)
		{
			if (item is Location { m_noBuild: not false } location && location.IsInside(point, 0f, buildCheck: true) && !IsCamp(location))
			{
				return true;
			}
		}
		return false;
	}

	internal static bool OnlyFarCamps(Vector3 point)
	{
		if (!(Locations?.GetValue(null) is IEnumerable enumerable))
		{
			return false;
		}
		bool result = false;
		foreach (object item in enumerable)
		{
			if (!(item is Location { m_noBuild: not false } location) || !location.IsInside(point, 0f, buildCheck: true) || !IsCamp(location))
			{
				continue;
			}
			location.GetComponentsInChildren(Zones);
			bool flag = false;
			foreach (TraderSafeZone zone in Zones)
			{
				if (!(zone.Radius < 2f))
				{
					flag = true;
					if (Utils.DistanceXZ(zone.transform.position, point) <= zone.Radius + 10f)
					{
						return false;
					}
				}
			}
			if (!flag)
			{
				return false;
			}
			result = true;
		}
		return result;
	}

	internal static string Set(string what)
	{
		if (ZoneSystem.instance == null)
		{
			return "Enter a world first.";
		}
		what = what.ToLowerInvariant();
		if (what == "on")
		{
			ZoneSystem.instance.SetGlobalKey("it_camp_build");
		}
		else
		{
			if (!(what == "off"))
			{
				return "Building in the trader camps is " + (Allowed ? "ALLOWED" : "not allowed") + " (it camps build on | off).";
			}
			ZoneSystem.instance.RemoveGlobalKey("it_camp_build");
		}
		if (!(what == "on"))
		{
			return "The trader camps are closed to building again.";
		}
		return "Everybody may now build, level and take down pieces inside the trader camps (saved with the world; it takes a moment to reach the players). 'it camps build off' closes it again.";
	}
}
