using AllInOne.InventoryFeatures;
using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace ExtraSlots;

public static class Slots
{
	public class Slot
	{
		private readonly string _id;

		private readonly Func<string> _getName;

		private readonly Func<KeyboardShortcut> _getShortcut;

		private readonly Func<string> _getShortcutText;

		private readonly Func<ItemDrop.ItemData, bool> _itemIsValid;

		private readonly Func<bool> _isActive;

		private int _index = -1;

		private Vector2 _position;

		private Vector2i _gridPos = emptyPosition;

		public string ID => _id;

		public string Name => ExtraSlots.IsDedicated ? ID : (_getName != null) ? Localization.instance.Localize(_getName()) : "";

		public bool IsActive => _isActive == null || _isActive();

		public Vector2 Position => _position;

		public Vector2i GridPosition => _gridPos;

		public int Index => _index;

		public int EquipmentIndex => IsCustomSlot ? (_index + 200) : ((IsTrinketSlot || IsVanillaSlot) ? _index : (_index + 100));

		public bool IsHotkeySlot => _getShortcut != null;

		// Hiding a bar is local. Disabling it on the server also disables its input routes.
		internal bool CanUseFromBar => IsHotkeySlot && API.IsReady() && IsActive &&
			((IsQuickSlot && ExtraSlots.quickSlotsHotBarEnabled.Value) ||
			(IsFoodSlot && ExtraSlots.foodSlotsHotBarEnabled.Value) ||
			(IsAmmoSlot && ExtraSlots.ammoSlotsHotBarEnabled.Value));

		public bool IsQuickSlot => _index < 6;

		public bool IsMiscSlot => 6 <= _index && _index <= 7;

		public bool IsCoinSlot => _index == CoinIndex;

		public bool IsAmmoSlot => 8 <= _index && _index <= 10;

		public bool IsFoodSlot => 11 <= _index && _index <= 13;

		public bool IsVanillaSlot => 16 <= _index && _index <= 20;

		public bool IsTrinketSlot => _index == 23;

		public bool IsEquipmentSlot => _index > 13 && !IsCoinSlot;

		public bool IsCustomSlot => _index >= CustomSlot.customSlotStartingIndex && _index < CoinIndex;

		public bool IsEmptySlot => _id == "Empty";

		public ItemDrop.ItemData Item
		{
			get
			{
				if (PlayerInventory == null || _gridPos == emptyPosition)
				{
					return null;
				}
				if (InventoryInteraction.TryGetCapacityQueryItem(PlayerInventory, _gridPos, out var item))
				{
					return item;
				}
				if (cachedItems.TryGetValue(_gridPos, out item))
				{
					return item;
				}
				return CacheItem();
			}
		}

		public bool IsFree => Item == null;

		internal void SetPosition(Vector2 newPosition)
		{
			if (_position != (_position = newPosition))
			{
				EquipmentPanel.MarkDirty();
			}
		}

		internal void UpdateGridPosition(bool moveResident = true)
		{
			ItemDrop.ItemData itemData = (moveResident ? Item : null);
			_gridPos = new Vector2i(_index % InventoryWidth, _index / InventoryWidth + InventoryHeightPlayer);
			if (itemData != null)
			{
				PlayerInventoryOperations.MoveForTopology(itemData, _gridPos);
			}
		}

		internal void SwapIndexWith(Slot slot)
		{
			using (PlayerInventoryOperations.Batch(PlayerInventory))
			{
				CacheItem();
				slot.CacheItem();
				int index = slot._index;
				int index2 = _index;
				_index = index;
				slot._index = index2;
				UpdateGridPosition();
				slot.UpdateGridPosition();
				ClearCachedItems();
			}
		}

		internal void SetSlotIndex(int index)
		{
			_index = index;
		}

		public bool IsVanillaEquipment()
		{
			return IsVanillaSlotID(_id);
		}

		public bool IsShortcutDown()
		{
			return CanUseFromBar && IsShortcutDown(_getShortcut()) && (Player.m_localPlayer?.TakeInput() ?? false);
		}

		public bool IsShortcutDownWithItem()
		{
			return IsShortcutDown() && Item != null;
		}

		public bool IsShortcutPressed()
		{
			return CanUseFromBar && IsShortcutPressed(_getShortcut()) && (Player.m_localPlayer?.TakeInput() ?? false);
		}

		public bool IsShortcutPressedWithItem()
		{
			return IsShortcutPressed() && Item != null;
		}

		public KeyboardShortcut GetShortcut()
		{
			return (_getShortcut == null) ? KeyboardShortcut.Empty : _getShortcut();
		}

		public string GetShortcutText()
		{
			return (_getShortcutText == null) ? Name : Localization.instance.Localize(_getShortcutText());
		}

		internal ItemDrop.ItemData CacheItem()
		{
			if (PlayerInventory == null)
			{
				return null;
			}
			if (InventoryInteraction.TryGetCapacityQueryItem(PlayerInventory, _gridPos, out var item))
			{
				return item;
			}
			item = PlayerInventory.GetItemAt(_gridPos.x, _gridPos.y);
			cachedItems[_gridPos] = item;
			return item;
		}

		public bool ItemFits(ItemDrop.ItemData item)
		{
			return item?.m_shared != null && IsActive && (_itemIsValid == null || _itemIsValid(item));
		}

		public bool IsFreeQuickSlot()
		{
			return IsQuickSlot && IsActive && IsFree;
		}

		public void ClearItemCache()
		{
			cachedItems.Remove(_gridPos);
		}

		public Slot(string slotID, int slotIndex, Func<string> getName, Func<ItemDrop.ItemData, bool> itemIsValid, Func<bool> isActive)
		{
			_id = slotID;
			_index = slotIndex;
			_getName = getName;
			_itemIsValid = itemIsValid;
			_isActive = isActive;
		}

		public Slot(string slotID, int slotIndex, Func<string> getName, Func<ItemDrop.ItemData, bool> itemIsValid, Func<bool> isActive, Func<KeyboardShortcut> getShortcut, Func<string> getShortcutText)
		{
			_id = slotID;
			_index = slotIndex;
			_getName = getName;
			_itemIsValid = itemIsValid;
			_getShortcut = getShortcut;
			_getShortcutText = getShortcutText;
			_isActive = isActive;
		}

