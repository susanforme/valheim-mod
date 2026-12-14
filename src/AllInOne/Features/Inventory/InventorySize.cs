// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class InventorySize
{
	private const int VanillaRows = 4;

	private static readonly Dictionary<ItemDrop.ItemData.SharedData, int> OriginalStackSizes = new Dictionary<ItemDrop.ItemData.SharedData, int>();

	private static ObjectDB _appliedDb;

	private static List<GameObject> _appliedItems;

	private static int _appliedStackSize = -1;

	private static bool _applying;

	private static int _lastRequested = -1;

	private static float _lastRequestTime = -999f;

	private static int _failedAttempts;

	private static ZNetScene _rowScene;

	private static readonly List<Trader.TradeItem> RowUpgrades = new List<Trader.TradeItem>();

	private static float _lastWarn = -999f;

	private static int _warnedFor = -1;

	private static int _warnCount;

	internal static int PurchasedRows(Player player)
	{
		if (player == null)
		{
			return 0;
		}
		ZNetScene instance = ZNetScene.instance;
		if (instance != null && (object)instance != _rowScene)
		{
			_rowScene = instance;
			RowUpgrades.Clear();
			foreach (GameObject prefab in instance.m_prefabs)
			{
				Trader trader = ((prefab != null) ? prefab.GetComponent<Trader>() : null);
				if (trader == null || trader.m_items == null)
				{
					continue;
				}
				foreach (Trader.TradeItem item in trader.m_items)
				{
					if (item != null && item.m_incrementKey == "invrows" && !string.IsNullOrEmpty(item.m_buyKey))
					{
						RowUpgrades.Add(item);
					}
				}
			}
		}
		int num = 0;
		for (int i = 0; i < RowUpgrades.Count; i++)
		{
			if (player.HaveUniqueKey(RowUpgrades[i].m_buyKey))
			{
				num += RowUpgrades[i].m_incrementAmount;
			}
		}
		if (RowUpgrades.Count == 0)
		{
			if (player.HaveUniqueKey("invslot1"))
			{
				num++;
			}
			if (player.HaveUniqueKey("invslot2"))
			{
				num++;
			}
		}
		return num;
	}

	internal static int TargetRows(Player player)
	{
		return Mathf.Clamp(AllInOnePlugin.InventoryRowCount.Value + PurchasedRows(player), 4, 9);
	}

	internal static void EnforceRows()
	{
		if (_applying || AllInOnePlugin.InventoryRows == null || !AllInOnePlugin.InventoryRows.Value)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return;
		}
		Inventory inventory = localPlayer.GetInventory();
		if (inventory == null)
		{
			return;
		}
		int num = TargetRows(localPlayer);
		int num2 = InvUtil.VanillaRows(localPlayer, inventory);
		if (num2 == num)
		{
			_lastRequested = num;
			_failedAttempts = 0;
			return;
		}
		if (_lastRequested != num)
		{
			_lastRequested = num;
			_failedAttempts = 0;
		}
		if (_failedAttempts >= 3)
		{
			if (Time.time - _lastRequestTime < 30f)
			{
				return;
			}
			_failedAttempts = 0;
		}
		if (num < num2)
		{
			int num3 = FirstOccupiedRow(inventory, num, num2);
			if (num3 >= 0)
			{
				WarnOccupied(localPlayer, num, num3 + 1);
				return;
			}
		}
		if (!(InventoryGui.instance == null))
		{
			_lastRequestTime = Time.time;
			_applying = true;
			try
			{
				localPlayer.SetInventorySize(num);
			}
			finally
			{
				_applying = false;
			}
			if (InvUtil.VanillaRows(localPlayer, inventory) == num)
			{
				_failedAttempts = 0;
				EquipmentRow.MarkSpawned();
				AllInOnePlugin.Log.LogInfo("Inventory set to " + num + " rows (invrows saved).");
				return;
			}
			_failedAttempts++;
			AllInOnePlugin.Log.LogWarning("Inventory row change failed: requested " + num + ", actual " + InvUtil.VanillaRows(localPlayer, inventory) + " (attempt " + _failedAttempts + ")");
		}
	}

	private static int FirstOccupiedRow(Inventory inventory, int rows, int current)
	{
		int num = -1;
		List<ItemDrop.ItemData> allItems = inventory.GetAllItems();
		for (int i = 0; i < allItems.Count; i++)
		{
			if (allItems[i] != null)
			{
				int y = allItems[i].m_gridPos.y;
				if (y >= rows && y < current && (num < 0 || y < num))
				{
					num = y;
				}
			}
		}
		return num;
	}

	private static void WarnOccupied(Player player, int rows, int occupiedRow)
	{
		if (_warnedFor != rows)
		{
			_warnedFor = rows;
			_warnCount = 0;
		}
		if (_warnCount < 3 && !(Time.time - _lastWarn < 3f))
		{
			_lastWarn = Time.time;
			_warnCount++;
			player.Message(MessageHud.MessageType.Center, Loc.F("row_still_has_items", "Row {0} still has items. Empty it to use {1} rows.", occupiedRow, rows));
		}
	}

	internal static void EnforceStackSize()
	{
		EnsurePrefabs();
		ApplyToPlayerInventory(Target());
	}

	private static int Target()
	{
		if (!AllInOnePlugin.BigStacks.Value)
		{
			return -1;
		}
		return AllInOnePlugin.MaxStackSize.Value;
	}

	internal static void EnsurePrefabs()
	{
		if (ObjectDB.instance == null || AllInOnePlugin.BigStacks == null)
		{
			return;
		}
		List<GameObject> items = ObjectDB.instance.m_items;
		if (items == null || items.Count == 0)
		{
			return;
		}
		int num = Target();
		if ((object)_appliedDb == ObjectDB.instance && _appliedItems == items && _appliedStackSize == num)
		{
			return;
		}
		if (_appliedItems != items)
		{
			OriginalStackSizes.Clear();
		}
		int num2 = 0;
		for (int i = 0; i < items.Count; i++)
		{
			GameObject gameObject = items[i];
			if (!(gameObject == null))
			{
				ItemDrop component = gameObject.GetComponent<ItemDrop>();
				if (!(component == null) && component.m_itemData != null && component.m_itemData.m_shared != null && Apply(component.m_itemData.m_shared, num))
				{
					num2++;
				}
			}
		}
		_appliedDb = ObjectDB.instance;
		_appliedItems = items;
		_appliedStackSize = num;
		if (num2 > 0)
		{
			AllInOnePlugin.Log.LogInfo("Stack size " + ((num < 0) ? "restored" : num.ToString()) + " - prefabs " + num2 + " applied.");
		}
	}

	private static void ApplyToPlayerInventory(int target)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return;
		}
		Inventory inventory = localPlayer.GetInventory();
		if (inventory == null)
		{
			return;
		}
		List<ItemDrop.ItemData> allItems = inventory.GetAllItems();
		for (int i = 0; i < allItems.Count; i++)
		{
			if (allItems[i] != null && allItems[i].m_shared != null)
			{
				Apply(allItems[i].m_shared, target);
			}
		}
	}

	private static bool Apply(ItemDrop.ItemData.SharedData shared, int target)
	{
		if (!OriginalStackSizes.TryGetValue(shared, out var value))
		{
			value = shared.m_maxStackSize;
			OriginalStackSizes[shared] = value;
		}
		if (value <= 1)
		{
			return false;
		}
		int num = ((target < 0) ? value : Mathf.Max(value, target));
		if (shared.m_maxStackSize == num)
		{
			return false;
		}
		shared.m_maxStackSize = num;
		return true;
	}
}

