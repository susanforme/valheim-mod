using System;
using System.Collections.Generic;
using HarmonyLib;

namespace Hunter_Legacy;

public static class TooltipHide
{
	public enum TooltipStat
	{
		Weight,
		Quality,
		Durability,
		RepairLevel,
		Value,
		Armor,
		Damage,
		Blunt,
		Slash,
		Pierce,
		Fire,
		Frost,
		Lightning,
		Poison,
		Spirit,
		BlockArmor,
		BlockForce,
		ParryBonus,
		ParryAdrenaline,
		Knockback,
		Backstab,
		EitrRegen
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
		private static void Postfix(ItemDrop.ItemData item, ref string __result)
		{
			if (item?.m_dropPrefab == null || string.IsNullOrEmpty(__result))
			{
				return;
			}
			string prefabName = Utils.GetPrefabName(item.m_dropPrefab);
			(string, TooltipStat)[] hiddenStats = HiddenStats;
			for (int i = 0; i < hiddenStats.Length; i++)
			{
				(string, TooltipStat) tuple = hiddenStats[i];
				if (string.Equals(tuple.Item1, prefabName, StringComparison.Ordinal) && StatTokens.TryGetValue(tuple.Item2, out var value))
				{
					__result = RemoveLine(__result, value);
				}
			}
		}
	}

	private static readonly (string Item, TooltipStat Stat)[] HiddenStats = new (string, TooltipStat)[26]
	{
		("ArmorAshenExileQuiver_DO", TooltipStat.Durability),
		("ArmorAshenExileQuiver_DO", TooltipStat.RepairLevel),
		("ArmorDemonHunterQuiver_DO", TooltipStat.Armor),
		("ArmorDemonHunterQuiver_DO", TooltipStat.Durability),
		("ArmorDemonHunterQuiver_DO", TooltipStat.RepairLevel),
		("ArmorDreadRenegadeQuiver_DO", TooltipStat.Armor),
		("ArmorDreadRenegadeQuiver_DO", TooltipStat.Durability),
		("ArmorDreadRenegadeQuiver_DO", TooltipStat.RepairLevel),
		("ArmorForestSentinelQuiver_DO", TooltipStat.Armor),
		("ArmorForestSentinelQuiver_DO", TooltipStat.Durability),
		("ArmorForestSentinelQuiver_DO", TooltipStat.RepairLevel),
		("ArmorFrostpeakHarrierQuiver_DO", TooltipStat.Armor),
		("ArmorFrostpeakHarrierQuiver_DO", TooltipStat.Durability),
		("ArmorFrostpeakHarrierQuiver_DO", TooltipStat.RepairLevel),
		("ArmorGoldenStriderQuiver_DO", TooltipStat.Armor),
		("ArmorGoldenStriderQuiver_DO", TooltipStat.Durability),
		("ArmorGoldenStriderQuiver_DO", TooltipStat.RepairLevel),
		("ArmorGraveMercenaryQuiver_DO", TooltipStat.Armor),
		("ArmorGraveMercenaryQuiver_DO", TooltipStat.Durability),
		("ArmorGraveMercenaryQuiver_DO", TooltipStat.RepairLevel),
		("ArmorNocturneArrowQuiver_DO", TooltipStat.Armor),
		("ArmorNocturneArrowQuiver_DO", TooltipStat.Durability),
		("ArmorNocturneArrowQuiver_DO", TooltipStat.RepairLevel),
		("ArmorSapphireFalconQuiver_DO", TooltipStat.Armor),
		("ArmorSapphireFalconQuiver_DO", TooltipStat.Durability),
		("ArmorSapphireFalconQuiver_DO", TooltipStat.RepairLevel)
	};
	private static readonly Dictionary<TooltipStat, string> StatTokens = new Dictionary<TooltipStat, string>
	{
		{
			TooltipStat.Weight,
			"$item_weight:"
		},
		{
			TooltipStat.Quality,
			"$item_quality:"
		},
		{
			TooltipStat.Durability,
			"$item_durability:"
		},
		{
			TooltipStat.RepairLevel,
			"$item_repairlevel:"
		},
		{
			TooltipStat.Value,
			"$item_value:"
		},
		{
			TooltipStat.Armor,
			"$item_armor:"
		},
		{
			TooltipStat.Damage,
			"$inventory_damage:"
		},
		{
			TooltipStat.Blunt,
			"$inventory_blunt:"
		},
		{
			TooltipStat.Slash,
			"$inventory_slash:"
		},
		{
			TooltipStat.Pierce,
			"$inventory_pierce:"
		},
		{
			TooltipStat.Fire,
			"$inventory_fire:"
		},
		{
			TooltipStat.Frost,
			"$inventory_frost:"
		},
		{
			TooltipStat.Lightning,
			"$inventory_lightning:"
		},
		{
			TooltipStat.Poison,
			"$inventory_poison:"
		},
		{
			TooltipStat.Spirit,
			"$inventory_spirit:"
		},
		{
			TooltipStat.BlockArmor,
			"$item_blockarmor:"
		},
		{
			TooltipStat.BlockForce,
			"$item_blockforce:"
		},
		{
			TooltipStat.ParryBonus,
			"$item_parrybonus:"
		},
		{
			TooltipStat.ParryAdrenaline,
			"$item_parryadrenaline:"
		},
		{
			TooltipStat.Knockback,
			"$item_knockback:"
		},
		{
			TooltipStat.Backstab,
			"$item_backstab:"
		},
		{
			TooltipStat.EitrRegen,
			"$item_eitrregen_modifier:"
		}
	};
	private static string RemoveLine(string tooltip, string token)
	{
		string[] array = tooltip.Split('\n');
		for (int num = array.Length - 1; num >= 0; num--)
		{
			if (array[num].StartsWith(token, StringComparison.Ordinal))
			{
				List<string> list = new List<string>(array);
				list.RemoveAt(num);
				return string.Join("\n", list);
			}
		}
		return tooltip;
	}
}
