using System;
using EpicLoot.MagicItemEffects;
using EpicLoot.MagicItemEffects.Shards;
using HarmonyLib;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

[HarmonyPatch(typeof(Character), "RPC_Damage")]
internal static class SharedCharacterRpcDamagePatch
{
	private struct HitState
	{
		public bool Landed;

		public Character Attacker;
	}

	[HarmonyPrefix]
	private static bool Prefix(Character __instance, HitData hit, out HitState __state)
	{
		__state = default;
		try
		{
			return PrefixBody(__instance, hit, ref __state);
		}
		catch (Exception e)
		{
			DispatchGuard.Report("RPC_Damage prefix", e);
			__state.Landed = false;
			return true;
		}
	}

	private static bool PrefixBody(Character __instance, HitData hit, ref HitState __state)
	{
		if (hit == null)
		{
			return true;
		}
		Character attacker = (__state.Attacker = hit.GetAttacker());
		if (!WillLand(__instance, hit, attacker) || IsSelfInflicted(__instance, hit, attacker))
		{
			return true;
		}
		SpiritAnimal.ModifyIncoming(__instance, hit, attacker);
		IncomingPhysicalConversion.ModifyIncoming(__instance, hit);
		if (!AvoidDamageTaken_Character_RPC_Damage_Patch.ShouldTakeDamage(__instance, hit, attacker))
		{
			return false;
		}
		ModifyResistance.ModifyIncoming(__instance, hit);
		DamageReductionAtNight.ModifyIncoming(__instance, hit);
		OffSetAttack.ReduceIncomingHit(__instance, hit);
		ReflectiveDamage_Character_Damage_Patch.OnIncomingHit(__instance, hit);
		CoilingVenom.OnIncomingHit(__instance, hit, attacker);
		LifeSiphon.OnHitLanding(__instance, hit, attacker);
		__state.Landed = true;
		return true;
	}

	[HarmonyPostfix]
	private static void Postfix(Character __instance, HitData hit, HitState __state)
	{
		try
		{
			PostfixBody(__instance, hit, __state);
		}
		catch (Exception e)
		{
			DispatchGuard.Report("RPC_Damage postfix", e);
		}
	}

	private static void PostfixBody(Character __instance, HitData hit, HitState __state)
	{
		if (hit != null && __state.Landed)
		{
			DamageTakenGivesAdrenaline.OnDamageTaken(__instance, hit);
			Bloodrage.OnDamageTaken(__instance, hit);
			CoilingVenom.OnDamageTaken(__instance);
			if (__state.Attacker != null)
			{
				ElderForestsAid.OnDamageTaken(__instance, hit);
				ModerIcyRetribution.OnDamageTaken(__instance, hit);
			}
		}
	}

	private static bool WillLand(Character target, HitData hit, Character attacker)
	{
		if (target.IsDebugFlying() || target.m_nview == null || !target.m_nview.IsOwner())
		{
			return false;
		}
		if (target.GetHealth() <= 0f || target.IsDead() || target.IsTeleporting() || target.InCutscene() || (hit.m_dodgeable && target.IsDodgeInvincible()))
		{
			return false;
		}
		if (hit.HaveAttacker() && attacker == null)
		{
			return false;
		}
		if (target.IsPlayer() && !target.IsPVPEnabled() && attacker != null && attacker.IsPlayer())
		{
			return hit.m_ignorePVP;
		}
		return true;
	}

	internal static bool IsSelfInflicted(Character target, HitData hit, Character attacker)
	{
		if (hit.m_hitType != HitData.HitType.Self)
		{
			if (attacker != null)
			{
				return attacker == target;
			}
			return false;
		}
		return true;
	}
}
