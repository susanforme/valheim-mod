using System;
using System.Collections.Generic;
using EpicLoot.Config;
using EpicLoot_UnityLib;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.CraftingV2;

[HarmonyPatch(typeof(Piece), "DropResources")]
public static class Piece_DropResources_Patch
{
	public static void Postfix(Piece __instance, HitData hitData)
	{
		EnchantingTable component = __instance.GetComponent<EnchantingTable>();
		if (component == null)
		{
			return;
		}
		ZNetView component2 = __instance.GetComponent<ZNetView>();
		bool cheated = component2 != null && component2.IsValid() && global::CheatUtils.IsCheated(component2.GetZDO()) && !PlayerProfile.s_bypassCheatChecks;
		Vector3 position = __instance.transform.position + Vector3.up * __instance.m_returnResourceHeightOffset;
		if (component2 != null && component2.IsValid())
		{
			foreach (KeyValuePair<string, int> item in EnchantingTableStash.ReadCounts(component2.GetZDO()))
			{
				GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(item.Key);
				ItemDrop itemDrop = ((itemPrefab != null) ? itemPrefab.GetComponent<ItemDrop>() : null);
				if (!(itemDrop == null) && item.Value > 0)
				{
					ItemDrop.ItemData itemData = itemDrop.m_itemData.Clone();
					itemData.m_dropPrefab = itemPrefab;
					itemData.m_stack = item.Value;
					DropCostItem(itemData, position, hitData, cheated);
				}
			}
		}
		if (!ELConfig.EnchantingTableUpgradesActive.Value)
		{
			return;
		}
		foreach (EnchantingFeature value in Enum.GetValues(typeof(EnchantingFeature)))
		{
			if (!component.IsFeatureAvailable(value) || component.IsFeatureLocked(value))
			{
				continue;
			}
			int num = Mathf.Max(0, EnchantingTable.GetDefaultFeatureLevel(value) + 1);
			int featureLevel = component.GetFeatureLevel(value);
			for (int i = num; i <= featureLevel; i++)
			{
				foreach (InventoryItemListElement item2 in EnchantingTableUpgrades.GetUpgradeCost(value, i))
				{
					DropCostItem(item2.Item, position, hitData, cheated);
				}
			}
		}
	}

	private static void DropCostItem(ItemDrop.ItemData costItem, Vector3 position, HitData hitData, bool cheated)
	{
		GameObject gameObject = costItem.m_dropPrefab;
		if (!(gameObject == null))
		{
			int dropCount = costItem.m_stack;
			ItemDrop component = gameObject.GetComponent<ItemDrop>();
			if (Game.instance != null && component != null)
			{
				gameObject = Game.instance.CheckDropConversion(hitData, component, gameObject, ref dropCount);
			}
			while (dropCount > 0)
			{
				ItemDrop component2 = UnityEngine.Object.Instantiate(gameObject, position, Quaternion.identity).GetComponent<ItemDrop>();
				component2.SetStack(Mathf.Min(dropCount, component2.m_itemData.m_shared.m_maxStackSize));
				ItemDrop.OnCreateNew(component2, cheated);
				dropCount -= Mathf.Max(1, component2.m_itemData.m_stack);
			}
		}
	}
}
