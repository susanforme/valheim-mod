using System.Collections.Generic;
using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Player), "CreateTombStone")]
internal static class QuestGraveKeepPatch
{
	private static void Prefix(Player __instance, out List<ItemDrop.ItemData> __state)
	{
		__state = null;
		Inventory inventory = __instance.GetInventory();
		if (inventory == null)
		{
			return;
		}
		foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
		{
			if (allItem?.m_shared != null && !allItem.m_shared.m_questItem)
			{
				string text = (allItem.m_dropPrefab ? allItem.m_dropPrefab.name : null);
				if (text != null && ItemKit.RoleOf(text, allItem.m_shared) == ItemRole.QuestCarried)
				{
					(__state ?? (__state = new List<ItemDrop.ItemData>())).Add(allItem);
					allItem.m_shared.m_questItem = true;
				}
			}
		}
	}

	private static void Finalizer(List<ItemDrop.ItemData> __state)
	{
		if (__state == null)
		{
			return;
		}
		foreach (ItemDrop.ItemData item in __state)
		{
			if (item?.m_shared != null)
			{
				item.m_shared.m_questItem = false;
			}
		}
	}
}
