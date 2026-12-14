// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class Stamina
{
	internal static float CostRate
	{
		get
		{
			if (!Settings.Ready || AllInOnePlugin.StaminaCost == null)
			{
				return 1f;
			}
			return Mathf.Clamp01(AllInOnePlugin.StaminaCost.Value / 100f);
		}
	}

	internal static bool Infinite => CostRate < 0.999f;
}

[HarmonyPatch(typeof(Player), "GetBuildStamina")]
internal static class Patch_Player_GetBuildStamina
{
	private static void Postfix(ref float __result)
	{
		if (Settings.Ready && AllInOnePlugin.BuildStaminaRate != null)
		{
			__result *= Mathf.Clamp01(AllInOnePlugin.BuildStaminaRate.Value / 100f);
		}
	}
}

[HarmonyPatch(typeof(Attack), "GetAttackEitr", new Type[]
{
	typeof(Character),
	typeof(ItemDrop.ItemData)
})]
internal static class Patch_Attack_GetAttackEitr
{
	private static void Postfix(Character character, ref float __result)
	{
		if (Settings.Ready && __result > 0f && AllInOnePlugin.EitrCost != null && (object)character == Player.m_localPlayer)
		{
			__result *= Mathf.Clamp01(AllInOnePlugin.EitrCost.Value / 100f);
		}
	}
}

[HarmonyPatch(typeof(Player), "UseStamina")]
internal static class Patch_Player_UseStamina
{
	private static bool Prefix(Player __instance, ref float v)
	{
		if (!Stamina.Infinite)
		{
			return true;
		}
		if ((object)__instance != Player.m_localPlayer)
		{
			return true;
		}
		float costRate = Stamina.CostRate;
		if (costRate <= 0f)
		{
			return false;
		}
		if (costRate >= 1f)
		{
			return true;
		}
		v *= costRate;
		return true;
	}
}