		public override string ToString()
		{
			return ID + (IsActive ? "" : " (inactive)");
		}

		public static bool IsShortcutDown(KeyboardShortcut shortcut)
		{
			return PreventSimilarHotkeys.IsShortcutDown(shortcut);
		}

		public static bool IsShortcutPressed(KeyboardShortcut shortcut)
		{
			return PreventSimilarHotkeys.IsShortcutPressed(shortcut);
		}

		public static bool IsVanillaSlotID(string id)
		{
			return vanillaSlots.Contains(id);
		}
	}

	internal static class CustomSlot
	{
		internal static int customSlotStartingIndex = 24;

		internal static bool TryAddNewSlotAfter(string[] slotIDs, string slotID, Func<string> getName = null, Func<ItemDrop.ItemData, bool> itemIsValid = null, Func<bool> isActive = null)
		{
			if (slots.Any((Slot slot2) => slot2.ID == GetSlotID(slotID)))
			{
				return true;
			}
			Slot slot = slots.LastOrDefault((Slot slot2) => slot2.IsCustomSlot && !slot2.IsEmptySlot && slotIDs != null && slotIDs.Any((string id) => slot2.ID == id || slot2.ID == GetSlotID(id)));
			if (slot == null)
			{
				return TryAddNewSlotWithIndex(slotID, -1, getName, itemIsValid, isActive);
			}
			if (slot.Index + 1 >= CoinIndex)
			{
				ExtraSlots.LogWarning("Error adding new slot " + slotID + " after " + slot.ID + ". No following custom slot is available.");
				return false;
			}
			int slotIndex = slot.Index - customSlotStartingIndex + 1;
			return TryAddNewSlotWithIndex(slotID, slotIndex, getName, itemIsValid, isActive);
		}

		internal static bool TryAddNewSlotWithIndex(string slotID, int slotIndex = -1, Func<string> getName = null, Func<ItemDrop.ItemData, bool> itemIsValid = null, Func<bool> isActive = null)
		{
			if (slots.Any((Slot slot) => slot.ID == GetSlotID(slotID)))
			{
				return true;
			}
			int index = ((slotIndex < 0) ? Array.FindIndex(slots, (Slot slot) => slot.IsCustomSlot && slot.IsEmptySlot) : Mathf.Clamp(slotIndex + customSlotStartingIndex, customSlotStartingIndex, CoinIndex - 1));
			if (index < 0)
			{
				ExtraSlots.LogWarning("Error adding new slot " + slotID + ". Too many custom slots.");
				return false;
			}
			if (index == CoinIndex - 1 && !slots[index].IsEmptySlot)
			{
				ExtraSlots.LogWarning($"Error adding new slot {slotID} with index {index}. Last available custom slot is taken.");
				return false;
			}
			if (!slots.Any((Slot slot) => slot.Index >= index && slot.IsEmptySlot))
			{
				ExtraSlots.LogWarning($"Error adding new slot {slotID} with index {index}. All following slots are taken.");
				return false;
			}
			if (slots[index].IsEmptySlot)
			{
				slots[index] = new Slot(GetSlotID(slotID), index, getName, itemIsValid, isActive);
			}
			else
			{
				InsertSlot(index, slotID, getName, itemIsValid, isActive);
			}
			API.UpdateSlots();
			return slots[index] != null && !slots[index].IsEmptySlot;
		}

		internal static bool TryRemoveSlot(string slotID)
		{
			int num = Array.FindIndex(slots, (Slot slot) => slot.IsCustomSlot && slot.ID == GetSlotID(slotID));
			if (num == -1)
			{
				return false;
			}
			using (PlayerInventoryOperations.Batch(PlayerInventory))
			{
				for (int num2 = num; num2 < CoinIndex; num2++)
				{
					slots[num2].CacheItem();
				}
				ItemDrop.ItemData item = slots[num].Item;
				if (item != null && CurrentPlayer != null)
				{
					item.m_customData[AllInOne.SaveKeys.ExtraSlotsEquippedBy] = CurrentPlayer.GetPlayerID().ToString();
					item.m_customData[AllInOne.SaveKeys.ExtraSlotsEquippedSlot] = slots[num].ID;
				}
				for (int num3 = num + 1; num3 < CoinIndex; num3++)
				{
					slots[num3 - 1] = slots[num3];
					slots[num3 - 1].SetSlotIndex(num3 - 1);
				}
				slots[CoinIndex - 1] = new Slot("Empty", CoinIndex - 1, null, (ItemDrop.ItemData itemData) => false, () => false);
				for (int num4 = num; num4 < CoinIndex; num4++)
				{
					slots[num4].UpdateGridPosition();
				}
				ClearCachedItems();
				if (item != null && PlayerInventory != null && PlayerInventory.ContainsItem(item) && !PlayerInventoryOperations.RelocateToBestAvailable(item, deferIfNoSpace: true))
				{
					ExtraSlots.LogWarning("While removing slot " + slotID + ", item " + item.m_shared.m_name + " could not be relocated.");
				}
			}
			API.UpdateSlots();
			return true;
		}

		internal static void InsertSlot(int startIndex, string slotID, Func<string> getName, Func<ItemDrop.ItemData, bool> itemIsValid, Func<bool> isActive)
		{
			using (PlayerInventoryOperations.Batch(PlayerInventory))
			{
				int num = Array.FindIndex(slots, (Slot slot) => slot.Index >= startIndex && slot.IsEmptySlot);
				ExtraSlots.LogInfo($"InsertSlot {slotID} at {startIndex} empty slot found {num}");
				if (num == -1)
				{
					ExtraSlots.LogWarning("Error trying to find empty slot to stop slots shifting after " + startIndex);
					return;
				}
				for (int num2 = startIndex; num2 < num; num2++)
				{
					slots[num2].CacheItem();
				}
				for (int num3 = num; num3 > startIndex; num3--)
				{
					slots[num3] = slots[num3 - 1];
					slots[num3].SetSlotIndex(num3);
				}
				slots[startIndex] = new Slot(GetSlotID(slotID), startIndex, getName, itemIsValid, isActive);
				for (int num4 = num; num4 >= startIndex; num4--)
				{
					slots[num4].UpdateGridPosition();
				}
				ClearCachedItems();
			}
		}

		internal static string GetSlotID(string slotID)
		{
			return "Custom" + slotID;
		}
	}

