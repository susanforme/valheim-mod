using System;
using System.Collections.Generic;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace HypnoCode.ItemKit;

internal static class Effects
{
	private static readonly Dictionary<string, SE_DataEffect> made = new Dictionary<string, SE_DataEffect>();

	internal static SE_DataEffect Get(string objectName, EffectDef def, Sprite icon)
	{
		if (made.TryGetValue(objectName, out var value))
		{
			return value;
		}
		value = ScriptableObject.CreateInstance<SE_DataEffect>();
		value.name = objectName;
		value.m_name = Kit.Translate(string.IsNullOrEmpty(def.Name) ? objectName : def.Name);
		if (!string.IsNullOrEmpty(def.Tooltip))
		{
			value.m_tooltip = Kit.Translate(def.Tooltip);
		}
		if (icon != null)
		{
			value.m_icon = icon;
		}
		value.m_runStaminaDrainModifier = def.RunStamina;
		value.m_jumpStaminaUseModifier = def.JumpStamina;
		value.m_attackStaminaUseModifier = def.AttackStamina;
		value.m_blockStaminaUseModifier = def.BlockStamina;
		value.m_dodgeStaminaUseModifier = def.DodgeStamina;
		value.m_swimStaminaUseModifier = def.SwimStamina;
		value.m_sneakStaminaUseModifier = def.SneakStamina;
		value.m_healthRegenMultiplier = 1f + def.HealthRegen;
		value.m_staminaRegenMultiplier = 1f + def.StaminaRegen;
		value.m_eitrRegenMultiplier = 1f + def.EitrRegen;
		value.m_speedModifier = def.Speed;
		value.m_addMaxCarryWeight = def.CarryWeight;
		value.m_noiseModifier = def.Noise;
		value.m_stealthModifier = def.Stealth;
		if (def.Resist != null && def.Resist.Count > 0)
		{
			value.m_mods = Stats.Mods(def.Resist);
		}
		int num = 0;
		if (def.Skills != null)
		{
			foreach (KeyValuePair<string, float> skill in def.Skills)
			{
				if (!Enum.TryParse<Skills.SkillType>(skill.Key, ignoreCase: true, out var result))
				{
					Kit.Warn(objectName + ": unknown skill " + skill.Key);
					continue;
				}
				switch (num)
				{
				case 0:
					value.m_skillLevel = result;
					value.m_skillLevelModifier = skill.Value;
					break;
				case 1:
					value.m_skillLevel2 = result;
					value.m_skillLevelModifier2 = skill.Value;
					break;
				default:
					value.ExtraSkills.Add(new KeyValuePair<Skills.SkillType, float>(result, skill.Value));
					break;
				}
				num++;
			}
		}
		ItemManager.Instance.AddStatusEffect(new CustomStatusEffect(value, fixReference: false));
		made[objectName] = value;
		return value;
	}
}
