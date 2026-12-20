using System;
using System.Collections.Generic;
using System.Linq;
using EpicLoot.Compatibility;
using EpicLoot.Config;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.ShardStones;

public static class ShardUI
{
	[HarmonyPatch(typeof(InventoryGui), "Update")]
	[HarmonyPriority(800)]
	public static class InventoryGui_Update_Patch
	{
		[UsedImplicitly]
		private static void Prefix(InventoryGui __instance)
		{
			if (!InventoryGui.IsVisible())
			{
				return;
			}
			ItemDrop.ItemData item;
			bool gamepad;
			if (InventoryPromptHost.IsOpen)
			{
				InventoryPromptHost.Update();
			}
			else if (IsOpen && _panel.HasFocus && SocketOverlayInput.GamepadPressed())
			{
				ZInput.ResetButtonStatus(SocketOverlayInput.GamepadButtonName);
				Close(__instance);
			}
			else if (SocketOverlayInput.TryGetPressTarget(__instance, out item, out gamepad))
			{
				if (gamepad)
				{
					OnGamepadGesture(__instance, item);
				}
				else
				{
					OnShortcut(__instance, item);
				}
			}
			else
			{
				KeepInventoryOpenOnUse(__instance);
			}
		}

		[UsedImplicitly]
		private static void Postfix(InventoryGui __instance)
		{
			if (IsOpen)
			{
				if (__instance.m_playerGrid.GetInventory().GetItemAt(_item.m_gridPos.x, _item.m_gridPos.y) != _item)
				{
					Close(__instance);
					return;
				}
				_panel.Place();
				_panel.Grid.UpdateInventory(_slots, null, __instance.m_dragItem);
			}
		}

		private static void OnShortcut(InventoryGui invGui, ItemDrop.ItemData item)
		{
			if (item == null)
			{
				return;
			}
			if (SocketOverlayInput.IsBlockedFor(item, gamepad: false))
			{
				EpicLoot.Log("[ShardUI] Yielding the Use press over " + item.m_shared.m_name + ": another mod owns its container, and the Socket Overlay Shortcut is only the Use key.");
				return;
			}
			bool flag = SocketOverlayInput.MainKeyIsUse();
			if (!SocketOverlayInput.HasSockets(item))
			{
				if (flag && ELConfig.KeepInventoryOpenOverItems.Value && !ForeignItemContainers.HasContainer(item))
				{
					ZInput.ResetButtonStatus("Use");
				}
				return;
			}
			if (flag)
			{
				ZInput.ResetButtonStatus("Use");
			}
			Toggle(invGui, item);
		}

		private static void OnGamepadGesture(InventoryGui invGui, ItemDrop.ItemData item)
		{
			if (SocketOverlayInput.HasSockets(item))
			{
				ZInput.ResetButtonStatus(SocketOverlayInput.GamepadButtonName);
				Toggle(invGui, item);
			}
		}

