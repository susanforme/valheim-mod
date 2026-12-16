using System;
using HarmonyLib;

namespace ImmersiveTrader.AfkTraining;

[HarmonyPatch(typeof(ZNetScene), "Awake")]
internal static class DummyRegisterPatch
{
	private static void Postfix(ZNetScene __instance)
	{
		try
		{
			DummyPrefab.Register(__instance);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogError("Trader dummy registration failed: " + ex);
		}
	}
}
