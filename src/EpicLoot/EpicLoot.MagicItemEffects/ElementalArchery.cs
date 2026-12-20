using System;
using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

public static class ElementalArchery
{
	[HarmonyPatch(typeof(Skills), "GetSkillFactor")]
	private static class Skills_GetSkillFactor_Patch
	{
		[HarmonyPrefix]
		[HarmonyPriority(800)]
		private static void Prefix(Skills __instance, ref Skills.SkillType skillType)
		{
			Remap(__instance, ref skillType);
		}
	}

	[HarmonyPatch(typeof(Skills), "GetSkillLevel")]
	private static class Skills_GetSkillLevel_Patch
	{
		[HarmonyPrefix]
		[HarmonyPriority(800)]
		private static void Prefix(Skills __instance, ref Skills.SkillType skillType)
		{
			Remap(__instance, ref skillType);
		}
	}

	[HarmonyPatch(typeof(Skills), "RaiseSkill")]
	private static class Skills_RaiseSkill_Patch
	{
		[HarmonyPrefix]
		[HarmonyPriority(800)]
		private static void Prefix(Skills __instance, ref Skills.SkillType skillType)
		{
			Remap(__instance, ref skillType);
		}
	}

	[HarmonyPatch(typeof(Humanoid), "GetAttackDrawPercentage")]
	private static class Humanoid_GetAttackDrawPercentage_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(Humanoid __instance, out bool __state)
		{
			Enter(__instance is Player && IsActiveFor(__instance, __instance.GetCurrentWeapon()), out __state);
		}

		[HarmonyFinalizer]
		private static void Finalizer(bool __state)
		{
			Exit(__state);
		}
	}

	[HarmonyPatch(typeof(ItemDrop.ItemData), "GetDrawStaminaDrain")]
	private static class ItemData_GetDrawStaminaDrain_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(ItemDrop.ItemData __instance, out bool __state)
		{
			Enter(IsActiveFor(Player.m_localPlayer, __instance), out __state);
		}

		[HarmonyFinalizer]
		private static void Finalizer(bool __state)
		{
			Exit(__state);
		}
	}

	[HarmonyPatch(typeof(Attack), "GetAttackStamina")]
	private static class Attack_GetAttackStamina_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(Attack __instance, out bool __state)
		{
			Enter(IsActiveFor(__instance.m_character, __instance.m_weapon), out __state);
		}

		[HarmonyFinalizer]
		private static void Finalizer(bool __state)
		{
			Exit(__state);
		}
	}

	[HarmonyPatch(typeof(Attack), "FireProjectileBurst")]
	private static class Attack_FireProjectileBurst_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(Attack __instance, out bool __state)
		{
			Enter(IsActiveFor(__instance.m_character, __instance.m_weapon), out __state);
		}

		[HarmonyFinalizer]
		private static void Finalizer(bool __state)
		{
			Exit(__state);
		}
	}

	[HarmonyPatch(typeof(Projectile), "OnHit")]
	private static class Projectile_OnHit_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(Projectile __instance, out bool __state)
		{
			Enter(__instance.m_skill == Skills.SkillType.Bows && IsActiveFor(__instance.m_owner, __instance.m_weapon), out __state);
		}

		[HarmonyFinalizer]
		private static void Finalizer(bool __state)
		{
			Exit(__state);
		}
	}

	[HarmonyPatch(typeof(ItemDrop.ItemData), "GetTooltip", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(int),
		typeof(bool),
		typeof(float),
		typeof(int),
		typeof(bool)
	})]
	private static class ItemData_GetTooltip_Patch
	{
		[HarmonyPrefix]
		[HarmonyPriority(800)]
		private static void Prefix(ItemDrop.ItemData item, out bool __state)
		{
			Enter(IsActiveFor(Player.m_localPlayer, item), out __state);
		}

		[HarmonyFinalizer]
		private static void Finalizer(bool __state)
		{
			Exit(__state);
		}
	}

	private const string GrapplingHookName = "$item_graplinghook";

	private static int _scopeDepth;

	internal static bool IsRemapping => _scopeDepth > 0;

	public static bool IsDrawnBow(ItemDrop.ItemData item)
	{
		if (item != null && item.m_shared.m_skillType == Skills.SkillType.Bows && item.m_shared.m_attack.m_bowDraw)
		{
			return item.m_shared.m_name != "$item_graplinghook";
		}
		return false;
	}

	private static bool IsActiveFor(Character character, ItemDrop.ItemData weapon)
	{
		float effectValue;
		if (character != null && character == Player.m_localPlayer && IsDrawnBow(weapon))
		{
			return Player.m_localPlayer.HasActiveMagicEffect(MagicEffectType.ElementalArchery, out effectValue);
		}
		return false;
	}

	private static void Enter(bool active, out bool entered)
	{
		entered = active;
		if (active)
		{
			_scopeDepth++;
		}
	}

	private static void Exit(bool entered)
	{
		if (entered)
		{
			_scopeDepth--;
		}
	}

	internal static bool EnterTooltipScope(ItemDrop.ItemData item)
	{
		Enter(IsActiveFor(Player.m_localPlayer, item), out var entered);
		return entered;
	}

	internal static void ExitTooltipScope(bool entered)
	{
		Exit(entered);
	}

	private static void Remap(Skills skills, ref Skills.SkillType skillType)
	{
		if (_scopeDepth > 0 && skillType == Skills.SkillType.Bows && skills.m_player != null && skills.m_player == Player.m_localPlayer)
		{
			skillType = Skills.SkillType.ElementalMagic;
		}
	}
}
