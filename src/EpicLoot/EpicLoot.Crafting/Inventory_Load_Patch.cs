using System;
using HarmonyLib;

namespace EpicLoot.Crafting;

[HarmonyPatch(typeof(Inventory), "Load", new Type[] { typeof(ZPackage) })]
public static class Inventory_Load_Patch
{
	public static void Postfix(Inventory __instance)
	{
		foreach (ItemDrop.ItemData item in __instance.m_inventory)
		{
			if (item.IsMagicCraftingMaterial())
			{
				int rarityIconIndex = EpicLoot.GetRarityIconIndex(item.GetCraftingMaterialRarity());
				item.m_variant = rarityIconIndex;
			}
			else if (item.IsShardStone())
			{
				item.m_variant = 0;
			}
		}
	}
}
