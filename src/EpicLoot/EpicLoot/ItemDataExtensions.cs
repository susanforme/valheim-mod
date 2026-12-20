using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BepInEx;
using EpicLoot.Crafting;
using EpicLoot.LegendarySystem;
using EpicLoot.ShardStones;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot;

public static class ItemDataExtensions
{
	private static readonly MethodInfo MemberwiseCloner = AccessTools.DeclaredMethod(typeof(object), "MemberwiseClone");

	private static readonly Dictionary<string, Color> ParsedColorCache = new Dictionary<string, Color>();

	internal static ItemDrop.ItemData.SharedData Clone(this ItemDrop.ItemData.SharedData sharedData)
	{
		return (ItemDrop.ItemData.SharedData)MemberwiseCloner.Invoke(sharedData, null);
	}

	public static bool IsMagic(this ItemDrop.ItemData itemData)
	{
		return MagicItemData.Get(itemData) != null;
	}

	public static bool IsShardStone(this ItemDrop.ItemData itemData)
	{
		return Shards.IsShard(itemData);
	}

	public static bool IsUnidentified(this ItemDrop.ItemData itemData)
	{
		return itemData.GetMagicItem()?.IsUnidentified ?? false;
	}

	public static bool IsMagic(this ItemDrop.ItemData itemData, out MagicItem magicItem)
	{
		magicItem = itemData.GetMagicItem();
		return magicItem != null;
	}

	public static bool UseMagicBackground(this ItemDrop.ItemData itemData)
	{
		if (!itemData.IsMagic())
		{
			return itemData.IsRunestone();
		}
		return true;
	}

	public static bool HasRarity(this ItemDrop.ItemData itemData)
	{
		if (!itemData.IsMagic() && !itemData.IsMagicCraftingMaterial())
		{
			return itemData.IsRunestone();
		}
		return true;
	}

	public static ItemRarity GetRarity(this ItemDrop.ItemData itemData)
	{
		if (itemData.IsMagic())
		{
			return itemData.GetMagicItem().Rarity;
		}
		if (itemData.IsMagicCraftingMaterial())
		{
			return itemData.GetCraftingMaterialRarity();
		}
		if (itemData.IsRunestone())
		{
			return itemData.GetRunestoneRarity();
		}
		throw new ArgumentException("itemData is not magic item, magic crafting material, or runestone");
	}

	public static Color GetRarityColor(this ItemDrop.ItemData itemData)
	{
		string text = "white";
		if (itemData.IsMagic())
		{
			text = itemData.GetMagicItem().GetColorString();
		}
		else if (itemData.IsMagicCraftingMaterial())
		{
			text = itemData.GetCraftingMaterialRarityColor();
		}
		else if (itemData.IsRunestone())
		{
			text = itemData.GetRunestoneRarityColor();
		}
		if (ParsedColorCache.TryGetValue(text, out var value))
		{
			return value;
		}
		Color color = (ColorUtility.TryParseHtmlString(text, out var color2) ? color2 : Color.white);
		ParsedColorCache[text] = color;
		return color;
	}

	public static bool HasMagicEffect(this ItemDrop.ItemData itemData, string effectType, bool includeSocketed = true)
	{
		return itemData.GetMagicItem()?.HasEffect(effectType, checkHealthCritical: false, includeSocketed) ?? false;
	}

	public static void SaveMagicItem(this ItemDrop.ItemData itemData, MagicItem magicItem)
	{
		MagicItemData.GetOrCreate(itemData).SetMagicItem(magicItem);
	}

	public static bool RemoveMagicItem(this ItemDrop.ItemData itemData)
	{
		return MagicItemData.Remove(itemData);
	}

	public static MagicItem GetMagicItem(this ItemDrop.ItemData itemData)
	{
		return MagicItemData.Get(itemData)?.MagicItem;
	}

