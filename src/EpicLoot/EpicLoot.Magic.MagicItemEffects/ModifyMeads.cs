using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using EpicLoot.MagicItemEffects;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.Magic.MagicItemEffects;

[HarmonyPatch]
public static class ModifyMeads
{
	[HarmonyTranspiler]
	[HarmonyPatch(typeof(Player), "ConsumeItem")]
	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		CodeMatcher codeMatcher = new CodeMatcher(instructions);
		codeMatcher.MatchStartForward(new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(ItemDrop.ItemData.SharedData), "m_consumeStatusEffect")), new CodeMatch(OpCodes.Ldc_I4_1), new CodeMatch(OpCodes.Ldc_I4_0), new CodeMatch(OpCodes.Ldc_R4));
		if (codeMatcher.IsInvalid)
		{
			EpicLoot.LogWarningForce("Mead effects: could not find where Player.ConsumeItem adds a mead's status effect, so Instant Mead, Meads Cooldown and Potion Duration will not work. Another mod may have changed that method.");
			return codeMatcher.Instructions();
		}
		codeMatcher.Advance(1).InsertAndAdvance(Transpilers.EmitDelegate<Func<StatusEffect, StatusEffect>>(ModifyMead));
		return codeMatcher.Instructions();
	}

	private static StatusEffect ModifyMead(StatusEffect original)
	{
		Player localPlayer = Player.m_localPlayer;
		StatusEffect statusEffect = ObjectDB.instance.GetStatusEffect(original.NameHash()) ?? original;
		if (localPlayer == null || !statusEffect.CanAdd(localPlayer))
		{
			return original;
		}
		if (statusEffect is SE_Stats sE_Stats && HasOverTimeValues(sE_Stats))
		{
			return ModifyRestoringMead(localPlayer, sE_Stats);
		}
		float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.PotionEfficacy, 0.01f);
		if (totalActiveMagicEffectValue <= 0f || statusEffect.m_ttl <= 0f)
		{
			return original;
		}
		StatusEffect statusEffect2 = statusEffect.Clone();
		statusEffect2.m_ttl = statusEffect.m_ttl * (1f + totalActiveMagicEffectValue);
		return statusEffect2;
	}

	private static SE_Stats ModifyRestoringMead(Player player, SE_Stats seStats)
	{
		SE_Stats sE_Stats = seStats;
		if (player.HasActiveMagicEffect(MagicEffectType.InstantMead) && (ModifyWithLowHealth.PlayerHasLowHealth(player) || AutoMeads.DrinkingForCriticalHit))
		{
			sE_Stats = CreateInstantMead(seStats);
		}
		if (player.HasActiveMagicEffect(MagicEffectType.DecreaseMeadCooldown, out var effectValue, 0.01f))
		{
			if (sE_Stats == seStats)
			{
				sE_Stats = (SE_Stats)seStats.Clone();
			}
			if (seStats.m_ttl > 0f)
			{
				sE_Stats.m_ttl = Mathf.Max(1f, seStats.m_ttl * Mathf.Clamp01(1f - effectValue));
			}
		}
		return sE_Stats;
	}

	private static SE_Stats CreateInstantMead(SE_Stats effect)
	{
		SE_Stats sE_Stats = (SE_Stats)effect.Clone();
		sE_Stats.m_healthUpFront += sE_Stats.m_healthOverTime;
		sE_Stats.m_staminaUpFront += sE_Stats.m_staminaOverTime;
		sE_Stats.m_eitrUpFront += sE_Stats.m_eitrOverTime;
		sE_Stats.m_healthOverTime = 0f;
		sE_Stats.m_staminaOverTime = 0f;
		sE_Stats.m_eitrOverTime = 0f;
		return sE_Stats;
	}

	private static bool HasOverTimeValues(SE_Stats se)
	{
		bool flag = se.m_healthOverTime > 0f;
		bool flag2 = se.m_staminaOverTime > 0f;
		bool flag3 = se.m_eitrOverTime > 0f;
		return flag | flag2 | flag3;
	}
}
