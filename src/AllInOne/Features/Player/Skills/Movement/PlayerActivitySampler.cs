using System;
using HarmonyLib;

namespace AllInOne.SkillFeatures;

internal static class PlayerActivitySampler
{
	[HarmonyPatch(typeof(Player), "UpdateStats", new Type[] { typeof(float) })]
	private static class Player_UpdateStats_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance)
		{
			if (!(__instance == null) && !(__instance != Player.m_localPlayer))
			{
				SneakSpeedBonus.OnPlayerStatsUpdate(__instance);
				HaulingSkill.OnPlayerStatsUpdate(__instance);
				SailingSkill.OnPlayerStatsUpdate(__instance);
			}
		}
	}
}
