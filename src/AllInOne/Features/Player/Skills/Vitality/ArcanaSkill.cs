using System;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

public sealed class ArcanaSkill : BaseSkill
{
	[HarmonyPatch(typeof(Player), "EatFood")]
	private static class EatPatch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance, ItemDrop.ItemData item, ref bool __result)
		{
			if (__result && SkillRuntime.IsLocal(__instance) && item != null && item.m_shared != null && !(item.m_shared.m_foodEitr <= 0f))
			{
				ExtraSkillsConfig settings = SkillServices.Settings;
				float a = item.m_shared.m_foodEitr * (settings?.ArcanaFoodXpPerEitr.Value ?? 0.02f);
				a = Mathf.Min(a, settings?.ArcanaMaxFoodXpPerEat.Value ?? 2f);
				SkillXpRouter.Raise(__instance, Instance.SkillType, a, "Arcana food");
			}
		}
	}

	[HarmonyPatch(typeof(Player), "RPC_UseEitr", new Type[]
	{
		typeof(long),
		typeof(float)
	})]
	private static class SpendPatch
	{
		[HarmonyPrefix]
		private static void Prefix(Player __instance, float v, out float __state)
		{
			__state = (SkillRuntime.IsLocal(__instance) ? __instance.GetEitr() : (-1f));
		}

		[HarmonyPostfix]
		private static void Postfix(Player __instance, float v, float __state)
		{
			if (!(__state < 0f) && SkillRuntime.IsLocal(__instance))
			{
				float num = Mathf.Max(0f, __state - __instance.GetEitr());
				if (!(num <= 0f))
				{
					ExtraSkillsConfig settings = SkillServices.Settings;
					float a = num * (settings?.ArcanaXpPerEitrSpent.Value ?? 0.02f);
					a = Mathf.Min(a, settings?.ArcanaMaxXpPerSpendEvent.Value ?? 2f);
					SkillXpRouter.Raise(__instance, Instance.SkillType, a, "Arcana spend");
				}
			}
		}
	}

	private static ArcanaSkill _instance;

	public static ArcanaSkill Instance => _instance ?? (_instance = new ArcanaSkill());

	private ArcanaSkill()
		: base(15002, "arcanaskill", "arcana")
	{
	}

	internal static void ResetRuntimeState()
	{
	}

	internal static float GetBonusEitr(Player p)
	{
		if (p == null || !SkillRegistry.IsSkillEnabled(Instance.SkillType))
		{
			return 0f;
		}
		float num = SkillServices.Settings?.ArcanaEitrBonusAt100.Value ?? 10f;
		return SkillRuntime.SignedFactor(p, Instance.SkillType) * num * SkillRegistry.GetSkillEffectMultiplier(Instance.SkillType);
	}
}
