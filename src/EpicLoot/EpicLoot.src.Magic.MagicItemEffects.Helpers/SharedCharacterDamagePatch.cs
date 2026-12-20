using System;
using EpicLoot.MagicItemEffects;
using EpicLoot.MagicItemEffects.Shards;
using HarmonyLib;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

[HarmonyPatch(typeof(Character), "Damage")]
internal static class SharedCharacterDamagePatch
{
	private struct HitState
	{
		public float HealthBefore;

		public Character Attacker;
	}

	private static bool IsSelfInflicted(Character target, Character attacker)
	{
		if (attacker != null)
		{
			return attacker == target;
		}
		return false;
	}

	private static bool IsDroppedHit(Character target, HitData hit)
	{
		if (hit != null && !(target.m_nview == null))
		{
			return !target.m_nview.IsValid();
		}
		return true;
	}

	private static void LogHandlerError(string stage, Character target, Exception e)
	{
		DispatchGuard.Report("Character.Damage " + stage, e);
	}

	[HarmonyPrefix]
	private static void EarlyPreDamagePatch(Character __instance, HitData hit, out HitState __state)
	{
		__state = default;
		if (IsDroppedHit(__instance, hit))
		{
			return;
		}
		__state.HealthBefore = __instance.GetHealth();
		__state.Attacker = hit.GetAttacker();
		try
		{
			EarlyPreDamage(__instance, hit, __state.Attacker);
		}
		catch (Exception e)
		{
			LogHandlerError("prefix", __instance, e);
		}
	}

	[HarmonyPrefix]
	[HarmonyPriority(0)]
	private static void LastPreDamagePatch(Character __instance, HitData hit)
	{
		if (IsDroppedHit(__instance, hit))
		{
			return;
		}
		try
		{
			LastPreDamage(__instance, hit);
		}
		catch (Exception e)
		{
			LogHandlerError("late prefix", __instance, e);
		}
	}

	[HarmonyPostfix]
	private static void PostDamagePatch(Character __instance, HitData hit, HitState __state)
	{
		if (IsDroppedHit(__instance, hit))
		{
			return;
		}
		try
		{
			PostDamage(__instance, hit, __state.HealthBefore, __state.Attacker);
		}
		catch (Exception e)
		{
			LogHandlerError("postfix", __instance, e);
		}
	}

	private static void EarlyPreDamage(Character __instance, HitData hit, Character attacker)
	{
		if (!IsSelfInflicted(__instance, attacker))
		{
			bool flag = !HitSource.IsBonusHit;
			if (flag)
			{
				EitrImbueAttack.ModifyOutgoingHit(hit, attacker);
			}
			IncreaseAllPoisonDamageDone.ModifyOutgoingHit(hit, attacker);
			PoisonToTrueDamage.ModifyOutgoingHit(__instance, hit, attacker);
			if (flag)
			{
				Mercenary.ModifyOutgoingHit(hit, attacker);
				Wager.ModifyOutgoingHit(__instance, hit, attacker);
				ChanceDoubleDamage.ModifyOutgoingHit(hit, attacker);
				ChanceToCritOnHit.ModifyOutgoingHit(hit, attacker);
			}
			ModifySummonDamage.ModifyOutgoingHit(hit, attacker);
			if (flag)
			{
				Vanish.ModifyOutgoingHit(__instance, hit, attacker);
				Opportunist_Character_RPC_Damage_Patch.ModifyIncoming(__instance, hit, attacker);
				RPC_TagCharacterOnHit_Character_RPC_Damage_Patch.TagStaggerDuration(__instance, hit, attacker);
				ModifyStaggerDamage_Character_Damage_Patch.ApplyStaggerModifier(__instance, hit, attacker);
				CloseQuarter.ModifyOutgoingHit(hit, attacker);
				QuarryMark.ModifyOutgoingHit(__instance, hit, attacker);
			}
		}
	}

	private static void LastPreDamage(Character __instance, HitData hit)
	{
		Character attacker = hit.GetAttacker();
		if (!HitSource.IsBonusHit && !IsSelfInflicted(__instance, attacker))
		{
			ExecutionerCheckDamage_Character_Damage_Patch.ModifyOutgoingHit(__instance, hit);
		}
		SpiritAnimal.ModifyOutgoingHit(__instance, hit, attacker);
		ElementalHitVariant.ModifyOutgoingHit(hit, attacker);
		CoilingVenom.TagOutgoingHit(__instance, hit, attacker);
	}

	private static void PostDamage(Character __instance, HitData hit, float healthBeforeHit, Character attacker)
	{
		if (!IsSelfInflicted(__instance, attacker))
		{
			bool flag = !HitSource.IsBonusHit;
			if (flag)
			{
				Wager.OnDamageDealt(__instance, hit);
				AddLifeSteal.CheckAndDoLifeSteal(hit, attacker, healthBeforeHit);
				BloodDrinker.OnDamageDealt(hit, attacker, healthBeforeHit);
				AddEitrLeech.OnDamageDealt(hit, attacker, healthBeforeHit);
				ChainLightning.OnDamageDealt(__instance, hit, attacker);
				StrikeCausesLightning.OnDamageDealt(__instance, hit, attacker);
				ApplySlow_Character_Damage_Patch.OnDamageDealt(__instance, hit, attacker);
				Paralyze.OnDamaged(__instance, hit, attacker);
				StaggerOnDamageTaken_Character_Damage_Patch.OnDamageDealt(__instance, hit, attacker);
				HealthGainPerXDamageDone.OnDamageDealt(hit, attacker, healthBeforeHit);
				LifeGainOnHit.OnDamageDealt(hit, attacker);
				QuarryMark.OnDamageDealt(__instance, hit, attacker);
			}
			GainAdrenalineWhenApplyingPoison.OnDamageDealt(__instance, hit, attacker);
			BurningAdrenaline.OnDamageDealt(hit, attacker);
			StaminaOnKill.OnDamageDealt(__instance, hit, attacker);
			LifeAfterKill.OnDamageDealt(__instance, hit, attacker);
			KillsReduceNextBloodCost.OnDamageDealt(__instance, hit, attacker);
			Conduit.OnDamageDealt(__instance, hit, attacker, healthBeforeHit);
			if (flag)
			{
				EikthyrShockingCharge.OnDamageDealt(__instance, hit, attacker);
				MeteorSummoner.OnDamageDealt(__instance, hit, attacker);
			}
			QueenEverflow.OnDamageDealt(__instance, hit, attacker);
		}
	}
}
