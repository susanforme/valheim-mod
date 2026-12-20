using HarmonyLib;

namespace EpicLoot.Crafting;

[HarmonyPatch(typeof(Player), "AddKnownItem")]
public static class Player_AddKnownItem_Patch
{
	public static bool Prefix(ItemDrop.ItemData item)
	{
		if (item.IsMagicCraftingMaterial())
		{
			int rarityIconIndex = EpicLoot.GetRarityIconIndex(item.GetCraftingMaterialRarity());
			item.m_variant = rarityIconIndex;
		}
		return true;
	}
}