		private static void KeepInventoryOpenOnUse(InventoryGui invGui)
		{
			if (!ELConfig.KeepInventoryOpenOverItems.Value || !ZInput.GetButtonDown("Use"))
			{
				return;
			}
			Vector3 mousePosition = Input.mousePosition;
			ItemDrop.ItemData item = invGui.m_playerGrid.GetItem(new Vector2i(Mathf.RoundToInt(mousePosition.x), Mathf.RoundToInt(mousePosition.y)));
			if (item != null)
			{
				if (ForeignItemContainers.HasContainer(item))
				{
					EpicLoot.Log("[ShardUI] Yielding the Use press over " + item.m_shared.m_name + ": another mod owns its container.");
				}
				else
				{
					ZInput.ResetButtonStatus("Use");
				}
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "UpdateContainer")]
	public static class InventoryGui_UpdateContainer_Patch
	{
		[UsedImplicitly]
		private static bool Prefix(InventoryGui __instance)
		{
			Container currentContainer = __instance.m_currentContainer;
			if (!IsOpen || (currentContainer != null && currentContainer.IsOwner()))
			{
				return true;
			}
			__instance.m_container.gameObject.SetActive(value: false);
			Inventory dragInventory = __instance.m_dragInventory;
			if (dragInventory != null && dragInventory != _slots && (Player.m_localPlayer == null || dragInventory != Player.m_localPlayer.GetInventory()))
			{
				__instance.SetupDragItem((ItemDrop.ItemData)null, (Inventory)null, 1);
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "GetSelectedGamepadElement")]
	public static class InventoryGui_GetSelectedGamepadElement_Patch
	{
		[UsedImplicitly]
		private static void Postfix(ref RectTransform __result)
		{
			if (__result == null && IsOpen && _panel.HasFocus)
			{
				__result = _panel.Grid.GetGamepadSelectedElement();
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "Hide")]
	public static class InventoryGui_Hide_Patch
	{
		[UsedImplicitly]
		private static void Prefix(InventoryGui __instance)
		{
			InventoryPromptHost.Cancel();
			if (IsOpen)
			{
				Close(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnSelectedItem")]
	public static class InventoryGui_OnSelectedItem_Patch
	{
		[UsedImplicitly]
		private static bool Prefix(InventoryGui __instance, InventoryGrid grid, ItemDrop.ItemData item, InventoryGrid.Modifier mod)
		{
			if (InventoryPromptHost.IsOpen)
			{
				return false;
			}
			if (!IsOpen || grid == null)
			{
				return true;
			}
			if (__instance.m_dragGo != null)
			{
				return true;
			}
			if (item == null)
			{
				return true;
			}
			bool flag = IsSlotGrid(grid);
			if (mod == InventoryGrid.Modifier.Move)
			{
				if (flag)
				{
					QuickRemoveFromSocket(__instance, item);
					return false;
				}
				if (grid == __instance.m_playerGrid && __instance.m_currentContainer == null)
				{
					QuickSocket(__instance, item);
					return false;
				}
				return true;
			}
			if (!flag)
			{
				return true;
			}
			SocketRemoval removalPolicy = ShardSocketManager.GetRemovalPolicy(_item, item);
			if (removalPolicy == SocketRemoval.Free)
			{
				return true;
			}
			ShowSocketMessage(ShardSocketManager.DescribeRemovalPolicy(removalPolicy));
			return false;
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnRightClickItem")]
	public static class InventoryGui_OnRightClickItem_Patch
	{
		[UsedImplicitly]
		private static bool Prefix(InventoryGui __instance, InventoryGrid grid, ItemDrop.ItemData item)
		{
			if (grid == null)
			{
				return true;
			}
			if (InventoryPromptHost.IsOpen)
			{
				return false;
			}
			if (!IsSlotGrid(grid))
			{
				return true;
			}
			switch (ShardSocketManager.GetRemovalPolicy(_item, item))
			{
			case SocketRemoval.BreakOnly:
				OpenBreakPrompt(item);
				return false;
			case SocketRemoval.Locked:
				ShowSocketMessage("$mod_epicloot_socket_permanent");
				return false;
			default:
				return true;
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGrid), "DropItem")]
	public static class InventoryGrid_DropItem_Patch
	{
		[UsedImplicitly]
		private static bool Prefix(InventoryGrid __instance, Inventory fromInventory, ItemDrop.ItemData item, ref int amount, Vector2i pos, ref bool __result)
		{
			if (!IsOpen)
			{
				return true;
			}
			if (IsSlotInventory(__instance.m_inventory))
			{
				ItemDrop.ItemData occupant = __instance.m_inventory.GetItemAt(pos.x, pos.y);
				if (occupant == item)
				{
					return true;
				}
				if (fromInventory == _slots)
				{
					Vector2i gridPos = item.m_gridPos;
					item.m_gridPos = pos;
					if (occupant != null)
					{
						occupant.m_gridPos = gridPos;
					}
					_slots.Changed(false, false);
					__result = true;
					return false;
				}
				if (occupant == null)
				{
					if (!ShardSocketManager.CanSocket(_item, item, out var reason))
					{
						ShowSocketMessage(reason);
						__result = false;
						return false;
					}
					amount = 1;
					return true;
				}
				SocketRemoval removalPolicy = ShardSocketManager.GetRemovalPolicy(_item, occupant);
				if (removalPolicy != SocketRemoval.Free)
				{
					ShowSocketMessage(ShardSocketManager.DescribeRemovalPolicy(removalPolicy));
					__result = false;
					return false;
				}
				List<ItemDrop.ItemData> coResident = _slots.GetAllItems().FindAll((ItemDrop.ItemData i) => i != occupant);
				if (!ShardSocketManager.CanCoexist(_item, item, coResident, out var reason2))
				{
					ShowSocketMessage(reason2);
					__result = false;
					return false;
				}
				__result = SwapIntoSocket(fromInventory, item, pos, occupant);
				return false;
			}
			if (IsSlotInventory(fromInventory))
			{
				ItemDrop.ItemData itemAt = __instance.m_inventory.GetItemAt(pos.x, pos.y);
				if (itemAt != null && itemAt != item)
				{
					List<ItemDrop.ItemData> coResident2 = _slots.GetAllItems().FindAll((ItemDrop.ItemData i) => i != item);
					if (!ShardSocketManager.CanCoexist(_item, itemAt, coResident2, out var reason3))
					{
						ShowSocketMessage(reason3);
						__result = false;
						return false;
					}
					if (itemAt.m_stack > 1 && itemAt.m_shared.m_name != item.m_shared.m_name)
					{
						ShowSocketMessage("$mod_epicloot_socket_singlestackonly");
						__result = false;
						return false;
					}
				}
			}
			return true;
		}
	}

	private static ItemDrop.ItemData _item;

	private static Inventory _slots;

	private static ShardSlotPanel _panel;

	private static bool _reconciling;

	public static bool IsOpen
	{
		get
		{
			if (_item != null && _slots != null && _panel != null)
			{
				return _panel.IsAlive;
			}
			return false;
		}
	}

	public static bool IsOpenFor(ItemDrop.ItemData item)
	{
		if (IsOpen && item != null)
		{
			return _item == item;
		}
		return false;
	}

	private static bool IsSlotInventory(Inventory inventory)
	{
		if (IsOpen && inventory != null)
		{
			return inventory == _slots;
		}
		return false;
	}

	private static bool IsSlotGrid(InventoryGrid grid)
	{
		if (IsOpen && grid != null)
		{
			return grid == _panel.Grid;
		}
		return false;
	}

	private static void PlaceInSocketSlot(Inventory inv, ItemDrop.ItemData item, Vector2i pos)
	{
		item.m_gridPos = pos;
		item.m_stack = 1;
		inv.GetAllItems().Add(item);
		inv.Changed(false, false);
	}

	private static Vector2i FindEmptySocketSlot()
	{
		for (int i = 0; i < _slots.GetWidth(); i++)
		{
			if (_slots.GetItemAt(i, 0) == null)
			{
				return new Vector2i(i, 0);
			}
		}
		return new Vector2i(-1, -1);
	}

	private static Inventory BuildSocketInventory(MagicItem magicItem)
	{
		int num = Mathf.Max(1, magicItem.SocketCount);
		Inventory inventory = new Inventory("Sockets", null, num, 1);
		for (int i = 0; i < magicItem.Sockets.Count && i < num; i++)
		{
			ItemDrop.ItemData itemData = ShardSocketManager.ReconstructShardItem(magicItem.Sockets[i]);
			if (itemData == null)
			{
				return null;
			}
			PlaceInSocketSlot(inventory, itemData, new Vector2i(i, 0));
		}
		return inventory;
	}

	private static void SaveSockets()
	{
		if (_reconciling || !IsOpen || !_item.IsMagic(out var magicItem))
		{
			return;
		}
		_reconciling = true;
		try
		{
			int count = magicItem.Sockets.Count;
			magicItem.Sockets.Clear();
			foreach (ItemDrop.ItemData item in from x in _slots.GetAllItems()
				orderby x.m_gridPos.x
				select x)
			{
				if (ShardSocketManager.ResolveSocketedEffect(_item, item, out var effect, out var color, out var rarity))
				{
					magicItem.Sockets.Add(new SocketedEffect(effect, ShardSocketManager.GetSourcePrefabName(item), rarity)
					{
						ShardType = color
					});
				}
			}
			ShardSocketManager.RecomputeSocketValues(_item, magicItem);
			API.WithChangeReason((magicItem.Sockets.Count < count) ? "Unsocket" : "Socket", () =>
			{
				_item.SaveMagicItem(magicItem);
			});
			if (Player.m_localPlayer != null)
			{
				EquipmentEffectCache.Reset(Player.m_localPlayer);
			}
		}
		finally
		{
			_reconciling = false;
		}
	}

	private static void Open(InventoryGui invGui, ItemDrop.ItemData item)
	{
		if (item == null || !item.IsMagic(out var magicItem) || !magicItem.HasSockets())
		{
			return;
		}
		if (IsOpen)
		{
			Close(invGui);
		}
		ShardSlotPanel shardSlotPanel = ShardSlotPanel.Get(invGui);
		if (shardSlotPanel == null)
		{
			ShowSocketMessage("$mod_epicloot_socket_unavailable");
			return;
		}
		Inventory inventory = BuildSocketInventory(magicItem);
		if (inventory == null)
		{
			ShowSocketMessage("$mod_epicloot_socket_unavailable");
			return;
		}
		inventory.m_onChanged = (Action)Delegate.Combine(inventory.m_onChanged, new Action(SaveSockets));
		_item = item;
		_slots = inventory;
		_panel = shardSlotPanel;
		shardSlotPanel.Show(Localization.instance.Localize(item.m_shared.m_name) + " - " + Localization.instance.Localize("$mod_epicloot_sockets"), magicItem.SocketCount);
		shardSlotPanel.Grid.UpdateInventory(inventory, null, invGui.m_dragItem);
		if (ZInput.IsGamepadActive())
		{
			shardSlotPanel.Grid.SetGamepadSelection(new Vector2i(0, 0));
			shardSlotPanel.Focus();
		}
	}

	public static void Close()
	{
		Close(InventoryGui.instance);
	}

	private static void Close(InventoryGui invGui)
	{
		if (!IsOpen)
		{
			_item = null;
			_slots = null;
			return;
		}
		if (Player.m_localPlayer != null)
		{
			SaveSockets();
		}
		if (invGui != null && invGui.m_dragInventory == _slots)
		{
			invGui.SetupDragItem((ItemDrop.ItemData)null, (Inventory)null, 1);
		}
		Inventory slots = _slots;
		slots.m_onChanged = (Action)Delegate.Remove(slots.m_onChanged, new Action(SaveSockets));
		_panel.Hide();
		_item = null;
		_slots = null;
	}

	private static void Toggle(InventoryGui invGui, ItemDrop.ItemData item)
	{
		if (IsOpenFor(item))
		{
			Close(invGui);
		}
		else
		{
			Open(invGui, item);
		}
	}

	internal static void ShowSocketMessage(string reason)
	{
		if (Player.m_localPlayer != null && !string.IsNullOrEmpty(reason))
		{
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, Localization.instance.Localize(reason));
		}
	}

	private static void OpenBreakPrompt(ItemDrop.ItemData item)
	{
		if (item != null && !(InventoryGui.instance == null))
		{
			string body = string.Format(Localization.instance.Localize("$mod_epicloot_socket_break_body"), Localization.instance.Localize(item.m_shared.m_name));
			if (!InventoryPromptHost.Open(SocketBreakPrompt.Create(InventoryGui.instance.transform, Localization.instance.Localize("$mod_epicloot_socket_break_title"), body), () =>
			{
				BreakSocketedItem(item);
			}))
			{
				ShowSocketMessage("$mod_epicloot_socket_mustbreak");
			}
		}
	}

	private static void BreakSocketedItem(ItemDrop.ItemData item)
	{
		if (item != null && IsOpen && _slots.ContainsItem(item))
		{
			_slots.RemoveItem(item);
		}
	}

	private static void QuickSocket(InventoryGui invGui, ItemDrop.ItemData item)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return;
		}
		if (!ShardSocketManager.CanSocket(_item, item, out var reason))
		{
			ShowSocketMessage(reason);
			return;
		}
		Vector2i vector2i = FindEmptySocketSlot();
		if (vector2i.x < 0)
		{
			ShowSocketMessage("$mod_epicloot_socket_nofreeslot");
			return;
		}
		_slots.MoveItemToThis(localPlayer.GetInventory(), item, 1, vector2i.x, vector2i.y);
		invGui.m_moveItemEffects.Create(invGui.transform.position, Quaternion.identity);
	}

	private static void QuickRemoveFromSocket(InventoryGui invGui, ItemDrop.ItemData item)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return;
		}
		SocketRemoval removalPolicy = ShardSocketManager.GetRemovalPolicy(_item, item);
		if (removalPolicy != SocketRemoval.Free)
		{
			ShowSocketMessage(ShardSocketManager.DescribeRemovalPolicy(removalPolicy));
			return;
		}
		Inventory inventory = localPlayer.GetInventory();
		if (!inventory.CanAddItem(item))
		{
			ShowSocketMessage("$inventory_full");
			return;
		}
		inventory.MoveItemToThis(_slots, item);
		invGui.m_moveItemEffects.Create(invGui.transform.position, Quaternion.identity);
	}

	private static bool SwapIntoSocket(Inventory source, ItemDrop.ItemData input, Vector2i pos, ItemDrop.ItemData occupant)
	{
		_slots.RemoveItem(occupant);
		if (!source.AddItem(occupant))
		{
			PlaceInSocketSlot(_slots, occupant, pos);
			ShowSocketMessage("$inventory_full");
			return false;
		}
		_slots.MoveItemToThis(source, input, 1, pos.x, pos.y);
		return true;
	}
}