	public const string helmetSlotID = "Helmet";

	public const string legsSlotID = "Legs";

	public const string utilitySlotID = "Utility";

	public const string chestSlotID = "Chest";

	public const string shoulderSlotID = "Shoulder";

	public const string extraUtilitySlotID = "ExtraUtility";

	public const string quickSlotID = "Quick";

	public const string foodSlotID = "Food";

	public const string ammoSlotID = "Ammo";

	public const string miscSlotID = "Misc";

	public const string customSlotID = "Custom";

	public const string emptySlotID = "Empty";

	public const string trinketSlotID = "Trinket";

	public static readonly Vector2i emptyPosition = new Vector2i(-1, -1);

	public static readonly string VanillaOrder = "Helmet,Chest,Legs,Shoulder,Utility,Trinket";

	public static readonly HashSet<string> vanillaSlots = new HashSet<string>(VanillaOrder.Split(','));

	public static readonly HashSet<string> miscItemsList = new HashSet<string>();

	public static readonly HashSet<string> ammoItemsList = new HashSet<string>();

	public static readonly HashSet<string> foodItemsList = new HashSet<string>();

	public static readonly HashSet<string> miscItemsBlackList = new HashSet<string>();

	public static readonly HashSet<string> ammoItemsBlackList = new HashSet<string>();

	public static readonly HashSet<string> foodItemsBlackList = new HashSet<string>();

	public const string customKeyPlayerID = AllInOne.SaveKeys.ExtraSlotsEquippedBy;

	public const string customKeySlotID = AllInOne.SaveKeys.ExtraSlotsEquippedSlot;

	internal const string customKeyWeaponShield = AllInOne.SaveKeys.ExtraSlotsEquippedWeaponShield;

	// Preserve saved positions 0–23 and all sixteen third-party equipment slots.
	private const int CoinIndex = 40;
	public static readonly Slot[] slots = new Slot[CoinIndex + 1];
	public static Slot CoinSlot => slots[CoinIndex];

	public static readonly Dictionary<Vector2i, ItemDrop.ItemData> cachedItems = new Dictionary<Vector2i, ItemDrop.ItemData>();

	public const int VanillaInventoryHeight = 4;

	public const int VanillaInventoryWidth = 8;

	public const int minAmountOfExtraRows = -3;

	public static Player loadedPlayer;

	public static PlayerProfile CurrentPlayerProfile => ExtraSlots.IsDedicated ? null : Game.instance?.GetPlayerProfile() ?? FejdStartup.instance?.m_profiles[FejdStartup.instance.m_profileIndex];

	public static Player CurrentPlayer => ExtraSlots.IsDedicated ? null : Player.m_localPlayer ?? EquipmentAndQuickSlotsCompat.playerToLoad ?? loadedPlayer ?? FejdStartup.instance?.GetPreviewPlayer();

	public static Inventory PlayerInventory => CurrentPlayer?.GetInventory();

	public static int ExtraRowsPlayer => GetExtraRows();

	public static int InventoryWidth => (PlayerInventory != null) ? PlayerInventory.GetWidth() : 8;

	public static int NativeInventoryHeight
	{
		get
		{
			string value;
			int result;
			return (CurrentPlayer != null && CurrentPlayer.TryGetUniqueKeyValue("invrows", out value) && int.TryParse(value, out result)) ? Mathf.Clamp(result, 0, 9) : 4;
		}
	}

	public static int InventoryHeightPlayer => Math.Max(1, NativeInventoryHeight + ExtraRowsPlayer);

	public static int InventoryHeightFull => InventoryHeightPlayer + GetTargetInventoryHeight(slots.Length, InventoryWidth);

	public static int InventorySizeVanilla => 4 * InventoryWidth;

	public static int InventorySizePlayer => InventoryHeightPlayer * InventoryWidth;

	public static int InventorySizeFull => InventoryHeightFull * InventoryWidth;

	public static int InventorySizeActive => InventorySizePlayer + slots.Count((Slot slot) => slot.IsActive);

	public static int GetTargetInventoryHeight(int inventorySize, int inventoryWidth)
	{
		return GetExtraRowsForItemsToFit(inventorySize, inventoryWidth);
	}

	public static int GetExtraRowsForItemsToFit(int itemsAmount, int rowWidth)
	{
		return (itemsAmount - 1) / rowWidth + 1;
	}

	public static bool IsValidPlayer(Character character)
	{
		return API.IsReady() && character != null && character.IsPlayer() && Player.m_localPlayer == character && (bool)character.m_nview && character.m_nview.IsValid() && character.m_nview.IsOwner();
	}

	public static int GetEquipmentSlotsCount()
	{
		return slots.Count((Slot slot) => slot.IsEquipmentSlot && slot.IsActive);
	}

	public static int GetQuickSlotsCount()
	{
		return slots.Count((Slot slot) => slot.IsQuickSlot && slot.IsActive);
	}

	public static Slot[] GetEquipmentSlots(bool onlyActive = true)
	{
		return (from slot in slots
			where slot.IsEquipmentSlot && (!onlyActive || slot.IsActive)
			orderby slot.EquipmentIndex
			select slot).ToArray();
	}

	public static Slot[] GetQuickSlots()
	{
		return Array.FindAll(slots, (Slot slot) => slot.IsQuickSlot);
	}

	public static Slot[] GetFoodSlots()
	{
		return Array.FindAll(slots, (Slot slot) => slot.IsFoodSlot);
	}

	public static Slot[] GetAmmoSlots()
	{
		return Array.FindAll(slots, (Slot slot) => slot.IsAmmoSlot);
	}

	public static Slot[] GetMiscSlots()
	{
		return Array.FindAll(slots, (Slot slot) => slot.IsMiscSlot);
	}

	public static Slot[] GetCustomSlots(bool onlyActive = true)
	{
		return Array.FindAll(slots, (Slot slot) => slot.IsCustomSlot && (!onlyActive || slot.IsActive));
	}

	public static Slot[] GetInactiveSlots()
	{
		return Array.FindAll(slots, (Slot slot) => !slot.IsActive);
	}

