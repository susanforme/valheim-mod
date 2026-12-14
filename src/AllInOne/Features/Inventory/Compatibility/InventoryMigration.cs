using SlotSettings = ExtraSlots.ExtraSlots;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

internal static class InventoryMigration
{
	private sealed class DeferredPayloadSnapshot
	{
		internal Player Player;

		internal bool HadPayload;

		internal string Payload;
	}

	private sealed class RecoverySourceState
	{
		internal DeferredPayloadSnapshot Deferred;

		internal readonly Dictionary<string, (bool Exists, string Value)> CustomData = new Dictionary<string, (bool, string)>(StringComparer.Ordinal);

		internal readonly Dictionary<string, (bool Exists, string Value)> KnownTexts = new Dictionary<string, (bool, string)>(StringComparer.Ordinal);

		internal bool RolledBack;
	}

	private sealed class AvailableRepresentation
	{
		internal string Key;

		internal ItemDrop.ItemData PlayerItem;

		internal string DeferredPreferredSlotId;
	}

	private readonly struct DeferredRepresentation
	{
		internal readonly string Key;

		internal readonly string PreferredSlotId;

		internal DeferredRepresentation(string key, string preferredSlotId)
		{
			Key = key;
			PreferredSlotId = preferredSlotId;
		}
	}

	internal sealed class RecoveryMatcher
	{
		private readonly List<AvailableRepresentation> available;

		internal RecoveryMatcher(Player player)
		{
			List<AvailableRepresentation> list = new List<AvailableRepresentation>();
			IEnumerable<ItemDrop.ItemData> enumerable = player.GetInventory()?.m_inventory ?? new List<ItemDrop.ItemData>();
			foreach (ItemDrop.ItemData item in enumerable)
			{
				string migrationKey = DeferredInventory.GetMigrationKey(item);
				if (!string.IsNullOrEmpty(migrationKey))
				{
					list.Add(new AvailableRepresentation
					{
						Key = migrationKey,
						PlayerItem = item
					});
				}
			}
			foreach (DeferredRepresentation materializedDeferredRepresentation in GetMaterializedDeferredRepresentations(player))
			{
				if (!string.IsNullOrEmpty(materializedDeferredRepresentation.Key))
				{
					list.Add(new AvailableRepresentation
					{
						Key = materializedDeferredRepresentation.Key,
						DeferredPreferredSlotId = materializedDeferredRepresentation.PreferredSlotId
					});
				}
			}
			available = list;
		}

		internal int Find(ItemDrop.ItemData item, Func<ItemDrop.ItemData, ItemDrop.ItemData, string, bool> matchesSource = null)
		{
			string key = DeferredInventory.GetMigrationKey(item);
			string storedKey = DeferredInventory.GetMigrationKey(InventorySerialization.GetSavedRepresentation(item));
			return available.FindIndex((AvailableRepresentation candidate) => (string.Equals(candidate.Key, key, StringComparison.Ordinal) || string.Equals(candidate.Key, storedKey, StringComparison.Ordinal)) && (matchesSource == null || matchesSource(item, candidate.PlayerItem, candidate.DeferredPreferredSlotId)));
		}

		internal void Consume(int index)
		{
			available.RemoveAt(index);
		}
	}

	[HarmonyPatch]
	private static class ComfyQuickSlots_RecoveryTransaction
	{
		private const string SnapshotKey = AllInOne.SaveKeys.LegacyComfyQuickSlotsInventory;

		private static MethodBase TargetMethod()
		{
			return AccessTools.Method(typeof(ComfyQuickSlotsCompat), "ImportSnapshot");
		}

		private static void Prefix(Player player, out RecoverySourceState __state)
		{
			__state = CaptureRecoverySource(player, new string[1] { AllInOne.SaveKeys.LegacyComfyQuickSlotsInventory }, new string[1] { AllInOne.SaveKeys.LegacyComfyQuickSlotsInventory });
		}

