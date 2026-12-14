// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class QuickStack
{
	private static FieldInfo _onChangedField;

	private static readonly Dictionary<Container, float> Asked = new Dictionary<Container, float>();

	private static readonly Dictionary<Container, float> Ready = new Dictionary<Container, float>();

	private static readonly List<Container> Scratch = new List<Container>();

	private static int _movedTotal;

	private static float _reportAt = -1f;

	private const float SettleSeconds = 0.4f;

	private const float AskTimeout = 3f;

	private static readonly AccessTools.FieldRef<InventoryGui, Container> _currentContainer = AccessTools.FieldRefAccess<InventoryGui, Container>("m_currentContainer");

	private static readonly AccessTools.FieldRef<InventoryGui, InventoryGrid> _containerGrid = AccessTools.FieldRefAccess<InventoryGui, InventoryGrid>("m_containerGrid");

	internal static void HandleInput()
	{
		if (!AllInOnePlugin.QuickStackEnabled.Value || ConfigWindow.IsOpen)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead() || (Chat.instance != null && Chat.instance.HasFocus()) || Console.IsVisible() || TextInput.IsVisible())
		{
			return;
		}
		if (AllInOnePlugin.QuickStackKey.Value.IsDown())
		{
			DoQuickStack(localPlayer);
		}
		if (AllInOnePlugin.SortKey.Value.IsDown())
		{
			Container container = OpenContainer();
			if (container != null && InventoryGui.IsVisible() && GridHover.Over(ContainerGrid()))
			{
				SortContainer(localPlayer, container);
			}
			else
			{
				DoSort(localPlayer);
			}
		}
	}

	private static void DoQuickStack(Player player)
	{
		if (player.GetInventory() == null)
		{
			return;
		}
		Asked.Clear();
		Ready.Clear();
		_movedTotal = 0;
		_reportAt = -1f;
		List<Container> nearby = ContainerScanner.GetNearby(player.transform.position, AllInOnePlugin.QuickStackRange.Value, force: true);
		if (nearby.Count == 0)
		{
			player.Message(MessageHud.MessageType.Center, Loc.T("no_containers_nearby", "No containers nearby"));
			return;
		}
		long playerID = Game.instance.GetPlayerProfile().GetPlayerID();
		int num = 0;
		for (int i = 0; i < nearby.Count; i++)
		{
			Container container = nearby[i];
			if (container == null)
			{
				continue;
			}
			ZNetView nView = ContainerScanner.GetNView(container);
			if (!(nView == null) && nView.IsValid())
			{
				if (nView.IsOwner())
				{
					Fill(player, container);
					continue;
				}
				if (!nView.GetZDO().HasOwner())
				{
					ContainerScanner.Claim(container);
					Fill(player, container);
					continue;
				}
				Asked[container] = Time.time;
				num++;
				nView.InvokeRPC("RPC_RequestStack", playerID);
			}
		}
		if (num == 0)
		{
			Report(player);
		}
		else
		{
			_reportAt = Time.time + 3f;
		}
	}

	internal static bool OnStackResponse(Container container, bool granted)
	{
		if (container == null)
		{
			return false;
		}
		if (!Asked.Remove(container))
		{
			return false;
		}
		if (granted)
		{
			Ready[container] = Time.time + 0.4f;
		}
		return true;
	}

	internal static void Poll()
	{
		if (Asked.Count == 0 && Ready.Count == 0 && _reportAt < 0f)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead())
		{
			Asked.Clear();
			Ready.Clear();
			_reportAt = -1f;
			_movedTotal = 0;
			return;
		}
		if (Ready.Count > 0)
		{
			Scratch.Clear();
			foreach (KeyValuePair<Container, float> item in Ready)
			{
				if (item.Key == null || Time.time >= item.Value)
				{
					Scratch.Add(item.Key);
				}
			}
			for (int i = 0; i < Scratch.Count; i++)
			{
				Container container = Scratch[i];
				Ready.Remove(container);
				Fill(localPlayer, container);
			}
			Scratch.Clear();
		}
		if (Asked.Count > 0)
		{
			Scratch.Clear();
			foreach (KeyValuePair<Container, float> item2 in Asked)
			{
				if (item2.Key == null || Time.time - item2.Value > 3f)
				{
					Scratch.Add(item2.Key);
				}
			}
			for (int j = 0; j < Scratch.Count; j++)
			{
				Asked.Remove(Scratch[j]);
			}
			Scratch.Clear();
		}
		if (!(_reportAt < 0f))
		{
			if (Asked.Count == 0 && Ready.Count == 0)
			{
				Report(localPlayer);
			}
			else if (Time.time > _reportAt)
			{
				Asked.Clear();
				Ready.Clear();
				Report(localPlayer);
			}
		}
	}

	private static void Report(Player player)
	{
		_reportAt = -1f;
		player.Message(MessageHud.MessageType.Center, (_movedTotal > 0) ? Loc.F("stacked_items", "Stacked {0} items", _movedTotal) : Loc.T("nothing_stack", "Nothing to stack"));
		_movedTotal = 0;
	}

	private static void Fill(Player player, Container container)
	{
		if (container == null)
		{
			return;
		}
		ZNetView nView = ContainerScanner.GetNView(container);
		if (nView == null || !nView.IsValid() || !nView.IsOwner())
		{
			return;
		}
		ContainerScanner.Refresh(container);
		if (container.IsInUse())
		{
			return;
		}
		Inventory inventory = container.GetInventory();
		Inventory inventory2 = player.GetInventory();
		if (inventory == null || inventory2 == null)
		{
			return;
		}
		bool value = AllInOnePlugin.ProtectHotbar.Value;
		bool flag = false;
		List<ItemDrop.ItemData> list = new List<ItemDrop.ItemData>(inventory2.GetAllItems());
		for (int i = 0; i < list.Count; i++)
		{
			ItemDrop.ItemData itemData = list[i];
			if (itemData != null && !itemData.m_equipped && (!value || itemData.m_gridPos.y != 0) && !SlotLock.IsLocked(itemData.m_gridPos) && itemData.m_gridPos.y < InvUtil.GridRows(inventory2) && !EquipmentRow.IsAutoFillBlocked(inventory2, itemData.m_gridPos.y) && inventory.ContainsItemByName(itemData.m_shared.m_name) && inventory.CanAddItem(itemData, itemData.m_stack))
			{
				int stack = itemData.m_stack;
				string name = itemData.m_shared.m_name;
				inventory.MoveItemToThis(inventory2, itemData);
				if (!inventory2.ContainsItem(itemData))
				{
					_movedTotal += stack;
					flag = true;
					Vector3 position = container.transform.position;
					AllInOnePlugin.Log.LogInfo("Stacked: " + name + " x" + stack + " -> " + container.gameObject.name + " (" + position.x.ToString("0") + ", " + position.y.ToString("0") + ", " + position.z.ToString("0") + ")");
				}
			}
		}
		if (flag)
		{
			ContainerScanner.Save(container);
		}
		ContainerScanner.Invalidate();
	}

	private static void DoSort(Player player)
	{
		Inventory inventory = player.GetInventory();
		if (inventory == null)
		{
			return;
		}
		int width = inventory.GetWidth();
		int num = InvUtil.GridRows(inventory);
		if (width <= 0 || num <= 0)
		{
			return;
		}
		int num2 = (AllInOnePlugin.ProtectHotbar.Value ? 1 : 0);
		HashSet<Vector2i> hashSet = new HashSet<Vector2i>();
		List<ItemDrop.ItemData> list = new List<ItemDrop.ItemData>();
		List<ItemDrop.ItemData> allItems = inventory.GetAllItems();
		for (int i = 0; i < allItems.Count; i++)
		{
			ItemDrop.ItemData itemData = allItems[i];
			if (itemData != null && itemData.m_gridPos.y >= num2 && itemData.m_gridPos.y < num && !EquipmentRow.IsAutoFillBlocked(inventory, itemData.m_gridPos.y))
			{
				if (itemData.m_equipped || SlotLock.IsLocked(itemData.m_gridPos))
				{
					hashSet.Add(itemData.m_gridPos);
				}
				else
				{
					list.Add(itemData);
				}
			}
		}
		list.Sort(CompareItems);
		int num3 = MergeStacks(inventory, list);
		int num4 = 0;
		int num5 = num2;
		for (int j = 0; j < list.Count; j++)
		{
			while (num5 < num && (EquipmentRow.IsAutoFillBlocked(inventory, num5) || hashSet.Contains(new Vector2i(num4, num5))))
			{
				if (EquipmentRow.IsAutoFillBlocked(inventory, num5))
				{
					num4 = 0;
					num5++;
				}
				else if (++num4 >= width)
				{
					num4 = 0;
					num5++;
				}
			}
			if (num5 >= num)
			{
				break;
			}
			list[j].m_gridPos = new Vector2i(num4, num5);
			if (++num4 >= width)
			{
				num4 = 0;
				num5++;
			}
		}
		if (num3 > 0)
		{
			AllInOnePlugin.Log.LogInfo("Sort merged stacks: " + num3);
		}
		RaiseChanged(inventory);
		player.Message(MessageHud.MessageType.Center, Loc.T("inventory_sorted", "Inventory sorted"));
	}

	private static Container OpenContainer()
	{
		InventoryGui instance = InventoryGui.instance;
		if (!(instance != null) || !instance.IsContainerOpen())
		{
			return null;
		}
		return _currentContainer(instance);
	}

	private static InventoryGrid ContainerGrid()
	{
		InventoryGui instance = InventoryGui.instance;
		if (!(instance != null))
		{
			return null;
		}
		return _containerGrid(instance);
	}

	private static void SortContainer(Player player, Container container)
	{
		ZNetView nView = ContainerScanner.GetNView(container);
		if (nView == null || !nView.IsValid() || !nView.IsOwner())
		{
			return;
		}
		Inventory inventory = container.GetInventory();
		if (inventory == null)
		{
			return;
		}
		int width = inventory.GetWidth();
		int height = inventory.GetHeight();
		if (width > 0 && height > 0)
		{
			List<ItemDrop.ItemData> list = new List<ItemDrop.ItemData>(inventory.GetAllItems());
			list.Sort(CompareItems);
			MergeStacks(inventory, list);
			for (int i = 0; i < list.Count && i < width * height; i++)
			{
				list[i].m_gridPos = new Vector2i(i % width, i / width);
			}
			InvUtil.Changed(inventory);
			player.Message(MessageHud.MessageType.Center, Loc.T("container_sorted", "Chest sorted"));
		}
	}

	private static int MergeStacks(Inventory inv, List<ItemDrop.ItemData> items)
	{
		int num = 0;
		for (int i = 0; i < items.Count; i++)
		{
			ItemDrop.ItemData itemData = items[i];
			int maxStackSize = itemData.m_shared.m_maxStackSize;
			if (maxStackSize <= 1)
			{
				continue;
			}
			for (int j = i + 1; j < items.Count; j++)
			{
				if (itemData.m_stack >= maxStackSize)
				{
					break;
				}
				ItemDrop.ItemData itemData2 = items[j];
				if (itemData2.m_shared.m_name != itemData.m_shared.m_name)
				{
					break;
				}
				if (itemData2.m_quality == itemData.m_quality && itemData2.m_worldLevel == itemData.m_worldLevel && itemData2.m_stack > 0)
				{
					int num2 = Math.Min(maxStackSize - itemData.m_stack, itemData2.m_stack);
					itemData.m_stack += num2;
					itemData2.m_stack -= num2;
					num += num2;
				}
			}
		}
		for (int num3 = items.Count - 1; num3 >= 0; num3--)
		{
			if (items[num3].m_stack <= 0)
			{
				inv.RemoveItem(items[num3]);
				items.RemoveAt(num3);
			}
		}
		return num;
	}

	private static int CompareItems(ItemDrop.ItemData a, ItemDrop.ItemData b)
	{
		int num = a.m_shared.m_itemType.CompareTo(b.m_shared.m_itemType);
		if (num != 0)
		{
			return num;
		}
		int num2 = string.Compare(a.m_shared.m_name, b.m_shared.m_name, StringComparison.Ordinal);
		if (num2 != 0)
		{
			return num2;
		}
		return b.m_quality.CompareTo(a.m_quality);
	}

	private static void RaiseChanged(Inventory inv)
	{
		if (_onChangedField == null)
		{
			_onChangedField = AccessTools.Field(typeof(Inventory), "m_onChanged");
		}
		if (!(_onChangedField == null) && _onChangedField.GetValue(inv) is Action action)
		{
			action();
		}
	}
}

[HarmonyPatch(typeof(Container), "RPC_StackResponse")]
internal static class Patch_Container_RPC_StackResponse
{
	private static bool Prefix(Container __instance, bool granted)
	{
		bool num = QuickStack.OnStackResponse(__instance, granted);
		bool flag = ChestHandoff.OnStackResponse(__instance, granted);
		return !(num || flag);
	}
}