	public static bool TryGetSavedPlayerSlot(ItemDrop.ItemData item, out Slot slot)
	{
		slot = null;
		if (item?.m_customData != null && item.m_customData.TryGetValue(AllInOne.SaveKeys.ExtraSlotsEquippedBy, out var value) && item.m_customData.TryGetValue(AllInOne.SaveKeys.ExtraSlotsEquippedSlot, out var value2) && value == CurrentPlayerProfile?.GetPlayerID().ToString() && (slot = API.FindSlot(value2)) != null)
		{
			return true;
		}
		return false;
	}

	public static bool TryFindFreeSlotForItem(ItemDrop.ItemData item, out Slot slot)
	{
		slot = null;
		if (item?.m_shared == null)
		{
			return false;
		}
		if (TryGetSavedPlayerSlot(item, out var slot2) && slot2.IsActive && slot2.ItemFits(item) && (slot2.IsFree || item == slot2.Item))
		{
			slot = slot2;
			return true;
		}
		int num = Array.FindIndex(slots, (Slot slot3) => slot3.IsCustomSlot && slot3.IsActive && slot3.IsFree && slot3.ItemFits(item));
		if (num == -1)
		{
			num = Array.FindIndex(slots, (Slot slot3) => slot3.IsActive && slot3.IsFree && slot3.ItemFits(item));
		}
		if (num == -1)
		{
			return false;
		}
		slot = slots[num];
		return true;
	}

	private static Slot FindEquipmentSlotByCustomFallback(ItemDrop.ItemData item, Func<Slot, bool> predicate)
	{
		Slot[] equipmentSlots = GetEquipmentSlots();
		Slot slot = equipmentSlots.FirstOrDefault((Slot slot2) => slot2.IsCustomSlot && predicate(slot2));
		if (slot != null)
		{
			return slot;
		}
		if (IsCustomSlotItem(item) && !ExtraSlots.customSlotItemsCanUseRegularEquipmentSlots.Value)
		{
			return null;
		}
		return equipmentSlots.FirstOrDefault((Slot slot2) => !slot2.IsCustomSlot && predicate(slot2));
	}

	public static bool TryFindFreeEquipmentSlotForItem(ItemDrop.ItemData item, out Slot slot)
	{
		slot = null;
		if (item?.m_shared == null)
		{
			return false;
		}
		if (TryGetSavedPlayerSlot(item, out var slot2) && slot2.IsActive && slot2.IsEquipmentSlot && slot2.ItemFits(item) && (slot2.IsFree || item == slot2.Item))
		{
			slot = slot2;
			return true;
		}
		slot = FindEquipmentSlotByCustomFallback(item, (Slot slot3) => slot3.IsFree && slot3.ItemFits(item));
		return slot != null;
	}

	public static bool TryFindFirstUnequippedSlotForItem(ItemDrop.ItemData item, out Slot slot)
	{
		slot = null;
		if (item?.m_shared == null)
		{
			return false;
		}
		if (TryGetSavedPlayerSlot(item, out var slot2) && slot2.IsActive && slot2.IsEquipmentSlot && slot2.ItemFits(item) && ((slot2.Item != null && !CurrentPlayer.IsItemEquiped(slot2.Item)) || item == slot2.Item))
		{
			slot = slot2;
			return true;
		}
		slot = FindEquipmentSlotByCustomFallback(item, (Slot slot3) => !slot3.IsFree && slot3.ItemFits(item) && !CurrentPlayer.IsItemEquiped(slot3.Item));
		return slot != null;
	}

	public static bool TryMakeFreeSpaceInPlayerInventory(bool tryFindRegularInventorySlot, out Vector2i gridPos)
	{
		return PlayerInventoryOperations.TryMakeFreeSpaceInPlayerInventory(tryFindRegularInventorySlot, out gridPos);
	}

	public static bool HaveEmptyQuickSlot()
	{
		return slots.Any((Slot slot) => slot.IsFreeQuickSlot());
	}

	public static int GetEmptyQuickSlots()
	{
		return slots.Count((Slot slot) => slot.IsFreeQuickSlot());
	}

	public static Vector2i FindEmptyQuickSlot()
	{
		Slot slot;
		return TryFindEmptyQuickSlot(out slot) ? slot.GridPosition : emptyPosition;
	}

	public static bool TryFindEmptyQuickSlot(out Slot slot)
	{
		slot = slots.FirstOrDefault((Slot slot2) => slot2.IsFreeQuickSlot());
		return slot != null;
	}

	internal static void SaveLastEquippedSlotsToItems()
	{
		if (!Game.instance)
		{
			return;
		}
		long playerID = Game.instance.GetPlayerProfile().GetPlayerID();
		int num = 0;
		Slot[] array = slots;
		foreach (Slot slot in array)
		{
			ItemDrop.ItemData item = slot.Item;
			if (item != null)
			{
				item.m_customData[AllInOne.SaveKeys.ExtraSlotsEquippedBy] = playerID.ToString();
				item.m_customData[AllInOne.SaveKeys.ExtraSlotsEquippedSlot] = slot.ID;
				num++;
			}
		}
		if (num > 0)
		{
			ExtraSlots.LogDebug($"Last slot was saved for {num} items at extra slots. Player ID: {playerID}");
		}
	}

	internal static void SaveLastEquippedWeaponShieldToItems(Player player)
	{
		long playerID = Game.instance.GetPlayerProfile().GetPlayerID();
		if (player.LeftItem != null)
		{
			player.LeftItem.m_customData[AllInOne.SaveKeys.ExtraSlotsEquippedWeaponShield] = playerID.ToString();
		}
		if (player.RightItem != null)
		{
			player.RightItem.m_customData[AllInOne.SaveKeys.ExtraSlotsEquippedWeaponShield] = playerID.ToString();
		}
		if (player.LeftItem != null || player.RightItem != null)
		{
			ExtraSlots.LogDebug(string.Format("Last equpped weapon/shield was saved to {0}{1}. Player ID: {2}", (player.LeftItem != null) ? (player.LeftItem.m_shared.m_name + " ") : "", (player.RightItem != null) ? player.RightItem.m_shared.m_name : "", playerID));
		}
	}

	internal static void PruneLastEquippedSlotFromItem(ItemDrop.ItemData item)
	{
		PruneLastEquippeWeaponShieldFromItem(item);
		if (item != null && item.m_customData.ContainsKey(AllInOne.SaveKeys.ExtraSlotsEquippedSlot))
		{
			item.m_customData.Remove(AllInOne.SaveKeys.ExtraSlotsEquippedBy);
			item.m_customData.Remove(AllInOne.SaveKeys.ExtraSlotsEquippedSlot);
			ExtraSlots.LogDebug($"{item.m_shared.m_name} {item.m_gridPos} pruned last taken slot");
		}
	}

