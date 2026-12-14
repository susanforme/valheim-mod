// Adapted from shudnal My Little UI 1.2.35. See Modules.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace AllInOne.Display;

internal static class InventoryCharacterStats
{
	[HarmonyPatch(typeof(InventoryGui), "UpdateCharacterStats")]
	private class InventoryGui_UpdateCharacterStats_CharacterStats
	{
		private static void Postfix(InventoryGui __instance, Player player, TextsDialog ___m_textsDialog)
		{
			if (!DisplayModule.Enabled || (!DisplayModule.statsCharacterArmor.Value && !DisplayModule.statsCharacterEffects.Value))
			{
				return;
			}
			if ((DisplayModule.statsCharacterArmor.Value && characterStatsTooltip == null) || (DisplayModule.statsCharacterEffects.Value && characterEffectsTooltip == null))
			{
				InitCharacterTooltips(__instance, player);
			}
			if ((bool)player && (bool)ZNet.instance && (ZNet.instance.GetTimeSeconds() < totalSecondTooltipWasUpdated || ZNet.instance.GetTimeSeconds() - totalSecondTooltipWasUpdated > 3.0))
			{
				totalSecondTooltipWasUpdated = ZNet.instance.GetTimeSeconds();
				if (DisplayModule.statsCharacterArmor.Value && (bool)characterStatsTooltip)
				{
					characterStatsTooltip.m_text = TooltipStats(player);
				}
				if (DisplayModule.statsCharacterEffects.Value && (bool)characterEffectsTooltip)
				{
					characterEffectsTooltip.m_text = TooltipEffects(player, ___m_textsDialog);
				}
			}
		}
	}

	[HarmonyPatch]
	public static class Humanoid_TooltipUpdate
	{
		private static IEnumerable<MethodBase> TargetMethods()
		{
			yield return AccessTools.Method(typeof(Humanoid), "EquipItem");
			yield return AccessTools.Method(typeof(Humanoid), "UnequipItem");
		}

		private static void Postfix(Humanoid __instance)
		{
			if (__instance == Player.m_localPlayer)
			{
				totalSecondTooltipWasUpdated = double.NegativeInfinity;
			}
		}
	}

	[HarmonyPatch(typeof(SEMan), "RemoveAllStatusEffects")]
	private class SEMan_RemoveAllStatusEffects_TooltipUpdate
	{
		private static void Postfix(SEMan __instance)
		{
			if (DisplayModule.Enabled && (DisplayModule.statsCharacterArmor.Value || DisplayModule.statsCharacterEffects.Value) && __instance == Player.m_localPlayer?.GetSEMan())
			{
				totalSecondTooltipWasUpdated = double.NegativeInfinity;
			}
		}
	}

	[HarmonyPatch(typeof(SEMan), "AddStatusEffect", new Type[]
	{
		typeof(StatusEffect),
		typeof(bool),
		typeof(int),
		typeof(float),
		typeof(short)
	})]
	private class SEMan_AddStatusEffect_TooltipUpdate
	{
		private static void Postfix(SEMan __instance, StatusEffect __result)
		{
			if (DisplayModule.Enabled && (DisplayModule.statsCharacterArmor.Value || DisplayModule.statsCharacterEffects.Value) && __result != null && __instance == Player.m_localPlayer?.GetSEMan())
			{
				totalSecondTooltipWasUpdated = double.NegativeInfinity;
			}
		}
	}

