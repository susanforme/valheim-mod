using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.InventoryFeatures;

public static class SlotsProgression
{
	[HarmonyPatch(typeof(Player), "AddKnownItem")]
	private static class Player_AddKnownItem_UpdateKnownItemTypes
	{
		private static void Prefix(Player __instance, ref int __state)
		{
			__state = __instance.m_knownMaterial.Count;
		}

		private static void Postfix(Player __instance, ItemDrop.ItemData item, int __state)
		{
			if (__state != __instance.m_knownMaterial.Count)
			{
				itemTypes.Add(item.m_shared.m_itemType);
				if (SlotSettings.slotsProgressionEnabled.Value || IsRowProgressionActive() || LightenedSlots.IsEnabled)
				{
					SlotSettings.instance.StartSlotsUpdateNextFrame();
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "OnSpawned")]
	private static class Player_OnSpawned_UpdateKnownItemTypes
	{
		private static void Prefix(Player __instance)
		{
			if (__instance == Player.m_localPlayer)
			{
				UpdateItemTypes();
			}
		}
	}

	[HarmonyPatch]
	public static class Player_ClearKnownItemTypes
	{
		private static IEnumerable<MethodBase> TargetMethods()
		{
			yield return AccessTools.Method(typeof(Player), "OnDestroy");
			yield return AccessTools.Method(typeof(Player), "ResetCharacter");
			yield return AccessTools.Method(typeof(Player), "ResetCharacterKnownItems");
			yield return AccessTools.Method(typeof(Player), "Load");
		}

		private static void Prefix(Player __instance)
		{
			if (__instance == Player.m_localPlayer)
			{
				itemTypes.Clear();
			}
		}
	}

	[HarmonyPatch]
	public static class Patch_UpdateAvailableRows
	{
		private static IEnumerable<MethodBase> TargetMethods()
		{
			yield return AccessTools.Method(typeof(Player), "ResetCharacter");
			yield return AccessTools.Method(typeof(Player), "ResetCharacterKnownItems");
			yield return AccessTools.Method(typeof(Player), "AddUniqueKey");
			yield return AccessTools.Method(typeof(Player), "RemoveUniqueKey");
			yield return AccessTools.Method(typeof(ZoneSystem), "RPC_GlobalKeys");
		}

		private static void Postfix()
		{
			if (SlotSettings.slotsProgressionEnabled.Value || IsRowProgressionActive() || LightenedSlots.IsEnabled)
			{
				SlotSettings.instance.StartSlotsUpdateNextFrame();
			}
		}
	}

	[HarmonyPatch(typeof(Player), "Load")]
	private static class Player_Load_UpdateSlotsGridPositions
	{
		private static void Postfix(Player __instance)
		{
			Player loadedPlayer = Slots.loadedPlayer;
			Slots.loadedPlayer = __instance;
			try
			{
				using (PlayerInventoryOperations.Batch(__instance.GetInventory()))
				{
					Slots.UpdateSlotsGridPosition(moveResidents: false);
					PlayerInventoryOperations.ReconcileLoadedTopology();
				}
			}
			finally
			{
				Slots.loadedPlayer = loadedPlayer;
			}
		}
	}

	[HarmonyPatch(typeof(Player), "SetLocalPlayer")]
	private static class Player_SetLocalPlayer_ClearPlayerKeyAndKnownMaterialsCache
	{
		private static void Prefix()
		{
			m_knownMaterialCache.Clear();
			m_uniquesCache.Clear();
		}
	}

	[HarmonyPatch(typeof(FejdStartup), "SetupCharacterPreview")]
	private static class FejdStartup_SetupCharacterPreview_CacheLastPlayer
	{
		private static void Postfix()
		{
			m_knownMaterialCache.Clear();
			m_uniquesCache.Clear();
			if (Slots.CurrentPlayer != null)
			{
				Slots.CurrentPlayer.m_knownMaterial.Do(delegate(string mat)
				{
					m_knownMaterialCache.Add(mat);
				});
				Slots.CurrentPlayer.m_uniques.Do(delegate(string mat)
				{
					m_uniquesCache.Add(mat);
				});
			}
		}
	}

	private static readonly HashSet<ItemDrop.ItemData.ItemType> itemTypes = new HashSet<ItemDrop.ItemData.ItemType>();

	private static readonly Dictionary<string, string[]> keysCache = new Dictionary<string, string[]>();

	public static readonly HashSet<string> m_knownMaterialCache = new HashSet<string>();

	public static readonly HashSet<string> m_uniquesCache = new HashSet<string>();

	internal static void ResetSession()
	{
		itemTypes.Clear();
		keysCache.Clear();
		m_knownMaterialCache.Clear();
		m_uniquesCache.Clear();
	}

	private static string[] GetKeys(string configValue)
	{
		configValue = configValue.Trim();
		if (keysCache.TryGetValue(configValue, out var value))
		{
			return value;
		}
		return keysCache[configValue] = (from s in configValue.Split(',')
			select s.Trim() into s
			where !s.IsNullOrWhiteSpace()
			select s).ToArray();
	}

	public static bool IsAnyGlobalKeyActive(string requiredKeys)
	{
		if (!SlotSettings.slotsProgressionEnabled.Value || !Slots.CurrentPlayer || Slots.CurrentPlayer.m_isLoading || string.IsNullOrEmpty(requiredKeys))
		{
			return true;
		}
		string[] keys = GetKeys(requiredKeys);
		if (keys.Length == 0)
		{
			return true;
		}
		if ((bool)ZoneSystem.instance)
		{
			for (int i = 0; i < keys.Length; i++)
			{
				if (ZoneSystem.instance.GetGlobalKey(keys[i]))
				{
					return true;
				}
			}
		}
		for (int j = 0; j < keys.Length; j++)
		{
			if (Slots.CurrentPlayer.HaveUniqueKey(keys[j]))
			{
				return true;
			}
		}
		return false;
	}

	public static bool IsItemTypeKnown(ItemDrop.ItemData.ItemType itemType)
	{
		if (!SlotSettings.slotsProgressionEnabled.Value || !Slots.CurrentPlayer || Slots.CurrentPlayer.m_isLoading || itemTypes.Count == 0)
		{
			return true;
		}
		return itemTypes.Contains(itemType);
	}

	public static bool IsAnyMaterialDiscovered(string itemNames)
	{
		if (!SlotSettings.slotsProgressionEnabled.Value || !Slots.CurrentPlayer || Slots.CurrentPlayer.m_isLoading || string.IsNullOrEmpty(itemNames))
		{
			return true;
		}
		string[] keys = GetKeys(itemNames);
		if (keys.Length == 0)
		{
			return true;
		}
		for (int i = 0; i < keys.Length; i++)
		{
			if (Slots.CurrentPlayer.IsMaterialKnown(keys[i].GetItemName()))
			{
				return true;
			}
		}
		return false;
	}

	public static bool IsAmmoSlotKnown()
	{
		return !SlotSettings.ammoSlotsAvailableAfterDiscovery.Value || IsItemTypeKnown(ItemDrop.ItemData.ItemType.Ammo);
	}

	public static bool IsFoodSlotKnown()
	{
		return !SlotSettings.foodSlotsAvailableAfterDiscovery.Value || IsItemTypeKnown(ItemDrop.ItemData.ItemType.Consumable);
	}

	public static bool IsUtilitySlotKnown()
	{
		return !SlotSettings.utilitySlotAvailableAfterDiscovery.Value || IsItemTypeKnown(ItemDrop.ItemData.ItemType.Utility);
	}

	public static bool IsHelmetSlotKnown()
	{
		return !SlotSettings.equipmentSlotsAvailableAfterDiscovery.Value || IsItemTypeKnown(ItemDrop.ItemData.ItemType.Helmet);
	}

	public static bool IsChestSlotKnown()
	{
		return !SlotSettings.equipmentSlotsAvailableAfterDiscovery.Value || IsItemTypeKnown(ItemDrop.ItemData.ItemType.Chest);
	}

	public static bool IsLegsSlotKnown()
	{
		return !SlotSettings.equipmentSlotsAvailableAfterDiscovery.Value || IsItemTypeKnown(ItemDrop.ItemData.ItemType.Legs);
	}

	public static bool IsShoulderSlotKnown()
	{
		return !SlotSettings.equipmentSlotsAvailableAfterDiscovery.Value || IsItemTypeKnown(ItemDrop.ItemData.ItemType.Shoulder);
	}

	public static bool IsTrinketSlotKnown()
	{
		return !SlotSettings.equipmentSlotsAvailableAfterDiscovery.Value || IsItemTypeKnown(ItemDrop.ItemData.ItemType.Trinket);
	}

	private static void UpdateItemTypes()
	{
		itemTypes.Clear();
		if (!ObjectDB.instance || !Player.m_localPlayer)
		{
			return;
		}
		foreach (GameObject item in ObjectDB.instance.m_items)
		{
			if (item == null)
			{
				continue;
			}
			ItemDrop component = item.GetComponent<ItemDrop>();
			if ((object)component == null)
			{
				continue;
			}
			ItemDrop.ItemData itemData = component.m_itemData;
			if (itemData != null)
			{
				ItemDrop.ItemData.SharedData shared = itemData.m_shared;
				if (shared != null && Player.m_localPlayer.m_knownMaterial.Contains(shared.m_name))
				{
					itemTypes.Add(shared.m_itemType);
				}
			}
		}
	}

	internal static bool IsQuickSlotKnown(int index)
	{
		return IsSlotActive(QuickSlotGlobalKey(index), QuickSlotItemDiscovered(index));
	}

	private static string QuickSlotGlobalKey(int index)
	{
		string result = index switch
		{
			0 => SlotSettings.quickSlotGlobalKey1.Value,
			1 => SlotSettings.quickSlotGlobalKey2.Value,
			2 => SlotSettings.quickSlotGlobalKey3.Value,
			3 => SlotSettings.quickSlotGlobalKey4.Value,
			4 => SlotSettings.quickSlotGlobalKey5.Value,
			5 => SlotSettings.quickSlotGlobalKey6.Value,
			_ => "",
		};
		return result;
	}

	private static string QuickSlotItemDiscovered(int index)
	{
		string result = index switch
		{
			0 => SlotSettings.quickSlotItemDiscovered1.Value,
			1 => SlotSettings.quickSlotItemDiscovered2.Value,
			2 => SlotSettings.quickSlotItemDiscovered3.Value,
			3 => SlotSettings.quickSlotItemDiscovered4.Value,
			4 => SlotSettings.quickSlotItemDiscovered5.Value,
			5 => SlotSettings.quickSlotItemDiscovered6.Value,
			_ => "",
		};
		return result;
	}

	internal static bool IsExtraUtilitySlotKnown(int index)
	{
		return IsSlotActive(UtilitySlotGlobalKey(index), UtilitySlotItemDiscovered(index));
	}

	internal static string UtilitySlotGlobalKey(int index)
	{
		string result = index switch
		{
			0 => SlotSettings.utilitySlotGlobalKey1.Value,
			1 => SlotSettings.utilitySlotGlobalKey2.Value,
			2 => SlotSettings.utilitySlotGlobalKey3.Value,
			3 => SlotSettings.utilitySlotGlobalKey4.Value,
			_ => "",
		};
		return result;
	}

	internal static string UtilitySlotItemDiscovered(int index)
	{
		string result = index switch
		{
			0 => SlotSettings.utilitySlotItemDiscovered1.Value,
			1 => SlotSettings.utilitySlotItemDiscovered2.Value,
			2 => SlotSettings.utilitySlotItemDiscovered3.Value,
			3 => SlotSettings.utilitySlotItemDiscovered4.Value,
			_ => "",
		};
		return result;
	}

	public static bool IsSlotActive(string globalKey, string itemDiscovered)
	{
		bool flag = !globalKey.IsNullOrWhiteSpace();
		bool flag2 = !itemDiscovered.IsNullOrWhiteSpace();
		if (!flag && !flag2)
		{
			return true;
		}
		if (flag && flag2)
		{
			return IsAnyGlobalKeyActive(globalKey) || IsAnyMaterialDiscovered(itemDiscovered);
		}
		return flag ? IsAnyGlobalKeyActive(globalKey) : IsAnyMaterialDiscovered(itemDiscovered);
	}

	public static bool IsAnyPlayerKeyActiveCached(string requiredKeys)
	{
		if (string.IsNullOrEmpty(requiredKeys))
		{
			return true;
		}
		string[] keys = GetKeys(requiredKeys);
		if (keys.Length == 0)
		{
			return true;
		}
		if ((bool)Slots.CurrentPlayer && !Slots.CurrentPlayer.m_isLoading)
		{
			for (int i = 0; i < keys.Length; i++)
			{
				if (Slots.CurrentPlayer.HaveUniqueKey(keys[i]))
				{
					return true;
				}
			}
		}
		else
		{
			for (int j = 0; j < keys.Length; j++)
			{
				if (m_uniquesCache.Contains(keys[j]))
				{
					return true;
				}
			}
		}
		return false;
	}

	public static bool IsAnyItemDiscoveredCached(string itemNames)
	{
		if (string.IsNullOrEmpty(itemNames))
		{
			return true;
		}
		string[] keys = GetKeys(itemNames);
		if (keys.Length == 0)
		{
			return true;
		}
		if ((bool)Slots.CurrentPlayer && !Slots.CurrentPlayer.m_isLoading)
		{
			for (int i = 0; i < keys.Length; i++)
			{
				if (Slots.CurrentPlayer.IsMaterialKnown(keys[i].GetItemName()))
				{
					return true;
				}
			}
		}
		else
		{
			for (int j = 0; j < keys.Length; j++)
			{
				if (m_knownMaterialCache.Contains(keys[j].GetItemName()))
				{
					return true;
				}
			}
		}
		return false;
	}

	internal static bool IsRowProgressionActive()
	{
		return SlotSettings.rowsProgressionEnabled.Value && (((bool)Slots.CurrentPlayer && !Slots.CurrentPlayer.m_isLoading) || m_knownMaterialCache.Count + m_uniquesCache.Count > 0);
	}

	internal static bool IsExtraRowKnown(int index)
	{
		if (!IsRowProgressionActive())
		{
			return true;
		}
		return IsPlayerKeyItemConditionMet(ExtraRowPlayerKey(index), ExtraRowItemDiscovered(index).GetItemName());
	}

	internal static bool IsPlayerKeyItemConditionMet(string playerKey, string itemDiscovered)
	{
		bool flag = !playerKey.IsNullOrWhiteSpace();
		bool flag2 = !itemDiscovered.IsNullOrWhiteSpace();
		if (!flag && !flag2)
		{
			return true;
		}
		if (flag && flag2)
		{
			return IsAnyPlayerKeyActiveCached(playerKey) || IsAnyItemDiscoveredCached(itemDiscovered);
		}
		return flag ? IsAnyPlayerKeyActiveCached(playerKey) : IsAnyItemDiscoveredCached(itemDiscovered);
	}

	private static string ExtraRowPlayerKey(int index)
	{
		string result = index switch
		{
			-3 => SlotSettings.extraRowPlayerKeyMinus2.Value,
			-2 => SlotSettings.extraRowPlayerKeyMinus1.Value,
			-1 => SlotSettings.extraRowPlayerKeyVanilla.Value,
			0 => SlotSettings.extraRowPlayerKey1.Value,
			1 => SlotSettings.extraRowPlayerKey2.Value,
			2 => SlotSettings.extraRowPlayerKey3.Value,
			3 => SlotSettings.extraRowPlayerKey4.Value,
			4 => SlotSettings.extraRowPlayerKey5.Value,
			_ => "",
		};
		return result;
	}

	private static string ExtraRowItemDiscovered(int index)
	{
		string result = index switch
		{
			-3 => SlotSettings.extraRowItemDiscoveredMinus2.Value,
			-2 => SlotSettings.extraRowItemDiscoveredMinus1.Value,
			-1 => SlotSettings.extraRowItemDiscoveredVanilla.Value,
			0 => SlotSettings.extraRowItemDiscovered1.Value,
			1 => SlotSettings.extraRowItemDiscovered2.Value,
			2 => SlotSettings.extraRowItemDiscovered3.Value,
			3 => SlotSettings.extraRowItemDiscovered4.Value,
			4 => SlotSettings.extraRowItemDiscovered5.Value,
			_ => "",
		};
		return result;
	}
}
