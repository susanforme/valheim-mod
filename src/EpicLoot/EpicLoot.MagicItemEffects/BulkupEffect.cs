using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch]
public static class BulkupEffect
{
	[HarmonyPriority(300)]
	[HarmonyPatch(typeof(SEMan), "ModifyHealthRegen")]
	public static class ModifyHealthRegen_Patch
	{
		public static void Postfix(SEMan __instance, ref float regenMultiplier)
		{
			if (!(__instance.m_character != Player.m_localPlayer))
			{
				regenMultiplier = GetHealthRegenWithBulkUp(regenMultiplier);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "GetTotalFoodValue")]
	public static class Player_GetTotalFoodValue_Patch
	{
		public static void Postfix(Player __instance, ref float hp)
		{
			if (!(__instance != Player.m_localPlayer))
			{
				hp += GetAdditionalHealthWithBulkUp(hp);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "GetBaseFoodHP")]
	public static class Player_GetBaseFoodHP_Patch
	{
		public static void Postfix(Player __instance, ref float __result)
		{
			__result += GetAdditionalHealthWithBulkUp(__result);
		}
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.BulkUp, (float value) => new object[2] { value, value });
	}

	private static float GetHealthRegenWithBulkUp(float regen)
	{
		if (Player.m_localPlayer.HasActiveMagicEffect(MagicEffectType.BulkUp, out var effectValue, 0.01f))
		{
			effectValue = Mathf.Clamp01(effectValue);
			regen -= Mathf.Min(effectValue, Mathf.Max(regen, 0f));
		}
		return regen;
	}

	private static float GetAdditionalHealthWithBulkUp(float health)
	{
		if (Player.m_localPlayer.HasActiveMagicEffect(MagicEffectType.BulkUp, out var effectValue, 0.01f))
		{
			effectValue = Mathf.Clamp01(effectValue);
			return health * effectValue;
		}
		return 0f;
	}
}
