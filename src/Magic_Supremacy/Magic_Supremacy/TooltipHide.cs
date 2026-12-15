using System;
using System.Collections.Generic;
using HarmonyLib;

namespace Magic_Supremacy;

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

	private static readonly (string Item, TooltipStat Stat)[] HiddenStats = new (string, TooltipStat)[9]
	{
		("StaffTotemcallerTotem_DO", TooltipStat.Weight),
		("StaffTotemcallerTotem_DO", TooltipStat.ParryBonus),
		("StaffTotemcallerTotem_DO", TooltipStat.ParryAdrenaline),
		("StaffWindcallerBuff_DO", TooltipStat.Weight),
		("StaffWindcallerBuff_DO", TooltipStat.ParryBonus),
		("StaffWindcallerBuff_DO", TooltipStat.ParryAdrenaline),
		("StaffBloodcallerShotgun_DO", TooltipStat.Weight),
		("StaffBloodcallerShotgun_DO", TooltipStat.ParryBonus),
		("StaffBloodcallerShotgun_DO", TooltipStat.ParryAdrenaline)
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
