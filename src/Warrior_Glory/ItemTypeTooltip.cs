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
	private static readonly ItemTypeDef[] Defs = new ItemTypeDef[6]
	{
		new ItemTypeDef("$armor_heavy_extra_DO", "#C23331", "ArmorBlackJuggernautChest_DO", "ArmorBlackJuggernautHelmet_DO", "ArmorBlackJuggernautLegs_DO", "ArmorCharredWarlordChest_DO", "ArmorCharredWarlordHelmet_DO", "ArmorCharredWarlordLegs_DO"),
		new ItemTypeDef("$armor_heavy_DO", "#D66A36", "ArmorCrusaderChest_DO", "ArmorCrusaderHelmet_DO", "ArmorCrusaderLegs_DO", "ArmorShogunChest_DO", "ArmorShogunHelmet_DO", "ArmorShogunLegs_DO", "ArmorWukongChest_DO", "ArmorWukongHelmet_DO", "ArmorWukongLegs_DO"),
		new ItemTypeDef("$armor_medium_DO", "#D3B34F", "ArmorLegionaryChest_DO", "ArmorLegionaryHelmet_DO", "ArmorLegionaryLegs_DO", "ArmorEmirChest_DO", "ArmorEmirHelmet_DO", "ArmorEmirLegs_DO", "ArmorOniChest_DO", "ArmorOniHelmet_DO", "ArmorOniLegs_DO"),
		new ItemTypeDef("$armor_light_DO", "#429642", "ArmorSilentThornChest_DO", "ArmorSilentThornHelmet_DO", "ArmorSilentThornLegs_DO", "ArmorCaptainChest_DO", "ArmorCaptainHelmet_DO", "ArmorCaptainLegs_DO", "ArmorSnowTalonChest_DO", "ArmorSnowTalonHelmet_DO", "ArmorSnowTalonLegs_DO", "ArmorNocturneBladeChest_DO", "ArmorNocturneBladeHelmet_DO", "ArmorNocturneBladeLegs_DO"),
		new ItemTypeDef("$armor_light_extra_DO", "#328C78", "ArmorBogCultistChest_DO", "ArmorBogCultistHelmet_DO", "ArmorBogCultistLegs_DO"),
		new ItemTypeDef("$offhand_DO", "#78D6C8", "OffhandThrowingKnifeBronze_DO", "OffhandThrowingKnifeFlint_DO", "OffhandThrowingKnifeSilver_DO", "OffhandThrowingShurikenBlackmetal_DO", "OffhandThrowingShurikenFlametal_DO", "OffhandThrowingShurikenIron_DO", "OffhandThrowingJavelinBlackmetal_DO", "OffhandThrowingJavelinBloodgold_DO", "OffhandThrowingJavelinFlametal_DO", "OffhandThrowingJavelinIron_DO", "OffhandThrowingJavelinSilver_DO", "OffhandThrowingJavelinWood_DO")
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