	internal static void PruneLastEquippeWeaponShieldFromItem(ItemDrop.ItemData item)
	{
		if (item != null && item.m_customData.Remove(AllInOne.SaveKeys.ExtraSlotsEquippedWeaponShield))
		{
			ExtraSlots.LogDebug($"{item.m_shared.m_name} {item.m_gridPos} pruned last equipped weapon/shield");
		}
	}

	private static string KeyTextOr(string customText, KeyboardShortcut key, string fallbackLabel)
	{
		return (!string.IsNullOrEmpty(customText)) ? customText : (key.Equals(KeyboardShortcut.Empty) ? fallbackLabel : key.ToString());
	}

	public static string GetQuickSlot1Text()
	{
		return string.IsNullOrEmpty(ExtraSlots.quickSlotHotKey1Text.Value) ? ExtraSlots.quickSlotHotKey1.Value.ToString() : ExtraSlots.quickSlotHotKey1Text.Value;
	}

	public static string GetQuickSlot2Text()
	{
		return string.IsNullOrEmpty(ExtraSlots.quickSlotHotKey2Text.Value) ? ExtraSlots.quickSlotHotKey2.Value.ToString() : ExtraSlots.quickSlotHotKey2Text.Value;
	}

	public static string GetQuickSlot3Text()
	{
		return string.IsNullOrEmpty(ExtraSlots.quickSlotHotKey3Text.Value) ? ExtraSlots.quickSlotHotKey3.Value.ToString() : ExtraSlots.quickSlotHotKey3Text.Value;
	}

	public static string GetQuickSlot4Text()
	{
		return string.IsNullOrEmpty(ExtraSlots.quickSlotHotKey4Text.Value) ? ExtraSlots.quickSlotHotKey4.Value.ToString() : ExtraSlots.quickSlotHotKey4Text.Value;
	}

	public static string GetQuickSlot5Text()
	{
		return string.IsNullOrEmpty(ExtraSlots.quickSlotHotKey5Text.Value) ? ExtraSlots.quickSlotHotKey5.Value.ToString() : ExtraSlots.quickSlotHotKey5Text.Value;
	}

	public static string GetQuickSlot6Text()
	{
		return string.IsNullOrEmpty(ExtraSlots.quickSlotHotKey6Text.Value) ? ExtraSlots.quickSlotHotKey6.Value.ToString() : ExtraSlots.quickSlotHotKey6Text.Value;
	}

	private static string GetQuickSlot1Label()
	{
		return ExtraSlots.quickSlotsShowLabel.Value ? GetQuickSlot1Text() : "";
	}

	private static string GetQuickSlot2Label()
	{
		return ExtraSlots.quickSlotsShowLabel.Value ? GetQuickSlot2Text() : "";
	}

	private static string GetQuickSlot3Label()
	{
		return ExtraSlots.quickSlotsShowLabel.Value ? GetQuickSlot3Text() : "";
	}

	private static string GetQuickSlot4Label()
	{
		return ExtraSlots.quickSlotsShowLabel.Value ? GetQuickSlot4Text() : "";
	}

	private static string GetQuickSlot5Label()
	{
		return ExtraSlots.quickSlotsShowLabel.Value ? GetQuickSlot5Text() : "";
	}

	private static string GetQuickSlot6Label()
	{
		return ExtraSlots.quickSlotsShowLabel.Value ? GetQuickSlot6Text() : "";
	}

	private static bool IsQuickSlot1Available()
	{
		return IsQuickSlotAvailable(0);
	}

	private static bool IsQuickSlot2Available()
	{
		return IsQuickSlotAvailable(1);
	}

	private static bool IsQuickSlot3Available()
	{
		return IsQuickSlotAvailable(2);
	}

	private static bool IsQuickSlot4Available()
	{
		return IsQuickSlotAvailable(3);
	}

	private static bool IsQuickSlot5Available()
	{
		return IsQuickSlotAvailable(4);
	}

	private static bool IsQuickSlot6Available()
	{
		return IsQuickSlotAvailable(5);
	}

	private static KeyboardShortcut GetQuickSlot1Key()
	{
		return ExtraSlots.quickSlotHotKey1.Value;
	}

	private static KeyboardShortcut GetQuickSlot2Key()
	{
		return ExtraSlots.quickSlotHotKey2.Value;
	}

	private static KeyboardShortcut GetQuickSlot3Key()
	{
		return ExtraSlots.quickSlotHotKey3.Value;
	}

	private static KeyboardShortcut GetQuickSlot4Key()
	{
		return ExtraSlots.quickSlotHotKey4.Value;
	}

	private static KeyboardShortcut GetQuickSlot5Key()
	{
		return ExtraSlots.quickSlotHotKey5.Value;
	}

	private static KeyboardShortcut GetQuickSlot6Key()
	{
		return ExtraSlots.quickSlotHotKey6.Value;
	}

	public static string GetAmmoSlot1Text()
	{
		return KeyTextOr(ExtraSlots.ammoSlotHotKey1Text.Value, ExtraSlots.ammoSlotHotKey1.Value, "$exsl_slot_ammo_label");
	}

	public static string GetAmmoSlot2Text()
	{
		return KeyTextOr(ExtraSlots.ammoSlotHotKey2Text.Value, ExtraSlots.ammoSlotHotKey2.Value, "$exsl_slot_ammo_label");
	}

	public static string GetAmmoSlot3Text()
	{
		return KeyTextOr(ExtraSlots.ammoSlotHotKey3Text.Value, ExtraSlots.ammoSlotHotKey3.Value, "$exsl_slot_ammo_label");
	}

	public static string GetFoodSlot1Text()
	{
		return KeyTextOr(ExtraSlots.foodSlotHotKey1Text.Value, ExtraSlots.foodSlotHotKey1.Value, "$exsl_slot_food_label");
	}

	public static string GetFoodSlot2Text()
	{
		return KeyTextOr(ExtraSlots.foodSlotHotKey2Text.Value, ExtraSlots.foodSlotHotKey2.Value, "$exsl_slot_food_label");
	}

