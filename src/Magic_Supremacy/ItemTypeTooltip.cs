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
	private static readonly ItemTypeDef[] Defs = new ItemTypeDef[2]
	{
		new ItemTypeDef("$armor_mage_elemental_DO", "#7959C9", "ArmorMushroomcallerChest_DO", "ArmorMushroomcallerHelmet_DO", "ArmorMushroomcallerLegs_DO", "ArmorDeathcallerChest_DO", "ArmorDeathcallerHelmet_DO", "ArmorDeathcallerLegs_DO", "ArmorFrostcallerChest_DO", "ArmorFrostcallerHelmet_DO", "ArmorFrostcallerLegs_DO", "ArmorFirecallerChest_DO", "ArmorFirecallerHelmet_DO", "ArmorFirecallerLegs_DO", "ArmorStonecallerChest_DO", "ArmorStonecallerHelmet_DO", "ArmorStonecallerLegs_DO", "ArmorLightcallerChest_DO", "ArmorLightcallerHelmet_DO", "ArmorLightcallerLegs_DO", "ArmorWindcallerChest_DO", "ArmorWindcallerHelmet_DO", "ArmorWindcallerLegs_DO", "ArmorStormcallerChest_DO", "ArmorStormcallerHelmet_DO", "ArmorStormcallerLegs_DO"),
		new ItemTypeDef("$armor_mage_blood_DO", "#AD438C", "ArmorTotemcallerChest_DO", "ArmorTotemcallerHelmet_DO", "ArmorTotemcallerLegs_DO", "ArmorBloodcallerChest_DO", "ArmorBloodcallerHelmet_DO", "ArmorBloodcallerLegs_DO")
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
