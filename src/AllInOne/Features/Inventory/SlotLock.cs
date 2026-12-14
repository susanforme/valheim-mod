// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne;

internal static class SlotLock
{
	private const string OverlayName = "AllInOne.SlotLock";

	private static readonly Color LockColor = new Color(0.95f, 0.35f, 0.3f, 0.32f);

	private static readonly HashSet<Vector2i> Locked = new HashSet<Vector2i>();

	private static Player _loadedFor;

	private static AccessTools.FieldRef<InventoryGrid, List<InventoryElement>> _elements = AccessTools.FieldRefAccess<InventoryGrid, List<InventoryElement>>("m_elements");

	internal static bool Enabled
	{
		get
		{
			if (AllInOnePlugin.SlotLockEnabled != null)
			{
				return AllInOnePlugin.SlotLockEnabled.Value;
			}
			return false;
		}
	}

	internal static bool AnyLocked
	{
		get
		{
			if (!Enabled)
			{
				return false;
			}
			Load();
			return Locked.Count > 0;
		}
	}

	internal static bool IsLocked(Vector2i pos)
	{
		if (!Enabled)
		{
			return false;
		}
		Load();
		return Locked.Contains(pos);
	}

	internal static bool IsLocked(Inventory inv, ItemDrop.ItemData item)
	{
		if (!Enabled || item == null || inv == null)
		{
			return false;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || inv != localPlayer.GetInventory())
		{
			return false;
		}
		return IsLocked(item.m_gridPos);
	}

	private static void Load()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == _loadedFor)
		{
			return;
		}
		_loadedFor = localPlayer;
		Locked.Clear();
		if (localPlayer == null) return;
		if (!localPlayer.m_customData.TryGetValue(SaveKeys.LockedSlots, out var value) &&
			!localPlayer.m_customData.TryGetValue(SaveKeys.LegacyStorageLocks, out value)) return;
		if (string.IsNullOrEmpty(value)) return;
		string[] array = value.Split(new char[1] { ';' });
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split(new char[1] { ',' });
			if (array2.Length == 2 && int.TryParse(array2[0], out var result) && int.TryParse(array2[1], out var result2))
			{
				Locked.Add(new Vector2i(result, result2));
			}
		}
	}

	private static void Save()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return;
		}
		List<string> list = new List<string>();
		foreach (Vector2i item in Locked)
		{
			int x = item.x;
			string text = x.ToString();
			x = item.y;
			list.Add(text + "," + x);
		}
		// Leave an explicit empty override to avoid restoring old locks after the last unlock.
		if (list.Count == 0 && !localPlayer.m_customData.ContainsKey(SaveKeys.LegacyStorageLocks))
		{
			localPlayer.m_customData.Remove(SaveKeys.LockedSlots);
		}
		else
		{
			localPlayer.m_customData[SaveKeys.LockedSlots] = string.Join(";", list.ToArray());
		}
	}

	internal static void HandleInput()
	{
		if (!Enabled || AllInOnePlugin.SlotLockKey == null || !InventoryGui.IsVisible() || GameplayWindows.AnyOpen)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || !AllInOnePlugin.SlotLockKey.Value.IsDown())
		{
			return;
		}
		InventoryGui instance = InventoryGui.instance;
		Vector2i? vector2i = GridHover.Cell((instance != null) ? instance.m_playerGrid : null);
		if (vector2i.HasValue) Toggle(vector2i.Value);
	}

	internal static void Toggle(Vector2i slot)
	{
		var player = Player.m_localPlayer;
		if (!Settings.Ready || !Enabled || !player) return;
		Load();
		bool locked = !Locked.Remove(slot);
		if (locked) Locked.Add(slot);
		Save();
		player.Message(MessageHud.MessageType.Center, locked ? Loc.T("slot_locked") : Loc.T("slot_unlocked"));
	}

	internal static void Paint(InventoryGrid grid)
	{
		Player localPlayer = Player.m_localPlayer;
		if (grid == null || localPlayer == null)
		{
			return;
		}
		Inventory inventory = grid.GetInventory();
		if (inventory == null || inventory != localPlayer.GetInventory())
		{
			return;
		}
		List<InventoryElement> list = _elements(grid);
		if (list == null)
		{
			return;
		}
		bool enabled = Enabled;
		if (enabled)
		{
			Load();
		}
		foreach (InventoryElement item in list)
		{
			if (!(item == null))
			{
				Image image = Overlay(item, enabled);
				if (!(image == null) && (image.enabled = enabled && Locked.Contains(item.Position)))
				{
					image.color = LockColor;
				}
			}
		}
	}

	private static Image Overlay(InventoryElement element, bool create)
	{
		RectTransform elementRectTransform = element.GetElementRectTransform();
		if (elementRectTransform == null)
		{
			return null;
		}
		Transform transform = elementRectTransform.Find(OverlayName);
		if (transform != null)
		{
			return transform.GetComponent<Image>();
		}
		if (!create)
		{
			return null;
		}
		GameObject gameObject = new GameObject(OverlayName, typeof(RectTransform), typeof(Image));
		RectTransform component = gameObject.GetComponent<RectTransform>();
		component.SetParent(elementRectTransform, worldPositionStays: false);
		component.anchorMin = Vector2.zero;
		component.anchorMax = Vector2.one;
		component.offsetMin = Vector2.zero;
		component.offsetMax = Vector2.zero;
		component.SetAsFirstSibling();
		Image component2 = gameObject.GetComponent<Image>();
		component2.raycastTarget = false;
		return component2;
	}
}

[HarmonyPatch(typeof(InventoryGrid), "UpdateGui")]
internal static class Patch_InventoryGrid_UpdateGui_Lock
{
	private static void Postfix(InventoryGrid __instance)
	{
		SlotLock.Paint(__instance);
	}
}

[HarmonyPatch(typeof(Inventory), "StackAll")]
internal static class Patch_Inventory_StackAll_Lock
{
	private static bool Prefix(Inventory __instance, Inventory fromInventory, bool message, ref int __result)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || fromInventory == null || fromInventory != localPlayer.GetInventory())
		{
			return true;
		}
		if (!SlotLock.AnyLocked)
		{
			return true;
		}
		List<ItemDrop.ItemData> list = new List<ItemDrop.ItemData>(fromInventory.GetAllItems());
		int num = __instance.CountItems(null);
		foreach (ItemDrop.ItemData item in list)
		{
			if (!SlotLock.IsLocked(item.m_gridPos) && __instance.ContainsItemByName(item.m_shared.m_name) && !localPlayer.IsItemEquiped(item) && __instance.AddItem(item))
			{
				fromInventory.RemoveItem(item);
			}
		}
		int num2 = __instance.CountItems(null) - num;
		if (message)
		{
			localPlayer.Message(MessageHud.MessageType.Center, (num2 > 0) ? ("$msg_stackall " + num2) : "$msg_stackall_none");
		}
		InvUtil.Changed(__instance);
		InvUtil.Changed(fromInventory);
		Game.instance.IncrementPlayerStat(PlayerStatType.PlaceStacks);
		__result = num2;
		return false;
	}
}
