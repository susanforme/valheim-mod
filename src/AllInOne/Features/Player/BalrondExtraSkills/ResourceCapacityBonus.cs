using HarmonyLib;
using UnityEngine;

namespace BalrondExtraSkills;

internal static class ResourceCapacityBonus
{
	[HarmonyPatch(typeof(Player), "GetTotalFoodValue")]
	private static class Player_GetTotalFoodValue_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance, ref float hp, ref float stamina, ref float eitr)
		{
			GetBonuses(__instance, out var hp2, out var stamina2, out var eitr2);
			hp = Mathf.Max(1f, hp + hp2);
			stamina = Mathf.Max(1f, stamina + stamina2);
			eitr = Mathf.Max(0f, eitr + eitr2);
		}
	}

	private const float CacheSeconds = 0.15f;

	private static Player s_player;

	private static float s_expiresAt;

	private static float s_hpBonus;

	private static float s_staminaBonus;

	private static float s_eitrBonus;

	private static void GetBonuses(Player player, out float hp, out float stamina, out float eitr)
	{
		if (player == null)
		{
			hp = (stamina = (eitr = 0f));
			return;
		}
		bool flag = player == Player.m_localPlayer;
		if (flag && s_player == player && Time.unscaledTime < s_expiresAt)
		{
			hp = s_hpBonus;
			stamina = s_staminaBonus;
			eitr = s_eitrBonus;
			return;
		}
		hp = VitalitySkill.GetBonusHp(player);
		stamina = EnduranceSkill.GetBonusStamina(player);
		eitr = ArcanaSkill.GetBonusEitr(player);
		if (flag)
		{
			s_player = player;
			s_hpBonus = hp;
			s_staminaBonus = stamina;
			s_eitrBonus = eitr;
			s_expiresAt = Time.unscaledTime + 0.15f;
		}
	}

	internal static void Invalidate()
	{
		s_player = null;
		s_expiresAt = 0f;
	}
}
