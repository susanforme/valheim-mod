// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne;

internal static partial class InventorySize
{
	private const int VanillaRows = 4;

	private static bool _applying;

	private static int _lastRequested = -1;

	private static float _lastRequestTime = -999f;

	private static int _failedAttempts;

	private static ZNetScene _rowScene;

	private static readonly List<Trader.TradeItem> RowUpgrades = new List<Trader.TradeItem>();

	private static float _lastWarn = -999f;

	private static int _warnedFor = -1;

	private static int _warnCount;

	private static float _nextCheck;

	internal static void ResetRows()
	{
		_applying = false;
		_lastRequested = _warnedFor = -1;
		_lastRequestTime = _lastWarn = -999f;
		_failedAttempts = _warnCount = 0;
		_nextCheck = 0;
		_rowScene = null;
		RowUpgrades.Clear();
	}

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
		if (_applying || Time.unscaledTime < _nextCheck || AllInOnePlugin.InventoryRows == null || !AllInOnePlugin.InventoryRows.Value)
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
		_nextCheck = Time.unscaledTime + 0.5f;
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
			int visible = InvUtil.GridRows(inventory);
			int target = InventoryLayout.AfterResize(num2, num, visible);
			int num3 = FirstOccupiedRow(inventory, target, visible);
			if (num3 >= 0)
			{
				WarnOccupied(localPlayer, target, num3 + 1);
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
			player.Message(MessageHud.MessageType.Center, Loc.T("row_still_has_items", occupiedRow, rows));
		}
	}

}