	[HarmonyPatch(typeof(SEMan), "RemoveStatusEffect", new Type[]
	{
		typeof(int),
		typeof(bool)
	})]
	private class SEMan_RemoveStatusEffect_TooltipUpdate
	{
		private static void Postfix(SEMan __instance, bool __result)
		{
			if (DisplayModule.Enabled && (DisplayModule.statsCharacterArmor.Value || DisplayModule.statsCharacterEffects.Value) && __result && __instance == Player.m_localPlayer?.GetSEMan())
			{
				totalSecondTooltipWasUpdated = double.NegativeInfinity;
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnDestroy")]
	private static class InventoryGui_OnDestroy_ClearTooltips
	{
		private static void Postfix()
		{
			characterStatsTooltip = null;
			characterEffectsTooltip = null;
			if ((bool)effectsTooltip)
			{
				UnityEngine.Object.Destroy(effectsTooltip);
			}
			effectsTooltip = null;
			if ((bool)stats)
			{
				UnityEngine.Object.Destroy(stats);
			}
			stats = null;
			skills.Clear();
			mods.Clear();
			totalSecondTooltipWasUpdated = double.NegativeInfinity;
		}
	}

	private static UITooltip characterStatsTooltip;

	private static UITooltip characterEffectsTooltip;

	private static double totalSecondTooltipWasUpdated = double.NegativeInfinity;

	private static readonly StringBuilder sb = new StringBuilder();

	private static readonly Dictionary<Skills.SkillType, float> skills = new Dictionary<Skills.SkillType, float>();

	private static readonly Dictionary<HitData.DamageType, HitData.DamageModifier> mods = new Dictionary<HitData.DamageType, HitData.DamageModifier>();

	private static SE_Stats stats;

	private static GameObject effectsTooltip;

	private static void ClearStats(this SE_Stats statsEffect)
	{
		statsEffect.m_mods.Clear();
		statsEffect.m_jumpStaminaUseModifier = 0f;
		statsEffect.m_runStaminaDrainModifier = 0f;
		statsEffect.m_healthOverTime = 0f;
		statsEffect.m_staminaOverTime = 0f;
		statsEffect.m_eitrOverTime = 0f;
		statsEffect.m_healthRegenMultiplier = 1f;
		statsEffect.m_staminaRegenMultiplier = 1f;
		statsEffect.m_eitrRegenMultiplier = 1f;
		statsEffect.m_addMaxCarryWeight = 0f;
		statsEffect.m_noiseModifier = 0f;
		statsEffect.m_stealthModifier = 0f;
		statsEffect.m_speedModifier = 0f;
		statsEffect.m_maxMaxFallSpeed = 0f;
		statsEffect.m_fallDamageModifier = 0f;
		statsEffect.m_adrenalineModifier = 0f;
		statsEffect.m_staggerModifier = 0f;
		statsEffect.m_blockStaminaUseFlatValue = 0f;
		statsEffect.m_timedBlockBonus = 0f;
		statsEffect.m_swimSpeedModifier = 0f;
		statsEffect.m_addArmor = 0f;
		statsEffect.m_armorMultiplier = 0f;
	}

	public static void UpdateTooltipState()
	{
		if (characterStatsTooltip != null)
		{
			characterStatsTooltip.enabled = DisplayModule.Enabled && DisplayModule.statsCharacterArmor.Value;
		}
		if (characterEffectsTooltip != null)
		{
			characterEffectsTooltip.enabled = DisplayModule.Enabled && DisplayModule.statsCharacterEffects.Value;
		}
	}

	private static void InitEffectsTooltipPrefab(UITooltip prefabTooltip)
	{
		effectsTooltip = UnityEngine.Object.Instantiate(prefabTooltip.m_tooltipPrefab);
		effectsTooltip.name = "InventoryCharacterEffectsTooltip";
		effectsTooltip.GetComponentsInChildren<RectTransform>(includeInactive: true).Do(delegate(RectTransform rt)
		{
			rt.sizeDelta += new Vector2(150f, 0f);
		});
	}

	private static void InitCharacterTooltips(InventoryGui __instance, Player player)
	{
		if (!player || !__instance.m_containerGrid || !__instance.m_containerGrid.m_elementPrefab || !__instance.m_armor || !__instance.m_weight)
		{
			return;
		}
		UITooltip component = __instance.m_containerGrid.m_elementPrefab.GetComponent<UITooltip>();
		if ((bool)component && (bool)component.m_tooltipPrefab)
		{
			if (effectsTooltip == null)
			{
				InitEffectsTooltipPrefab(component);
			}
			if (characterStatsTooltip == null)
			{
				characterStatsTooltip = InitTooltip(component, component.m_tooltipPrefab, __instance.m_armor, player.GetPlayerName(), __instance.m_containerGrid.m_tooltipAnchor);
			}
			if (characterEffectsTooltip == null)
			{
				characterEffectsTooltip = InitTooltip(component, effectsTooltip, __instance.m_weight, "$inventory_activeeffects", __instance.m_containerGrid.m_tooltipAnchor);
			}
			DisplayModule.LogInfo("Character inventory stats patched");
		}
	}

	private static UITooltip InitTooltip(UITooltip uiTooltip, GameObject tooltipPrefab, TMP_Text text, string topic, RectTransform tooltipAnchor)
	{
		FieldInfo[] fields = uiTooltip.GetType().GetFields();
		UITooltip uITooltip = text.transform.parent.gameObject.AddComponent<UITooltip>();
		FieldInfo[] array = fields;
		foreach (FieldInfo fieldInfo in array)
		{
			if (!fieldInfo.IsStatic && !fieldInfo.IsInitOnly)
			{
				fieldInfo.SetValue(uITooltip, fieldInfo.GetValue(uiTooltip));
			}
		}
		uITooltip.m_topic = topic;
		uITooltip.m_anchor = tooltipAnchor;
		uITooltip.m_gamepadFocusObject = null;
		uITooltip.m_tooltipPrefab = tooltipPrefab;
		return uITooltip;
	}

	private static void AddRegenStat(ref float stat, float multiplier)
	{
		if (multiplier > 1f)
		{
			stat += multiplier - 1f;
		}
		else
		{
			stat *= multiplier;
		}
	}

	private static bool ShouldOverride(HitData.DamageModifier a, HitData.DamageModifier b)
	{
		if (a == HitData.DamageModifier.Ignore)
		{
			return false;
		}
		if (b == HitData.DamageModifier.Immune)
		{
			return true;
		}
		if (a == HitData.DamageModifier.VeryResistant && b == HitData.DamageModifier.Resistant)
		{
			return false;
		}
		if (a == HitData.DamageModifier.VeryWeak && b == HitData.DamageModifier.Weak)
		{
			return false;
		}
		if ((a == HitData.DamageModifier.VeryResistant || a == HitData.DamageModifier.Resistant) && b == HitData.DamageModifier.SlightlyResistant)
		{
			return false;
		}
		if ((a == HitData.DamageModifier.VeryWeak || a == HitData.DamageModifier.Weak) && b == HitData.DamageModifier.SlightlyWeak)
		{
			return false;
		}
		if ((a == HitData.DamageModifier.Resistant || a == HitData.DamageModifier.VeryResistant || a == HitData.DamageModifier.SlightlyResistant || a == HitData.DamageModifier.Immune) && (b == HitData.DamageModifier.Weak || b == HitData.DamageModifier.VeryWeak || b == HitData.DamageModifier.SlightlyWeak))
		{
			return false;
		}
		return true;
	}

	private static string TooltipModifierColored(string tooltip, float value, bool flat)
	{
		string arg = ((value >= 0f) ? "#00FF00" : "#FF0000");
		return flat ? $"{tooltip}: <color={arg}>{value}</color>\n" : $"{tooltip}: <color={arg}>{value:P0}</color>\n";
	}

	private static string TooltipEffects(Player player, TextsDialog textsDialog)
	{
		sb.Clear();
		for (int i = 0; i < Math.Min(player.m_equipmentModifierValues.Length, Player.s_equipmentModifierTooltips.Length); i++)
		{
			if (player.m_equipmentModifierValues[i] != 0f)
			{
				sb.Append(TooltipModifierColored(Player.s_equipmentModifierTooltips[i], player.m_equipmentModifierValues[i], i >= 10));
			}
		}
		skills.Clear();
		mods.Clear();
		if (!stats)
		{
			stats = ScriptableObject.CreateInstance<SE_Stats>();
		}
		stats.ClearStats();
		foreach (StatusEffect item in player.GetSEMan().GetStatusEffects().ToList())
		{
			if (item is SE_Stats sE_Stats)
			{
				stats.m_jumpStaminaUseModifier += sE_Stats.m_jumpStaminaUseModifier;
				stats.m_runStaminaDrainModifier += sE_Stats.m_runStaminaDrainModifier;
				stats.m_healthOverTime += sE_Stats.m_healthOverTime;
				stats.m_staminaOverTime += sE_Stats.m_staminaOverTime;
				stats.m_eitrOverTime += sE_Stats.m_eitrOverTime;
				AddRegenStat(ref stats.m_healthRegenMultiplier, sE_Stats.m_healthRegenMultiplier);
				AddRegenStat(ref stats.m_staminaRegenMultiplier, sE_Stats.m_staminaRegenMultiplier);
				if (player.GetMaxEitr() > 0f)
				{
					AddRegenStat(ref stats.m_eitrRegenMultiplier, sE_Stats.m_eitrRegenMultiplier);
				}
				stats.m_addMaxCarryWeight += sE_Stats.m_addMaxCarryWeight;
				stats.m_noiseModifier += sE_Stats.m_noiseModifier;
				stats.m_stealthModifier += sE_Stats.m_stealthModifier;
				stats.m_speedModifier += sE_Stats.m_speedModifier;
				stats.m_maxMaxFallSpeed += sE_Stats.m_maxMaxFallSpeed;
				stats.m_fallDamageModifier += sE_Stats.m_fallDamageModifier;
				stats.m_adrenalineModifier += sE_Stats.m_adrenalineModifier;
				stats.m_staggerModifier += sE_Stats.m_staggerModifier;
				stats.m_blockStaminaUseFlatValue += sE_Stats.m_blockStaminaUseFlatValue;
				stats.m_timedBlockBonus += sE_Stats.m_timedBlockBonus;
				stats.m_swimSpeedModifier += sE_Stats.m_swimSpeedModifier;
				stats.m_addArmor += sE_Stats.m_addArmor;
				stats.m_armorMultiplier += sE_Stats.m_armorMultiplier;
				if (skills.ContainsKey(sE_Stats.m_skillLevel))
				{
					skills[sE_Stats.m_skillLevel] += sE_Stats.m_skillLevelModifier;
				}
				else
				{
					skills.Add(sE_Stats.m_skillLevel, sE_Stats.m_skillLevelModifier);
				}
				if (skills.ContainsKey(sE_Stats.m_skillLevel2))
				{
					skills[sE_Stats.m_skillLevel2] += sE_Stats.m_skillLevelModifier2;
				}
				else
				{
					skills.Add(sE_Stats.m_skillLevel2, sE_Stats.m_skillLevelModifier2);
				}
				foreach (HitData.DamageModPair mod in sE_Stats.m_mods)
				{
					if (mods.ContainsKey(mod.m_type))
					{
						if (ShouldOverride(mods[mod.m_type], mod.m_modifier))
						{
							mods[mod.m_type] = mod.m_modifier;
						}
					}
					else
					{
						mods[mod.m_type] = mod.m_modifier;
					}
				}
			}
			else
			{
				string text = item.GetTooltipString();
				if (!item.m_tooltip.IsNullOrWhiteSpace())
				{
					text = text.Replace(item.m_tooltip, "");
				}
				if (!text.IsNullOrWhiteSpace())
				{
					sb.Append("\n");
					sb.Append("<color=orange>" + item.m_name + "</color>");
					sb.Append(text);
				}
			}
		}
		foreach (ItemDrop.ItemData equippedItem in player.GetInventory().GetEquippedItems())
		{
			if (equippedItem == null || equippedItem.m_shared.m_damageModifiers.Count == 0)
			{
				continue;
			}
			foreach (HitData.DamageModPair damageModifier in equippedItem.m_shared.m_damageModifiers)
			{
				if (mods.ContainsKey(damageModifier.m_type))
				{
					if (ShouldOverride(mods[damageModifier.m_type], damageModifier.m_modifier))
					{
						mods[damageModifier.m_type] = damageModifier.m_modifier;
					}
				}
				else
				{
					mods[damageModifier.m_type] = damageModifier.m_modifier;
				}
			}
		}
		foreach (KeyValuePair<HitData.DamageType, HitData.DamageModifier> mod2 in mods)
		{
			stats.m_mods.Add(new HitData.DamageModPair
			{
				m_modifier = mod2.Value,
				m_type = mod2.Key
			});
		}
		if (player.GetMaxEitr() > 0f)
		{
			stats.m_eitrRegenMultiplier += player.GetEquipmentEitrRegenModifier();
		}
		string tooltipString = stats.GetTooltipString();
		if (!tooltipString.IsNullOrWhiteSpace())
		{
			sb.Append("\n");
			sb.Append(tooltipString);
		}
		foreach (KeyValuePair<Skills.SkillType, float> skill in skills)
		{
			if (skill.Value != 0f)
			{
				sb.AppendFormat("\n{0} <color=orange>{1}</color>", "$skill_" + skill.Key.ToString().ToLower(), skill.Value.ToString("+0;-0"));
			}
		}
		return Localization.instance.Localize(sb.ToString()).Trim();
	}

	private static string TooltipStats(Player player)
	{
		sb.Clear();
		sb.AppendFormat("$item_armor: <color=orange>{0}</color>", player.GetBodyArmor());
		ItemDrop.ItemData currentWeapon = player.GetCurrentWeapon();
		if (currentWeapon != null)
		{
			HitData.DamageTypes damage = currentWeapon.GetDamage(currentWeapon.m_quality, Game.m_worldLevel);
			ItemDrop.ItemData ammoItem = player.GetAmmoItem();
			if (ammoItem != null && currentWeapon.m_shared.m_skillType == ammoItem.m_shared.m_skillType && (currentWeapon.m_shared.m_skillType == Skills.SkillType.Bows || currentWeapon.m_shared.m_skillType == Skills.SkillType.Crossbows))
			{
				damage.Add(player.GetAmmoItem().GetDamage());
			}
			sb.Append("\n");
			ItemDrop.ItemData.AddHandedTip(currentWeapon, sb);
			sb.Append(damage.GetTooltipString(currentWeapon.m_shared.m_skillType) ?? "");
			sb.Append($"\n$item_knockback: <color=orange>{currentWeapon.m_shared.m_attackForce}</color>");
			sb.Append($"\n$item_backstab: <color=orange>{currentWeapon.m_shared.m_backstabBonus}x</color>");
		}
		ItemDrop.ItemData currentBlocker = player.GetCurrentBlocker();
		if (currentBlocker != null)
		{
			int quality = currentBlocker.m_quality;
			sb.Append("\n");
			sb.Append($"\n$item_blockpower: <color=orange>{currentBlocker.GetBlockPowerTooltip(quality):0}</color>");
			if (currentBlocker.m_shared.m_timedBlockBonus > 1f)
			{
				sb.Append($"\n$item_blockforce: <color=orange>{currentBlocker.GetDeflectionForce(quality)}</color>");
				sb.Append($"\n$item_parrybonus: <color=orange>{currentBlocker.m_shared.m_timedBlockBonus}x</color>");
			}
			string damageModifiersTooltipString = SE_Stats.GetDamageModifiersTooltipString(currentBlocker.m_shared.m_damageModifiers);
			if (damageModifiersTooltipString.Length > 0)
			{
				sb.Append(damageModifiersTooltipString);
			}
		}
		return Localization.instance.Localize(sb.ToString()).Trim();
	}
}
