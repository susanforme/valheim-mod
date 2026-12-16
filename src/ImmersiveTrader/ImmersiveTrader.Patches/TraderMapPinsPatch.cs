using System;
using System.Collections.Generic;
using HarmonyLib;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(Minimap), "UpdateLocationPins")]
internal static class TraderMapPinsPatch
{
	private static void Postfix(Minimap __instance, List<Minimap.PinData> ___m_pins)
	{
		try
		{
			TraderMapPins.Tick(__instance, ___m_pins);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Trader map icons: " + ex.Message);
		}
	}
}