		private static void Postfix(Player player, RecoverySourceState __state)
		{
			if (HasNonEmptyValue(player?.m_customData, AllInOne.SaveKeys.LegacyComfyQuickSlotsInventory) || HasNonEmptyValue(player?.m_knownTexts, AllInOne.SaveKeys.LegacyComfyQuickSlotsInventory))
			{
				RollbackRecoverySource(__state, "ComfyQuickSlots snapshot");
			}
		}

		private static void Finalizer(Exception __exception, RecoverySourceState __state)
		{
			if (__exception != null)
			{
				RollbackRecoverySource(__state, "ComfyQuickSlots snapshot");
			}
		}
	}

	[HarmonyPatch]
	private static class InventorySlots_RecoveryTransaction
	{
		private const string BackupKey = AllInOne.SaveKeys.LegacyInventorySlotsBackup;

		private const string MigrationKey = AllInOne.SaveKeys.ExtraSlotsMigrationInventorySlotsBackup;

		private static MethodBase TargetMethod()
		{
			return AccessTools.Method(typeof(InventorySlotsCompat), "ImportBackup");
		}

		private static void Prefix(Player player, out RecoverySourceState __state)
		{
			__state = CaptureRecoverySource(player, new string[2] { AllInOne.SaveKeys.LegacyInventorySlotsBackup, AllInOne.SaveKeys.ExtraSlotsMigrationInventorySlotsBackup });
		}

		private static void Postfix(Player player, RecoverySourceState __state)
		{
			if (!HasMatchingFingerprint(player, AllInOne.SaveKeys.LegacyInventorySlotsBackup, AllInOne.SaveKeys.ExtraSlotsMigrationInventorySlotsBackup))
			{
				RollbackRecoverySource(__state, "InventorySlots backup");
			}
		}

		private static void Finalizer(Exception __exception, RecoverySourceState __state)
		{
			if (__exception != null)
			{
				RollbackRecoverySource(__state, "InventorySlots backup");
			}
		}
	}

	[HarmonyPatch]
	private static class EquipmentAndQuickSlotsBackup_RecoveryTransaction
	{
		private const string BackupKey = AllInOne.SaveKeys.LegacyEaQsBackup;

		private const string MigrationKey = AllInOne.SaveKeys.ExtraSlotsMigrationEaQSBackup;

		private static MethodBase TargetMethod()
		{
			return AccessTools.Method(typeof(EquipmentAndQuickSlotsCompat), "ImportCurrentBackup");
		}

		private static void Prefix(Player player, out RecoverySourceState __state)
		{
			__state = CaptureRecoverySource(player, new string[2] { AllInOne.SaveKeys.LegacyEaQsBackup, AllInOne.SaveKeys.ExtraSlotsMigrationEaQSBackup });
		}

		private static void Postfix(Player player, RecoverySourceState __state)
		{
			if (!HasMatchingFingerprint(player, AllInOne.SaveKeys.LegacyEaQsBackup, AllInOne.SaveKeys.ExtraSlotsMigrationEaQSBackup))
			{
				RollbackRecoverySource(__state, "EaQS 3.x backup");
			}
		}

		private static void Finalizer(Exception __exception, RecoverySourceState __state)
		{
			if (__exception != null)
			{
				RollbackRecoverySource(__state, "EaQS 3.x backup");
			}
		}
	}

	internal static int ImportMissingItemsToDeferred(Player player, IEnumerable<ItemDrop.ItemData> sourceItems, string sourceName, Func<ItemDrop.ItemData, string> preferredSlot = null, Func<ItemDrop.ItemData, bool> restoreEquipped = null)
	{
		bool allRepresented;
		return ImportMissingItemsToDeferred(player, sourceItems, sourceName, preferredSlot, restoreEquipped, out allRepresented);
	}

