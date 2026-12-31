using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.InventoryFeatures;

public static class TombStoneInteraction
{
	internal static bool ServerPatch(Type type) =>
		type == typeof(Container_UpdateRows_PreserveTombstoneDimensions)
		|| type == typeof(Container_Save_PersistTombstoneDimensions)
		|| type == typeof(Container_Load_PreserveTombstoneState)
		|| type == typeof(Container_Awake_TombstoneContainerHeightAdjustment)
		|| type == typeof(TombStone_Setup_PersistDimensions)
		|| type == typeof(DeferredTombstone.GraveAccess)
		|| type == typeof(DeferredTombstone.TombStone_UpdateDespawn_PreserveOpaqueDeferred);

	private class KeptItem
	{
		public ItemDrop.ItemData item;

		public bool wasEquipped;
	}

	[HarmonyPatch(typeof(TombStone), "OnTakeAllSuccess")]
	private static class TombStone_OnTakeAllSuccess_AutoEquip
	{
		private static void Postfix(TombStone __instance)
		{
			if (Slots.PlayerInventory != null)
			{
				Slots.CurrentPlayer?.StartCoroutine(AutoEquipItemsOnTombstoneTakeAll());
			}
		}
	}

	[HarmonyPatch(typeof(FloatingTerrain), "OnDestroy")]
	private static class FloatingTerrain_OnDestroy_DisableTombstonePickupDummy
	{
		private static void Prefix(FloatingTerrain __instance)
		{
			if (!(__instance == null) && !(__instance.GetComponentInParent<TombStone>() == null))
			{
				if ((bool)__instance.m_dummyCollider)
				{
					__instance.m_dummyCollider.enabled = false;
				}
				if ((bool)__instance.m_dummyBody)
				{
					__instance.m_dummyBody.detectCollisions = false;
				}
				if ((bool)__instance.m_dummy)
				{
					__instance.m_dummy.gameObject.SetActive(value: false);
				}
				else if ((bool)__instance.m_dummyBody)
				{
					__instance.m_dummyBody.gameObject.SetActive(value: false);
				}
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnTakeAll")]
	private static class InventoryGui_OnTakeAll_TombstoneAutoEquip
	{
		private static void Prefix(InventoryGui __instance, ref long __state)
		{
			__state = -1L;
			if (SlotSettings.slotsTombstoneAutoEquipManualTakeAll.Value && !(__instance.m_currentContainer == null) && !(__instance.m_currentContainer.GetComponentInParent<TombStone>() == null))
			{
				__state = ((IEnumerable<ItemDrop.ItemData>)__instance.m_currentContainer.GetInventory().GetAllItems()).Sum((Func<ItemDrop.ItemData, long>)((ItemDrop.ItemData item) => item.m_stack));
			}
		}

		private static void Postfix(InventoryGui __instance, long __state)
		{
			if (__state >= 0 && !(__instance.m_currentContainer == null))
			{
				long num = ((IEnumerable<ItemDrop.ItemData>)__instance.m_currentContainer.GetInventory().GetAllItems()).Sum((Func<ItemDrop.ItemData, long>)((ItemDrop.ItemData item) => item.m_stack));
				if (num < __state)
				{
					Slots.CurrentPlayer?.StartCoroutine(AutoEquipItemsOnTombstoneTakeAll());
				}
			}
		}
	}

	[HarmonyPatch(typeof(Container), "UpdateRows")]
	private static class Container_UpdateRows_PreserveTombstoneDimensions
	{
		private static void Prefix(Container __instance)
		{
			if (__instance.m_inventory != null && (bool)__instance.GetComponentInParent<TombStone>())
			{
				__instance.m_width = Math.Max(__instance.m_width, __instance.m_inventory.m_width);
				__instance.m_height = Math.Max(__instance.m_height, __instance.m_inventory.m_height);
			}
		}
	}

	[HarmonyPatch(typeof(Container), "Save")]
	private static class Container_Save_PersistTombstoneDimensions
	{
		private static void Prefix(Container __instance)
		{
			if (__instance.m_inventory != null)
			{
				PersistTombstoneDimensions(__instance, __instance.m_inventory.m_width, __instance.m_inventory.m_height);
			}
		}
	}

	[HarmonyPatch(typeof(Container), "Load")]
	private static class Container_Load_PreserveTombstoneState
	{
		private sealed class LoadState
		{
			internal bool Loading;

			internal uint Revision;

			internal int Width;

			internal int Height;

			internal List<ItemDrop.ItemData> Items;
		}

		private static void Prefix(Container __instance, out LoadState __state)
		{
			__state = null;
			if (__instance.m_inventory != null && !__instance.m_inUse)
			{
				ZNetView nview = __instance.m_nview;
				if ((object)nview != null && nview.IsValid() && (bool)__instance.GetComponentInParent<TombStone>() && __instance.m_lastRevision != __instance.m_nview.GetZDO().DataRevision)
				{
					__state = new LoadState
					{
						Loading = __instance.m_loading,
						Revision = __instance.m_lastRevision,
						Width = __instance.m_inventory.m_width,
						Height = __instance.m_inventory.m_height,
						Items = new List<ItemDrop.ItemData>(__instance.m_inventory.m_inventory)
					};
				}
			}
		}

		[HarmonyPriority(0)]
		private static void Finalizer(Container __instance, LoadState __state, Exception __exception)
		{
			if (__state != null)
			{
				__instance.m_loading = __state.Loading;
				if (__exception != null)
				{
					__instance.m_inventory.m_inventory.Clear();
					__instance.m_inventory.m_inventory.AddRange(__state.Items);
					__instance.m_inventory.m_width = __state.Width;
					__instance.m_inventory.m_height = __state.Height;
					__instance.m_lastRevision = __state.Revision;
					__instance.m_inventory.UpdateTotalWeight();
				}
			}
		}
	}

	[HarmonyPatch(typeof(Container), "Awake")]
	private static class Container_Awake_TombstoneContainerHeightAdjustment
	{
		private static void Prefix(Container __instance)
		{
			if (__instance.m_name == "Grave" || (bool)__instance.GetComponentInParent<TombStone>())
			{
				// An unattended grave can belong to a character with the maximum nine native rows.
				int capacity = SlotSettings.IsDedicated
					? (9 + Math.Max(0, SlotSettings.extraRows.Value)) * Slots.VanillaInventoryWidth + Slots.slots.Length
					: Slots.InventorySizeFull;
				int targetInventoryHeight = Slots.GetTargetInventoryHeight(capacity, Math.Max(1, __instance.m_width));
				if (targetInventoryHeight > __instance.m_height)
				{
					SlotSettings.LogDebug($"TombStone Container Awake height {__instance.m_height} -> {targetInventoryHeight}");
					__instance.m_height = targetInventoryHeight;
				}
				else
				{
					SlotSettings.LogDebug($"TombStone Container Awake current height {__instance.m_height}, target height {targetInventoryHeight}");
				}
			}
		}

		private static void Postfix(Container __instance)
		{
			if (!(__instance.GetComponentInParent<TombStone>() == null) && PersistTombstoneDimensions(__instance, __instance.m_width, __instance.m_height))
			{
				SlotSettings.LogDebug(string.Format("TombStone Container Awake dimensions {0}x{1} saved with {2}", __instance.m_width, __instance.m_height, "HasFields"));
			}
		}
	}

	[HarmonyPatch(typeof(TombStone), "Setup")]
	private static class TombStone_Setup_PersistDimensions
	{
		private static void Postfix(TombStone __instance)
		{
			Container container = ((__instance.m_container != null) ? __instance.m_container : __instance.GetComponent<Container>());
			if (container?.m_inventory != null)
			{
				PersistTombstoneDimensions(container, container.m_inventory.m_width, container.m_inventory.m_height);
			}
		}
	}

	[HarmonyPatch(typeof(TombStone), "Interact")]
	internal static class TombStone_Interact_AdjustHeightAndStopAutoPickup
	{
		[HarmonyPriority(800)]
		private static void Prefix(TombStone __instance, bool hold)
		{
			if (!hold)
			{
				int num = Mathf.Max(Slots.GetTargetInventoryHeight(Slots.InventorySizeFull, __instance.m_container.m_width), __instance.m_container.m_inventory?.m_height ?? 0);
				if (num > __instance.m_container.m_height)
				{
					SlotSettings.LogDebug($"TombStone Interact height {__instance.m_container.m_height} -> {num}. Existing items retained.");
					__instance.m_container.m_height = num;
					__instance.m_container.m_inventory.m_height = num;
				}
				PersistTombstoneDimensions(__instance.m_container, __instance.m_container.m_inventory?.m_width ?? __instance.m_container.m_width, __instance.m_container.m_inventory?.m_height ?? __instance.m_container.m_height);
			}
		}
	}

	[HarmonyPatch(typeof(TombStone), "EasyFitInInventory")]
	private static class TombStone_EasyFitInInventory_ExactSimulation
	{
		[HarmonyPostfix]
		private static void AllInOne_GraveCapacity(TombStone __instance, Player player, ref bool __result)
		{
			if (Slots.IsValidPlayer(player))
			{
				Inventory inventory = __instance.m_container?.GetInventory();
				Inventory inventory2 = player.GetInventory();
				if (inventory == null || inventory2 == null)
				{
					__result = false;
					return;
				}
				if (!PlayerInventoryOperations.CanFitItems(inventory.GetAllItems(), out var equipmentPlacements, out float coinDiscount))
				{
					__result = false;
					return;
				}
				__result = CarryWeight.Unlimited || inventory2.GetTotalWeight() + inventory.GetTotalWeight() - coinDiscount <=
					GetRecoveryMaxCarryWeight(player, __instance.m_lootStatusEffect, equipmentPlacements);
			}
		}
	}

	[HarmonyPatch(typeof(Character), "CheckDeath")]
	private static class Character_CheckDeath_OnDeathWrapping
	{
		[HarmonyPriority(800)]
		[HarmonyPrefix]
		private static void AllInOne_PrepareGrave(Character __instance)
		{
			if (Slots.IsValidPlayer(__instance) && !__instance.IsDead() && __instance.GetHealth() <= 0f && !TeamRevival.Held(__instance))
			{
				OnDeathPrefix((Player)__instance);
			}
		}

		[HarmonyFinalizer]
		[HarmonyPriority(0)]
		private static void Finalizer(Character __instance)
		{
			if (Slots.IsValidPlayer(__instance))
			{
				OnDeathPostfix((Player)__instance, "Character.CheckDeath.Finalizer");
			}
		}
	}

	[HarmonyPatch(typeof(Player), "OnDeath")]
	private static class Player_OnDeath_RestoreItemsToKeep
	{
		[HarmonyPriority(0)]
		private static void Postfix(Player __instance)
		{
			if (Slots.IsValidPlayer(__instance))
			{
				OnDeathPostfix(__instance, "Player.OnDeath.Postfix");
			}
		}

		[HarmonyFinalizer]
		[HarmonyPriority(0)]
		private static void Finalizer(Player __instance)
		{
			if (Slots.IsValidPlayer(__instance))
			{
				OnDeathPostfix(__instance, "Player.OnDeath.Finalizer");
			}
		}
	}

	private static readonly List<KeptItem> itemsToKeep = new List<KeptItem>();

	private static IDisposable keepItemsMutation;

	public static List<string> autoEquipItemList = new List<string>();

	public static List<string> autoEquipWhiteList = new List<string>();

	public static List<string> autoEquipBlackList = new List<string>();

	public static List<string> keepItemList = new List<string>();

	public static List<string> keepItemWhiteList = new List<string>();

	public static List<string> keepItemBlackList = new List<string>();

	public static readonly int AfterdeathGhost = "Afterdeath Ghost".GetStableHashCode();

	public static void UpdateItemLists()
	{
		UpdateItemList(autoEquipItemList, SlotSettings.slotsTombstoneAutoEquipItemList);
		UpdateItemList(autoEquipWhiteList, SlotSettings.slotsTombstoneAutoEquipWhiteList);
		UpdateItemList(autoEquipBlackList, SlotSettings.slotsTombstoneAutoEquipBlackList);
		UpdateItemList(keepItemList, SlotSettings.keepOnDeathItemList);
		UpdateItemList(keepItemWhiteList, SlotSettings.keepOnDeathWhiteList);
		UpdateItemList(keepItemBlackList, SlotSettings.keepOnDeathBlackList);
	}

	private static void UpdateItemList(List<string> list, ConfigEntry<string> config)
	{
		list.Clear();
		(from p in config.Value.Split(',')
			select p.GetItemName() into p
			where !string.IsNullOrWhiteSpace(p)
			select p).Do(list.Add);
	}

	internal static bool ItemFitLists(ItemDrop.ItemData item, List<string> itemList, List<string> whiteList, List<string> blackList)
	{
		if (item?.m_shared == null)
		{
			return false;
		}
		if (itemList.Contains(item.m_shared.m_name.ToLower()))
		{
			return true;
		}
		if (whiteList.Contains(item.m_shared.m_name.ToLower()))
		{
			return true;
		}
		if (whiteList.Count > 0)
		{
			return false;
		}
		if (blackList.Contains(item.m_shared.m_name.ToLower()))
		{
			return false;
		}
		return true;
	}

	private static float GetCarryWeightChange(StatusEffect effect)
	{
		if (effect == null)
		{
			return 0f;
		}
		effect = ValheimPlusCompat.ProjectCarryWeightEffect(effect);
		float limit = 0f;
		effect.ModifyMaxCarryWeight(0f, ref limit);
		return limit;
	}

	private static float GetItemCarryWeightChange(ItemDrop.ItemData item)
	{
		return (item?.m_shared?.m_equipStatusEffect != null) ? GetCarryWeightChange(item.m_shared.m_equipStatusEffect) : 0f;
	}

	private static bool CanGuaranteeAdditionalEquipEffect(Player player, ItemDrop.ItemData item, Slots.Slot destinationSlot)
	{
		if (player == null || item == null || destinationSlot == null || !destinationSlot.IsEquipmentSlot || !IsItemToEquip(item))
		{
			return false;
		}
		if (Slots.IsCustomSlotItem(item))
		{
			return false;
		}
		if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Utility)
		{
			if (player.m_utilityItem == null)
			{
				return true;
			}
			int slotForItem = ExtraUtilitySlots.GetSlotForItem(item);
			return slotForItem >= 0 && ExtraUtilitySlots.GetItem(slotForItem) == null;
		}
		return !player.GetInventory().m_inventory.Any((ItemDrop.ItemData existing) => existing != null && existing != item && player.IsItemEquiped(existing) && existing.m_shared.m_itemType == item.m_shared.m_itemType);
	}

	private static bool HasIncomingEquipConflict(PlayerInventoryOperations.SimulatedEquipmentPlacement placement, List<PlayerInventoryOperations.SimulatedEquipmentPlacement> autoEquipPlacements)
	{
		foreach (PlayerInventoryOperations.SimulatedEquipmentPlacement autoEquipPlacement in autoEquipPlacements)
		{
			if (placement.Item != autoEquipPlacement.Item)
			{
				if (placement.Slot == autoEquipPlacement.Slot)
				{
					return true;
				}
				ItemDrop.ItemData.ItemType itemType = placement.Item.m_shared.m_itemType;
				if (autoEquipPlacement.Item.m_shared.m_itemType == itemType && (itemType != ItemDrop.ItemData.ItemType.Utility || TombstoneUtilityConflictGuard.ShareConfiguredUniqueGroup(placement.Item, autoEquipPlacement.Item)))
				{
					return true;
				}
			}
		}
		return false;
	}

	private static float GetRecoveryMaxCarryWeight(Player player, StatusEffect lootEffect, List<PlayerInventoryOperations.SimulatedEquipmentPlacement> equipmentPlacements)
	{
		float num = player.GetMaxCarryWeight();
		List<PlayerInventoryOperations.SimulatedEquipmentPlacement> list = equipmentPlacements.Where((PlayerInventoryOperations.SimulatedEquipmentPlacement simulatedEquipmentPlacement) => simulatedEquipmentPlacement.Item?.m_shared != null && simulatedEquipmentPlacement.Slot != null && IsItemToEquip(simulatedEquipmentPlacement.Item)).ToList();
		List<ItemDrop.ItemData> list2 = player.GetInventory().m_inventory.Where((ItemDrop.ItemData item) => item?.m_shared != null && player.IsItemEquiped(item)).ToList();
		HashSet<int> hashSet = new HashSet<int>();
		Dictionary<int, StatusEffect> dictionary = new Dictionary<int, StatusEffect>();
		foreach (StatusEffect statusEffect in player.GetSEMan().GetStatusEffects())
		{
			if (!(statusEffect == null))
			{
				int num2 = statusEffect.NameHash();
				hashSet.Add(num2);
				dictionary[num2] = statusEffect;
			}
		}
		bool[] array = new bool[list.Count];
		HashSet<int> hashSet2 = new HashSet<int>();
		for (int num3 = 0; num3 < list.Count; num3++)
		{
			PlayerInventoryOperations.SimulatedEquipmentPlacement placement = list[num3];
			array[num3] = CanGuaranteeAdditionalEquipEffect(player, placement.Item, placement.Slot) && !HasIncomingEquipConflict(placement, list);
			if (array[num3])
			{
				continue;
			}
			foreach (ItemDrop.ItemData item in list2)
			{
				if (item != placement.Item && (item.m_shared.m_itemType == placement.Item.m_shared.m_itemType || Slots.GetItemSlot(item) == placement.Slot))
				{
					if (item.m_shared.m_equipStatusEffect != null)
					{
						hashSet2.Add(item.m_shared.m_equipStatusEffect.NameHash());
					}
					if (item.m_shared.m_setStatusEffect != null)
					{
						hashSet2.Add(item.m_shared.m_setStatusEffect.NameHash());
					}
				}
			}
		}
		foreach (int item2 in hashSet2)
		{
			if (dictionary.TryGetValue(item2, out var value))
			{
				float carryWeightChange = GetCarryWeightChange(value);
				if (carryWeightChange > 0f)
				{
					num -= carryWeightChange;
					hashSet.Remove(item2);
				}
			}
		}
		if (lootEffect != null && hashSet.Add(lootEffect.NameHash()))
		{
			num += GetCarryWeightChange(lootEffect);
		}
		for (int num4 = 0; num4 < list.Count; num4++)
		{
			StatusEffect equipStatusEffect = list[num4].Item.m_shared.m_equipStatusEffect;
			if (!(equipStatusEffect == null))
			{
				float carryWeightChange2 = GetCarryWeightChange(equipStatusEffect);
				if ((!(carryWeightChange2 > 0f) || array[num4]) && hashSet.Add(equipStatusEffect.NameHash()))
				{
					num += carryWeightChange2;
				}
			}
		}
		return num;
	}

	public static IEnumerator EquipItemsInSlots()
	{
		Slots.ClearCachedItems();
		foreach (Slots.Slot slot in Slots.GetEquipmentSlots(onlyActive: false).ToList())
		{
			ItemDrop.ItemData item = slot.Item;
			if (IsItemToEquip(item))
			{
				TryEquipItem(item);
			}
			yield return null;
		}
	}

	private static bool IsItemToEquip(ItemDrop.ItemData item)
	{
		if (SlotSettings.slotsTombstoneAutoEquipCarryWeightItemsEnabled.Value && GetItemCarryWeightChange(item) > 0f)
		{
			return true;
		}
		if (!SlotSettings.slotsTombstoneAutoEquipEnabled.Value)
		{
			return false;
		}
		return ItemFitLists(item, autoEquipItemList, autoEquipWhiteList, autoEquipBlackList);
	}

	private static bool IsWeaponShieldToEquip(ItemDrop.ItemData item)
	{
		string value;
		return item?.m_shared != null && SlotSettings.slotsTombstoneAutoEquipWeaponShield.Value && item.m_customData.TryGetValue(AllInOne.SaveKeys.ExtraSlotsEquippedWeaponShield, out value) && value == Game.instance.GetPlayerProfile().GetPlayerID().ToString();
	}

	private static void TryEquipItem(ItemDrop.ItemData item)
	{
		if (item?.m_shared != null && Slots.CurrentPlayer != null && !Slots.CurrentPlayer.IsItemEquiped(item) && Slots.CurrentPlayer.EquipItem(item))
		{
			SlotSettings.LogDebug("Item " + item.m_shared.m_name + " was equipped on tombstone interaction");
		}
	}

	public static IEnumerator EquipWeaponShield()
	{
		List<ItemDrop.ItemData> items = Slots.PlayerInventory.GetAllItems().Where(IsWeaponShieldToEquip).ToList();
		foreach (ItemDrop.ItemData item in items)
		{
			TryEquipItem(item);
			yield return null;
		}
	}

	public static void OnDeathPrefix(Player player)
	{
		if (itemsToKeep.Count != 0)
		{
			SlotSettings.LogDebug($"Character.CheckDeath.Prefix: skipped because {itemsToKeep.Count} item(s) are already pending death cleanup.");
			return;
		}
		Slots.SaveLastEquippedSlotsToItems();
		Slots.SaveLastEquippedWeaponShieldToItems(player);
		// KeepInventory already skips CreateTombStone. Leave the equipped instances
		// in place instead of removing them and relying on a later reinsertion.
		if (AllInOnePlugin.KeepInventory.Value && SlotSettings.keepOnDeathEquippedState.Value) return;
		List<Slots.Slot> list = Slots.slots.Where(IsSlotToKeep).ToList();
		if (list.Count == 0)
		{
			return;
		}
		if (keepItemsMutation == null)
		{
			keepItemsMutation = PlayerInventoryOperations.Batch(player.GetInventory());
		}
		foreach (Slots.Slot item2 in list)
		{
			ItemDrop.ItemData item = item2.Item;
			if (item != null)
			{
				itemsToKeep.Add(new KeptItem
				{
					item = item,
					wasEquipped = (item.m_equipped || player.IsItemEquiped(item))
				});
				if (PlayerInventoryOperations.Remove(item))
				{
					SlotSettings.LogDebug($"Character.CheckDeath.Prefix: On death drop prevented for item {item.m_shared.m_name} from slot {item2}. Item temporarily removed from player inventory.");
				}
			}
		}
		Slots.ClearCachedItems();
	}

	public static bool IsSlotToKeep(Slots.Slot slot)
	{
		ItemDrop.ItemData item = slot.Item;
		if (item == null)
		{
			return false;
		}
		if ((!slot.IsEquipmentSlot || !SlotSettings.keepOnDeathEquipmentSlots.Value) && (!slot.IsQuickSlot || !SlotSettings.keepOnDeathQuickSlots.Value) && (!slot.IsAmmoSlot || !SlotSettings.keepOnDeathAmmoSlots.Value) && (!slot.IsFoodSlot || !SlotSettings.keepOnDeathFoodSlots.Value) && (!(slot.IsMiscSlot || slot.IsCoinSlot) || !SlotSettings.keepOnDeathMiscSlots.Value) && !keepItemList.Contains(item.m_shared.m_name.ToLower()))
		{
			return false;
		}
		return ItemFitLists(item, keepItemList, keepItemWhiteList, keepItemBlackList);
	}

	public static void OnDeathPostfix(Player player, string reason = "unknown")
	{
		if (itemsToKeep.Count == 0)
		{
			keepItemsMutation?.Dispose();
			keepItemsMutation = null;
			return;
		}
		try
		{
			foreach (KeptItem item in itemsToKeep)
			{
				if (!PlayerInventoryOperations.InsertExisting(item.item, item.item.m_gridPos))
				{
					PlayerInventoryOperations.InsertForReconciliation(item.item, item.item.m_gridPos);
				}
				if (SlotSettings.keepOnDeathEquippedState.Value && item.wasEquipped)
				{
					item.item.m_equipped = true;
				}
			}
			Slots.ClearCachedItems();
			ItemsSlotsValidation.ValidateItems();
			ItemsSlotsValidation.ValidateSlots();
			ItemsSlotsValidation.Validate();
			SlotSettings.LogDebug($"Death wrapping cleanup from {reason}: {itemsToKeep.Count} item(s) returned to player inventory.");
		}
		finally
		{
			itemsToKeep.Clear();
			Slots.ClearCachedItems();
			keepItemsMutation?.Dispose();
			keepItemsMutation = null;
		}
	}

	public static IEnumerator AutoEquipItemsOnTombstoneTakeAll()
	{
		float timeoutTime = Time.time + 5f;
		Player player = Player.m_localPlayer;
		yield return new WaitUntil(() => !Slots.IsValidPlayer(player) || Time.time >= timeoutTime ||
			(!player.IsDead() && player.GetSEMan()?.HaveStatusEffect(AfterdeathGhost) == false));
		yield return null;
		if (!Slots.IsValidPlayer(player)) yield break;
		yield return EquipItemsInSlots();
		yield return EquipWeaponShield();
	}

	private static bool PersistTombstoneDimensions(Container container, int width, int height)
	{
		if ((object)container == null || container.m_nview?.IsValid() != true || !container.m_nview.IsOwner() || container.GetComponentInParent<TombStone>() == null)
		{
			return false;
		}
		container.m_width = Mathf.Max(container.m_width, width);
		container.m_height = Mathf.Max(container.m_height, height);
		string name = container.GetType().Name;
		ZDO zDO = container.m_nview.GetZDO();
		zDO.Set("HasFields", value: true);
		zDO.Set(("HasFields" + name).GetStableHashCode(), value: true);
		zDO.Set(name + ".m_width", container.m_width);
		zDO.Set(name + ".m_height", container.m_height);
		return true;
	}
}
