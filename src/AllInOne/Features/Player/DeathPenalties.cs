// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch(typeof(Player), "CreateTombStone")]
internal static class Patch_Player_CreateTombStone
{
	private static bool Prefix(Player __instance)
	{
		if (AllInOnePlugin.KeepInventory.Value)
		{
			return false;
		}
		if (AllInOnePlugin.KeepGearOnDeath == null || !AllInOnePlugin.KeepGearOnDeath.Value)
		{
			return true;
		}
		return !KeepGear.CreateTombStone(__instance);
	}
}

internal static class KeepGear
{
	internal static bool CreateTombStone(Player player)
	{
		ZoneSystem instance = ZoneSystem.instance;
		if (player == null || instance == null)
		{
			return false;
		}
		if (instance.GetGlobalKey(GlobalKeys.DeathDeleteItems) || instance.GetGlobalKey(GlobalKeys.DeathDeleteUnequipped))
		{
			return false;
		}
		Inventory inventory = player.GetInventory();
		if (inventory == null)
		{
			return false;
		}
		if (inventory.NrOfItems() == 0 || instance.GetGlobalKey(GlobalKeys.DeathKeepInventory))
		{
			return true;
		}
		List<ItemDrop.ItemData> list = new List<ItemDrop.ItemData>();
		foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
		{
			if (allItem != null && !allItem.m_equipped && allItem.m_gridPos.y == 0)
			{
				list.Add(allItem);
			}
		}
		try
		{
			foreach (ItemDrop.ItemData item in list)
			{
				item.m_equipped = true;
			}
			bool flag = false;
			foreach (ItemDrop.ItemData allItem2 in inventory.GetAllItems())
			{
				if (allItem2 != null && !allItem2.m_equipped && !allItem2.m_shared.m_questItem)
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				return true;
			}
			GameObject gameObject = UnityEngine.Object.Instantiate(player.m_tombstone, player.GetCenterPoint(), player.transform.rotation);
			gameObject.GetComponent<Container>().GetInventory().MoveInventoryToGrave(inventory);
			PlayerProfile playerProfile = Game.instance.GetPlayerProfile();
			gameObject.GetComponent<TombStone>().Setup(playerProfile.GetName(), playerProfile.GetPlayerID());
		}
		finally
		{
			foreach (ItemDrop.ItemData item2 in list)
			{
				item2.m_equipped = false;
			}
		}
		return true;
	}
}

[HarmonyPatch(typeof(Skills), "OnDeath")]
internal static class Patch_Skills_OnDeath
{
	private static bool Prefix()
	{
		return !AllInOnePlugin.KeepSkills.Value;
	}
}

[HarmonyPatch(typeof(Player), "OnDeath")]
internal static class Patch_Player_OnDeath_Food
{
	private static IList GetFoods(Player player)
	{
		return AccessTools.Field(typeof(Player), "m_foods").GetValue(player) as IList;
	}

	private static void Prefix(Player __instance, out object[] __state)
	{
		__state = null;
		if (AllInOnePlugin.KeepFood.Value)
		{
			IList foods = GetFoods(__instance);
			if (foods != null && foods.Count != 0)
			{
				__state = new object[foods.Count];
				foods.CopyTo(__state, 0);
			}
		}
	}

	private static void Postfix(Player __instance, object[] __state)
	{
		if (__state == null)
		{
			return;
		}
		IList foods = GetFoods(__instance);
		if (foods != null)
		{
			foods.Clear();
			for (int i = 0; i < __state.Length; i++)
			{
				foods.Add(__state[i]);
			}
		}
	}
}
