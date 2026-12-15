using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
public static class ItemTypeTooltip
{
	private static class DevLog
	{
		public const bool Enabled = false;
	}

	private sealed class ItemTypeDef
	{
		public readonly string LocalizationKey;
		public readonly string Color;
		public readonly HashSet<string> PrefabNames;
		public ItemTypeDef(string localizationKey, string color, params string[] prefabNames)
		{
			LocalizationKey = localizationKey;
			Color = color;
			PrefabNames = new HashSet<string>(prefabNames ?? Array.Empty<string>(), StringComparer.Ordinal);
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
	private static class ItemData_GetTooltip_ItemTypeTooltipPatch
	{
		private static void Postfix(ItemDrop.ItemData item, int qualityLevel, bool crafting, float worldLevel, int stackOverride, bool appending, ref string __result)
		{
			try
			{
				if (appending || item == null || item.m_shared == null)
				{
					return;
				}
				string itemPrefabName = GetItemPrefabName(item);
				if (string.IsNullOrEmpty(itemPrefabName))
				{
					return;
				}
				ItemTypeDef itemTypeDef = FindDef(itemPrefabName);
				if (itemTypeDef == null)
				{
					return;
				}
				string text = Localize(itemTypeDef.LocalizationKey);
				if (!string.IsNullOrEmpty(text))
				{
					string text2 = "<align=center><color=" + itemTypeDef.Color + ">[ " + text + " ]</color></align>";
					if (string.IsNullOrEmpty(__result))
					{
						__result = text2;
					}
					else
					{
						__result = text2 + "\n" + __result;
					}
					DLog("Added item type '" + itemTypeDef.LocalizationKey + "' to '" + itemPrefabName + "'.");
				}
			}
			catch (Exception arg)
			{
				DLog($"ERROR while adding item type tooltip: {arg}");
			}
		}
	}

	private const string LogPrefix = "[ItemTypeTooltip]";
	private static readonly ItemTypeDef[] Defs = new ItemTypeDef[7]
	{
		new ItemTypeDef("$armor_medium_DO", "#D3A359", "ArmorSapphireFalconChest_DO", "ArmorSapphireFalconHelmet_DO", "ArmorSapphireFalconLegs_DO", "ArmorAshenExileChest_DO", "ArmorAshenExileHelmet_DO", "ArmorAshenExileLegs_DO"),
		new ItemTypeDef("$armor_light_DO", "#429642", "ArmorForestSentinelChest_DO", "ArmorForestSentinelHelmet_DO", "ArmorForestSentinelLegs_DO", "ArmorGraveMercenaryChest_DO", "ArmorGraveMercenaryHelmet_DO", "ArmorGraveMercenaryLegs_DO", "ArmorFrostpeakHarrierChest_DO", "ArmorFrostpeakHarrierHelmet_DO", "ArmorFrostpeakHarrierLegs_DO", "ArmorGoldenStriderChest_DO", "ArmorGoldenStriderHelmet_DO", "ArmorGoldenStriderLegs_DO", "ArmorDreadRenegadeChest_DO", "ArmorDreadRenegadeHelmet_DO", "ArmorDreadRenegadeLegs_DO", "ArmorNocturneArrowChest_DO", "ArmorNocturneArrowHelmet_DO", "ArmorNocturneArrowLegs_DO", "ArmorDemonHunterChest_DO", "ArmorDemonHunterHelmet_DO", "ArmorDemonHunterLegs_DO"),
		new ItemTypeDef("$bow_light_DO", "#63C99A", "BowForestSentinel_DO", "BowFrostpeakHarrier_DO", "BowNocturneArrow_DO", "BowEvoCoreAshlandsLightning_DO"),
		new ItemTypeDef("$bow_medium_DO", "#8cc66b", "BowEvoCoreBlackforest_DO", "BowEvoCoreSwamp_DO", "BowEvoCoreMountain_DO", "BowEvoCorePlains_DO", "BowEvoCoreMistlands_DO", "BowEvoCoreAshlandsNature_DO"),
		new ItemTypeDef("$bow_heavy_DO", "#C5C65D", "BowGoldenStrider_DO", "BowSapphireFalcon_DO", "BowAshenExile_DO", "BowEvoCoreAshlandsBlood_DO"),
		new ItemTypeDef("$crossbow_heavy_DO", "#c6ba5d", "CrossbowEvoCoreAshlandsBlood_DO", "CrossbowEvoCoreBlackforest_DO", "CrossbowEvoCoreMistlands_DO", "CrossbowEvoCoreMountain_DO", "CrossbowEvoCorePlains_DO", "CrossbowEvoCoreSwamp_DO", "CrossbowEvoCoreAshlandsLightning_DO", "CrossbowEvoCoreAshlandsNature_DO", "CrossbowDemonHunter_DO", "CrossbowEvoRenegadeAshlandsFrost_DO", "CrossbowEvoRenegadeAshlandsSpirit_DO", "CrossbowEvoRenegadeBlackforest_DO", "CrossbowEvoRenegadeMistlands_DO", "CrossbowEvoRenegadeMountain_DO", "CrossbowEvoRenegadePlains_DO", "CrossbowEvoRenegadeSwamp_DO"),
		new ItemTypeDef("$offhand_DO", "#78D6C8", "OffhandCrossbowBronze_DO", "OffhandCrossbowSilver_DO", "OffhandCrossbowRepeating_DO", "OffhandCrossbowDualshot_DO")
	};
	private static ItemTypeDef FindDef(string prefabName)
	{
		if (string.IsNullOrEmpty(prefabName))
		{
			return null;
		}
		ItemTypeDef[] defs = Defs;
		foreach (ItemTypeDef itemTypeDef in defs)
		{
			if (itemTypeDef != null && itemTypeDef.PrefabNames.Contains(prefabName))
			{
				return itemTypeDef;
			}
		}
		return null;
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
