using EpicLoot.LootBeams;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.Crafting;

[HarmonyPatch(typeof(ItemDrop), "Awake")]
public static class ItemDrop_Awake_Patch
{
	public static void Postfix(ItemDrop __instance)
	{
		if (InitializeItemData(__instance.m_itemData, out var rarity))
		{
			if (ColorUtility.TryParseHtmlString(EpicLoot.GetRarityColor(rarity), out var color))
			{
				BeamColor.Apply(__instance.gameObject, color);
			}
			Transform transform = __instance.transform.Find("Particles");
			if (transform != null)
			{
				__instance.gameObject.AddComponent<LootBeam>().OwnEffect = transform.gameObject;
			}
		}
	}

	public static bool InitializeItemData(ItemDrop.ItemData itemData, out ItemRarity rarity)
	{
		rarity = ItemRarity.Magic;
		bool flag = itemData.IsMagicCraftingMaterial();
		bool flag2 = itemData.IsRunestone();
		bool flag3 = itemData.IsUnidentifiedMaterial();
		bool flag4 = itemData.IsShardSlotChisel();
		if (!flag && !flag2 && !flag3 && !flag4)
		{
			return false;
		}
		rarity = (flag2 ? itemData.GetRunestoneRarity() : itemData.GetCraftingMaterialRarity());
		int variant = ((!flag2) ? EpicLoot.GetRarityIconIndex(rarity) : 0);
		if (flag3 && !itemData.IsMagic())
		{
			itemData.SaveMagicItem(new MagicItem
			{
				Rarity = rarity,
				IsUnidentified = true
			});
		}
		else if (flag4 && !itemData.IsMagic())
		{
			itemData.SaveMagicItem(new MagicItem
			{
				Rarity = rarity
			});
		}
		if (flag3 | flag4)
		{
			variant = 0;
		}
		itemData.m_variant = variant;
		return true;
	}
}
