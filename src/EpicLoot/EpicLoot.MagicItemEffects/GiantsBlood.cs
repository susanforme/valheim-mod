using System.Collections.Generic;
using EpicLoot.Transformation;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class GiantsBlood
{
	[HarmonyPatch(typeof(Character), "GetDamageModifiers")]
	private static class Character_GetDamageModifiers_Patch
	{
		private static void Postfix(Character __instance, ref HitData.DamageModifiers __result)
		{
			Player localPlayer = Player.m_localPlayer;
			if (!(localPlayer == null) && !(__instance != localPlayer) && TryGetFireModifier(localPlayer, out var modifier))
			{
				FirePair[0] = new HitData.DamageModPair
				{
					m_type = HitData.DamageType.Fire,
					m_modifier = modifier
				};
				__result.Apply(FirePair);
			}
		}
	}

	private struct AttackRangeAndAoe
	{
		private bool _applied;

		private float _range;

		private float _height;

		private float _offset;

		private float _rayWidth;

		private float _rayWidthCharExtra;

		private float _heightChar1;

		private float _heightChar2;

		public static AttackRangeAndAoe Scale(Attack attack)
		{
			AttackRangeAndAoe result = default;
			if (attack == null)
			{
				return result;
			}
			float num = GiantsBloodForm.Of(attack.m_character);
			if (Mathf.Approximately(num, 1f))
			{
				return result;
			}
			result._applied = true;
			result._range = attack.m_attackRange;
			result._height = attack.m_attackHeight;
			result._offset = attack.m_attackOffset;
			result._rayWidth = attack.m_attackRayWidth;
			result._rayWidthCharExtra = attack.m_attackRayWidthCharExtra;
			result._heightChar1 = attack.m_attackHeightChar1;
			result._heightChar2 = attack.m_attackHeightChar2;
			attack.m_attackRange *= num;
			attack.m_attackHeight *= num;
			attack.m_attackOffset *= num;
			attack.m_attackRayWidth *= num;
			attack.m_attackRayWidthCharExtra *= num;
			attack.m_attackHeightChar1 *= num;
			attack.m_attackHeightChar2 *= num;
			return result;
		}

		public void Restore(Attack attack)
		{
			if (_applied && attack != null)
			{
				attack.m_attackRange = _range;
				attack.m_attackHeight = _height;
				attack.m_attackOffset = _offset;
				attack.m_attackRayWidth = _rayWidth;
				attack.m_attackRayWidthCharExtra = _rayWidthCharExtra;
				attack.m_attackHeightChar1 = _heightChar1;
				attack.m_attackHeightChar2 = _heightChar2;
			}
		}
	}

	[HarmonyPatch(typeof(Attack), "DoMeleeAttack")]
	private static class Attack_DoMeleeAttack_Patch
	{
		private static void Prefix(Attack __instance, out AttackRangeAndAoe __state)
		{
			__state = AttackRangeAndAoe.Scale(__instance);
		}

		[HarmonyFinalizer]
		private static void Finalizer(Attack __instance, AttackRangeAndAoe __state)
		{
			__state.Restore(__instance);
		}
	}

	[HarmonyPatch(typeof(Attack), "DoAreaAttack")]
	private static class Attack_DoAreaAttack_Patch
	{
		private static void Prefix(Attack __instance, out AttackRangeAndAoe __state)
		{
			__state = AttackRangeAndAoe.Scale(__instance);
		}

		[HarmonyFinalizer]
		private static void Finalizer(Attack __instance, AttackRangeAndAoe __state)
		{
			__state.Restore(__instance);
		}
	}

	public const float CarryWeightPctPerPoint = 1f;

	public const float HealthRegenPctPerPoint = 4f;

	public const float PhysicalDamagePctPerPoint = 0.5f;

	private static readonly List<HitData.DamageModPair> FirePair = new List<HitData.DamageModPair> { default };

	public static float GiantsBloodValue(Player player)
	{
		if (!(player == null))
		{
			return player.GetTotalActiveMagicEffectValue(MagicEffectType.GiantsBlood);
		}
		return 0f;
	}

	public static void ModifyMaxCarryWeight(Player player, float baseLimit, ref float limit)
	{
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.GiantsBlood, 0.01f);
		if (totalActiveMagicEffectValue != 0f)
		{
			limit += baseLimit * totalActiveMagicEffectValue * 1f;
		}
	}

	public static void ApplyHealthRegen(Player player, string magicEffect, ref float regenValue)
	{
		if (!(magicEffect != MagicEffectType.ModifyHealthRegen))
		{
			regenValue += GiantsBloodValue(player) * 4f * 0.01f;
		}
	}

	public static void ApplyPhysicalDamage(Player player, ref HitData.DamageTypes damages)
	{
		float num = GiantsBloodValue(player);
		if (!(num <= 0f))
		{
			ModifyDamage.ModifyPhysicalDamage(ref damages, 1f + num * 0.5f * 0.01f);
		}
	}

	public static bool TryGetFireModifier(Player player, out HitData.DamageModifier modifier)
	{
		if (player != null)
		{
			if (player.HasActiveMagicEffect(MagicEffectType.VeryWeakToFire))
			{
				modifier = HitData.DamageModifier.VeryWeak;
				return true;
			}
			if (player.HasActiveMagicEffect(MagicEffectType.WeakToFire))
			{
				modifier = HitData.DamageModifier.Weak;
				return true;
			}
			if (player.HasActiveMagicEffect(MagicEffectType.SlightlyWeakToFire))
			{
				modifier = HitData.DamageModifier.SlightlyWeak;
				return true;
			}
		}
		modifier = HitData.DamageModifier.Normal;
		return false;
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.GiantsBlood, (float value) => new object[4]
		{
			value,
			value * 1f,
			value * 4f,
			value * 0.5f
		});
	}
}