	public static string GetDisplayName(this ItemDrop.ItemData itemData)
	{
		if (itemData.IsSetRune())
		{
			return itemData.GetSetRuneName();
		}
		string result = itemData.m_shared.m_name;
		if (itemData.IsMagic(out var magicItem) && !string.IsNullOrEmpty(magicItem.DisplayName))
		{
			Match match = Regex.Match(itemData.m_shared.m_name, "\\(.+?[+\\-]\\d+.+?\\)");
			string text = string.Empty;
			if (match.Success)
			{
				string value = match.Value;
				text = " " + value;
			}
			result = magicItem.DisplayName + text;
		}
		return result;
	}

	public static string GetDecoratedName(this ItemDrop.ItemData itemData, string colorOverride = null)
	{
		string text = "white";
		string displayName = itemData.GetDisplayName();
		MagicItem magicItem;
		if (!string.IsNullOrEmpty(colorOverride))
		{
			text = colorOverride;
		}
		else if (itemData.IsMagic(out magicItem))
		{
			text = magicItem.GetColorString();
		}
		else if (itemData.IsMagicCraftingMaterial() || itemData.IsRunestone())
		{
			text = itemData.GetCraftingMaterialRarityColor();
		}
		return "<color=" + text + ">" + displayName + "</color>";
	}

	public static string GetSetRuneName(this ItemDrop.ItemData itemData)
	{
		if (!UniqueLegendaryHelper.TryGetLegendarySetInfo(itemData.GetMagicItem()?.SetID, out var legendarySetInfo))
		{
			return Localization.instance.Localize("$mod_epicloot_setrune_unknown");
		}
		return Localization.instance.Localize("$mod_epicloot_setrune_nameformat", Localization.instance.Localize(legendarySetInfo.Name));
	}

	public static string GetDescription(this ItemDrop.ItemData itemData)
	{
		if (itemData.IsSetRune())
		{
			return "$mod_epicloot_setrune_desc";
		}
		if (itemData.IsMagic())
		{
			MagicItem magicItem = itemData.GetMagicItem();
			if (magicItem.IsUniqueLegendary() && UniqueLegendaryHelper.TryGetLegendaryInfo(magicItem.LegendaryID, out var legendaryInfo))
			{
				return legendaryInfo.Description;
			}
		}
		return itemData.m_shared.m_description;
	}

	public static bool IsPartOfSet(this ItemDrop.ItemData itemData, string setName)
	{
		if (!(itemData.m_shared.m_setName == setName))
		{
			if (itemData.IsMagic(out var magicItem))
			{
				return magicItem.SetID == setName;
			}
			return false;
		}
		return true;
	}

	public static bool CanBeAugmented(this ItemDrop.ItemData itemData)
	{
		if (!itemData.IsMagic())
		{
			return false;
		}
		return itemData.GetMagicItem().Effects.Any((MagicItemEffect effect) => MagicItemEffectDefinitions.TryGet(effect.EffectType, out var effectDef) && effectDef.CanBeAugmented);
	}

	public static bool CanBeRunified(this ItemDrop.ItemData itemData)
	{
		if (!itemData.IsMagic())
		{
			return false;
		}
		return itemData.GetMagicItem().Effects.Any((MagicItemEffect effect) => MagicItemEffectDefinitions.TryGet(effect.EffectType, out var effectDef) && effectDef.CanBeRunified);
	}

	public static bool CanBeDisenchanted(this ItemDrop.ItemData itemData)
	{
		if (itemData == null || itemData.IsShardStone() || itemData.IsShardSlotChisel())
		{
			return false;
		}
		if (itemData.IsMagic(out var magicItem) && !magicItem.IsUnidentified)
		{
			return magicItem.CanBeDisenchanted();
		}
		return false;
	}

	public static string GetSetID(this ItemDrop.ItemData itemData, out bool isMundane)
	{
		isMundane = true;
		if (itemData.IsMagic(out var magicItem) && !string.IsNullOrEmpty(magicItem.SetID))
		{
			isMundane = false;
			return magicItem.SetID;
		}
		if (!string.IsNullOrEmpty(itemData.m_shared.m_setName))
		{
			return itemData.m_shared.m_setName;
		}
		return null;
	}

	public static string GetSetID(this ItemDrop.ItemData itemData)
	{
		bool isMundane;
		return itemData.GetSetID(out isMundane);
	}

