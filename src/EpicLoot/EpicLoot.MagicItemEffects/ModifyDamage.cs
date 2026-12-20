using System;
using System.Collections.Generic;
using System.Reflection;
using EpicLoot.General;
using EpicLoot.MagicItemEffects.Shards;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class ModifyDamage
{
	[HarmonyPatch(typeof(ItemDrop.ItemData), "GetDamage", new Type[]
	{
		typeof(int),
		typeof(float)
	})]
	private class ModifyDamage_ItemData_GetDamage_Patch
	{
		private static void Postfix(ItemDrop.ItemData __instance, ref HitData.DamageTypes __result)
		{
			if (RunGetDamagePatch(__instance))
			{
				ApplyEquippedWeaponModifiers(__instance, ref __result);
			}
		}
	}

	[HarmonyPatch(typeof(Projectile), "Setup")]
	private class ModifyDamage_Projectile_Setup_Patch
	{
		private static void Postfix(Projectile __instance, Character owner, HitData hitData, ItemDrop.ItemData item)
		{
			ApplyToSpawnedDamage(__instance, owner, hitData, item, ref __instance.m_damage);
		}
	}

	[HarmonyPatch(typeof(Aoe), "Setup")]
	private class ModifyDamage_Aoe_Setup_Patch
	{
		private static void Postfix(Aoe __instance, Character owner, HitData hitData, ItemDrop.ItemData item)
		{
			ApplyToSpawnedDamage(__instance, owner, hitData, item, ref __instance.m_damage);
		}
	}

	private class StaffDamageApplied : MonoBehaviour
	{
	}

	[HarmonyPatch]
	private static class Attack_DamageRead_Patch
	{
		private static IEnumerable<MethodBase> TargetMethods()
		{
			yield return AccessTools.Method(typeof(Attack), "DoMeleeAttack");
			yield return AccessTools.Method(typeof(Attack), "DoAreaAttack");
			yield return AccessTools.Method(typeof(Attack), "FireProjectileBurst");
		}

		private static void Prefix()
		{
			_attacksRunning++;
		}

		private static void Finalizer()
		{
			_attacksRunning--;
		}
	}

	private const float PoisonPerPierce = 3f;

	private const float PoisonPerSlash = 2f;

	private const float LightningRollMax = 2f;

	private static int _attacksRunning;

	private static void ApplyToSpawnedDamage(MonoBehaviour spawned, Character owner, HitData hitData, ItemDrop.ItemData item, ref HitData.DamageTypes damage)
	{
		if (StaffRoles.CarriesOwnDamage(owner, hitData, item) && RunGetDamagePatch(item) && spawned.GetComponent<StaffDamageApplied>() == null)
		{
			ApplyEquippedWeaponModifiers(item, ref damage);
			spawned.gameObject.AddComponent<StaffDamageApplied>();
		}
	}

	private static float LightningRoll()
	{
		if (_attacksRunning <= 0)
		{
			return 1f;
		}
		return UnityEngine.Random.Range(0f, 2f);
	}

	private static void ApplyEquippedWeaponModifiers(ItemDrop.ItemData item, ref HitData.DamageTypes damage)
	{
		Player localPlayer = Player.m_localPlayer;
		ApplyMagicDamageModifiers(localPlayer, item, ref damage, CoinHoarder.GetDamageBonus(localPlayer));
		ApplyShardWeaponModifiers(item, ref damage);
	}

	private static void ApplyShardWeaponModifiers(ItemDrop.ItemData item, ref HitData.DamageTypes damage)
	{
		IncreaseDamageDuringDaytime.ModifyWeaponDamage(item, ref damage);
		IncreaseDamageDuringNighttime.ModifyWeaponDamage(item, ref damage);
		DamageBonusFromPlayerWeight.ModifyWeaponDamage(item, ref damage);
		DamageIncreaseFromMovementPenalty.ModifyWeaponDamage(item, ref damage);
		IncreaseHarvestDamage.ModifyWeaponDamage(item, ref damage);
		ConvertPhysicalDamageToLightning.ModifyWeaponDamage(item, ref damage);
		CoilingVenom.ModifyWeaponDamage(ref damage);
		IcyWeight.ModifyWeaponDamage(item, ref damage);
		ReduceArmorIncreaseDamage.ModifyWeaponDamage(item, ref damage);
		NecroticFire.ModifyWeaponDamage(item, ref damage);
	}

	public static bool RunGetDamagePatch(ItemDrop.ItemData item)
	{
		if (Player.m_localPlayer == null || !Player.m_localPlayer.IsItemEquiped(item))
		{
			return false;
		}
		return true;
	}

	public static HitData.DamageTypes GetDamageWithMagicEffects(ItemDrop.ItemData item)
	{
		HitData.DamageTypes damages = item.GetDamage();
		if (!RunGetDamagePatch(item))
		{
			ApplyMagicDamageModifiers(null, item, ref damages, CoinHoarder.GetDamageBonus(Player.m_localPlayer));
		}
		return damages;
	}

	private static void ApplyMagicDamageModifiers(Player player, ItemDrop.ItemData item, ref HitData.DamageTypes damages, float coinHoarderBonus)
	{
		damages.EpicLootGetTotalDamage();
		float modifyAll = 1f + coinHoarderBonus;
		if (player != null && player.GetSEMan().HaveStatusEffect("DodgeBuffStatusEffect".GetStableHashCode()) && player.HasActiveMagicEffect(MagicEffectType.DodgeBuff, out var effectValue, 0.01f))
		{
			modifyAll += effectValue;
		}
		GiantsBlood.ApplyPhysicalDamage(player, ref damages);
		if (!item.IsMagic())
		{
			damages.Modify(modifyAll);
			return;
		}
		float num = damages.EpicLootGetTotalDamage();
		Skills.SkillType skillType = item.m_shared.m_skillType;
		HitData.DamageTypes damageTypes = damages;
		float num2 = Value(MagicEffectType.AddBluntDamage);
		float num3 = Value(MagicEffectType.AddSlashingDamage);
		float num4 = Value(MagicEffectType.AddPiercingDamage);
		damages.m_blunt += damageTypes.m_blunt * num2;
		damages.m_slash += damageTypes.m_slash * num3;
		damages.m_pierce += damageTypes.m_pierce * num4;
		switch (skillType)
		{
		case Skills.SkillType.Axes:
			damages.m_chop += damageTypes.m_chop * num3;
			break;
		case Skills.SkillType.Pickaxes:
			damages.m_pickaxe += damageTypes.m_pickaxe * num4;
			break;
		}
		damages.m_fire += num * Value(MagicEffectType.AddFireDamage);
		damages.m_frost += num * Value(MagicEffectType.AddFrostDamage);
		damages.m_lightning += num * Value(MagicEffectType.AddLightningDamage) * LightningRoll();
		damages.m_poison += (3f * damageTypes.m_pierce + 2f * damageTypes.m_slash + damageTypes.m_blunt) * Value(MagicEffectType.AddPoisonDamage);
		damages.m_spirit += (damages.m_fire + damages.m_frost + damages.m_lightning + damages.m_poison) * Value(MagicEffectType.AddSpiritDamage);
		EitrInfusion.AddInfusedDamage(player, item, ref damages);
		if (MagicEffectsHelper.HasActiveMagicEffectOnWeapon(player, item, MagicEffectType.ModifyPhysicalDamage, out var effectValue2, 0.01f))
		{
			ModifyPhysicalDamage(ref damages, 1f + effectValue2);
		}
		if (MagicEffectsHelper.HasActiveMagicEffectOnWeapon(player, item, MagicEffectType.ModifyElementalDamage, out var effectValue3, 0.01f))
		{
			ModifyElementalDamage(ref damages, 1f + effectValue3);
		}
		if (Spellsword.IsSpellswordWeapon(item) && MagicEffectsHelper.HasActiveMagicEffectOnWeapon(player, item, MagicEffectType.SpellSword, out var effectValue4, 0.01f))
		{
			modifyAll += effectValue4;
		}
		ModifyWithLowHealth.Apply(player, MagicEffectType.ModifyDamage, (string effect) =>
		{
			if (MagicEffectsHelper.HasActiveMagicEffectOnWeapon(player, item, effect, out var effectValue5, 0.01f))
			{
				modifyAll += effectValue5;
			}
		});
		if (player != null && player.GetSEMan().HaveStatusEffect("BerserkerStatusEffect".GetStableHashCode()))
		{
			modifyAll += Mathf.Lerp(2f, 0.5f, player.GetHealthPercentage());
		}
		damages.Modify(modifyAll);
		float Value(string effectType)
		{
			return MagicEffectsHelper.GetTotalActiveMagicEffectValueForWeapon(player, item, effectType, 0.01f);
		}
	}

	internal static void ModifyPhysicalDamage(ref HitData.DamageTypes damages, float modifier)
	{
		damages.m_blunt *= modifier;
		damages.m_slash *= modifier;
		damages.m_pierce *= modifier;
		damages.m_chop *= modifier;
		damages.m_pickaxe *= modifier;
	}

	private static void ModifyElementalDamage(ref HitData.DamageTypes damages, float modifier)
	{
		damages.m_fire *= modifier;
		damages.m_frost *= modifier;
		damages.m_lightning *= modifier;
		damages.m_poison *= modifier;
		damages.m_spirit *= modifier;
	}
}
