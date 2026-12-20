using System.Collections.Generic;
using UnityEngine;

namespace EpicLoot_UnityLib;

public class ConversionRecipeUnity : IListElement
{
	public ItemDrop.ItemData Product;

	public int Amount;

	public List<ConversionRecipeCostUnity> Cost;

	public string GetEnchantName()
	{
		return string.Empty;
	}

	public ItemDrop.ItemData GetItem()
	{
		return Product;
	}

	public string GetDisplayNameSuffix()
	{
		if (Amount <= 1)
		{
			return string.Empty;
		}
		return $" x{Amount}";
	}

	public int GetMax()
	{
		int num = int.MaxValue;
		foreach (ConversionRecipeCostUnity item in Cost)
		{
			int b = Mathf.FloorToInt((float)InventoryManagement.Instance.CountItem(item.Item) / (float)item.Amount);
			num = Mathf.Min(num, b);
		}
		return num;
	}
}
