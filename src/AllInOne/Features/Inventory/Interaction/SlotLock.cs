// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne;

internal static class SlotLock
{
	private static readonly HashSet<Vector2i> Locked = new HashSet<Vector2i>();

	private static Player _loadedFor;

	internal static void Reset()
	{
		_loadedFor = null;
		Locked.Clear();
	}

	internal static bool Enabled
	{
		get
		{
			if (Settings.Ready && AllInOnePlugin.SlotLockEnabled != null)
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
}
