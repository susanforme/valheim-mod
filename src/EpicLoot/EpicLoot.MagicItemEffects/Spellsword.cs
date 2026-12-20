using System;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

public static class Spellsword
{
	[HarmonyPriority(500)]
	[HarmonyPatch(typeof(Attack), "GetAttackStamina")]
	public static class Attack_GetAttackStamina_Prefix_Patch_SpellSword
	{
		public static void Postfix(Attack __instance, ref float __result)
		{
			if (__instance.m_character == Player.m_localPlayer && IsSpellswordWeapon(__instance.m_weapon) && MagicEffectsHelper.HasActiveMagicEffectOnWeapon(Player.m_localPlayer, __instance.m_weapon, MagicEffectType.SpellSword, out var _))
			{
				__result = GetSpellswordAttackStamina(__result);
			}
		}
	}

	[HarmonyPriority(500)]
	[HarmonyPatch(typeof(Attack), "GetAttackEitr", new Type[]
	{
		typeof(Character),
		typeof(ItemDrop.ItemData)
	})]
	public class Spellsword_Attack_GetAttackEitr_Patch
	{
		public static void Postfix(Attack __instance, Character character, ItemDrop.ItemData weapon, ref float __result)
		{
			if (character == Player.m_localPlayer && IsSpellswordWeapon(weapon) && !EitrInfusion.IsInfused && MagicEffectsHelper.HasActiveMagicEffectOnWeapon(Player.m_localPlayer, weapon, MagicEffectType.SpellSword, out var _))
			{
				__result += GetAdditionalSpellswordAttackEitr(__instance.m_attackStamina);
			}
		}
	}

	internal static bool IsSpellswordWeapon(ItemDrop.ItemData weapon)
	{
		if (weapon == null || weapon.m_shared.m_attack.m_bowDraw)
		{
			return false;
		}
		ItemDrop.ItemData.ItemType itemType = weapon.m_shared.m_itemType;
		if (itemType != ItemDrop.ItemData.ItemType.OneHandedWeapon && itemType != ItemDrop.ItemData.ItemType.TwoHandedWeapon && itemType != ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft)
		{
			return false;
		}
		switch (weapon.m_shared.m_skillType)
		{
		case Skills.SkillType.Bows:
		case Skills.SkillType.ElementalMagic:
		case Skills.SkillType.BloodMagic:
		case Skills.SkillType.Pickaxes:
		case Skills.SkillType.Crossbows:
		case Skills.SkillType.Fishing:
			return false;
		default:
			return true;
		}
	}

	public static float GetAdditionalSpellswordAttackEitr(float attackStamina)
	{
		return attackStamina / 2f;
	}

	public static float GetSpellswordAttackStamina(float attackStamina)
	{
		return attackStamina / 2f;
	}
}
