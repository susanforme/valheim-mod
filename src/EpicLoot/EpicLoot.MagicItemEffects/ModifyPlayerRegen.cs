using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using EpicLoot.MagicItemEffects.Shards;
using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

public static class ModifyPlayerRegen
{
	[HarmonyPatch]
	private static class SEMan_ModifyRegen_Patches
	{
		[HarmonyTranspiler]
		[HarmonyPatch(typeof(Player), "UpdateFood")]
		private static IEnumerable<CodeInstruction> ModifyHealthRegen_Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			codeMatcher.MatchStartForward(new CodeMatch(OpCodes.Ldloc_S), new CodeMatch(OpCodes.Ldloc_S), new CodeMatch(OpCodes.Mul), new CodeMatch(OpCodes.Stloc_S), new CodeMatch(OpCodes.Ldarg_0), new CodeMatch(OpCodes.Ldloc_S), new CodeMatch(OpCodes.Ldc_I4_1), new CodeMatch(OpCodes.Call, AccessTools.Method(typeof(Character), "Heal")));
			if (codeMatcher.IsValid)
			{
				return codeMatcher.Advance(1).InsertAndAdvance(Transpilers.EmitDelegate<Func<float, float>>(AddHealthTicks)).Instructions();
			}
			EpicLoot.Log("Unable to patch vanilla pattern of Player.UpdateFood for AddHealthRegen effect. Trying alternative pattern match...");
			codeMatcher.Start().MatchStartForward(new CodeMatch(OpCodes.Ldloc_S), new CodeMatch(OpCodes.Ldloc_S), new CodeMatch(OpCodes.Mul), new CodeMatch(OpCodes.Stloc_S), new CodeMatch(OpCodes.Ldarg_0), new CodeMatch(OpCodes.Ldloc_S), new CodeMatch(OpCodes.Ldc_R4), new CodeMatch(OpCodes.Mul), new CodeMatch(OpCodes.Ldc_I4_0), new CodeMatch(OpCodes.Call, AccessTools.Method(typeof(Character), "Heal")));
			if (codeMatcher.IsValid)
			{
				return codeMatcher.Advance(1).InsertAndAdvance(Transpilers.EmitDelegate<Func<float, float>>(AddHealthTicks)).Instructions();
			}
			EpicLoot.LogErrorForce("Mod conflict detected! Modify Health Regen effects WILL NOT WORK!");
			return codeMatcher.Instructions();
		}

		private static float AddHealthTicks(float value)
		{
			return value + Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.AddHealthRegen);
		}

		[HarmonyPostfix]
		[HarmonyPatch(typeof(SEMan), "ModifyHealthRegen")]
		private static void ModifyHealthRegen_Postfix(SEMan __instance, ref float regenMultiplier)
		{
			DoPostfix(__instance, MagicEffectType.ModifyHealthRegen, ref regenMultiplier);
			DayHealthRegen.Apply(__instance, ref regenMultiplier);
			RestingHealthRegen.Apply(__instance, ref regenMultiplier);
			BloodMagicLevelIncreasesHealthRegen.Apply(__instance, ref regenMultiplier);
		}

		[HarmonyPostfix]
		[HarmonyPatch(typeof(SEMan), "ModifyStaminaRegen")]
		private static void ModifyStaminaRegen_Postfix(SEMan __instance, ref float staminaMultiplier)
		{
			DoPostfix(__instance, MagicEffectType.ModifyStaminaRegen, ref staminaMultiplier);
			DayStaminaRegen.Apply(__instance, ref staminaMultiplier);
			NightStaminaRegenIncrease.Apply(__instance, ref staminaMultiplier);
			StaminaRegenBonusFromPlayerWeight.Apply(__instance, ref staminaMultiplier);
		}

		[HarmonyPostfix]
		[HarmonyPatch(typeof(SEMan), "ModifyEitrRegen")]
		private static void ModifyEitrRegen_Postfix(SEMan __instance, ref float eitrMultiplier)
		{
			DoPostfix(__instance, MagicEffectType.ModifyEitrRegen, ref eitrMultiplier);
		}
	}

	private static void DoPostfix(SEMan __instance, string magicEffect, ref float __result)
	{
		if (!(__instance.m_character != Player.m_localPlayer))
		{
			__result += GetModifyRegenValue(Player.m_localPlayer, magicEffect);
		}
	}

	public static float GetModifyRegenValue(Player player, string magicEffect)
	{
		float regenValue = ModifyWithLowHealth.Sum(player, magicEffect);
		GiantsBlood.ApplyHealthRegen(player, magicEffect, ref regenValue);
		return regenValue;
	}

	public static float GetModifiedRegenValue(ItemDrop.ItemData item, string magicEffect, float originalValue)
	{
		if (item.HasMagicEffect(magicEffect))
		{
			return originalValue + GetModifyRegenValue(Player.m_localPlayer, magicEffect);
		}
		return originalValue;
	}
}
