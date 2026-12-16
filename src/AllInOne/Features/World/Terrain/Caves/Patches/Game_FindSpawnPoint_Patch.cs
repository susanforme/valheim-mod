using HarmonyLib;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(Game), "FindSpawnPoint")]
internal static class Game_FindSpawnPoint_Patch
{
	private static Vector3? _protectSpawn;

	private static void Prefix(Game __instance)
	{
		_protectSpawn = null;
		if (!__instance.m_respawnAfterDeath && __instance.m_playerProfile.HaveLogoutPoint())
		{
			Vector3 logoutPoint = __instance.m_playerProfile.GetLogoutPoint();
			if (Heightmap.GetHeight(logoutPoint, out var height) && logoutPoint.y < height - 1f)
			{
				_protectSpawn = logoutPoint;
			}
		}
	}

	private static void Postfix(ref Vector3 point, ref bool usedLogoutPoint, ref bool __result)
	{
		Vector3? protectSpawn = _protectSpawn;
		if (protectSpawn.HasValue)
		{
			Vector3 valueOrDefault = protectSpawn.GetValueOrDefault();
			_protectSpawn = null;
			if (__result && usedLogoutPoint && Utils.DistanceXZ(point, valueOrDefault) < 0.5f && point.y > valueOrDefault.y + 0.5f)
			{
				point.y = valueOrDefault.y + 0.25f;
			}
		}
	}
}
