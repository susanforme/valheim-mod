// Adapted from Goldenrevolver’s Quick Stack Store Sort Trash Restock 1.4.16 (Copyright © Goldenrevolver 2022).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using HarmonyLib;
using AllInOne;

namespace AllInOne.Storage;

[HarmonyPatch(typeof(Player))]
internal static class PlayerPatch
{
	[HarmonyPatch("Start")]
	[HarmonyPostfix]
	internal static void StartPatch(Player __instance)
	{
		if (__instance == Player.m_localPlayer)
		{
			StorageSettings.ResetAllFavoritingData_SettingChanged(null, null);
		}
	}
}

// Character-specific favorites are UI preferences. Avoid deserializing legacy BinaryFormatter files.
public class UserConfig
{
	private static Player owner;
	private static UserConfig current;
	private readonly HashSet<Vector2i> favoritedSlots = new();
	private readonly HashSet<string> favoritedItems = new();
	private readonly HashSet<string> trashFlaggedItems = new();

	internal static void Clear()
	{
		owner = null;
		current = null;
	}

	public static UserConfig GetPlayerConfig(long playerID)
	{
		var player = Player.m_localPlayer;
		if (!player || player.GetPlayerID() != playerID) return new UserConfig();
		if (owner != player || current == null)
		{
			owner = player;
			current = new UserConfig();
			if (player.m_customData.TryGetValue(SaveKeys.StackPreferences, out var data))
				current.Load(data);
			else if (playerID != 0)
				current.TryImport(playerID);
		}
		return current;
	}

	private void TryImport(long playerID)
	{
		var file = Path.Combine(Paths.ConfigPath, $"QuickStackStore_player_{playerID}.dat");
		if (!File.Exists(file)) return;
		try
		{
			using var input = File.OpenRead(file);
			if (input.Length == 0) return;
			Load(LegacyFavorites.Read(input));
			Save();
		}
		catch (Exception error) when (error is IOException || error is InvalidDataException ||
			error is ArgumentException || error is UnauthorizedAccessException || error is FormatException)
		{
			Helper.LogO($"Could not import old favorites. Original file unchanged. {error.Message}");
		}
	}

	internal void ResetAllFavoriting()
	{
		favoritedSlots.Clear();
		favoritedItems.Clear();
		trashFlaggedItems.Clear();
		Save();
	}

	private void Save()
	{
		if (current != this || !owner) return;
		var lines = favoritedSlots.Select(p => $"S{p.x},{p.y}")
			.Concat(favoritedItems.Select(name => "F" + Uri.EscapeDataString(name)))
			.Concat(trashFlaggedItems.Select(name => "T" + Uri.EscapeDataString(name)));
		owner.m_customData[SaveKeys.StackPreferences] = string.Join("\n", lines);
	}

	private void Load(string data)
	{
		foreach (string line in (data ?? "").Split('\n'))
		{
			if (line.Length <= 1) continue;
			string value = line.Substring(1);
			switch (line[0])
			{
			case 'F': favoritedItems.Add(Uri.UnescapeDataString(value)); break;
			case 'T': trashFlaggedItems.Add(Uri.UnescapeDataString(value)); break;
			case 'S':
				var pair = value.Split(',');
				if (pair.Length == 2 && int.TryParse(pair[0], out var x) && int.TryParse(pair[1], out var y))
					favoritedSlots.Add(new Vector2i(x, y));
				break;
			}
		}
	}
	public void ToggleSlotFavoriting(Vector2i position)
	{
		favoritedSlots.XAdd(position);
		Save();
	}

	public bool ToggleItemNameFavoriting(ItemDrop.ItemData.SharedData item)
	{
		if (trashFlaggedItems.Contains(item.m_name))
		{
			return false;
		}
		favoritedItems.XAdd(item.m_name);
		Save();
		return true;
	}

	public bool ToggleItemNameTrashFlagging(ItemDrop.ItemData.SharedData item)
	{
		if (favoritedItems.Contains(item.m_name))
		{
			return false;
		}
		trashFlaggedItems.XAdd(item.m_name);
		Save();
		return true;
	}

	internal bool HasFavoriteSlots => favoritedSlots.Count > 0 || SlotLock.AnyLocked;
	internal bool HasItemMarks => favoritedItems.Count > 0 || trashFlaggedItems.Count > 0 ||
		StorageSettings.TrashConfig.AlwaysConsiderTrophiesTrashFlagged.Value;

	public bool IsSlotFavorited(Vector2i position)
	{
		return SlotLock.IsLocked(position) || favoritedSlots.Contains(position);
	}

	public bool IsItemNameFavorited(ItemDrop.ItemData.SharedData item)
	{
		return favoritedItems.Contains(item.m_name);
	}

	public bool IsItemNameLiterallyTrashFlagged(ItemDrop.ItemData.SharedData item)
	{
		return trashFlaggedItems.Contains(item.m_name);
	}

	public bool IsItemNameConsideredTrashFlagged(ItemDrop.ItemData.SharedData item)
	{
		if (CompatibilitySupport.DisallowAllTrashCanFeatures())
		{
			return false;
		}
		if (IsItemNameLiterallyTrashFlagged(item))
		{
			return true;
		}
		if (!StorageSettings.TrashConfig.AlwaysConsiderTrophiesTrashFlagged.Value)
		{
			return false;
		}
		return item.m_itemType == ItemDrop.ItemData.ItemType.Trophy && !IsItemNameFavorited(item);
	}

	public bool IsItemNameOrSlotFavorited(ItemDrop.ItemData item)
	{
		return IsItemNameFavorited(item.m_shared) || IsSlotFavorited(item.m_gridPos);
	}
}

public static class CollectionExtension
{
	public static bool XAdd<T>(this HashSet<T> instance, T item)
	{
		if (instance.Contains(item))
		{
			instance.Remove(item);
			return false;
		}
		instance.Add(item);
		return true;
	}
}
