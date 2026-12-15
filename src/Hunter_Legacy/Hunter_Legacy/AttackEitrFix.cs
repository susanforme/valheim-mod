using System;
using System.Collections.Generic;
using HarmonyLib;

namespace Hunter_Legacy;

[HarmonyPatch]
internal static class AttackEitrFix
{
	private static readonly HashSet<string> ManagedPrefabs = new HashSet<string> { "BowEvoCoreAshlandsLightning_DO", "CrossbowEvoCoreAshlandsLightning_DO" };
	[HarmonyPostfix]
	[HarmonyPatch(typeof(Attack), "GetAttackEitr", new Type[] { })]
	[HarmonyPriority(800)]
	private static void GetAttackEitr_Postfix(Attack __instance, ref float __result)
	{
		if (!(__instance.m_weapon?.m_dropPrefab == null) && ManagedPrefabs.Contains(__instance.m_weapon.m_dropPrefab.name))
		{
			if (__instance.m_attackEitr <= 0f)
			{
				__result = 0f;
				return;
			}
			float attackEitr = __instance.m_attackEitr;
			float skillFactor = __instance.m_character.GetSkillFactor(__instance.m_weapon.m_shared.m_skillType);
			__result = attackEitr - attackEitr * 0.33f * skillFactor;
		}
	}
}