	internal static int ImportMissingItemsToDeferred(Player player, IEnumerable<ItemDrop.ItemData> sourceItems, string sourceName, Func<ItemDrop.ItemData, string> preferredSlot, Func<ItemDrop.ItemData, bool> restoreEquipped, out bool allRepresented, Func<ItemDrop.ItemData, ItemDrop.ItemData, string, bool> representationMatchesSource = null)
	{
		allRepresented = true;
		if (player == null || sourceItems == null)
		{
			allRepresented = false;
			return 0;
		}
		DeferredPayloadSnapshot snapshot = CaptureDeferredPayload(player);
		RecoveryMatcher recoveryMatcher = new RecoveryMatcher(player);
		int num = 0;
		try
		{
			foreach (ItemDrop.ItemData item in sourceItems.Where((ItemDrop.ItemData item) => item != null))
			{
				int num2 = recoveryMatcher.Find(item, representationMatchesSource);
				if (num2 >= 0)
				{
					recoveryMatcher.Consume(num2);
					continue;
				}
				string preferredSlotId = preferredSlot?.Invoke(item);
				bool restoreEquipped2 = restoreEquipped?.Invoke(item) ?? item.m_equipped;
				if (!DeferredInventory.EnqueueDetached(player, item, preferredSlotId, restoreEquipped2, "imported from " + sourceName))
				{
					allRepresented = false;
					RestoreDeferredPayload(snapshot);
					SlotSettings.LogWarning("Recovery import from " + sourceName + " was rolled back after a deferred item could not be adopted.");
					return 0;
				}
				num++;
			}
		}
		catch (Exception arg)
		{
			allRepresented = false;
			RestoreDeferredPayload(snapshot);
			SlotSettings.LogWarning($"Recovery import from {sourceName} was rolled back after an unexpected error:\n{arg}");
			return 0;
		}
		if (num > 0)
		{
			SlotSettings.LogMessage($"Imported {num} missing item(s) from {sourceName} into deferred inventory.");
		}
		return num;
	}

