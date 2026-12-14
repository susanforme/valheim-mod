using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

public static class DeferredInventory
{
	internal sealed class DeferredEntry
	{
		internal string PrefabName;

		internal string PreferredSlotId;

		internal bool RestoreEquipped;

		internal int OriginalStack;

		internal string ItemPackageBase64;

		internal bool PendingFinalization;
	}

	[HarmonyPatch(typeof(Player), "Load")]
	private static class Player_Load_ReadDeferredInventory
	{
		[HarmonyPriority(0)]
		private static void Postfix(Player __instance)
		{
			EnsureLoaded(__instance);
			ItemsSlotsValidation.ValidateItems();
			ItemsSlotsValidation.ValidateSlots();
			ItemsSlotsValidation.Validate();
		}
	}

	[HarmonyPatch(typeof(Player), "Save")]
	private static class Player_Save_FlushDeferredInventory
	{
		[HarmonyPriority(800)]
		private static void Prefix(Player __instance)
		{
			if ((object)__instance == statePlayer || __instance == Slots.CurrentPlayer)
			{
				Flush(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(Inventory), "MoveInventoryToGrave")]
	private static class Inventory_MoveInventoryToGrave_AppendDeferredItems
	{
		[HarmonyPriority(0)]
		private static void Postfix(Inventory __instance, Inventory original)
		{
			if (original == Slots.PlayerInventory)
			{
				MoveAllToTombstone(__instance);
			}
		}
	}

	public const string CustomDataKey = AllInOne.SaveKeys.ExtraSlotsDeferredInventory;

	public const int EnvelopeVersion = 1;

	private static readonly List<DeferredEntry> entries = new List<DeferredEntry>();

	private static readonly HashSet<string> unavailablePrefabsLogged = new HashSet<string>(StringComparer.Ordinal);

	private static Player statePlayer;

	private static string statePayload = "";

	private static bool storageAvailable = true;

	private static int revision;

	private static int lastAttemptRevision = -1;

	private static int lastRestorationFingerprint;

	private static bool hasLastRestorationFingerprint;

	public static int Count(Player player = null)
	{
		if ((object)player == null)
		{
			player = Slots.CurrentPlayer;
		}
		return EnsureLoaded(player) ? entries.Count : 0;
	}

	internal static void ClearSession()
	{
		// Backing data remains on the saved player. Never flush it into the next character.
		statePlayer = null;
		statePayload = "";
		entries.Clear();
		unavailablePrefabsLogged.Clear();
		InvalidateRestorationOpportunity();
	}

	internal static void InvalidateRestorationOpportunity()
	{
		lastAttemptRevision = -1;
		hasLastRestorationFingerprint = false;
	}

	internal static bool EnsureLoaded(Player player)
	{
		if (player == null)
		{
			return false;
		}
		string value;
		string text = (player.m_customData.TryGetValue(AllInOne.SaveKeys.ExtraSlotsDeferredInventory, out value) ? (value ?? "") : "");
		if ((object)statePlayer == player && string.Equals(statePayload, text, StringComparison.Ordinal))
		{
			return storageAvailable;
		}
		statePlayer = player;
		statePayload = text;
		entries.Clear();
		unavailablePrefabsLogged.Clear();
		storageAvailable = true;
		revision = 0;
		lastAttemptRevision = -1;
		hasLastRestorationFingerprint = false;
		if (string.IsNullOrEmpty(text))
		{
			return true;
		}
		try
		{
			ZPackage zPackage = new ZPackage(text);
			int num = zPackage.ReadInt();
			if (num != 1)
			{
				storageAvailable = false;
				SlotSettings.LogWarning($"Deferred inventory uses unsupported envelope version {num}. Existing data will be left untouched.");
				return false;
			}
			int num2 = zPackage.ReadInt();
			if (num2 < 0)
			{
				throw new InvalidOperationException($"Invalid deferred inventory entry count {num2}.");
			}
			for (int i = 0; i < num2; i++)
			{
				string prefabName = zPackage.ReadString();
				string preferredSlotId = zPackage.ReadString();
				bool restoreEquipped = zPackage.ReadBool();
				int originalStack = zPackage.ReadInt();
				string text2 = zPackage.ReadString();
				if (string.IsNullOrEmpty(text2))
				{
					throw new InvalidOperationException($"Deferred inventory entry {i} has an empty item package.");
				}
				entries.Add(new DeferredEntry
				{
					PrefabName = prefabName,
					PreferredSlotId = preferredSlotId,
					RestoreEquipped = restoreEquipped,
					OriginalStack = originalStack,
					ItemPackageBase64 = text2
				});
			}
			SlotSettings.LogDebug($"Deferred inventory loaded with {entries.Count} item(s).");
			return true;
		}
		catch (Exception arg)
		{
			entries.Clear();
			storageAvailable = false;
			SlotSettings.LogWarning($"Failed to read deferred inventory. Existing data will be left untouched:\n{arg}");
			return false;
		}
	}

	internal static bool Flush(Player player = null)
	{
		if ((object)player == null)
		{
			player = statePlayer ?? Slots.CurrentPlayer;
		}
		if (player == null || !EnsureLoaded(player) || !storageAvailable)
		{
			return false;
		}
		try
		{
			if (entries.Count == 0)
			{
				player.m_customData.Remove(AllInOne.SaveKeys.ExtraSlotsDeferredInventory);
				statePayload = "";
				return true;
			}
			ZPackage zPackage = new ZPackage();
			zPackage.Write(1);
			zPackage.Write(entries.Count);
			foreach (DeferredEntry entry in entries)
			{
				zPackage.Write(entry.PrefabName ?? "");
				zPackage.Write(entry.PreferredSlotId ?? "");
				zPackage.Write(entry.RestoreEquipped);
				zPackage.Write(entry.OriginalStack);
				zPackage.Write(entry.ItemPackageBase64 ?? "");
			}
			statePayload = zPackage.GetBase64();
			player.m_customData[AllInOne.SaveKeys.ExtraSlotsDeferredInventory] = statePayload;
			return true;
		}
		catch (Exception arg)
		{
			SlotSettings.LogWarning($"Failed to persist deferred inventory:\n{arg}");
			return false;
		}
	}

	private static bool TryCreateEntry(ItemDrop.ItemData item, string preferredSlotId, bool restoreEquipped, out DeferredEntry entry)
	{
		entry = null;
		if (item == null)
		{
			return false;
		}
		string text = item.m_dropPrefab?.name;
		if (string.IsNullOrEmpty(text))
		{
			SlotSettings.LogWarning("Cannot defer " + (item.m_shared?.m_name ?? "<unknown>") + ": item has no prefab reference.");
			return false;
		}
		try
		{
			ItemDrop.ItemData itemData = item.Clone();
			itemData.m_equipped = false;
			itemData.m_gridPos = new Vector2i(0, 0);
			Inventory inventory = new Inventory(AllInOne.SaveKeys.ExtraSlotsDeferredInventory, null, 1, 1);
			inventory.m_inventory.Add(itemData);
			ZPackage pkg = new ZPackage();
			inventory.Save(pkg);
			ZPackage zPackage = new ZPackage();
			zPackage.WriteCompressed(pkg);
			entry = new DeferredEntry
			{
				PrefabName = text,
				PreferredSlotId = (preferredSlotId ?? ""),
				RestoreEquipped = restoreEquipped,
				OriginalStack = item.m_stack,
				ItemPackageBase64 = zPackage.GetBase64()
			};
			return true;
		}
		catch (Exception arg)
		{
			SlotSettings.LogWarning($"Failed to serialize {item.m_shared?.m_name ?? text} for deferred inventory:\n{arg}");
			return false;
		}
	}

	private static bool TryMaterialize(DeferredEntry entry, out ItemDrop.ItemData item)
	{
		item = null;
		if (entry == null || string.IsNullOrEmpty(entry.PrefabName) || string.IsNullOrEmpty(entry.ItemPackageBase64))
		{
			return false;
		}
		if (ObjectDB.instance?.GetItemPrefab(entry.PrefabName) == null)
		{
			if (unavailablePrefabsLogged.Add(entry.PrefabName))
			{
				SlotSettings.LogWarning("Deferred item prefab " + entry.PrefabName + " is unavailable. Its opaque item package will be preserved until the prefab exists again.");
			}
			return false;
		}
		try
		{
			ZPackage zPackage = new ZPackage(entry.ItemPackageBase64);
			ZPackage package = zPackage.ReadCompressedPackage();
			Inventory inventory = new Inventory(AllInOne.SaveKeys.ExtraSlotsDeferredInventory, null, 1, 1);
			InventorySerialization.Load(inventory, package);
			item = inventory.m_inventory.FirstOrDefault();
			if (inventory.m_inventory.Count != 1 || item == null || !string.Equals(item.m_dropPrefab?.name, entry.PrefabName, StringComparison.Ordinal))
			{
				SlotSettings.LogWarning("Deferred item " + entry.PrefabName + " did not materialize as the expected single item. Original package will be preserved.");
				item = null;
				return false;
			}
			inventory.m_inventory.Clear();
			item.m_equipped = false;
			if (item.m_stack != entry.OriginalStack)
			{
				SlotSettings.LogWarning($"Deferred item {entry.PrefabName} stack changed while materializing ({entry.OriginalStack} -> {item.m_stack}). Original package will be preserved.");
				item = null;
				return false;
			}
			return true;
		}
		catch (Exception arg)
		{
			SlotSettings.LogWarning($"Failed to materialize deferred item {entry.PrefabName}. Original package will be preserved:\n{arg}");
			item = null;
			return false;
		}
	}

	private static string CapturePreferredSlot(ItemDrop.ItemData item)
	{
		if (item == null)
		{
			return "";
		}
		if (item.m_customData.TryGetValue(AllInOne.SaveKeys.ExtraSlotsEquippedBy, out var value) && item.m_customData.TryGetValue(AllInOne.SaveKeys.ExtraSlotsEquippedSlot, out var value2) && !string.IsNullOrEmpty(value2) && value == Slots.CurrentPlayerProfile?.GetPlayerID().ToString())
		{
			return value2;
		}
		Slots.Slot itemSlot = Slots.GetItemSlot(item);
		return (itemSlot != null && !itemSlot.IsEmptySlot) ? itemSlot.ID : "";
	}

	private static void ApplyPreferredSlotMetadata(Player player, ItemDrop.ItemData item, string preferredSlotId)
	{
		if (!(player == null) && item != null && !string.IsNullOrEmpty(preferredSlotId))
		{
			item.m_customData[AllInOne.SaveKeys.ExtraSlotsEquippedBy] = player.GetPlayerID().ToString();
			item.m_customData[AllInOne.SaveKeys.ExtraSlotsEquippedSlot] = preferredSlotId;
		}
	}

	private static void CancelTransientReferences(Player player, ItemDrop.ItemData item)
	{
		if (!(player == null) && item != null)
		{
			while (player.IsEquipActionQueued(item))
			{
				player.RemoveEquipAction(item);
			}
			player.m_actionQueue.RemoveAll((Player.MinorActionData action) => action != null && action.m_item == item && (action.m_type == Player.MinorActionData.ActionType.Equip || action.m_type == Player.MinorActionData.ActionType.Unequip));
			InventoryGui instance = InventoryGui.instance;
			if (instance != null && instance.m_dragItem == item)
			{
				instance.SetupDragItem(null, null, 1);
			}
			if (instance != null && instance.m_splitItem == item)
			{
				instance.OnSplitCancel();
			}
		}
	}

	internal static bool DeferExisting(ItemDrop.ItemData item, string reason = null, string preferredSlotId = null, bool restoreEquipped = false)
	{
		Player currentPlayer = Slots.CurrentPlayer;
		Inventory playerInventory = Slots.PlayerInventory;
		if (currentPlayer == null || playerInventory == null || item == null || !playerInventory.ContainsItem(item) || !EnsureLoaded(currentPlayer))
		{
			return false;
		}
		if (preferredSlotId == null)
		{
			preferredSlotId = CapturePreferredSlot(item);
		}
		bool restoreEquipped2 = restoreEquipped || item.m_equipped || currentPlayer.IsItemEquiped(item);
		ItemDrop.ItemData itemData = item.Clone();
		itemData.m_equipped = false;
		ApplyPreferredSlotMetadata(currentPlayer, itemData, preferredSlotId);
		if (!TryCreateEntry(itemData, preferredSlotId, restoreEquipped2, out var entry))
		{
			return false;
		}
		entries.Add(entry);
		revision++;
		if (!Flush(currentPlayer))
		{
			entries.Remove(entry);
			revision++;
			return false;
		}
		CancelTransientReferences(currentPlayer, item);
		if (item.m_equipped || currentPlayer.IsItemEquiped(item))
		{
			currentPlayer.UnequipItem(item, triggerEquipEffects: false);
		}
		item.m_equipped = false;
		if (!playerInventory.m_inventory.Remove(item))
		{
			entries.Remove(entry);
			revision++;
			Flush(currentPlayer);
			return false;
		}
		Slots.ClearCachedItems();
		PlayerInventoryOperations.MarkChanged(playerInventory);
		SlotSettings.LogWarning("Item " + (item.m_shared?.m_name ?? entry.PrefabName) + " was moved to deferred inventory" + (string.IsNullOrEmpty(reason) ? "." : (" (" + reason + ").")));
		return true;
	}

	internal static bool EnqueueDetached(Player player, ItemDrop.ItemData item, string preferredSlotId = null, bool restoreEquipped = false, string reason = null)
	{
		DeferredEntry handle;
		return EnqueueDetached(player, item, out handle, preferredSlotId, restoreEquipped, reason);
	}

	internal static bool EnqueueDetached(Player player, ItemDrop.ItemData item, out DeferredEntry handle, string preferredSlotId = null, bool restoreEquipped = false, string reason = null, bool pendingFinalization = false)
	{
		handle = null;
		if (player == null || item == null || !EnsureLoaded(player))
		{
			return false;
		}
		ItemDrop.ItemData itemData = item.Clone();
		itemData.m_equipped = false;
		ApplyPreferredSlotMetadata(player, itemData, preferredSlotId);
		if (!TryCreateEntry(itemData, preferredSlotId, restoreEquipped || item.m_equipped, out var entry))
		{
			return false;
		}
		entry.PendingFinalization = pendingFinalization;
		entries.Add(entry);
		revision++;
		if (!Flush(player))
		{
			entries.Remove(entry);
			revision++;
			return false;
		}
		handle = entry;
		SlotSettings.LogWarning("Item " + (item.m_shared?.m_name ?? entry.PrefabName) + " was added to deferred inventory" + (string.IsNullOrEmpty(reason) ? "." : (" (" + reason + ").")));
		return true;
	}

	internal static string GetMigrationKey(ItemDrop.ItemData item)
	{
		if (item == null)
		{
			return "";
		}
		StringBuilder key = new StringBuilder();
		Append(item.m_dropPrefab?.name ?? "");
		Append(item.m_stack.ToString(CultureInfo.InvariantCulture));
		Append(item.m_quality.ToString(CultureInfo.InvariantCulture));
		Append(item.m_variant.ToString(CultureInfo.InvariantCulture));
		Append(item.m_durability.ToString("R", CultureInfo.InvariantCulture));
		Append(item.m_crafterID.ToString(CultureInfo.InvariantCulture));
		Append(item.m_crafterName ?? "");
		Append(item.m_worldLevel.ToString(CultureInfo.InvariantCulture));
		Append(item.m_pickedUp ? "1" : "0");
		Append(item.m_cheated ? "1" : "0");
		if (item.m_customData != null)
		{
			foreach (KeyValuePair<string, string> item2 in item.m_customData.OrderBy<KeyValuePair<string, string>, string>((KeyValuePair<string, string> pair) => pair.Key, StringComparer.Ordinal))
			{
				if (!(item2.Key == AllInOne.SaveKeys.ExtraSlotsEquippedBy) && !(item2.Key == AllInOne.SaveKeys.ExtraSlotsEquippedSlot) && !(item2.Key == AllInOne.SaveKeys.ExtraSlotsEquippedWeaponShield))
				{
					Append(item2.Key ?? "");
					Append(item2.Value ?? "");
				}
			}
		}
		return key.ToString();
		void Append(string value)
		{
			key.Append(value.Length.ToString(CultureInfo.InvariantCulture));
			key.Append(':');
			key.Append(value);
			key.Append(';');
		}
	}

	internal static List<string> GetMaterializedMigrationKeys(Player player)
	{
		List<string> list = new List<string>();
		if (player == null || !EnsureLoaded(player))
		{
			return list;
		}
		foreach (DeferredEntry entry in entries)
		{
			if (TryMaterialize(entry, out var item))
			{
				list.Add(GetMigrationKey(item));
			}
		}
		return list;
	}

	private static int ComputeRestorationFingerprint()
	{
		Inventory playerInventory = Slots.PlayerInventory;
		if (playerInventory?.m_inventory == null)
		{
			return 0;
		}
		int num = 17;
		num = num * 31 + playerInventory.m_width;
		num = num * 31 + Slots.InventoryHeightPlayer;
		num = num * 31 + Slots.InventoryHeightFull;
		foreach (ItemDrop.ItemData item in playerInventory.m_inventory)
		{
			if (item != null)
			{
				num = num * 31 + (item.m_dropPrefab?.name?.GetStableHashCode() ?? (item.m_shared?.m_name?.GetStableHashCode()).GetValueOrDefault());
				num = num * 31 + item.m_stack;
				num = num * 31 + item.m_quality;
				num = num * 31 + item.m_variant;
				num = num * 31 + item.m_worldLevel;
				num = num * 31 + ((item.m_gridPos.y < Slots.InventoryHeightPlayer) ? 1 : 2);
			}
		}
		Slots.Slot[] slots = Slots.slots;
		foreach (Slots.Slot slot in slots)
		{
			num = num * 31 + slot.ID.GetStableHashCode();
			num = num * 31 + (slot.IsActive ? 1 : 0);
			num = num * 31 + (slot.IsFree ? 1 : 0);
		}
		return num;
	}

	internal static bool TryRestoreAvailable()
	{
		Player currentPlayer = Slots.CurrentPlayer;
		if (currentPlayer == null || currentPlayer.m_isLoading || InventoryBackup.IsRecovering(currentPlayer) || Slots.PlayerInventory == null || !EnsureLoaded(currentPlayer) || entries.Count == 0)
		{
			return false;
		}
		int num = ComputeRestorationFingerprint();
		if (lastAttemptRevision == revision && hasLastRestorationFingerprint && lastRestorationFingerprint == num)
		{
			return false;
		}
		bool flag = false;
		using (PlayerInventoryOperations.Batch(Slots.PlayerInventory))
		{
			try
			{
				int num2 = 0;
				int num3 = entries.Count;
				while (num2 < entries.Count && num3 > 0)
				{
					DeferredEntry deferredEntry = entries[num2];
					if (deferredEntry.PendingFinalization || !TryMaterialize(deferredEntry, out var item))
					{
						num2++;
					}
					else
					{
						ApplyPreferredSlotMetadata(currentPlayer, item, deferredEntry.PreferredSlotId);
						EquipmentAndQuickSlotsCompat.ApplyCurrentSlotMetadata(currentPlayer, item);
						InventorySlotsCompat.ApplyCurrentSlotMetadata(currentPlayer, item);
						if (!PlayerInventoryOperations.TryInsertDetachedToBestAvailable(item, deferredEntry.PreferredSlotId, deferredEntry.RestoreEquipped, out var placedItem, out var fullyInserted, out var madeProgress))
						{
							num2++;
						}
						else if (fullyInserted)
						{
							entries.RemoveAt(num2);
							revision++;
							flag = true;
							if (deferredEntry.RestoreEquipped && placedItem != null && placedItem.IsEquipable() && Slots.PlayerInventory.ContainsItem(placedItem) && !currentPlayer.IsItemEquiped(placedItem))
							{
								try
								{
									currentPlayer.EquipItem(placedItem, triggerEquipEffects: false);
								}
								catch (Exception arg)
								{
									SlotSettings.LogWarning($"Deferred item {deferredEntry.PrefabName} was restored, but could not be equipped:\n{arg}");
								}
							}
							Slots.Slot itemSlot = Slots.GetItemSlot(placedItem);
							if (itemSlot != null && !itemSlot.ItemFits(placedItem))
							{
								ItemsSlotsValidation.TryRelocateInvalidSlotWithoutDisplacing(placedItem);
							}
							if (placedItem != null && Slots.PlayerInventory.ContainsItem(placedItem))
							{
								SlotSettings.LogMessage("Deferred item " + deferredEntry.PrefabName + " was restored to player inventory.");
							}
						}
						else
						{
							if (madeProgress && item.m_stack > 0 && TryCreateEntry(item, deferredEntry.PreferredSlotId, deferredEntry.RestoreEquipped, out var entry))
							{
								entries[num2] = entry;
								revision++;
								flag = true;
							}
							num2++;
						}
					}
					num3--;
				}
			}
			finally
			{
				if (flag)
				{
					Flush(currentPlayer);
				}
			}
		}
		lastAttemptRevision = revision;
		lastRestorationFingerprint = ComputeRestorationFingerprint();
		hasLastRestorationFingerprint = true;
		return flag;
	}

	internal static bool MoveAllToTombstone(Inventory graveInventory)
	{
		Player currentPlayer = Slots.CurrentPlayer;
		if (currentPlayer == null || graveInventory == null || graveInventory.m_temoraryInventory || !EnsureLoaded(currentPlayer) || entries.Count == 0)
		{
			return false;
		}
		int height = graveInventory.m_height;
		bool flag = false;
		int num = 0;
		while (num < entries.Count)
		{
			DeferredEntry deferredEntry = entries[num];
			if (!TryMaterialize(deferredEntry, out var item))
			{
				num++;
				continue;
			}
			ApplyPreferredSlotMetadata(currentPlayer, item, deferredEntry.PreferredSlotId);
			item.m_equipped = false;
			Vector2i vector2i = FindTombstoneAppendPosition(graveInventory, height);
			if (vector2i.x < 0 && graveInventory.m_height <= 255)
			{
				graveInventory.m_height++;
				vector2i = FindTombstoneAppendPosition(graveInventory, height);
			}
			int stack = item.m_stack;
			if (vector2i.x < 0 || vector2i.x > 255 || vector2i.y > 255 || !graveInventory.AddItem(item, stack, vector2i.x, vector2i.y))
			{
				SlotSettings.LogWarning("Unable to place deferred item " + deferredEntry.PrefabName + " into expanded tombstone inventory. Item remains deferred.");
				num++;
				continue;
			}
			entries.RemoveAt(num);
			revision++;
			flag = true;
			SlotSettings.LogMessage("Deferred item " + deferredEntry.PrefabName + " was moved into tombstone inventory.");
		}
		if (flag)
		{
			Flush(currentPlayer);
		}
		return flag;
	}

	private static Vector2i FindTombstoneAppendPosition(Inventory inventory, int startHeight)
	{
		for (int i = Math.Max(0, startHeight); i < inventory.m_height; i++)
		{
			for (int j = 0; j < inventory.m_width; j++)
			{
				if (inventory.GetItemAt(j, i) == null)
				{
					return new Vector2i(j, i);
				}
			}
		}
		return Slots.emptyPosition;
	}
}
