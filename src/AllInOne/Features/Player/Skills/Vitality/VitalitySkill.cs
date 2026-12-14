using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

public sealed class VitalitySkill : BaseSkill
{
	[HarmonyPatch(typeof(Player), "EatFood")]
	private static class EatPatch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance, ItemDrop.ItemData item, ref bool __result)
		{
			if (__result && item != null && item.m_shared != null)
			{
				AwardFood(__instance, item.m_shared.m_food);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "SetSleeping")]
	private static class SleepPatch
	{
		[HarmonyPrefix]
		private static void Prefix(Player __instance, out bool __state)
		{
			__state = __instance != null && __instance.IsSleeping();
		}

		[HarmonyPostfix]
		private static void Postfix(Player __instance, bool sleep, bool __state)
		{
			if (!(!SkillRuntime.IsLocal(__instance) || !__state || sleep) && !__instance.IsSleeping())
			{
				ExtraSkillsConfig settings = SkillServices.Settings;
				float num = settings?.VitalitySleepAwardCooldownSeconds.Value ?? 2f;
				if (!(Time.time - s_lastSleepAward < num))
				{
					s_lastSleepAward = Time.time;
					SkillXpRouter.Raise(__instance, Instance.SkillType, settings?.VitalitySleepXpPerWake.Value ?? 0.25f, "Vitality sleep");
				}
			}
		}
	}

	private static VitalitySkill _instance;

	private static float s_lastSleepAward = float.NegativeInfinity;

	public static VitalitySkill Instance => _instance ?? (_instance = new VitalitySkill());

	private VitalitySkill()
		: base(15001, "vitalityskill", "vitality")
	{
	}

	internal static void ResetRuntimeState()
	{
		s_lastSleepAward = float.NegativeInfinity;
	}

	internal static float GetBonusHp(Player p)
	{
		if (p == null || !SkillRegistry.IsSkillEnabled(Instance.SkillType))
		{
			return 0f;
		}
		float num = SkillServices.Settings?.VitalityHealthBonusAt100.Value ?? 10f;
		return SkillRuntime.SignedFactor(p, Instance.SkillType) * num * SkillRegistry.GetSkillEffectMultiplier(Instance.SkillType);
	}

	private static void AwardFood(Player p, float value)
	{
		if (SkillRuntime.IsLocal(p) && !(value <= 0f))
		{
			ExtraSkillsConfig settings = SkillServices.Settings;
			float a = value * (settings?.VitalityFoodXpPerHealth.Value ?? 0.01f);
			a = Mathf.Min(a, settings?.VitalityMaxFoodXpPerEat.Value ?? 2f);
			SkillXpRouter.Raise(p, Instance.SkillType, a, "Vitality food");
		}
	}
}
