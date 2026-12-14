using HarmonyLib;
using UnityEngine;

namespace BalrondExtraSkills;

public sealed class FortitudeSkill : BaseSkill
{
	[HarmonyPatch(typeof(Player), "GetBodyArmor")]
	private static class Player_GetBodyArmor_Patch
	{
		[HarmonyPostfix]
		[HarmonyPriority(0)]
		private static void Postfix(Player __instance, ref float __result)
		{
			__result = Mathf.Max(0f, __result + GetArmorBonus(__instance));
		}
	}

	private static FortitudeSkill _instance;

	public static FortitudeSkill Instance => _instance ?? (_instance = new FortitudeSkill());

	internal static void ResetRuntimeState()
	{
	}

	private FortitudeSkill()
		: base(15005, "fortitudeskill", "fortitude")
	{
	}

	internal static float GetArmorBonus(Player player)
	{
		if (player == null)
		{
			return 0f;
		}
		if (!BalrondSkillSystem.IsSkillEnabled(Instance.SkillType))
		{
			return 0f;
		}
		if (player.GetSkills() == null)
		{
			return 0f;
		}
		float level = SkillRuntime.GetLevel(player, Instance.SkillType);
		float b = BesRuntime.Settings?.FortitudeArmorBonusAt100.Value ?? 10f;
		float skillEffectMultiplier = BalrondSkillSystem.GetSkillEffectMultiplier(Instance.SkillType);
		return level / 100f * Mathf.Max(0f, b) * skillEffectMultiplier;
	}

	private static float GetDamageCompositionMultiplier(HitData hit, float elementalMultiplier)
	{
		if (hit == null)
		{
			return 1f;
		}
		float num = Mathf.Max(0f, hit.m_damage.m_fire) + Mathf.Max(0f, hit.m_damage.m_frost) + Mathf.Max(0f, hit.m_damage.m_lightning);
		if (num <= 0f)
		{
			return 1f;
		}
		float num2 = Mathf.Max(0f, hit.m_damage.GetTotalDamage());
		if (num2 <= 0f)
		{
			return 1f;
		}
		float num3 = Mathf.Clamp01(num / num2);
		return 1f - num3 + num3 * Mathf.Max(0f, elementalMultiplier);
	}

	private static float GetSourceMultiplier(Player player, HitData hit, ExtraSkillsConfig settings)
	{
		if (hit == null)
		{
			return 0f;
		}
		float b = settings?.FortitudeEnvironmentalXpMultiplier.Value ?? 0.25f;
		float b2 = settings?.FortitudeSelfAndFallXpMultiplier.Value ?? 0f;
		HitData.HitType hitType = hit.m_hitType;
		HitData.HitType hitType2 = hitType;
		if (hitType2 - 3 <= HitData.HitType.EnemyHit || hitType2 == HitData.HitType.EdgeOfWorld || hitType2 == HitData.HitType.Self)
		{
			return Mathf.Max(0f, b2);
		}
		Character character = (hit.HaveAttacker() ? hit.GetAttacker() : null);
		if (character != null)
		{
			if (character == player)
			{
				return Mathf.Max(0f, b2);
			}
			return 1f;
		}
		return Mathf.Max(0f, b);
	}

	internal static void OnDamageTaken(Player player, HitData originalHit, float hpLost)
	{
		if (player == null || player != Player.m_localPlayer || !BalrondSkillSystem.IsSkillEnabled(Instance.SkillType) || hpLost <= 0f || player.IsDead() || player.InCutscene() || player.InIntro())
		{
			return;
		}
		ExtraSkillsConfig settings = BesRuntime.Settings;
		float b = settings?.FortitudeXpPerHpLost.Value ?? 0.016f;
		float b2 = settings?.FortitudeMaxXpPerHit.Value ?? 1f;
		float elementalMultiplier = settings?.FortitudeElementalXpMultiplier.Value ?? 0.5f;
		float sourceMultiplier = GetSourceMultiplier(player, originalHit, settings);
		if (!(sourceMultiplier <= 0f))
		{
			float damageCompositionMultiplier = GetDamageCompositionMultiplier(originalHit, elementalMultiplier);
			float a = hpLost * Mathf.Max(0f, b) * sourceMultiplier * damageCompositionMultiplier;
			a = Mathf.Min(a, Mathf.Max(0f, b2));
			if (a > 0f)
			{
				SkillXpRouter.Raise(player, Instance.SkillType, a, "Fortitude damage");
			}
		}
	}
}
