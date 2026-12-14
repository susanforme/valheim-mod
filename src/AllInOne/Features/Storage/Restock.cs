// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne;

internal static class Restock
{
	private const float Timeout = 4f;

	private static readonly List<Container> Pending = new List<Container>();

	private static float _until = -1f;

	private static int _moved;

	internal static void HandleInput()
	{
		if (AllInOnePlugin.RestockKey != null && !ConfigWindow.AnyOpen && (!(Chat.instance != null) || !Chat.instance.HasFocus()) && !Console.IsVisible() && !TextInput.IsVisible())
		{
			Player localPlayer = Player.m_localPlayer;
			if (!(localPlayer == null) && !localPlayer.IsDead() && AllInOnePlugin.RestockKey.Value.IsDown())
			{
				Start(localPlayer);
			}
		}
	}

	private static bool Wanted(Player p, ItemDrop.ItemData item)
	{
		if (item == null || item.m_shared.m_maxStackSize <= 1 || item.m_stack >= item.m_shared.m_maxStackSize)
		{
			return false;
		}
		if (item.m_gridPos.y == 0)
		{
			return true;
		}
		if (SlotLock.IsLocked(item.m_gridPos))
		{
			return true;
		}
		ItemDrop.ItemData.ItemType itemType = item.m_shared.m_itemType;
		if (item.m_equipped)
		{
			if (itemType != ItemDrop.ItemData.ItemType.Ammo)
			{
				return itemType == ItemDrop.ItemData.ItemType.AmmoNonEquipable;
			}
			return true;
		}
		return false;
	}

	private static void Start(Player p)
	{
		Pending.Clear();
		_moved = 0;
		HashSet<string> hashSet = new HashSet<string>();
		foreach (ItemDrop.ItemData allItem in p.GetInventory().GetAllItems())
		{
			if (Wanted(p, allItem))
			{
				hashSet.Add(allItem.m_shared.m_name);
			}
		}
		if (hashSet.Count == 0)
		{
			p.Message(MessageHud.MessageType.Center, Loc.T("restock_nothing", "Nothing to restock"));
			return;
		}
		float range = ((AllInOnePlugin.QuickStackRange != null) ? AllInOnePlugin.QuickStackRange.Value : 10f);
		foreach (Container item in ContainerScanner.GetNearby(p.transform.position, range, force: true))
		{
			if (item == null)
			{
				continue;
			}
			Inventory inventory = item.GetInventory();
			if (inventory == null)
			{
				continue;
			}
			foreach (string item2 in hashSet)
			{
				if (inventory.ContainsItemByName(item2))
				{
					Pending.Add(item);
					ChestHandoff.Prefetch(item);
					break;
				}
			}
		}
		if (Pending.Count == 0)
		{
			p.Message(MessageHud.MessageType.Center, Loc.T("restock_none_found", "No nearby chest has those items"));
		}
		else
		{
			_until = Time.time + 4f;
		}
	}

	internal static void Poll()
	{
		if (_until < 0f)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead())
		{
			Pending.Clear();
			_until = -1f;
			return;
		}
		for (int num = Pending.Count - 1; num >= 0; num--)
		{
			Container container = Pending[num];
			if (container == null || ContainerScanner.IsOpen(container))
			{
				Pending.RemoveAt(num);
			}
			else if (ChestHandoff.Acquire(container))
			{
				Pending.RemoveAt(num);
				Take(localPlayer, container);
			}
		}
		if (Pending.Count <= 0 || !(Time.time < _until))
		{
			Pending.Clear();
			_until = -1f;
			localPlayer.Message(MessageHud.MessageType.Center, (_moved > 0) ? Loc.F("restocked", "Restocked {0} items", _moved) : Loc.T("restock_nothing", "Nothing to restock"));
		}
	}

	private static void Take(Player p, Container c)
	{
		Inventory inventory = c.GetInventory();
		Inventory inventory2 = p.GetInventory();
		if (inventory == null || inventory2 == null)
		{
			return;
		}
		bool flag = false;
		foreach (ItemDrop.ItemData allItem in inventory2.GetAllItems())
		{
			if (!Wanted(p, allItem))
			{
				continue;
			}
			foreach (ItemDrop.ItemData item in new List<ItemDrop.ItemData>(inventory.GetAllItems()))
			{
				int num = allItem.m_shared.m_maxStackSize - allItem.m_stack;
				if (num <= 0)
				{
					break;
				}
				if (item.m_shared.m_name != allItem.m_shared.m_name || item.m_quality != allItem.m_quality || item.m_worldLevel != allItem.m_worldLevel)
				{
					continue;
				}
				int num2 = Mathf.Min(num, item.m_stack);
				if (num2 > 0)
				{
					allItem.m_stack += num2;
					_moved += num2;
					flag = true;
					if (num2 >= item.m_stack)
					{
						inventory.RemoveItem(item);
					}
					else
					{
						item.m_stack -= num2;
					}
				}
			}
		}
		if (flag)
		{
			InvUtil.Changed(inventory);
			ContainerScanner.Save(c);
			InvUtil.Changed(inventory2);
			ContainerScanner.Invalidate();
		}
	}
}
