using System;
using System.Collections.Generic;
using System.Globalization;
using EpicLoot.Config;
using UnityEngine;

namespace EpicLoot;

public static class MagicItemNames
{
	public static ItemNameConfig Config;

	public static void Initialize(ItemNameConfig config)
	{
		Config = config;
	}

	public static ItemNameConfig GetCFG()
	{
		return Config;
	}

	public static string GetNameForItem(ItemDrop.ItemData item, MagicItem magicItem)
	{
		string text = TranslateAndCapitalize(item.m_shared.m_name);
		if (!ELConfig.UseGeneratedMagicItemNames.Value || magicItem == null)
		{
			return null;
		}
		switch (magicItem.Rarity)
		{
		case ItemRarity.Magic:
			return string.Format(Localization.instance.Localize("$mod_epicloot_basicmagicnameformat"), text);
		case ItemRarity.Rare:
		{
			object prefix = GetPrefix(magicItem);
			object suffix = GetSuffix(magicItem);
			return string.Format(Localization.instance.Localize("$mod_epicloot_fullnameformat"), prefix, text, suffix);
		}
		case ItemRarity.Epic:
			return BuildEpicName(item, magicItem);
		case ItemRarity.Legendary:
			return GetLegendaryName(item, magicItem);
		case ItemRarity.Mythic:
			return GetTopTierName(Config.Mythic, "$mod_epicloot_basicmythicnameformat", item, magicItem);
		case ItemRarity.Ancient:
			return GetTopTierName(Config.Ancient, "$mod_epicloot_basicancientnameformat", item, magicItem);
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	private static string TranslateAndCapitalize(string baseName)
	{
		string str = Localization.instance.Localize(baseName);
		return CultureInfo.CurrentCulture.TextInfo.ToTitleCase(str);
	}

	public static object GetPrefix(MagicItem magicItem)
	{
		if (magicItem.Effects.Count == 0)
		{
			return null;
		}
		if (!MagicItemEffectDefinitions.TryGet(magicItem.Effects[0].EffectType, out var effectDef))
		{
			return null;
		}
		string randomStringFromList = GetRandomStringFromList(effectDef.Prefixes ?? Config.Rare.GenericPrefixes);
		string format = Localization.instance.Localize("$mod_epicloot_prefixformat");
		if (!string.IsNullOrEmpty(randomStringFromList))
		{
			return string.Format(format, randomStringFromList);
		}
		return null;
	}

	public static object GetSuffix(MagicItem magicItem)
	{
		if (magicItem.Effects.Count < 2)
		{
			return null;
		}
		if (!MagicItemEffectDefinitions.TryGet(magicItem.Effects[1].EffectType, out var effectDef))
		{
			return null;
		}
		string randomStringFromList = GetRandomStringFromList(effectDef.Suffixes ?? Config.Rare.GenericSuffixes);
		string format = Localization.instance.Localize("$mod_epicloot_suffixformat");
		if (!string.IsNullOrEmpty(randomStringFromList))
		{
			return string.Format(format, randomStringFromList);
		}
		return null;
	}

	public static string BuildEpicName(ItemDrop.ItemData item, MagicItem magicItem)
	{
		string adjectivePartForItem = GetAdjectivePartForItem(item, magicItem);
		string namePartForItem = GetNamePartForItem(item, magicItem);
		return string.Format(Localization.instance.Localize("$mod_epicloot_epicnameformat"), adjectivePartForItem, namePartForItem);
	}

	public static string GetRandomStringFromList(List<string> list)
	{
		if (list == null || list.Count == 0)
		{
			return null;
		}
		return list[UnityEngine.Random.Range(0, list.Count)];
	}

	public static string GetAdjectivePartForItem(ItemDrop.ItemData item, MagicItem magicItem)
	{
		string randomStringFromList = GetRandomStringFromList(GetAllowedNamesFromList(Config.Epic.Adjectives, item, magicItem));
		if (!string.IsNullOrEmpty(randomStringFromList))
		{
			return randomStringFromList;
		}
		return EpicLoot.GetRarityDisplayName(ItemRarity.Epic);
	}

	public static string GetNamePartForItem(ItemDrop.ItemData item, MagicItem magicItem)
	{
		string randomStringFromList = GetRandomStringFromList(GetAllowedNamesFromList(Config.Epic.Names, item, magicItem));
		if (!string.IsNullOrEmpty(randomStringFromList))
		{
			return randomStringFromList;
		}
		return TranslateAndCapitalize(item.m_shared.m_name);
	}

	public static List<string> GetAllowedNamesFromList(List<ItemNameEntry> nameEntries, ItemDrop.ItemData item, MagicItem magicItem)
	{
		List<string> list = new List<string>();
		foreach (ItemNameEntry nameEntry in nameEntries)
		{
			ItemDrop.ItemData.ItemType itemType = item.m_shared.m_itemType;
			if (nameEntry.Types.Count > 0 && nameEntry.Types.Contains(itemType))
			{
				list.Add(nameEntry.Name);
			}
			else if (IsValidTypeForSkillCheck(itemType) && nameEntry.Skills.Count > 0 && nameEntry.Skills.Contains(item.m_shared.m_skillType))
			{
				list.Add(nameEntry.Name);
			}
			else if (nameEntry.MagicEffects.Count > 0 && magicItem.HasAnyEffect(nameEntry.MagicEffects))
			{
				list.Add(nameEntry.Name);
			}
			else if (nameEntry.Types.Count == 0 && nameEntry.Skills.Count == 0 && nameEntry.MagicEffects.Count == 0)
			{
				list.Add(nameEntry.Name);
			}
		}
		return list;
	}

	private static string GetLegendaryName(ItemDrop.ItemData item, MagicItem magicItem)
	{
		string randomStringFromList = GetRandomStringFromList(GetAllowedNamesFromListAllRequired(Config.Legendary, item, magicItem));
		if (!string.IsNullOrEmpty(randomStringFromList))
		{
			return randomStringFromList;
		}
		string format = Localization.instance.Localize("$mod_epicloot_basiclegendarynameformat");
		string arg = TranslateAndCapitalize(item.m_shared.m_name);
		return string.Format(format, arg);
	}

	private static string GetTopTierName(List<ItemNameEntry> nameEntries, string formatToken, ItemDrop.ItemData item, MagicItem magicItem)
	{
		string randomStringFromList = GetRandomStringFromList(GetAllowedNamesFromListAllRequired(nameEntries, item, magicItem));
		if (!string.IsNullOrEmpty(randomStringFromList))
		{
			return randomStringFromList;
		}
		string format = Localization.instance.Localize(formatToken);
		string arg = TranslateAndCapitalize(item.m_shared.m_name);
		return string.Format(format, arg);
	}

	public static List<string> GetAllowedNamesFromListAllRequired(List<ItemNameEntry> nameEntries, ItemDrop.ItemData item, MagicItem magicItem)
	{
		List<string> list = new List<string>();
		if (nameEntries == null)
		{
			return list;
		}
		foreach (ItemNameEntry nameEntry in nameEntries)
		{
			ItemDrop.ItemData.ItemType itemType = item.m_shared.m_itemType;
			if ((nameEntry.Types.Count <= 0 || nameEntry.Types.Contains(itemType)) && (!IsValidTypeForSkillCheck(itemType) || nameEntry.Skills.Count <= 0 || nameEntry.Skills.Contains(item.m_shared.m_skillType)) && (nameEntry.MagicEffects.Count <= 0 || magicItem.HasAnyEffect(nameEntry.MagicEffects)))
			{
				list.Add(nameEntry.Name);
			}
		}
		return list;
	}

	public static bool IsValidTypeForSkillCheck(ItemDrop.ItemData.ItemType itemType)
	{
		if (itemType != ItemDrop.ItemData.ItemType.OneHandedWeapon && itemType != ItemDrop.ItemData.ItemType.TwoHandedWeapon && itemType != ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft && itemType != ItemDrop.ItemData.ItemType.Bow && itemType != ItemDrop.ItemData.ItemType.Shield)
		{
			return itemType == ItemDrop.ItemData.ItemType.Torch;
		}
		return true;
	}
}
