using System;
using System.Reflection;
using HarmonyLib;

namespace ImmersiveTrader;

[HarmonyPatch]
internal static class EnhancementMaxEitrPatch
{
	private static MethodBase? Target()
	{
		return AccessTools.Method(typeof(Player), "SetMaxEitr", new Type[2]
		{
			typeof(float),
			typeof(bool)
		}) ?? AccessTools.Method(typeof(Player), "SetMaxEitr");
	}

	private static bool Prepare()
	{
		if (Target() != null)
		{
			return true;
		}
		Plugin.Log.LogWarning("Focus: Player.SetMaxEitr not found; max Eitr bonus disabled.");
		return false;
	}

	private static MethodBase TargetMethod()
	{
		return Target();
	}

	private static void Prefix(Player __instance, ref float __0)
	{
		if ((object)__instance == Player.m_localPlayer && EnhancementStatusRegistry.Has(__instance, "focus"))
		{
			__0 *= 1.15f;
		}
	}
}
