using ExtraSlots;
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.InventoryFeatures;

public static class ItemNameTokens
{
	[HarmonyPatch(typeof(Player), "Load")]
	private static class Player_Load_UpdateRegisters
	{
		private static void Prefix()
		{
			UpdateRegisters();
		}
	}

	public static readonly Dictionary<string, string> itemNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	public static void UpdateRegisters()
	{
		if (!ObjectDB.instance)
		{
			return;
		}
		foreach (GameObject item in ObjectDB.instance.m_items)
		{
			if (item == null)
			{
				continue;
			}
			ItemDrop component = item.GetComponent<ItemDrop>();
			if ((object)component == null)
			{
				continue;
			}
			ItemDrop.ItemData itemData = component.m_itemData;
			if (itemData != null)
			{
				ItemDrop.ItemData.SharedData shared = itemData.m_shared;
				if (shared != null && shared.m_name.StartsWith("$"))
				{
					itemNames[item.name] = shared.m_name;
					itemNames[shared.m_name] = shared.m_name;
				}
			}
		}
		Slots.UpdateCustomItemLists();
		ExtraUtilitySlots.UpdateUniqueEquipped();
		TombStoneInteraction.UpdateItemLists();
	}

	public static string GetItemName(this string input)
	{
		return itemNames.TryGetValue(input.Trim(), out var result) ? result : input;
	}
}