	public static string GetFoodSlot3Text()
	{
		return KeyTextOr(ExtraSlots.foodSlotHotKey3Text.Value, ExtraSlots.foodSlotHotKey3.Value, "$exsl_slot_food_label");
	}

	private static string GetMiscSlotLabel()
	{
		return ExtraSlots.miscSlotsShowLabel.Value ? "$exsl_slot_misc_label" : "";
	}

	private static string GetAmmoSlot1Label()
	{
		return ExtraSlots.ammoSlotsShowLabel.Value ? GetAmmoSlot1Text() : "";
	}

	private static string GetAmmoSlot2Label()
	{
		return ExtraSlots.ammoSlotsShowLabel.Value ? GetAmmoSlot2Text() : "";
	}

	private static string GetAmmoSlot3Label()
	{
		return ExtraSlots.ammoSlotsShowLabel.Value ? GetAmmoSlot3Text() : "";
	}

	private static KeyboardShortcut GetAmmoSlot1Key()
	{
		return ExtraSlots.ammoSlotHotKey1.Value;
	}

	private static KeyboardShortcut GetAmmoSlot2Key()
	{
		return ExtraSlots.ammoSlotHotKey2.Value;
	}

	private static KeyboardShortcut GetAmmoSlot3Key()
	{
		return ExtraSlots.ammoSlotHotKey3.Value;
	}

	private static string GetFoodSlot1Label()
	{
		return ExtraSlots.foodSlotsShowLabel.Value ? GetFoodSlot1Text() : "";
	}

	private static string GetFoodSlot2Label()
	{
		return ExtraSlots.foodSlotsShowLabel.Value ? GetFoodSlot2Text() : "";
	}

	private static string GetFoodSlot3Label()
	{
		return ExtraSlots.foodSlotsShowLabel.Value ? GetFoodSlot3Text() : "";
	}

	private static KeyboardShortcut GetFoodSlot1Key()
	{
		return ExtraSlots.foodSlotHotKey1.Value;
	}

	private static KeyboardShortcut GetFoodSlot2Key()
	{
		return ExtraSlots.foodSlotHotKey2.Value;
	}

	private static KeyboardShortcut GetFoodSlot3Key()
	{
		return ExtraSlots.foodSlotHotKey3.Value;
	}

	private static bool IsUtilitySlot1Available()
	{
		return IsExtraUtilitySlotAvailable(0);
	}

	private static bool IsUtilitySlot2Available()
	{
		return IsExtraUtilitySlotAvailable(1);
	}

	private static bool IsUtilitySlot3Available()
	{
		return IsExtraUtilitySlotAvailable(2);
	}

	private static bool IsUtilitySlot4Available()
	{
		return IsExtraUtilitySlotAvailable(3);
	}

	internal static void InitializeSlots()
	{
		int index = 0;
		AddHotkeySlot("Quick1", GetQuickSlot1Label, null, IsQuickSlot1Available, GetQuickSlot1Key, GetQuickSlot1Text);
		AddHotkeySlot("Quick2", GetQuickSlot2Label, null, IsQuickSlot2Available, GetQuickSlot2Key, GetQuickSlot2Text);
		AddHotkeySlot("Quick3", GetQuickSlot3Label, null, IsQuickSlot3Available, GetQuickSlot3Key, GetQuickSlot3Text);
		AddHotkeySlot("Quick4", GetQuickSlot4Label, null, IsQuickSlot4Available, GetQuickSlot4Key, GetQuickSlot4Text);
		AddHotkeySlot("Quick5", GetQuickSlot5Label, null, IsQuickSlot5Available, GetQuickSlot5Key, GetQuickSlot5Text);
		AddHotkeySlot("Quick6", GetQuickSlot6Label, null, IsQuickSlot6Available, GetQuickSlot6Key, GetQuickSlot6Text);
		AddSlot("Misc1", GetMiscSlotLabel, IsMiscSlotItem, IsFirstMiscSlotAvailable);
		AddSlot("Misc2", GetMiscSlotLabel, IsMiscSlotItem, IsSecondMiscSlotAvailable);
		AddHotkeySlot("Ammo1", GetAmmoSlot1Label, IsAmmoSlotItem, IsAmmoSlotAvailable, GetAmmoSlot1Key, GetAmmoSlot1Text);
		AddHotkeySlot("Ammo2", GetAmmoSlot2Label, IsAmmoSlotItem, IsAmmoSlotAvailable, GetAmmoSlot2Key, GetAmmoSlot2Text);
		AddHotkeySlot("Ammo3", GetAmmoSlot3Label, IsAmmoSlotItem, IsAmmoSlotAvailable, GetAmmoSlot3Key, GetAmmoSlot3Text);
		AddHotkeySlot("Food1", GetFoodSlot1Label, IsFoodSlotItem, IsFoodSlotAvailable, GetFoodSlot1Key, GetFoodSlot1Text);
		AddHotkeySlot("Food2", GetFoodSlot2Label, IsFoodSlotItem, IsFoodSlotAvailable, GetFoodSlot2Key, GetFoodSlot2Text);
		AddHotkeySlot("Food3", GetFoodSlot3Label, IsFoodSlotItem, IsFoodSlotAvailable, GetFoodSlot3Key, GetFoodSlot3Text);
		AddSlot("ExtraUtility1", () => "$exsl_slot_equipment_utility_label", IsUtilitySlotItem, IsUtilitySlot1Available);
		AddSlot("ExtraUtility2", () => "$exsl_slot_equipment_utility_label", IsUtilitySlotItem, IsUtilitySlot2Available);
		AddSlot("Helmet", () => "$exsl_slot_equipment_helmet_label", IsHelmetSlotItem, () => ExtraSlots.regularEquipmentSlotsEnabled.Value && SlotsProgression.IsHelmetSlotKnown());
		AddSlot("Chest", () => "$exsl_slot_equipment_chest_label", IsChestSlotItem, () => ExtraSlots.regularEquipmentSlotsEnabled.Value && SlotsProgression.IsChestSlotKnown());
		AddSlot("Legs", () => "$exsl_slot_equipment_legs_label", IsLegsSlotItem, () => ExtraSlots.regularEquipmentSlotsEnabled.Value && SlotsProgression.IsLegsSlotKnown());
		AddSlot("Shoulder", () => "$exsl_slot_equipment_shoulders_label", IsShoulderSlotItem, () => ExtraSlots.regularEquipmentSlotsEnabled.Value && SlotsProgression.IsShoulderSlotKnown());
		AddSlot("Utility", () => "$exsl_slot_equipment_utility_label", IsUtilitySlotItem, () => ExtraSlots.regularEquipmentSlotsEnabled.Value && SlotsProgression.IsUtilitySlotKnown());
		AddSlot("ExtraUtility3", () => "$exsl_slot_equipment_utility_label", IsUtilitySlotItem, IsUtilitySlot3Available);
		AddSlot("ExtraUtility4", () => "$exsl_slot_equipment_utility_label", IsUtilitySlotItem, IsUtilitySlot4Available);
		AddSlot("Trinket", () => "$exsl_slot_equipment_trinket_label", IsTrinketSlotItem, () => ExtraSlots.regularEquipmentSlotsEnabled.Value && SlotsProgression.IsTrinketSlotKnown());
		CustomSlot.customSlotStartingIndex = index;
		for (int num = index; num < CoinIndex; num++)
		{
			AddSlot("Empty", () => "", (ItemDrop.ItemData item) => false, () => false);
		}
		AddSlot("Coins", () => "$exsl_slot_coins", IsCoin, () => ExtraSlots.coinSlotEnabled.Value);
		if (ExtraSlots.IsDedicated)
		{
			// Register slot IDs and predicates for the public API without creating any UI.
			UpdateServerLayout();
			ExtraSlots.extraRows.SettingChanged += (_, _) => UpdateServerLayout();
			foreach (var entry in new[] { ExtraSlots.miscSlotsItemList, ExtraSlots.miscSlotsItemBlackList,
				ExtraSlots.ammoSlotsItemList, ExtraSlots.ammoSlotsItemBlackList, ExtraSlots.foodSlotsItemList, ExtraSlots.foodSlotsItemBlackList })
				entry.SettingChanged += (_, _) => UpdateCustomItemLists();
			return;
		}
		UpdateSlotsGridPosition();
		UpdateCustomItemLists();
		QuickSlotsHotBar.UpdateSlots();
		AmmoSlotsHotBar.UpdateSlots();
		FoodSlotsHotBar.UpdateSlots();
		EquipmentPanel.UpdateSlotsCount();
		void AddHotkeySlot(string id, Func<string> getName, Func<ItemDrop.ItemData, bool> itemIsValid, Func<bool> isActive, Func<KeyboardShortcut> getShortcut, Func<string> getShortcutText)
		{
			slots[index] = new Slot(id, index, getName, itemIsValid, isActive, getShortcut, getShortcutText);
			index++;
		}
		void AddSlot(string id, Func<string> getName, Func<ItemDrop.ItemData, bool> itemIsValid, Func<bool> isActive)
		{
			slots[index] = new Slot(id, index, getName, itemIsValid, isActive);
			index++;
		}
	}

