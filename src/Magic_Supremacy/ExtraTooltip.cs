using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using UnityEngine;
public static class ExtraTooltip
{
	private static class DevLog
	{
		public const bool Enabled = false;
	}

	public enum TooltipAttackSlot
	{
		Main,
		Secondary
	}

	private class TooltipLinkDef
	{
		public readonly string ItemPrefabName;
		public readonly TooltipAttackSlot AttackSlot;
		public readonly List<TooltipEntry> Entries;
		public TooltipLinkDef(string itemPrefabName, TooltipAttackSlot attackSlot, string statusEffectPrefabName)
		{
			ItemPrefabName = itemPrefabName;
			AttackSlot = attackSlot;
			Entries = new List<TooltipEntry>
			{
				new TooltipSELine(statusEffectPrefabName)
			};
		}

		public TooltipLinkDef(string itemPrefabName, TooltipAttackSlot attackSlot, params TooltipEntry[] entries)
		{
			ItemPrefabName = itemPrefabName;
			AttackSlot = attackSlot;
			Entries = new List<TooltipEntry>(entries);
		}
	}

	private abstract class TooltipEntry
	{
		public abstract string Build(string itemPrefabName, int qualityLevel, float skillLevel);
	}

	private class TooltipSELine : TooltipEntry
	{
		private readonly string StatusEffectPrefabName;
		public TooltipSELine(string statusEffectPrefabName)
		{
			StatusEffectPrefabName = statusEffectPrefabName;
		}

		public override string Build(string itemPrefabName, int qualityLevel, float skillLevel)
		{
			StatusEffect statusEffect = FindStatusEffect(StatusEffectPrefabName);
			if (statusEffect == null)
			{
				DLog("StatusEffect not found: " + StatusEffectPrefabName + " for item " + itemPrefabName + ".");
				return "";
			}
			string text = BuildVanillaStatusEffectTooltip(statusEffect, qualityLevel, skillLevel);
			if (string.IsNullOrEmpty(text))
			{
				DLog("Tooltip skipped for " + itemPrefabName + ": empty tooltip from " + StatusEffectPrefabName + ".");
				return "";
			}
			return text;
		}
	}

	private class TooltipTextLine : TooltipEntry
	{
		private readonly string TextKeyOrText;
		private readonly string Color;
		public TooltipTextLine(string textKeyOrText, string color = null)
		{
			TextKeyOrText = textKeyOrText;
			Color = color;
		}

		public override string Build(string itemPrefabName, int qualityLevel, float skillLevel)
		{
			return Colorize(Localize(TextKeyOrText), Color);
		}
	}

	private class TooltipInlineLine : TooltipEntry
	{
		private readonly List<TooltipInlinePart> Parts;
		public TooltipInlineLine(params TooltipInlinePart[] parts)
		{
			Parts = new List<TooltipInlinePart>(parts);
		}

		public override string Build(string itemPrefabName, int qualityLevel, float skillLevel)
		{
			StringBuilder stringBuilder = new StringBuilder();
			foreach (TooltipInlinePart part in Parts)
			{
				if (part != null)
				{
					stringBuilder.Append(part.Build());
				}
			}
			return stringBuilder.ToString();
		}
	}

	private class TooltipInlinePart
	{
		private readonly string TextKeyOrText;
		private readonly string Color;
		public TooltipInlinePart(string textKeyOrText, string color = null)
		{
			TextKeyOrText = textKeyOrText;
			Color = color;
		}