[HarmonyPatch(typeof(ObjectDB), "Awake")]
internal static class Patch_ObjectDB_Awake
{
	private static void Postfix()
	{
		InventorySize.EnforceStackSize();
	}
}

[HarmonyPatch(typeof(ObjectDB), "CopyOtherDB")]
internal static class Patch_ObjectDB_CopyOtherDB
{
	private static void Postfix()
	{
		InventorySize.EnforceStackSize();
	}
}

[HarmonyPatch(typeof(Inventory), "Load", new Type[] { typeof(ZPackage) })]
internal static class Patch_Inventory_Load
{
	private static void Prefix()
	{
		InventorySize.EnsurePrefabs();
	}
}

[HarmonyPatch(typeof(Inventory), "Load", new Type[]
{
	typeof(ZPackage),
	typeof(bool)
})]
internal static class Patch_Inventory_LoadWithFlag
{
	private static void Prefix()
	{
		InventorySize.EnsurePrefabs();
	}
}

[HarmonyPatch(typeof(Inventory), "AddItem", new Type[]
{
	typeof(int),
	typeof(int),
	typeof(float),
	typeof(Vector2i),
	typeof(bool),
	typeof(int),
	typeof(int),
	typeof(long),
	typeof(string),
	typeof(Dictionary<string, string>),
	typeof(int),
	typeof(bool),
	typeof(bool),
	typeof(bool)
})]
internal static class Patch_Inventory_AddItem_NoTruncate
{
	internal struct Guard
	{
		internal ItemDrop.ItemData.SharedData Shared;

		internal int Limit;
	}

	private static void Prefix(int prefabHash, int stack, ref Guard __state)
	{
		__state = default(Guard);
		if (ObjectDB.instance == null)
		{
			return;
		}
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(prefabHash);
		if (itemPrefab == null)
		{
			return;
		}
		ItemDrop component = itemPrefab.GetComponent<ItemDrop>();
		if (!(component == null) && component.m_itemData != null && component.m_itemData.m_shared != null)
		{
			ItemDrop.ItemData.SharedData shared = component.m_itemData.m_shared;
			if (shared.m_maxStackSize > 1 && shared.m_maxStackSize < stack)
			{
				__state.Shared = shared;
				__state.Limit = shared.m_maxStackSize;
				shared.m_maxStackSize = stack;
			}
		}
	}

	private static void Postfix(Inventory __instance, Vector2i pos, ref Guard __state)
	{
		if (__state.Shared != null)
		{
			__state.Shared.m_maxStackSize = __state.Limit;
			ItemDrop.ItemData itemAt = __instance.GetItemAt(pos.x, pos.y);
			if (itemAt != null && itemAt.m_shared != null && itemAt.m_shared != __state.Shared)
			{
				itemAt.m_shared.m_maxStackSize = __state.Limit;
			}
		}
	}
}