	private static List<DeferredRepresentation> GetMaterializedDeferredRepresentations(Player player)
	{
		List<DeferredRepresentation> list = new List<DeferredRepresentation>();
		if (player == null || !DeferredInventory.EnsureLoaded(player) || !player.m_customData.TryGetValue(AllInOne.SaveKeys.ExtraSlotsDeferredInventory, out var value) || string.IsNullOrEmpty(value))
		{
			return list;
		}
		try
		{
			ZPackage zPackage = new ZPackage(value);
			if (zPackage.ReadInt() != 1)
			{
				return list;
			}
			int num = zPackage.ReadInt();
			if (num < 0)
			{
				return list;
			}
			for (int i = 0; i < num; i++)
			{
				string text = zPackage.ReadString();
				string preferredSlotId = zPackage.ReadString();
				zPackage.ReadBool();
				int num2 = zPackage.ReadInt();
				string text2 = zPackage.ReadString();
				if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(text2) || ObjectDB.instance?.GetItemPrefab(text) == null)
				{
					continue;
				}
				try
				{
					ZPackage zPackage2 = new ZPackage(text2);
					Inventory inventory = new Inventory(AllInOne.SaveKeys.ExtraSlotsDeferredInventory, null, 1, 1);
					InventorySerialization.Load(inventory, zPackage2.ReadCompressedPackage());
					ItemDrop.ItemData itemData = ((inventory.m_inventory.Count == 1) ? inventory.m_inventory[0] : null);
					if (itemData != null && itemData.m_stack == num2 && string.Equals(itemData.m_dropPrefab?.name, text, StringComparison.Ordinal))
					{
						list.Add(new DeferredRepresentation(DeferredInventory.GetMigrationKey(itemData), preferredSlotId));
					}
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
		return list;
	}

	internal static bool TryLoadInventoryPackage(string base64, string name, int width, int height, out Inventory inventory)
	{
		inventory = null;
		if (string.IsNullOrWhiteSpace(base64) || width <= 0 || height <= 0)
		{
			return false;
		}
		try
		{
			inventory = new Inventory(name, null, width, height);
			InventorySerialization.Load(inventory, new ZPackage(base64).ReadCompressedPackage());
			return true;
		}
		catch (Exception arg)
		{
			SlotSettings.LogWarning($"Failed to read {name} inventory package:\n{arg}");
			inventory = null;
			return false;
		}
	}

	private static DeferredPayloadSnapshot CaptureDeferredPayload(Player player)
	{
		string value = null;
		bool hadPayload = player != null && player.m_customData.TryGetValue(AllInOne.SaveKeys.ExtraSlotsDeferredInventory, out value);
		return new DeferredPayloadSnapshot
		{
			Player = player,
			HadPayload = hadPayload,
			Payload = value
		};
	}

	private static void RestoreDeferredPayload(DeferredPayloadSnapshot snapshot)
	{
		if (!(snapshot?.Player == null))
		{
			if (snapshot.HadPayload)
			{
				snapshot.Player.m_customData[AllInOne.SaveKeys.ExtraSlotsDeferredInventory] = snapshot.Payload;
			}
			else
			{
				snapshot.Player.m_customData.Remove(AllInOne.SaveKeys.ExtraSlotsDeferredInventory);
			}
			DeferredInventory.EnsureLoaded(snapshot.Player);
		}
	}

	private static RecoverySourceState CaptureRecoverySource(Player player, IEnumerable<string> customDataKeys = null, IEnumerable<string> knownTextKeys = null)
	{
		if (player == null)
		{
			return null;
		}
		RecoverySourceState recoverySourceState = new RecoverySourceState
		{
			Deferred = CaptureDeferredPayload(player)
		};
		if (customDataKeys != null)
		{
			foreach (string customDataKey in customDataKeys)
			{
				string value;
				bool item = player.m_customData.TryGetValue(customDataKey, out value);
				recoverySourceState.CustomData[customDataKey] = (item, value);
			}
		}
		if (knownTextKeys != null)
		{
			foreach (string knownTextKey in knownTextKeys)
			{
				string value2;
				bool item2 = player.m_knownTexts.TryGetValue(knownTextKey, out value2);
				recoverySourceState.KnownTexts[knownTextKey] = (item2, value2);
			}
		}
		return recoverySourceState;
	}

	private static void RollbackRecoverySource(RecoverySourceState state, string sourceName)
	{
		if (state?.Deferred?.Player == null || state.RolledBack)
		{
			return;
		}
		state.RolledBack = true;
		Player player = state.Deferred.Player;
		foreach (KeyValuePair<string, (bool, string)> customDatum in state.CustomData)
		{
			if (customDatum.Value.Item1)
			{
				player.m_customData[customDatum.Key] = customDatum.Value.Item2;
			}
			else
			{
				player.m_customData.Remove(customDatum.Key);
			}
		}
		foreach (KeyValuePair<string, (bool, string)> knownText in state.KnownTexts)
		{
			if (knownText.Value.Item1)
			{
				player.m_knownTexts[knownText.Key] = knownText.Value.Item2;
			}
			else
			{
				player.m_knownTexts.Remove(knownText.Key);
			}
		}
		RestoreDeferredPayload(state.Deferred);
		SlotSettings.LogWarning("Rolled back partial recovery adoption from " + sourceName + "; the original source remains intact for a later retry.");
	}

	private static bool HasNonEmptyValue(Dictionary<string, string> values, string key)
	{
		string value;
		return values != null && values.TryGetValue(key, out value) && !string.IsNullOrWhiteSpace(value);
	}

	private static bool HasMatchingFingerprint(Player player, string sourceKey, string markerKey)
	{
		if (player == null || !player.m_customData.TryGetValue(sourceKey, out var value) || string.IsNullOrWhiteSpace(value))
		{
			return true;
		}
		string text = $"{value.Length}:{value.GetStableHashCode()}";
		string value2;
		return player.m_customData.TryGetValue(markerKey, out value2) && value2 == text;
	}
}