		public string Build()
		{
			return Colorize(Localize(TextKeyOrText), Color);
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
	private static class ItemData_GetTooltip_ExtraTooltipPatch
	{
		private static void Postfix(ItemDrop.ItemData item, int qualityLevel, bool crafting, float worldLevel, int stackOverride, bool appending, ref string __result)
		{
			try
			{
				if (item == null || item.m_shared == null)
				{
					return;
				}
				string itemPrefabName = GetItemPrefabName(item);
				if (string.IsNullOrEmpty(itemPrefabName))
				{
					return;
				}
				List<TooltipLinkDef> defsForItem = GetDefsForItem(itemPrefabName);
				if (defsForItem.Count != 0)
				{
					float skillLevel = 0f;
					if (Player.m_localPlayer != null)
					{
						skillLevel = Player.m_localPlayer.GetSkillLevel(item.m_shared.m_skillType);
					}
					StringBuilder stringBuilder = new StringBuilder();
					AppendEntriesForSlot(stringBuilder, defsForItem, TooltipAttackSlot.Main, qualityLevel, skillLevel);
					AppendEntriesForSlot(stringBuilder, defsForItem, TooltipAttackSlot.Secondary, qualityLevel, skillLevel);
					if (stringBuilder.Length <= 0)
					{
						DLog("Tooltip skipped for " + itemPrefabName + ": no valid extra tooltip was generated.");
						return;
					}
					__result = __result + "\n\n" + stringBuilder.ToString().TrimEnd();
					DLog("Extra tooltip added for " + itemPrefabName + ".");
				}
			}
			catch (Exception arg)
			{
				DLog($"ERROR while adding extra tooltip: {arg}");
			}
		}
	}

	private const string MainAttackHeaderColor = "#FFC654";
	private const string SecondaryAttackHeaderColor = "#FFC654";
	private const string VanillaSENameColor = "orange";
	private const string HealValueColor = "#C8FF6A";
	private const string MainAttackKey = "$main_attack_DO";
	private const string SecondaryAttackKey = "$secondary_attack_DO";
	private static readonly List<TooltipLinkDef> Defs = new List<TooltipLinkDef>
	{
		new TooltipLinkDef("StaffTotemcallerTotem_DO", TooltipAttackSlot.Main, "SE_TotemcallerSlow_DO"),
		new TooltipLinkDef("StaffTotemcallerTotem_DO", TooltipAttackSlot.Secondary, "SE_TotemcallerBuff_DO"),
		new TooltipLinkDef("StaffTotemcallerBoomerang_DO", TooltipAttackSlot.Secondary, "SE_TotemcallerOrbit_DO"),
		new TooltipLinkDef("StaffMushroomcallerMushroom_DO", TooltipAttackSlot.Main, new TooltipTextLine("$aoe_trap_damage_DO"), new TooltipTextLine(" "), new TooltipSELine("SE_MushroomcallerSlow_DO")),
		new TooltipLinkDef("StaffMushroomcallerMushroom_DO", TooltipAttackSlot.Secondary, new TooltipTextLine("$aoe_area_light_DO")),
		new TooltipLinkDef("StaffDeathcallerBlaster_DO", TooltipAttackSlot.Secondary, "SE_DeathcallerDebuff_DO"),
		new TooltipLinkDef("BowFrostcallerIce_DO", TooltipAttackSlot.Secondary, new TooltipTextLine("$aoe_trap_damage_DO"), new TooltipTextLine("$aoe_area_debuff_DO"), new TooltipTextLine(" "), new TooltipSELine("SE_FrostcallerAura_DO")),
		new TooltipLinkDef("StaffFrostcallerShotgun_DO", TooltipAttackSlot.Secondary, new TooltipTextLine("$aoe_area_spawn_DO"), new TooltipTextLine("$aoe_area_obstacle_DO")),
		new TooltipLinkDef("StaffFirecallerRing_DO", TooltipAttackSlot.Secondary, "SE_FirecallerOrbit_DO"),
		new TooltipLinkDef("StaffStonecallerBurst_DO", TooltipAttackSlot.Secondary, new TooltipTextLine("$aoe_area_obstacle_DO")),
		new TooltipLinkDef("StaffWindcallerBuff_DO", TooltipAttackSlot.Main, "SE_WindcallerShield_DO"),
		new TooltipLinkDef("StaffWindcallerBuff_DO", TooltipAttackSlot.Secondary, "SE_WindcallerPetal_DO"),
		new TooltipLinkDef("StaffLightcallerHeal_DO", TooltipAttackSlot.Main, new TooltipTextLine("$aoe_trap_heal_DO"), new TooltipInlineLine(new TooltipInlinePart("$heal_DO"), new TooltipInlinePart(": "), new TooltipInlinePart("40", "orange"))),
		new TooltipLinkDef("StaffLightcallerHeal_DO", TooltipAttackSlot.Secondary, "SE_LightcallerHeal_DO"),
		new TooltipLinkDef("StaffLightcallerSphere_DO", TooltipAttackSlot.Secondary, new TooltipTextLine("$aoe_area_light_DO"), new TooltipTextLine("$aoe_area_damage_DO")),
		new TooltipLinkDef("StaffStormcallerSphere_DO", TooltipAttackSlot.Secondary, new TooltipTextLine("$aoe_trap_damage_DO")),
		new TooltipLinkDef("StaffStormcallerShocker_DO", TooltipAttackSlot.Secondary, "SE_StormcallerOrbit_DO"),
		new TooltipLinkDef("StaffBloodcallerHeal_DO", TooltipAttackSlot.Main, "SE_BloodcallerHeal_DO"),
		new TooltipLinkDef("StaffBloodcallerHeal_DO", TooltipAttackSlot.Secondary, "SE_BloodcallerBuff_DO"),
		new TooltipLinkDef("StaffBloodcallerShotgun_DO", TooltipAttackSlot.Secondary, new TooltipTextLine("$aoe_area_damage_DO"), new TooltipTextLine(" "), new TooltipTextLine("$aoe_area_debuff_DO"), new TooltipTextLine(" "), new TooltipSELine("SE_BloodcallerDebuff_DO"))
	};
	private static void AppendEntriesForSlot(StringBuilder sb, List<TooltipLinkDef> itemDefs, TooltipAttackSlot slot, int qualityLevel, float skillLevel)
	{
		bool flag = false;
		foreach (TooltipLinkDef itemDef in itemDefs)
		{
			if (itemDef.AttackSlot != slot)
			{
				continue;
			}
			string value = BuildDefTooltip(itemDef, qualityLevel, skillLevel);
			if (string.IsNullOrEmpty(value))
			{
				continue;
			}
			if (!flag)
			{
				if (sb.Length > 0)
				{
					sb.Append("\n\n");
				}
				sb.Append(GetAttackHeader(slot));
				sb.Append("\n");
				flag = true;
			}
			else
			{
				sb.Append("\n\n");
			}
			sb.Append(value);
		}
	}

	private static string BuildDefTooltip(TooltipLinkDef def, int qualityLevel, float skillLevel)
	{
		if (def == null || def.Entries == null || def.Entries.Count == 0)
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder();
		foreach (TooltipEntry entry in def.Entries)
		{
			if (entry == null)
			{
				continue;
			}
			string value = entry.Build(def.ItemPrefabName, qualityLevel, skillLevel);
			if (!string.IsNullOrEmpty(value))
			{
				if (stringBuilder.Length > 0)
				{
					stringBuilder.Append("\n");
				}
				stringBuilder.Append(value);
			}
		}
		return stringBuilder.ToString();
	}

	private static string BuildVanillaStatusEffectTooltip(StatusEffect statusEffect, int qualityLevel, float skillLevel)
	{
		if (statusEffect == null)
		{
			return "";
		}
		statusEffect.SetLevel(qualityLevel, skillLevel);
		return "<color=orange>" + statusEffect.m_name + "</color>\n" + statusEffect.GetTooltipString();
	}

	private static string GetAttackHeader(TooltipAttackSlot slot)
	{
		return slot switch
		{
			TooltipAttackSlot.Main => Colorize(Localize("$main_attack_DO"), "#FFC654"),
			TooltipAttackSlot.Secondary => Colorize(Localize("$secondary_attack_DO"), "#FFC654"),
			_ => "",
		};
	}

	private static string Colorize(string text, string color)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		if (string.IsNullOrEmpty(color))
		{
			return text;
		}
		return "<color=" + color + ">" + text + "</color>";
	}

