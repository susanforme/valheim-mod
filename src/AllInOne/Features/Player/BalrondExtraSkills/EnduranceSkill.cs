using System;
using HarmonyLib;
using UnityEngine;

namespace BalrondExtraSkills;

public sealed class EnduranceSkill : BaseSkill
{
	[HarmonyPatch(typeof(Player), "RPC_UseStamina", new Type[]
	{
		typeof(long),
		typeof(float)
	})]
	private static class SpendPatch
	{
		[HarmonyPrefix]
		private static void Prefix(Player __instance, float v, out float __state)
		{
			__state = (SkillRuntime.IsLocal(__instance) ? __instance.GetStamina() : (-1f));
		}

		[HarmonyPostfix]
		private static void Postfix(Player __instance, float v, float __state)
		{
			if (__state >= 0f)
			{
				Observe(__instance, Mathf.Max(0f, __state - __instance.GetStamina()), __state);
			}
		}
	}

	private static EnduranceSkill _instance;

	private static bool s_armed;

	private static float s_spent;

	private static Player s_maxStaminaPlayer;

	private static float s_cachedMaxStamina;

	private static float s_maxStaminaExpiresAt;

	private const float MaxStaminaCacheSeconds = 0.2f;

	public static EnduranceSkill Instance => _instance ?? (_instance = new EnduranceSkill());

	private EnduranceSkill()
		: base(15003, "enduranceskill", "endurance")
	{
	}

	internal static void ResetRuntimeState()
	{
		s_armed = false;
		s_spent = 0f;
		s_maxStaminaPlayer = null;
		s_cachedMaxStamina = 0f;
		s_maxStaminaExpiresAt = 0f;
	}

	internal static float GetBonusStamina(Player p)
	{
		if (p == null || !BalrondSkillSystem.IsSkillEnabled(Instance.SkillType))
		{
			return 0f;
		}
		float num = BesRuntime.Settings?.EnduranceStaminaBonusAt100.Value ?? 20f;
		return SkillRuntime.SignedFactor(p, Instance.SkillType) * num * BalrondSkillSystem.GetSkillEffectMultiplier(Instance.SkillType);
	}

	private static float GetCachedMaxStamina(Player player)
	{
		if (player == null)
		{
			return 1f;
		}
		float unscaledTime = Time.unscaledTime;
		if (s_maxStaminaPlayer == player && unscaledTime < s_maxStaminaExpiresAt && s_cachedMaxStamina > 0f)
		{
			return s_cachedMaxStamina;
		}
		s_maxStaminaPlayer = player;
		s_cachedMaxStamina = Mathf.Max(1f, player.GetMaxStamina());
		s_maxStaminaExpiresAt = unscaledTime + 0.2f;
		return s_cachedMaxStamina;
	}

	private static void Observe(Player p, float actualSpent, float staminaBeforeSpend)
	{
		if (!BalrondSkillSystem.IsSkillEnabled(Instance.SkillType))
		{
			ResetRuntimeState();
		}
		else
		{
			if (!SkillRuntime.IsLocal(p) || p.IsDead() || actualSpent < 0f)
			{
				return;
			}
			ExtraSkillsConfig settings = BesRuntime.Settings;
			float cachedMaxStamina = GetCachedMaxStamina(p);
			float num = p.GetStamina() / cachedMaxStamina;
			float num2 = Mathf.Max(0f, staminaBeforeSpend) / cachedMaxStamina;
			float num3 = settings?.EnduranceRearmFraction.Value ?? 0.7f;
			float num4 = settings?.EnduranceTriggerFraction.Value ?? 0.1f;
			if (!s_armed && num2 >= num3)
			{
				s_armed = true;
				s_spent = 0f;
			}
			if (!s_armed)
			{
				return;
			}
			s_spent += actualSpent;
			if (!(num > num4))
			{
				float num5 = settings?.EnduranceMinimumSpent.Value ?? 25f;
				if (s_spent >= num5)
				{
					float a = s_spent * (settings?.EnduranceXpPerStaminaSpent.Value ?? 0.02f);
					a = Mathf.Min(a, settings?.EnduranceMaxXpPerCycle.Value ?? 5f);
					SkillXpRouter.Raise(p, Instance.SkillType, a, "Endurance cycle");
				}
				s_armed = false;
				s_spent = 0f;
			}
		}
	}
}