	public static LegendarySetInfo GetLegendarySetInfo(this ItemDrop.ItemData itemData)
	{
		UniqueLegendaryHelper.TryGetLegendarySetInfo(itemData.GetSetID(), out var legendarySetInfo);
		return legendarySetInfo;
	}

	public static bool IsSetItem(this ItemDrop.ItemData itemData)
	{
		return !string.IsNullOrEmpty(itemData.GetSetID());
	}

	public static bool IsMagicSetItem(this ItemDrop.ItemData itemData)
	{
		if (itemData.IsMagic(out var magicItem))
		{
			return !string.IsNullOrEmpty(magicItem.SetID);
		}
		return false;
	}

	public static bool IsUniqueItem(this ItemDrop.ItemData itemData)
	{
		if (itemData.IsMagic(out var magicItem) && magicItem.IsUniqueLegendary())
		{
			return !magicItem.IsLegendarySetItem();
		}
		return false;
	}

	public static int GetSetSize(this ItemDrop.ItemData itemData, string setID = null, bool isMundane = false)
	{
		if (setID == null)
		{
			setID = itemData.GetSetID(out isMundane);
		}
		if (!string.IsNullOrEmpty(setID))
		{
			if (isMundane)
			{
				return itemData.m_shared.m_setSize;
			}
			if (UniqueLegendaryHelper.TryGetLegendarySetInfo(setID, out var legendarySetInfo))
			{
				return UniqueLegendaryHelper.GetFullSetCount(legendarySetInfo);
			}
		}
		return 0;
	}

	public static bool HealDropPrefab(this ItemDrop.ItemData itemData)
	{
		if (itemData?.m_shared == null || ObjectDB.instance == null)
		{
			return false;
		}
		GameObject dropPrefab = itemData.m_dropPrefab;
		if (dropPrefab != null && dropPrefab.name != "EL_DummyPrefab")
		{
			return false;
		}
		if (!ObjectDB.instance.TryGetItemPrefab(itemData.m_shared, out var prefab) || prefab == null)
		{
			prefab = FindItemPrefabBySharedName(itemData.m_shared.m_name);
		}
		if (prefab == null)
		{
			return false;
		}
		itemData.m_dropPrefab = prefab;
		EpicLoot.Log("Healed m_dropPrefab on '" + itemData.m_shared.m_name + "' -> '" + prefab.name + "' (was " + ((dropPrefab == null) ? "null" : "EL_DummyPrefab") + ").");
		return true;
	}

	private static GameObject FindItemPrefabBySharedName(string sharedName)
	{
		if (sharedName.IsNullOrWhiteSpace())
		{
			return null;
		}
		foreach (GameObject item in ObjectDB.instance.m_items)
		{
			if (!(item == null) && item.TryGetComponent<ItemDrop>(out var component) && component.m_itemData?.m_shared?.m_name == sharedName)
			{
				return item;
			}
		}
		return null;
	}

	public static void InitializeCustomData(this ItemDrop.ItemData itemData)
	{
		if (itemData?.m_shared == null)
		{
			return;
		}
		Shards.EnsureShardMetadata(itemData);
		itemData.HealDropPrefab();
		GameObject dropPrefab = itemData.m_dropPrefab;
		if (dropPrefab == null || !dropPrefab.TryGetComponent<ItemDrop>(out var component))
		{
			return;
		}
		MagicItemData.CopyFromPrefab(itemData, component.m_itemData);
		if (!MagicItemData.HasMagicData(itemData) && EpicLoot.CanBeMagicItem(component.m_itemData))
		{
			MagicItem magicItem = MagicItemComponent.VanillaMagicFor(itemData.m_shared.m_name);
			if (magicItem != null)
			{
				MagicItemData.GetOrCreate(itemData).SetMagicItemQuietly(magicItem);
			}
		}
		if (itemData.m_shared.m_maxStackSize > 1 && MagicItemData.HasMagicData(itemData))
		{
			MagicItemData.Get(itemData);
		}
	}
}
