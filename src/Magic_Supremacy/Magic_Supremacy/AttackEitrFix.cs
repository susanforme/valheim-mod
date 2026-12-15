using System;
using System.Collections.Generic;
using HarmonyLib;

namespace Magic_Supremacy;

[HarmonyPatch]
internal static class AttackEitrFix
{
	private static readonly HashSet<string> ManagedPrefabs = new HashSet<string>
	{
		"StaffBloodcallerHeal_DO", "StaffBloodcallerShotgun_DO", "StaffDeathcallerBlaster_DO", "StaffDeathcallerPoisonDO", "StaffFirecallerBlaster_DO", "StaffFirecallerRing_DO", "StaffFrostcallerShotgun_DO", "StaffLightcallerHeal_DO", "StaffLightcallerSphere_DO", "StaffMushroomcallerMushroom_DO",
		"StaffStonecallerBurst_DO", "StaffStormcallerShocker_DO", "StaffStormcallerSphere_DO", "StaffTotemcallerBoomerang_DO", "StaffTotemcallerTotem_DO", "StaffWindcallerBuff_DO"
	};
	[HarmonyPriority(800)]
	[HarmonyPatch(typeof(Attack), "GetAttackEitr", new Type[] { })]
	[HarmonyPostfix]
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
