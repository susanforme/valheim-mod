// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch(typeof(Humanoid), "EquipItem")]
internal static class Patch_Humanoid_EquipItem_AutoShield
{
	private static void Postfix(Humanoid __instance, ItemDrop.ItemData item, bool __result)
	{
		if (!__result || item == null || AllInOnePlugin.AutoEquipShield == null || !AllInOnePlugin.AutoEquipShield.Value || (object)__instance != Player.m_localPlayer || item.m_shared.m_itemType != ItemDrop.ItemData.ItemType.OneHandedWeapon || __instance.LeftItem != null)
		{
			return;
		}
		Inventory inventory = __instance.GetInventory();
		if (inventory == null)
		{
			return;
		}
		ItemDrop.ItemData itemData = null;
		float num = -1f;
		foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
		{
			if (allItem != null && allItem.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shield && (!allItem.m_shared.m_useDurability || !(allItem.m_durability <= 0f)))
			{
				float num2 = allItem.m_shared.m_blockPower + (float)Mathf.Max(0, allItem.m_quality - 1) * allItem.m_shared.m_blockPowerPerLevel;
				if (num2 > num)
				{
					num = num2;
					itemData = allItem;
				}
			}
		}
		if (itemData != null)
		{
			__instance.EquipItem(itemData);
		}
	}
}
