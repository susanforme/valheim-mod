using System;
using BepInEx;

namespace EpicLoot.Crafting;

public static class CraftingItemExtensions
{
	private const string magicMat = "MagicCraftingMaterial";

	private const string magicUnidentified = "Unidentified";

	private const string shardSlotChisel = "|ShardSlotChisel";

	public static bool IsMagicCraftingMaterial(this ItemDrop.ItemData item)
	{
		if (item.m_shared == null)
		{
			return false;
		}
		if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Material)
		{
			return item.m_shared.m_ammoType.EndsWith("MagicCraftingMaterial");
		}
		return false;
	}

	public static bool IsUnidentifiedMaterial(this ItemDrop.ItemData item)
	{
		if (item.m_shared == null)
		{
			return false;
		}
		if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Material)
		{
			return item.m_shared.m_ammoType.EndsWith("Unidentified");
		}
		return false;
	}

	public static ItemRarity GetCraftingMaterialRarity(this ItemDrop.ItemData item)
	{
		if (item.m_shared == null || item.m_shared.m_ammoType.IsNullOrWhiteSpace())
		{
			return ItemRarity.Magic;
		}
		string[] array = item.m_shared.m_ammoType.Split(new char[1] { '|' }, StringSplitOptions.RemoveEmptyEntries);
		if (array.Length == 0 || array.Length > 2)
		{
			return ItemRarity.Magic;
		}
		if (Enum.TryParse<ItemRarity>(array[0], out var result))
		{
			return result;
		}
		return ItemRarity.Magic;
	}

	public static string GetCraftingMaterialRarityColor(this ItemDrop.ItemData item)
	{
		return EpicLoot.GetRarityColor(item.GetCraftingMaterialRarity());
	}

	public static bool IsRunestone(this ItemDrop.ItemData item)
	{
		if (item.m_shared == null)
		{
			return false;
		}
		if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Material)
		{
			return item.m_shared.m_ammoType.EndsWith("Runestone");
		}
		return false;
	}

	public static bool IsSetRune(this ItemDrop.ItemData item)
	{
		if (item.IsRunestone() && item.IsMagic(out var magicItem))
		{
			return !string.IsNullOrEmpty(magicItem.SetID);
		}
		return false;
	}

	public static ItemRarity GetRunestoneRarity(this ItemDrop.ItemData item)
	{
		return item.GetCraftingMaterialRarity();
	}

	public static string GetRunestoneRarityColor(this ItemDrop.ItemData item)
	{
		return item.GetCraftingMaterialRarityColor();
	}

	public static bool IsShardSlotChisel(this ItemDrop.ItemData item)
	{
		if (item.m_shared == null || item.m_shared.m_ammoType.IsNullOrWhiteSpace())
		{
			return false;
		}
		return item.m_shared.m_ammoType.EndsWith("|ShardSlotChisel");
	}

	public static ItemRarity GetShardSlotChiselRarity(this ItemDrop.ItemData item)
	{
		return item.GetCraftingMaterialRarity();
	}
}
