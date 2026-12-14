// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class SkillRates
{
	internal static readonly Skills.SkillType[] Types = new Skills.SkillType[24]
	{
		Skills.SkillType.Swords,
		Skills.SkillType.Knives,
		Skills.SkillType.Clubs,
		Skills.SkillType.Polearms,
		Skills.SkillType.Spears,
		Skills.SkillType.Blocking,
		Skills.SkillType.Axes,
		Skills.SkillType.Bows,
		Skills.SkillType.Crossbows,
		Skills.SkillType.ElementalMagic,
		Skills.SkillType.BloodMagic,
		Skills.SkillType.Unarmed,
		Skills.SkillType.Pickaxes,
		Skills.SkillType.WoodCutting,
		Skills.SkillType.Jump,
		Skills.SkillType.Sneak,
		Skills.SkillType.Run,
		Skills.SkillType.Swim,
		Skills.SkillType.Fishing,
		Skills.SkillType.Cooking,
		Skills.SkillType.Farming,
		Skills.SkillType.Crafting,
		Skills.SkillType.Dodge,
		Skills.SkillType.Ride
	};

	internal static readonly Dictionary<Skills.SkillType, ConfigEntry<float>> Rates = new Dictionary<Skills.SkillType, ConfigEntry<float>>();

	internal static float Rate(Skills.SkillType type)
	{
		if (!Settings.Ready || !Rates.TryGetValue(type, out var value) || value == null)
		{
			return 1f;
		}
		return float.IsNaN(value.Value) || float.IsInfinity(value.Value) ? 0f : Mathf.Clamp(value.Value, 0f, 10f);
	}
}

[HarmonyPatch(typeof(Skills.Skill), "Raise")]
internal static class Patch_Skill_Raise_Rate
{
	private static bool Prefix(Skills.Skill __instance, ref float factor, ref bool __result)
	{
		if (__instance == null || __instance.m_info == null)
		{
			return true;
		}
		float num = SkillRates.Rate(__instance.m_info.m_skill);
		factor *= num;
		if (num <= 0f || float.IsNaN(factor) || float.IsInfinity(factor))
		{
			__result = false;
			return false;
		}
		return true;
	}
}
