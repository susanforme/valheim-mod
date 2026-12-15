using System;
using System.Collections.Generic;
using HarmonyLib;

namespace Warrior_Glory;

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
		EitrRegen,
		FallDamage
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
		[HarmonyPriority(0)]
		private static void Postfix(ItemDrop.ItemData item, ref string __result)
		{
			if (item?.m_dropPrefab == null || string.IsNullOrEmpty(__result))
			{
				return;
			}
			string prefabName = Utils.GetPrefabName(item.m_dropPrefab);
			if (!HiddenTokens.TryGetValue(prefabName, out var value))
			{
				return;
			}
			foreach (string item2 in value)
			{
				__result = RemoveLine(__result, item2);
			}
		}
	}

	private static readonly (TooltipStat[] Stats, string[] Items)[] HiddenStats = new (TooltipStat[], string[])[3]
	{
		(new TooltipStat[3]
		{
			TooltipStat.BlockArmor,
			TooltipStat.BlockForce,
			TooltipStat.ParryAdrenaline
		}, new string[12]
		{
			"OffhandThrowingKnifeBronze_DO", "OffhandThrowingKnifeFlint_DO", "OffhandThrowingKnifeSilver_DO", "OffhandThrowingShurikenBlackmetal_DO", "OffhandThrowingShurikenFlametal_DO", "OffhandThrowingShurikenIron_DO", "OffhandThrowingJavelinBlackmetal_DO", "OffhandThrowingJavelinBloodgold_DO", "OffhandThrowingJavelinFlametal_DO", "OffhandThrowingJavelinIron_DO",
			"OffhandThrowingJavelinSilver_DO", "OffhandThrowingJavelinWood_DO"
		}),
		(new TooltipStat[2]
		{
			TooltipStat.Knockback,
			TooltipStat.Weight
		}, new string[6] { "OffhandThrowingKnifeBronze_DO", "OffhandThrowingKnifeFlint_DO", "OffhandThrowingKnifeSilver_DO", "OffhandThrowingShurikenBlackmetal_DO", "OffhandThrowingShurikenFlametal_DO", "OffhandThrowingShurikenIron_DO" }),
		(new TooltipStat[1] { TooltipStat.FallDamage }, new string[1] { "ArmorWukongCape_DO" })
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
		},
		{
			TooltipStat.FallDamage,
			"$item_falldamage:"
		}
	};
	private static readonly Dictionary<string, HashSet<string>> HiddenTokens = BuildHiddenTokens();
	private static Dictionary<string, HashSet<string>> BuildHiddenTokens()
	{
		Dictionary<string, HashSet<string>> dictionary = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
		(TooltipStat[], string[])[] hiddenStats = HiddenStats;
		for (int i = 0; i < hiddenStats.Length; i++)
		{
			(TooltipStat[], string[]) tuple = hiddenStats[i];
			string[] item = tuple.Item2;
			foreach (string key in item)
			{
				if (!dictionary.TryGetValue(key, out var value))
				{
					value = new HashSet<string>(StringComparer.Ordinal);
					dictionary.Add(key, value);
				}
				TooltipStat[] item2 = tuple.Item1;
				foreach (TooltipStat key2 in item2)
				{
					if (StatTokens.TryGetValue(key2, out var value2))
					{
						value.Add(value2);
					}
				}
			}
		}
		return dictionary;
	}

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
