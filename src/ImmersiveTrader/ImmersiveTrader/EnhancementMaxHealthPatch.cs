using System;
using System.Reflection;
using HarmonyLib;

namespace ImmersiveTrader;

[HarmonyPatch]
internal static class EnhancementMaxHealthPatch
{
	private static MethodBase? Target()
	{
		return AccessTools.Method(typeof(Character), "SetMaxHealth", new Type[1] { typeof(float) });
	}

	private static bool Prepare()
	{
		if (Target() != null)
		{
			return true;
		}
		Plugin.Log.LogWarning("Vitality: Character.SetMaxHealth(float) not found; max HP bonus disabled.");
		return false;
	}

	private static MethodBase TargetMethod()
	{
		return Target();
	}

	private static void Prefix(Character __instance, ref float __0)
	{
		if (__instance is Player player && (object)player == Player.m_localPlayer && EnhancementStatusRegistry.Has(player, "vitality"))
		{
			__0 *= 1.1f;
		}
	}
}
