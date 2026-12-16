using System;
using HarmonyLib;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(ZoneSystem), "Start")]
internal static class CampWatchdogStart
{
	private static void Postfix(ZoneSystem __instance)
	{
		try
		{
			__instance.StartCoroutine(CampWatchdog.Run(__instance));
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Camp watchdog did not start: " + ex.Message);
		}
	}
}