	private static string Localize(string keyOrText)
	{
		if (string.IsNullOrEmpty(keyOrText))
		{
			return "";
		}
		if (Localization.instance == null)
		{
			return keyOrText;
		}
		if (keyOrText.StartsWith("$"))
		{
			return Localization.instance.Localize(keyOrText);
		}
		return keyOrText;
	}

	private static List<TooltipLinkDef> GetDefsForItem(string itemPrefabName)
	{
		List<TooltipLinkDef> list = new List<TooltipLinkDef>();
		foreach (TooltipLinkDef def in Defs)
		{
			if (def.ItemPrefabName == itemPrefabName)
			{
				list.Add(def);
			}
		}
		return list;
	}

	private static StatusEffect FindStatusEffect(string statusEffectPrefabName)
	{
		if (ObjectDB.instance == null)
		{
			return null;
		}
		foreach (StatusEffect statusEffect in ObjectDB.instance.m_StatusEffects)
		{
			if (!(statusEffect == null))
			{
				if (statusEffect.name == statusEffectPrefabName)
				{
					return statusEffect;
				}
				if (Utils.GetPrefabName(statusEffect.name) == statusEffectPrefabName)
				{
					return statusEffect;
				}
			}
		}
		return null;
	}

	private static string GetItemPrefabName(ItemDrop.ItemData item)
	{
		if (item == null)
		{
			return "";
		}
		if (item.m_dropPrefab != null)
		{
			return Utils.GetPrefabName(item.m_dropPrefab.name);
		}
		if (item.m_shared != null && !string.IsNullOrEmpty(item.m_shared.m_name))
		{
			GameObject gameObject = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(item.m_shared.m_name) : null);
			if (gameObject != null)
			{
				return Utils.GetPrefabName(gameObject.name);
			}
		}
		return "";
	}

	private static void DLog(string message)
	{
	}
}
