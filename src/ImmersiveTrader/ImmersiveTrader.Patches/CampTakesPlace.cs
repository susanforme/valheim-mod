using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(ZoneSystem), "RegisterLocation")]
internal static class CampTakesPlace
{
	internal static ZoneSystem.ZoneLocation? Placing;

	private static void Prefix(ZoneSystem __instance, ZoneSystem.ZoneLocation location, Vector3 pos, bool generated)
	{
		if (generated || location == null || !TraderCampSpacingPatch.IsCamp(location) || (Placing != location && CampGeneration.Asking != location))
		{
			return;
		}
		float num = TraderCampSpacingPatch.EdgeOf(location);
		Vector2s zone = ZoneSystem.GetZone(pos);
		List<KeyValuePair<Vector2s, ZoneSystem.LocationInstance>> list = null;
		foreach (KeyValuePair<Vector2s, ZoneSystem.LocationInstance> locationInstance in __instance.m_locationInstances)
		{
			if (TraderCampSpacingPatch.GivesWay(locationInstance.Value) && (locationInstance.Key.Equals(zone) || !(Utils.DistanceXZ(locationInstance.Value.m_position, pos) >= num)))
			{
				(list ?? (list = new List<KeyValuePair<Vector2s, ZoneSystem.LocationInstance>>())).Add(locationInstance);
			}
		}
		if (list == null)
		{
			return;
		}
		List<string> list2 = new List<string>();
		foreach (KeyValuePair<Vector2s, ZoneSystem.LocationInstance> item in list)
		{
			ZoneSystem.LocationInstance ruin = item.Value;
			__instance.m_locationInstances.Remove(item.Key);
			foreach (List<ZoneSystem.LocationInstance> value in __instance.m_locationIDCache.Values)
			{
				value.RemoveAll(Same);
			}
			foreach (List<ZoneSystem.LocationInstance> value2 in __instance.m_locationGroupCache.Values)
			{
				value2.RemoveAll(Same);
			}
			foreach (List<ZoneSystem.LocationInstance> value3 in __instance.m_locationMaxGroupCache.Values)
			{
				value3.RemoveAll(Same);
			}
			list2.Add($"{ruin.m_location.m_prefabName} ({Utils.DistanceXZ(ruin.m_position, pos):0} m)");
			bool Same(ZoneSystem.LocationInstance one)
			{
				if (one.m_location == ruin.m_location)
				{
					return one.m_position == ruin.m_position;
				}
				return false;
			}
		}
		Plugin.Log.LogInfo(string.Format("Camps: {0} takes its place at {1:0}, {2:0}; ruins without a dungeon that were not built yet left the list: {3}.", location.m_prefabName, pos.x, pos.z, string.Join(", ", list2)));
	}

	private static void Postfix()
	{
		TraderCampSpacingPatch.Forget();
	}
}
