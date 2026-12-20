using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

public static class Bloodlust
{
	[HarmonyPriority(600)]
	[HarmonyPatch(typeof(Attack), "GetAttackStamina")]
	public static class Attack_GetAttackStamina_Prefix_Patch_Bloodlust
	{
		public static bool Prefix(Attack __instance, ref float __result)
		{
			if (AttackHasBloodlust(__instance))
			{
				__result = GetBloodlustStamina();
				return false;
			}
			return true;
		}
	}

	[HarmonyPriority(600)]
	[HarmonyPatch(typeof(Attack), "GetAttackHealth")]
	public class Bloodlust_Attack_GetAttackHealth_Patch
	{
		public static void Prefix(Attack __instance, ref float __state)
		{
			__state = __instance.m_attackHealth;
			if (AttackHasBloodlust(__instance))
			{
				__instance.m_attackHealth = GetBloodlustHealth(__instance.m_attackHealth, __instance.m_attackStamina);
			}
		}

		public static void Postfix(Attack __instance, ref float __state)
		{
			__instance.m_attackHealth = __state;
		}
	}

	private static bool WeaponHasBloodlust(ItemDrop.ItemData weapon)
	{
		if (weapon != null && weapon.IsMagic(out var magicItem))
		{
			return magicItem.HasEffect(MagicEffectType.Bloodlust, checkHealthCritical: false, includeSocketed: true);
		}
		return false;
	}

	private static bool AttackHasBloodlust(Attack attack)
	{
		if (attack.m_character is Player player)
		{
			return HasBloodlust(player, attack.m_weapon, attack);
		}
		return false;
	}

	internal static bool HasBloodlust(Player player, ItemDrop.ItemData weapon, Attack attack)
	{
		if (!WeaponHasBloodlust(weapon))
		{
			return SetGrantsBloodlust(player, weapon, attack);
		}
		return true;
	}

	private static bool SetGrantsBloodlust(Player player, ItemDrop.ItemData weapon, Attack attack)
	{
		if (MagicEffectsHelper.GetTotalActiveSetEffectValue(player, MagicEffectType.Bloodlust) <= 0f)
		{
			return false;
		}
		if (weapon == null || attack.m_attackStamina <= 0f || attack.m_attackEitr > 0f)
		{
			return false;
		}
		Skills.SkillType skillType = weapon.m_shared.m_skillType;
		if (skillType == Skills.SkillType.Pickaxes || skillType == Skills.SkillType.ElementalMagic || skillType == Skills.SkillType.BloodMagic)
		{
			return false;
		}
		ItemDrop.ItemData.ItemType itemType = weapon.m_shared.m_itemType;
		if (itemType != ItemDrop.ItemData.ItemType.OneHandedWeapon && itemType != ItemDrop.ItemData.ItemType.TwoHandedWeapon)
		{
			return itemType == ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft;
		}
		return true;
	}

	public static float GetBloodlustStamina()
	{
		return 0f;
	}

	public static float GetBloodlustHealth(float attackHealth, float attackStamina)
	{
		return attackHealth + attackStamina;
	}
}
