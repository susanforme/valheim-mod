using System.Collections.Generic;
using EpicLoot.MagicItemEffects;
using UnityEngine;

namespace EpicLoot.Compendium;

public static class DefenseTextSection
{
	private const string MoreDamageColor = "#ff8a8aff";

	private const string LessDamageColor = "#8aff8aff";

	private static readonly HitData.DamageType[] DamageTypes = new HitData.DamageType[8]
	{
		HitData.DamageType.Blunt,
		HitData.DamageType.Slash,
		HitData.DamageType.Pierce,
		HitData.DamageType.Fire,
		HitData.DamageType.Frost,
		HitData.DamageType.Lightning,
		HitData.DamageType.Poison,
		HitData.DamageType.Spirit
	};

	public static void Build(MagicPages instance)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer)
		{
			return;
		}
		instance.MagicPagesTextArea.Add("");
		instance.MagicPagesTextArea.Add($"<size={24}>$mod_epicloot_resistances</size>");
		MagicTextTable magicTextTable = instance.MagicPagesTextArea.AddTable(new MagicTableColumn
		{
			Header = "$mod_epicloot_defense_col_type",
			Weight = 0.26f,
			Outline = true
		}, new MagicTableColumn
		{
			Header = "$mod_epicloot_defense_col_modifier",
			Weight = 0.3f,
			Alignment = TextAnchor.MiddleCenter
		}, new MagicTableColumn
		{
			Header = "$mod_epicloot_defense_col_resistance",
			Weight = 0.22f,
			Alignment = TextAnchor.MiddleCenter
		}, new MagicTableColumn
		{
			Header = "$mod_epicloot_defense_col_taken",
			Weight = 0.22f,
			Alignment = TextAnchor.MiddleRight
		});
		HitData.DamageModifiers damageModifiers = localPlayer.GetDamageModifiers();
		HitData hitData = new HitData();
		hitData.m_damage = new HitData.DamageTypes
		{
			m_blunt = 1f,
			m_slash = 1f,
			m_pierce = 1f,
			m_chop = 1f,
			m_pickaxe = 1f,
			m_fire = 1f,
			m_frost = 1f,
			m_lightning = 1f,
			m_poison = 1f,
			m_spirit = 1f
		};
		hitData.ApplyResistance(damageModifiers, out var _);
		HitData.DamageTypes damage = hitData.m_damage;
		HitData.DamageType[] damageTypes = DamageTypes;
		foreach (HitData.DamageType type in damageTypes)
		{
			float damage2 = GetDamage(damage, type);
			string resistanceEffect = ModifyResistance.GetResistanceEffect(type);
			string groupResistanceEffect = ModifyResistance.GetGroupResistanceEffect(type);
			float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(groupResistanceEffect, 0.01f);
			float uncappedResistanceFraction = ModifyResistance.GetUncappedResistanceFraction(localPlayer, resistanceEffect, totalActiveMagicEffectValue);
			float resistanceFraction = ModifyResistance.GetResistanceFraction(localPlayer, resistanceEffect, totalActiveMagicEffectValue);
			float resistanceCap = ModifyResistance.GetResistanceCap(resistanceEffect);
			float num = damage2 * (1f - resistanceFraction);
			List<string> list = new List<string>();
			foreach (KeyValuePair<HitData.DamageModifier, string> vanillaSource in GetVanillaSources(localPlayer, type))
			{
				list.Add(CompendiumFormat.Grey(GetModifierText(vanillaSource.Key) + " (" + vanillaSource.Value + ")"));
			}
			HitData.DamageModifier modifier = damageModifiers.GetModifier(type);
			if (modifier != HitData.DamageModifier.Normal && list.Count == 0)
			{
				list.Add(CompendiumFormat.Grey(GetModifierText(modifier)));
			}
			list.AddRange(StatSourceLines.GetMagicSources(localPlayer, resistanceEffect));
			list.AddRange(StatSourceLines.GetMagicSources(localPlayer, groupResistanceEffect));
			if (uncappedResistanceFraction > resistanceCap)
			{
				list.Add(CompendiumFormat.Grey(string.Format(Localization.instance.Localize("$mod_epicloot_defense_capped"), Mathf.RoundToInt(resistanceCap * 100f), Mathf.RoundToInt(uncappedResistanceFraction * 100f))));
			}
			string arg;
			if (num > 1.001f)
			{
				arg = "#ff8a8aff";
			}
			else
			{
				arg = ((num < 0.999f) ? "#8aff8aff" : "#c0c0c0ff");
			}
			string[] cells = new string[4]
			{
				GetDamageTypeText(type),
				(modifier == HitData.DamageModifier.Normal) ? "<color=#808080ff>-</color>" : GetModifierText(modifier),
				(resistanceFraction > 0f) ? $"{Mathf.RoundToInt(resistanceFraction * 100f)}%" : "<color=#808080ff>-</color>",
				$"<color={arg}>{Mathf.RoundToInt(num * 100f)}%</color>"
			};
			magicTextTable.AddRow(cells, list, expanded: true);
		}
		magicTextTable.Finish();
	}

	private static IEnumerable<KeyValuePair<HitData.DamageModifier, string>> GetVanillaSources(Player player, HitData.DamageType type)
	{
		foreach (ItemDrop.ItemData item in player.GetInventory().GetEquippedItems())
		{
			foreach (HitData.DamageModPair damageModifier in item.m_shared.m_damageModifiers)
			{
				if (damageModifier.m_type == type && damageModifier.m_modifier != HitData.DamageModifier.Normal)
				{
					yield return new KeyValuePair<HitData.DamageModifier, string>(damageModifier.m_modifier, item.m_shared.m_name);
				}
			}
		}
		foreach (StatusEffect statusEffect in player.GetSEMan().GetStatusEffects())
		{
			if (!(statusEffect is SE_Stats sE_Stats))
			{
				continue;
			}
			foreach (HitData.DamageModPair mod in sE_Stats.m_mods)
			{
				if (mod.m_type == type && mod.m_modifier != HitData.DamageModifier.Normal)
				{
					yield return new KeyValuePair<HitData.DamageModifier, string>(mod.m_modifier, statusEffect.m_name);
				}
			}
		}
	}

	private static float GetDamage(HitData.DamageTypes damage, HitData.DamageType type)
	{
		return type switch
		{
			HitData.DamageType.Blunt => damage.m_blunt,
			HitData.DamageType.Slash => damage.m_slash,
			HitData.DamageType.Pierce => damage.m_pierce,
			HitData.DamageType.Chop => damage.m_chop,
			HitData.DamageType.Pickaxe => damage.m_pickaxe,
			HitData.DamageType.Fire => damage.m_fire,
			HitData.DamageType.Frost => damage.m_frost,
			HitData.DamageType.Lightning => damage.m_lightning,
			HitData.DamageType.Poison => damage.m_poison,
			HitData.DamageType.Spirit => damage.m_spirit,
			_ => 1f,
		};
	}

	private static string GetDamageTypeText(HitData.DamageType type)
	{
		return type switch
		{
			HitData.DamageType.Blunt => "$inventory_blunt",
			HitData.DamageType.Slash => "$inventory_slash",
			HitData.DamageType.Pierce => "$inventory_pierce",
			HitData.DamageType.Chop => "$inventory_chop",
			HitData.DamageType.Pickaxe => "$inventory_pickaxe",
			HitData.DamageType.Fire => "$inventory_fire",
			HitData.DamageType.Frost => "$inventory_frost",
			HitData.DamageType.Lightning => "$inventory_lightning",
			HitData.DamageType.Poison => "$inventory_poison",
			HitData.DamageType.Spirit => "$inventory_spirit",
			_ => type.ToString(),
		};
	}

	private static string GetModifierText(HitData.DamageModifier modifier)
	{
		return modifier switch
		{
			HitData.DamageModifier.SlightlyResistant => "$inventory_slightlyresistant",
			HitData.DamageModifier.Resistant => "$inventory_resistant",
			HitData.DamageModifier.VeryResistant => "$inventory_veryresistant",
			HitData.DamageModifier.SlightlyWeak => "$inventory_slightlyweak",
			HitData.DamageModifier.Weak => "$inventory_weak",
			HitData.DamageModifier.VeryWeak => "$inventory_veryweak",
			HitData.DamageModifier.Immune => "$inventory_immune",
			_ => modifier.ToString(),
		};
	}
}