	internal static void UpdateServerLayout()
	{
		foreach (var slot in slots) slot.UpdateGridPosition(moveResident: false);
		UpdateCustomItemLists();
	}

	internal static void UpdateCustomItemLists()
	{
		UpdateMiscSlotCustomItemList();
		UpdateAmmoSlotCustomItemList();
		UpdateFoodSlotCustomItemList();
	}

	internal static bool IsQuickSlotAvailable(int index)
	{
		return ExtraSlots.quickSlotsAmount.Value > index && SlotsProgression.IsQuickSlotKnown(index) && (index == 0 || IsQuickSlotAvailable(index - 1));
	}

	internal static bool IsExtraUtilitySlotAvailable(int index)
	{
		return ExtraSlots.extraUtilitySlotsAmount.Value > index && SlotsProgression.IsUtilitySlotKnown() && SlotsProgression.IsExtraUtilitySlotKnown(index) && (index == 0 || IsExtraUtilitySlotAvailable(index - 1));
	}

	internal static bool IsFirstMiscSlotAvailable()
	{
		return IsQuickSlotAvailable(0) && ExtraSlots.miscSlotsEnabled.Value && (IsFoodSlotAvailable() || IsAmmoSlotAvailable()) && SlotsProgression.IsAnyGlobalKeyActive(ExtraSlots.miscSlotsGlobalKey.Value);
	}

	internal static bool IsSecondMiscSlotAvailable()
	{
		return IsQuickSlotAvailable(0) && ExtraSlots.miscSlotsEnabled.Value && IsFoodSlotAvailable() && IsAmmoSlotAvailable() && SlotsProgression.IsAnyGlobalKeyActive(ExtraSlots.miscSlotsGlobalKey.Value);
	}

	internal static bool IsFoodSlotAvailable()
	{
		return ExtraSlots.foodSlotsEnabled.Value && SlotsProgression.IsAnyGlobalKeyActive(ExtraSlots.foodSlotsGlobalKey.Value) && SlotsProgression.IsFoodSlotKnown();
	}

	internal static bool IsAmmoSlotAvailable()
	{
		return ExtraSlots.ammoSlotsEnabled.Value && SlotsProgression.IsAnyGlobalKeyActive(ExtraSlots.ammoSlotsGlobalKey.Value) && SlotsProgression.IsAmmoSlotKnown();
	}

	internal static bool IsExtraRowAvailable(int index)
	{
		return ExtraSlots.extraRows.Value > index && SlotsProgression.IsExtraRowKnown(index) && (index == -3 || IsExtraRowAvailable(index - 1));
	}

	internal static int GetExtraRows()
	{
		for (int num = ExtraSlots.extraRows.Value - 1; num >= -3; num--)
		{
			if (IsExtraRowAvailable(num))
			{
				return num + 1;
			}
		}
		return -3;
	}

	internal static void UpdateSlotsGridPosition(bool moveResidents = true)
	{
		using (PlayerInventoryOperations.Batch(PlayerInventory))
		{
			ClearCachedItems();
			if (moveResidents)
			{
				slots.Do(delegate(Slot slot)
				{
					slot.CacheItem();
				});
			}
			slots.Do(delegate(Slot slot)
			{
				slot.UpdateGridPosition(moveResidents);
			});
			ClearCachedItems();
			InventoryInteraction.UpdatePlayerInventorySize();
			ItemsSlotsValidation.ValidateItems();
			ItemsSlotsValidation.ValidateSlots();
			ItemsSlotsValidation.Validate();
		}
	}

