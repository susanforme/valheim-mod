// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class EquipmentRow
{
	private const float SettleSeconds = 3f;

	private static float _spawnTime = float.MaxValue;

	private static FieldInfo _onChangedField;

	internal static bool Enabled
	{
		get
		{
			if (AllInOnePlugin.EquipmentRowEnabled != null)
			{
				return AllInOnePlugin.EquipmentRowEnabled.Value;
			}
			return false;
		}
	}

	private static bool Settled => Time.time - _spawnTime >= 3f;

	internal static int TargetHeight(Inventory inventory)
	{
		if (global::ExtraSlots.API.IsReady()) return InvUtil.GridRows(inventory);
		if (AllInOnePlugin.InventoryRows != null && AllInOnePlugin.InventoryRows.Value && AllInOnePlugin.InventoryRowCount != null)
		{
			return InventorySize.TargetRows(Player.m_localPlayer);
		}
		return inventory.GetHeight();
	}

	internal static bool Ready(Inventory inventory)
	{
		if (inventory != null)
		{
			return inventory.GetHeight() >= TargetHeight(inventory);
		}
		return false;
	}

	internal static void MarkSpawned()
	{
		_spawnTime = Time.time;
	}

	private static int RowFromBottom(Inventory inventory, int fromBottom)
	{
		return TargetHeight(inventory) - fromBottom;
	}

	private static int QuickSlotRow(Inventory inventory)
	{
		if (AllInOnePlugin.QuickSlotsEnabled == null || !AllInOnePlugin.QuickSlotsEnabled.Value)
		{
			return -1;
		}
		return RowFromBottom(inventory, AllInOnePlugin.QuickSlotRowFromBottom.Value);
	}

	internal static bool IsReserved(Inventory inventory, int y)
	{
		if (!Enabled)
		{
			return false;
		}
		if (y <= 0)
		{
			return false;
		}
		if (y == QuickSlotRow(inventory))
		{
			return false;
		}
		int value = AllInOnePlugin.EquipmentRowFromBottom.Value;
		int value2 = AllInOnePlugin.EquipmentRowCount.Value;
		for (int i = 0; i < value2; i++)
		{
			if (RowFromBottom(inventory, value + i) == y)
			{
				return true;
			}
		}
		return false;
	}

	internal static bool IsAutoFillBlocked(Inventory inventory, int y)
	{
		if (y <= 0)
		{
			return false;
		}
		if (IsReserved(inventory, y))
		{
			return true;
		}
		return y == QuickSlotRow(inventory);
	}

	internal static bool IsLocalPlayerInventory(Inventory inventory)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || inventory == null)
		{
			return false;
		}
		return localPlayer.GetInventory() == inventory;
	}

	internal static Vector2i FindFreeReserved(Inventory inventory)
	{
		for (int num = TargetHeight(inventory) - 1; num >= 1; num--)
		{
			if (IsReserved(inventory, num))
			{
				for (int i = 0; i < inventory.GetWidth(); i++)
				{
					if (inventory.GetItemAt(i, num) == null)
					{
						return new Vector2i(i, num);
					}
				}
			}
		}
		return new Vector2i(-1, -1);
	}

	internal static Vector2i FindFreeNormal(Inventory inventory)
	{
		for (int i = 0; i < InvUtil.GridRows(inventory); i++)
		{
			if (IsAutoFillBlocked(inventory, i))
			{
				continue;
			}
			for (int j = 0; j < inventory.GetWidth(); j++)
			{
				if (inventory.GetItemAt(j, i) == null)
				{
					return new Vector2i(j, i);
				}
			}
		}
		return new Vector2i(-1, -1);
	}

	internal static void MoveToReserved(Inventory inventory, ItemDrop.ItemData item)
	{
		if (Enabled && item != null && Ready(inventory) && Settled && item.m_gridPos.y != 0 && item.m_gridPos.y < InvUtil.GridRows(inventory) && !IsReserved(inventory, item.m_gridPos.y))
		{
			Vector2i gridPos = FindFreeReserved(inventory);
			if (gridPos.x >= 0)
			{
				AllInOnePlugin.Log.LogInfo("Equipment -> reserved row " + gridPos.y + " (" + item.m_shared.m_name + ")");
				item.m_gridPos = gridPos;
				RaiseChanged(inventory);
			}
		}
	}

	internal static void MoveToNormal(Inventory inventory, ItemDrop.ItemData item)
	{
		if (Enabled && item != null && Ready(inventory) && Settled && IsReserved(inventory, item.m_gridPos.y))
		{
			Vector2i gridPos = FindFreeNormal(inventory);
			if (gridPos.x >= 0)
			{
				AllInOnePlugin.Log.LogInfo("Unequipped -> row " + gridPos.y + " (" + item.m_shared.m_name + ")");
				item.m_gridPos = gridPos;
				RaiseChanged(inventory);
			}
		}
	}

	private static void RaiseChanged(Inventory inventory)
	{
		if (_onChangedField == null)
		{
			_onChangedField = AccessTools.Field(typeof(Inventory), "m_onChanged");
		}
		if (!(_onChangedField == null) && _onChangedField.GetValue(inventory) is Action action)
		{
			action();
		}
	}
}

[HarmonyPatch(typeof(Player), "OnSpawned")]
internal static class Patch_Player_OnSpawned_EquipmentRow
{
	private static void Postfix(Player __instance)
	{
		if ((object)__instance == Player.m_localPlayer)
		{
			EquipmentRow.MarkSpawned();
		}
	}
}

[HarmonyPatch(typeof(Humanoid), "EquipItem")]
internal static class Patch_Humanoid_EquipItem
{
	private static void Postfix(Humanoid __instance, ItemDrop.ItemData item, bool __result)
	{
		if (__result && (object)__instance == Player.m_localPlayer)
		{
			Inventory inventory = __instance.GetInventory();
			if (EquipmentRow.IsLocalPlayerInventory(inventory))
			{
				EquipmentRow.MoveToReserved(inventory, item);
			}
		}
	}
}

[HarmonyPatch(typeof(Humanoid), "UnequipItem")]
internal static class Patch_Humanoid_UnequipItem
{
	private static void Postfix(Humanoid __instance, ItemDrop.ItemData item)
	{
		if ((object)__instance == Player.m_localPlayer)
		{
			Inventory inventory = __instance.GetInventory();
			if (EquipmentRow.IsLocalPlayerInventory(inventory))
			{
				EquipmentRow.MoveToNormal(inventory, item);
			}
		}
	}
}

[HarmonyPatch(typeof(Inventory), "FindEmptySlot")]
internal static class Patch_Inventory_FindEmptySlot
{
	private static void Postfix(Inventory __instance, ref Vector2i __result)
	{
		if (EquipmentRow.IsLocalPlayerInventory(__instance) && EquipmentRow.Ready(__instance) && __result.x >= 0 && EquipmentRow.IsAutoFillBlocked(__instance, __result.y))
		{
			Vector2i vector2i = EquipmentRow.FindFreeNormal(__instance);
			if (vector2i.x >= 0)
			{
				__result = vector2i;
			}
		}
	}
}