	internal static void UpdateMiscSlotCustomItemList()
	{
		AddItemsToList(ExtraSlots.miscSlotsItemList, miscItemsList);
		miscItemsList.Add("$item_coins");
		AddItemsToList(ExtraSlots.miscSlotsItemBlackList, miscItemsBlackList);
	}

	internal static void UpdateAmmoSlotCustomItemList()
	{
		AddItemsToList(ExtraSlots.ammoSlotsItemList, ammoItemsList);
		AddItemsToList(ExtraSlots.ammoSlotsItemBlackList, ammoItemsBlackList);
	}

	internal static void UpdateFoodSlotCustomItemList()
	{
		AddItemsToList(ExtraSlots.foodSlotsItemList, foodItemsList);
		AddItemsToList(ExtraSlots.foodSlotsItemBlackList, foodItemsBlackList);
	}

	internal static void AddItemsToList(ConfigEntry<string> configEntry, HashSet<string> strings)
	{
		strings.Clear();
		configEntry.Value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Do(delegate(string item)
		{
			strings.Add(item.GetItemName());
		});
	}

	public static bool IsEquipmentSlotItem(ItemDrop.ItemData item)
	{
		return item?.m_shared != null && slots.Any((Slot slot) => slot.IsEquipmentSlot && slot.IsActive && slot.ItemFits(item));
	}

	public static bool IsAmmoSlotItem(ItemDrop.ItemData item)
	{
		return item?.m_shared != null && !ammoItemsBlackList.Contains(item.m_shared.m_name) && (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Ammo || ammoItemsList.Contains(item.m_shared.m_name) || (ExtraSlots.ammoSlotsAllowThrowables.Value && IsThrowable(item.m_shared)));
		static bool IsThrowable(ItemDrop.ItemData.SharedData sharedData)
		{
			return sharedData.m_itemType == ItemDrop.ItemData.ItemType.OneHandedWeapon && sharedData.m_animationState == ItemDrop.ItemData.AnimationState.Unarmed && sharedData.m_attack?.m_attackAnimation == "throw_bomb";
		}
	}

	internal static bool IsCoin(ItemDrop.ItemData item) => item?.m_shared?.m_name == "$item_coins" &&
		(!item.m_dropPrefab || item.m_dropPrefab.name == "Coins");

	public static bool IsMiscSlotItem(ItemDrop.ItemData item)
	{
		return item?.m_shared != null && !miscItemsBlackList.Contains(item.m_shared.m_name) && (item.m_shared.m_questItem || item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trophy || item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Misc || item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Fish || miscItemsList.Contains(item.m_shared.m_name));
	}

	public static bool IsFoodSlotItem(ItemDrop.ItemData item)
	{
		return item?.m_shared != null && !foodItemsBlackList.Contains(item.m_shared.m_name) && ((item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Consumable && (item.m_shared.m_food > 0f || item.m_shared.m_foodStamina > 0f || item.m_shared.m_foodEitr > 0f || item.m_shared.m_isDrink || (item.m_shared.m_consumeStatusEffect is SE_Stats sE_Stats && sE_Stats.m_healthOverTime + sE_Stats.m_staminaOverTime + sE_Stats.m_eitrOverTime > 0f))) || foodItemsList.Contains(item.m_shared.m_name));
	}

	public static bool IsHelmetSlotItem(ItemDrop.ItemData item)
	{
		return item?.m_shared != null && item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Helmet;
	}

	public static bool IsChestSlotItem(ItemDrop.ItemData item)
	{
		return item?.m_shared != null && item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Chest;
	}

	public static bool IsLegsSlotItem(ItemDrop.ItemData item)
	{
		return item?.m_shared != null && item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Legs;
	}

	public static bool IsShoulderSlotItem(ItemDrop.ItemData item)
	{
		return item?.m_shared != null && item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shoulder;
	}

	public static bool IsUtilitySlotItem(ItemDrop.ItemData item)
	{
		return item?.m_shared != null && item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Utility;
	}

	public static bool IsCustomSlotItem(ItemDrop.ItemData item)
	{
		// Gear dragging can check every bag item. Don't materialize a new
		// custom-slot array and predicate closure for each one.
		if (item?.m_shared == null) return false;
		foreach (var slot in slots)
			if (slot.IsCustomSlot && slot.IsActive && slot.ItemFits(item)) return true;
		return false;
	}

	public static bool IsTrinketSlotItem(ItemDrop.ItemData item)
	{
		return item?.m_shared != null && item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trinket;
	}

	public static bool IsGridPositionASlot(Vector2i gridPos)
	{
		return gridPos.y >= InventoryHeightPlayer;
	}

	public static bool IsItemInSlot(ItemDrop.ItemData item)
	{
		return item != null && IsGridPositionASlot(item.m_gridPos);
	}

	public static bool IsItemInEquipmentSlot(ItemDrop.ItemData item)
	{
		return GetItemSlot(item)?.IsEquipmentSlot ?? false;
	}

	public static Slot GetSlotInGrid(Vector2i pos)
	{
		if (!IsGridPositionASlot(pos))
		{
			return null;
		}
		Slot[] array = slots;
		foreach (Slot slot in array)
		{
			if (slot.GridPosition == pos)
			{
				return slot;
			}
		}
		return null;
	}

	public static Slot GetItemSlot(ItemDrop.ItemData item)
	{
		if (!IsItemInSlot(item))
		{
			return null;
		}
		if (PlayerInventory == null || !PlayerInventory.ContainsItem(item))
		{
			return null;
		}
		Slot[] array = slots;
		foreach (Slot slot in array)
		{
			if (slot.GridPosition == item.m_gridPos)
			{
				return slot;
			}
		}
		return null;
	}

	public static bool IsSameSlotType(Slot a, Slot b)
	{
		return a.IsEquipmentSlot == b.IsEquipmentSlot && a.IsFoodSlot == b.IsFoodSlot && a.IsQuickSlot == b.IsQuickSlot && a.IsAmmoSlot == b.IsAmmoSlot && a.IsMiscSlot == b.IsMiscSlot && a.IsCoinSlot == b.IsCoinSlot;
	}

	internal static void ClearCachedItems()
	{
		cachedItems.Clear();
	}
}
