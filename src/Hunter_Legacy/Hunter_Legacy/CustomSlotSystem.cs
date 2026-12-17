using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace Hunter_Legacy;

public static class CustomSlotSystem
{
	public sealed class CustomSlotDefinition
	{
		public string SlotId;
		public string PlayerSaveKey;
		public Func<ItemDrop.ItemData, bool> IsValid;
		public int VisualItemZdoKey => ("DO_CustomSlotVisual_" + SlotId).GetStableHashCode();
		public int VisualVariantZdoKey => ("DO_CustomSlotVisualVariant_" + SlotId).GetStableHashCode();
	}

	public sealed class HumanoidCustomSlotData
	{
		public readonly Dictionary<string, ItemDrop.ItemData> EquippedItems = new Dictionary<string, ItemDrop.ItemData>();
	}

	public sealed class VisCustomSlotState
	{
		public string ItemName = "";
		public int ItemHash;
		public int Variant;
		public List<GameObject> Instances;
	}

	public sealed class VisCustomSlotData
	{
		public readonly Dictionary<string, VisCustomSlotState> States = new Dictionary<string, VisCustomSlotState>();
	}

	private struct EquipPatchState
	{
		public bool Intercepted;
		public CustomSlotDefinition Definition;
		public ItemDrop.ItemData.ItemType OriginalType;
	}

	[HarmonyPatch(typeof(Humanoid), "EquipItem")]
	private static class Humanoid_EquipItem_CustomSlots
	{
		private static void Prefix(Humanoid __instance, ItemDrop.ItemData item, bool triggerEquipEffects, ref EquipPatchState __state)
		{
			__state = default;
			EnsureDefinitionsInitialized();
			if (IsSystemOwner() && IsValidPlayer(__instance) && item != null)
			{
				CustomSlotDefinition matchingSlotDefinition = GetMatchingSlotDefinition(item);
				if (matchingSlotDefinition != null)
				{
					__state.Intercepted = true;
					__state.Definition = matchingSlotDefinition;
					__state.OriginalType = item.m_shared.m_itemType;
					item.m_shared.m_itemType = (ItemDrop.ItemData.ItemType)727;
					item.m_shared?.m_equipEffect?.Create(__instance.transform.position + Vector3.up, __instance.transform.rotation);
					Log("EquipItem Prefix intercepted custom slot '" + matchingSlotDefinition.SlotId + "' for item: " + GetSafeItemName(item));
				}
			}
		}

		[HarmonyPriority(800)]
		private static void Postfix(Humanoid __instance, ItemDrop.ItemData item, bool triggerEquipEffects, ref bool __result, EquipPatchState __state)
		{
			EnsureDefinitionsInitialized();
			if (IsSystemOwner() && __state.Intercepted && IsValidPlayer(__instance) && item != null && __state.Definition != null)
			{
				item.m_shared.m_itemType = __state.OriginalType;
				EquipSlotInternal(__instance, __state.Definition, item, triggerEquipEffects);
				__result = true;
				Log("EquipItem Postfix equipped custom slot '" + __state.Definition.SlotId + "' for item: " + GetSafeItemName(item));
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), "UnequipItem")]
	private static class Humanoid_UnequipItem_CustomSlots
	{
		private static bool Prefix(Humanoid __instance, ItemDrop.ItemData item, bool triggerEquipEffects = true)
		{
			EnsureDefinitionsInitialized();
			if (!IsSystemOwner())
			{
				return true;
			}
			if (!IsValidPlayer(__instance))
			{
				return true;
			}
			if (item == null)
			{
				return true;
			}
			KeyValuePair<string, ItemDrop.ItemData>[] array = GetRuntimeData(__instance).EquippedItems.ToArray();
			for (int i = 0; i < array.Length; i++)
			{
				KeyValuePair<string, ItemDrop.ItemData> keyValuePair = array[i];
				if (keyValuePair.Value == item)
				{
					CustomSlotDefinition definitionBySlotId = GetDefinitionBySlotId(keyValuePair.Key);
					if (definitionBySlotId == null)
					{
						return true;
					}
					UnequipSlotInternal(__instance, definitionBySlotId, item, triggerEquipEffects);
					return false;
				}
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Humanoid), "IsItemEquiped")]
	private static class Humanoid_IsItemEquiped_CustomSlots
	{
		private static void Postfix(Humanoid __instance, ItemDrop.ItemData item, ref bool __result)
		{
			EnsureDefinitionsInitialized();
			if (IsSystemOwner() && IsValidPlayer(__instance) && !__result)
			{
				__result = IsItemEquippedInCustomSlot(__instance, item);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "UnequipDeathDropItems")]
	private static class Player_UnequipDeathDropItems_CustomSlots
	{
		private static void Prefix(Player __instance)
		{
			EnsureDefinitionsInitialized();
			if (IsSystemOwner() && !(__instance == null))
			{
				Log("Handling custom slot cleanup on death.");
				UnequipAllCustomSlots(__instance, triggerEquipEffects: false);
			}
		}
	}

	[HarmonyPatch(typeof(Inventory), "MoveInventoryToGrave")]
	private static class Inventory_MoveInventoryToGrave_CustomSlots
	{
		private static void Prefix(Inventory __instance, Inventory original)
		{
			EnsureDefinitionsInitialized();
			if (IsSystemOwner())
			{
				Player localPlayer = Player.m_localPlayer;
				if (!(localPlayer == null) && original != null && original == localPlayer.GetInventory())
				{
					Log("Preparing custom slot items for tombstone transfer.");
					UnequipAllCustomSlots(localPlayer, triggerEquipEffects: false);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "OnInventoryChanged")]
	private static class Player_OnInventoryChanged_CustomSlots
	{
		private static void Postfix(Player __instance)
		{
			EnsureDefinitionsInitialized();
			if (IsSystemOwner() && !(__instance == null) && !__instance.m_isLoading)
			{
				RestoreOrValidateCustomSlots(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "OnSpawned")]
	private static class Player_OnSpawned_CustomSlots
	{
		private static void Postfix(Player __instance, bool spawnValkyrie)
		{
			EnsureDefinitionsInitialized();
			if (IsSystemOwner() && !(__instance == null))
			{
				RestoreOrValidateCustomSlots(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), "SetupVisEquipment")]
	private static class Humanoid_SetupVisEquipment_CustomSlots
	{
		private static void Postfix(Humanoid __instance, VisEquipment visEq, bool isRagdoll)
		{
			if (visEq == null)
			{
				return;
			}
			EnsureDefinitionsInitialized();
			if (!IsSystemOwner())
			{
				return;
			}
			for (int i = 0; i < SlotDefinitions.Count; i++)
			{
				CustomSlotDefinition customSlotDefinition = SlotDefinitions[i];
				ItemDrop.ItemData equippedItem = GetEquippedItem(__instance, customSlotDefinition.SlotId);
				string itemName = "";
				int variant = 0;
				if (equippedItem != null && equippedItem.m_dropPrefab != null)
				{
					itemName = equippedItem.m_dropPrefab.name;
					variant = equippedItem.m_variant;
				}
				SetCustomVisualState(visEq, customSlotDefinition, itemName, variant);
			}
		}
	}

	[HarmonyPatch(typeof(VisEquipment), "UpdateEquipmentVisuals")]
	private static class VisEquipment_UpdateEquipmentVisuals_CustomSlots
	{
		internal static VisEquipment _currentVisEquipment;
		internal static bool _updateLodGroup;
		private static void Prefix(VisEquipment __instance)
		{
			EnsureDefinitionsInitialized();
			if (!IsSystemOwner())
			{
				return;
			}
			_currentVisEquipment = __instance;
			_updateLodGroup = false;
			ZNetView visNView = GetVisNView(__instance);
			ZDO zDO = ((visNView != null) ? visNView.GetZDO() : null);
			for (int i = 0; i < SlotDefinitions.Count; i++)
			{
				CustomSlotDefinition customSlotDefinition = SlotDefinitions[i];
				int itemHash = 0;
				int num = 0;
				if (zDO != null)
				{
					itemHash = zDO.GetInt(customSlotDefinition.VisualItemZdoKey);
					num = zDO.GetInt(customSlotDefinition.VisualVariantZdoKey);
				}
				else
				{
					VisCustomSlotState visualState = GetVisualState(__instance, customSlotDefinition.SlotId);
					if (!string.IsNullOrEmpty(visualState.ItemName))
					{
						itemHash = visualState.ItemName.GetStableHashCode();
					}
					num = visualState.Variant;
				}
				if (SetCustomVisualEquipped(__instance, customSlotDefinition, itemHash, num))
				{
					_updateLodGroup = true;
				}
			}
		}

		private static void Postfix(VisEquipment __instance)
		{
			if (IsSystemOwner())
			{
				if (_updateLodGroup)
				{
					CallUpdateLodgroup(__instance);
				}
				_currentVisEquipment = null;
				_updateLodGroup = false;
			}
		}
	}

	[HarmonyPatch(typeof(VisEquipment), "UpdateLodgroup")]
	private static class VisEquipment_UpdateLodgroup_CustomSlots
	{
		private static void Finalizer(VisEquipment __instance)
		{
			if (IsSystemOwner() && __instance == VisEquipment_UpdateEquipmentVisuals_CustomSlots._currentVisEquipment)
			{
				VisEquipment_UpdateEquipmentVisuals_CustomSlots._updateLodGroup = false;
			}
		}
	}

	private const bool EnableCustomSlotDebugLogs = false;
	private const string LocalSystemId = "Hunter_Legacy";
	private const string SharedOwnerKey = "DO_CustomSlotSystem_Owner";
	private const string SharedSlotRegistryKey = "DO_CustomSlotSystem_SlotPrefabs";
	private const string GenericItemGuidKey = "DO_CustomSlotGuid";
	private const int FakeCustomSlotItemType = 727;
	private static readonly MethodInfo SetupEquipmentMethod = AccessTools.Method(typeof(Humanoid), "SetupEquipment");
	private static readonly MethodInfo TriggerEquipEffectMethod = AccessTools.Method(typeof(Humanoid), "TriggerEquipEffect", new Type[1] { typeof(ItemDrop.ItemData) });
	private static readonly MethodInfo HaveStatusEffectMethod = AccessTools.Method(typeof(SEMan), "HaveStatusEffect", new Type[1] { typeof(int) });
	private static readonly MethodInfo GetStatusEffectMethod = AccessTools.Method(typeof(SEMan), "GetStatusEffect", new Type[1] { typeof(int) });
	private static readonly MethodInfo VisAttachArmorMethod = AccessTools.Method(typeof(VisEquipment), "AttachArmor", new Type[3]
	{
		typeof(int),
		typeof(int),
		typeof(int)
	});
	private static readonly MethodInfo VisUpdateLodgroupMethod = AccessTools.Method(typeof(VisEquipment), "UpdateLodgroup");
	private static readonly FieldInfo VisNViewField = AccessTools.Field(typeof(VisEquipment), "m_nview");
	private static readonly FieldInfo VisLodGroupField = AccessTools.Field(typeof(VisEquipment), "m_lodGroup");
	private static readonly ConditionalWeakTable<Humanoid, HumanoidCustomSlotData> RuntimeData = new ConditionalWeakTable<Humanoid, HumanoidCustomSlotData>();
	private static readonly List<CustomSlotDefinition> SlotDefinitions = new List<CustomSlotDefinition>();
	private static bool _definitionsInitialized;
	private static readonly ConditionalWeakTable<VisEquipment, VisCustomSlotData> VisualRuntimeData = new ConditionalWeakTable<VisEquipment, VisCustomSlotData>();
	private static readonly Dictionary<string, HashSet<string>> LocalSlotPrefabs = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal) { ["quiver"] = new HashSet<string> { "ArmorForestSentinelQuiver_DO", "ArmorFrostpeakHarrierQuiver_DO", "ArmorGoldenStriderQuiver_DO", "ArmorNocturneArrowQuiver_DO", "ArmorSapphireFalconQuiver_DO", "ArmorAshenExileQuiver_DO", "ArmorGraveMercenaryQuiver_DO", "ArmorDreadRenegadeQuiver_DO", "ArmorDemonHunterQuiver_DO" } };
	private static void Log(string msg)
	{
	}

	private static void LogWarning(string msg)
	{
	}

	private static Dictionary<string, HashSet<string>> GetSharedSlotRegistry()
	{
		if (AppDomain.CurrentDomain.GetData("DO_CustomSlotSystem_SlotPrefabs") is Dictionary<string, HashSet<string>> result)
		{
			return result;
		}
		Dictionary<string, HashSet<string>> dictionary = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
		AppDomain.CurrentDomain.SetData("DO_CustomSlotSystem_SlotPrefabs", dictionary);
		return dictionary;
	}

	private static void RegisterLocalSlotPrefabsIntoSharedRegistry()
	{
		Dictionary<string, HashSet<string>> sharedSlotRegistry = GetSharedSlotRegistry();
		foreach (KeyValuePair<string, HashSet<string>> localSlotPrefab in LocalSlotPrefabs)
		{
			string key = localSlotPrefab.Key;
			if (string.IsNullOrWhiteSpace(key))
			{
				continue;
			}
			if (!sharedSlotRegistry.TryGetValue(key, out var value))
			{
				value = (sharedSlotRegistry[key] = new HashSet<string>());
			}
			foreach (string item in localSlotPrefab.Value)
			{
				if (!string.IsNullOrWhiteSpace(item))
				{
					value.Add(item);
				}
			}
			Log("Registered local slot '" + key + "' into shared registry. " + $"Local={localSlotPrefab.Value.Count}, Shared={value.Count}");
		}
	}

	private static bool IsItemValidForSlot(ItemDrop.ItemData item, string slotId)
	{
		if (item == null || item.m_dropPrefab == null || string.IsNullOrWhiteSpace(slotId))
		{
			return false;
		}
		if (GetSharedSlotRegistry().TryGetValue(slotId, out var value))
		{
			return value.Contains(item.m_dropPrefab.name);
		}
		return false;
	}

	private static void SyncDefinitionsFromSharedRegistry()
	{
		foreach (string sharedSlotId in GetSharedSlotRegistry().Keys)
		{
			if (!string.IsNullOrWhiteSpace(sharedSlotId) && FindRegisteredSlot(sharedSlotId) == null)
			{
				string slotId = sharedSlotId;
				SlotDefinitions.Add(new CustomSlotDefinition
				{
					SlotId = slotId,
					PlayerSaveKey = "DO_Equipped_" + slotId,
					IsValid = (ItemDrop.ItemData item) => IsItemValidForSlot(item, slotId)
				});
				Log("Discovered shared custom slot definition: '" + slotId + "'");
			}
		}
	}

	private static void TryClaimSystemOwner()
	{
		if (AppDomain.CurrentDomain.GetData("DO_CustomSlotSystem_Owner") is string text && !string.IsNullOrWhiteSpace(text))
		{
			Log("CustomSlotSystem owner already exists: " + text + ". Local system is follower: Hunter_Legacy");
			return;
		}
		AppDomain.CurrentDomain.SetData("DO_CustomSlotSystem_Owner", "Hunter_Legacy");
		Log("CustomSlotSystem owner claimed by: Hunter_Legacy");
	}

	private static bool IsSystemOwner()
	{
		if (AppDomain.CurrentDomain.GetData("DO_CustomSlotSystem_Owner") is string text)
		{
			return text == "Hunter_Legacy";
		}
		return false;
	}

	private static void EnsureDefinitionsInitialized()
	{
		if (!_definitionsInitialized)
		{
			_definitionsInitialized = true;
			RegisterLocalSlotPrefabsIntoSharedRegistry();
			TryClaimSystemOwner();
			Log("CustomSlotSystem initialized for local system: Hunter_Legacy");
		}
		SyncDefinitionsFromSharedRegistry();
	}

	public static void Initialize()
	{
		EnsureDefinitionsInitialized();
	}

	private static bool IsValidPlayer(Humanoid humanoid)
	{
		if (humanoid is Player player && player != null)
		{
			return player.GetInventory() != null;
		}
		return false;
	}

	private static HumanoidCustomSlotData GetRuntimeData(Humanoid humanoid)
	{
		return RuntimeData.GetOrCreateValue(humanoid);
	}

	private static VisCustomSlotData GetVisualRuntimeData(VisEquipment visEquipment)
	{
		return VisualRuntimeData.GetOrCreateValue(visEquipment);
	}

	private static VisCustomSlotState GetVisualState(VisEquipment visEquipment, string slotId)
	{
		VisCustomSlotData visualRuntimeData = GetVisualRuntimeData(visEquipment);
		if (!visualRuntimeData.States.TryGetValue(slotId, out var value))
		{
			value = new VisCustomSlotState();
			visualRuntimeData.States[slotId] = value;
		}
		return value;
	}

	public static CustomSlotDefinition GetMatchingSlotDefinition(ItemDrop.ItemData item)
	{
		EnsureDefinitionsInitialized();
		if (item == null)
		{
			return null;
		}
		for (int i = 0; i < SlotDefinitions.Count; i++)
		{
			if (SlotDefinitions[i].IsValid(item))
			{
				return SlotDefinitions[i];
			}
		}
		return null;
	}

	private static CustomSlotDefinition GetDefinitionBySlotId(string slotId)
	{
		EnsureDefinitionsInitialized();
		return FindRegisteredSlot(slotId);
	}

	// Registry synchronization must not recursively initialize the definitions.
	private static CustomSlotDefinition FindRegisteredSlot(string slotId)
	{
		for (int i = 0; i < SlotDefinitions.Count; i++)
		{
			if (SlotDefinitions[i].SlotId == slotId)
			{
				return SlotDefinitions[i];
			}
		}
		return null;
	}

	public static bool IsCustomSlotItem(ItemDrop.ItemData item)
	{
		return GetMatchingSlotDefinition(item) != null;
	}

	public static ItemDrop.ItemData GetEquippedItem(Humanoid humanoid, string slotId)
	{
		if (humanoid == null || string.IsNullOrEmpty(slotId))
		{
			return null;
		}
		if (!GetRuntimeData(humanoid).EquippedItems.TryGetValue(slotId, out var value))
		{
			return null;
		}
		return value;
	}

	public static void SetEquippedItem(Humanoid humanoid, string slotId, ItemDrop.ItemData item)
	{
		if (!(humanoid == null) && !string.IsNullOrEmpty(slotId))
		{
			HumanoidCustomSlotData runtimeData = GetRuntimeData(humanoid);
			if (item == null)
			{
				runtimeData.EquippedItems.Remove(slotId);
			}
			else
			{
				runtimeData.EquippedItems[slotId] = item;
			}
		}
	}

	public static bool IsItemEquippedInCustomSlot(Humanoid humanoid, ItemDrop.ItemData item)
	{
		if (humanoid == null || item == null)
		{
			return false;
		}
		foreach (KeyValuePair<string, ItemDrop.ItemData> equippedItem in GetRuntimeData(humanoid).EquippedItems)
		{
			if (equippedItem.Value == item)
			{
				return true;
			}
		}
		return false;
	}

	private static void RefreshEquipment(Humanoid humanoid)
	{
		if (!(humanoid == null))
		{
			SetupEquipmentMethod?.Invoke(humanoid, null);
		}
	}

	private static void TriggerEquipRefresh(Humanoid humanoid, ItemDrop.ItemData item)
	{
		if (!(humanoid == null) && item != null)
		{
			TriggerEquipEffectMethod?.Invoke(humanoid, new object[1] { item });
		}
	}

	private static ZNetView GetVisNView(VisEquipment visEquipment)
	{
		return VisNViewField?.GetValue(visEquipment) as ZNetView;
	}

	private static LODGroup GetVisLodGroup(VisEquipment visEquipment)
	{
		return VisLodGroupField?.GetValue(visEquipment) as LODGroup;
	}

	private static List<GameObject> CallAttachArmor(VisEquipment visEquipment, int itemHash, int variant)
	{
		if (visEquipment == null || VisAttachArmorMethod == null || itemHash == 0)
		{
			return null;
		}
		return VisAttachArmorMethod.Invoke(visEquipment, new object[3] { itemHash, variant, 0 }) as List<GameObject>;
	}

	private static void CallUpdateLodgroup(VisEquipment visEquipment)
	{
		if (!(visEquipment == null) && !(VisUpdateLodgroupMethod == null))
		{
			VisUpdateLodgroupMethod.Invoke(visEquipment, null);
		}
	}

	private static string GetItemGuid(ItemDrop.ItemData item)
	{
		if (item == null || item.m_customData == null)
		{
			return null;
		}
		if (!item.m_customData.TryGetValue("DO_CustomSlotGuid", out var value))
		{
			return null;
		}
		return value;
	}

	private static string GetOrCreateItemGuid(ItemDrop.ItemData item)
	{
		if (item == null)
		{
			return null;
		}
		if (item.m_customData == null)
		{
			item.m_customData = new Dictionary<string, string>();
		}
		if (!item.m_customData.TryGetValue("DO_CustomSlotGuid", out var value) || string.IsNullOrWhiteSpace(value))
		{
			value = Guid.NewGuid().ToString("N");
			item.m_customData["DO_CustomSlotGuid"] = value;
			Log("Generated new item GUID for " + GetSafeItemName(item) + ": " + value);
		}
		return value;
	}

	private static string GetSavedEquippedGuid(Player player, CustomSlotDefinition definition)
	{
		if (player == null || definition == null || player.m_customData == null)
		{
			return null;
		}
		if (!player.m_customData.TryGetValue(definition.PlayerSaveKey, out var value))
		{
			return null;
		}
		return value;
	}

	private static void SetSavedEquippedGuid(Player player, CustomSlotDefinition definition, string guid)
	{
		if (!(player == null) && definition != null)
		{
			if (player.m_customData == null)
			{
				player.m_customData = new Dictionary<string, string>();
			}
			player.m_customData[definition.PlayerSaveKey] = guid;
			Log("Saved equipped GUID for slot '" + definition.SlotId + "': " + guid);
		}
	}

	private static void ClearSavedEquippedGuid(Player player, CustomSlotDefinition definition)
	{
		if (!(player == null) && definition != null && player.m_customData != null && player.m_customData.Remove(definition.PlayerSaveKey))
		{
			Log("Cleared saved equipped GUID for slot '" + definition.SlotId + "'");
		}
	}

	private static ItemDrop.ItemData FindInventoryItemByGuid(Player player, string guid, CustomSlotDefinition definition)
	{
		if (player == null || string.IsNullOrWhiteSpace(guid) || definition == null)
		{
			return null;
		}
		List<ItemDrop.ItemData> allItems = player.GetInventory().GetAllItems();
		for (int i = 0; i < allItems.Count; i++)
		{
			ItemDrop.ItemData itemData = allItems[i];
			if (itemData != null && definition.IsValid(itemData) && GetItemGuid(itemData) == guid)
			{
				return itemData;
			}
		}
		return null;
	}

	private static string GetSafeItemName(ItemDrop.ItemData item)
	{
		if (item == null)
		{
			return "<null item>";
		}
		if (!string.IsNullOrEmpty(item.m_shared?.m_name))
		{
			return item.m_shared.m_name;
		}
		if (item.m_dropPrefab != null)
		{
			return item.m_dropPrefab.name;
		}
		return "<unnamed item>";
	}

	private static bool HasStatusEffect(SEMan seman, int nameHash)
	{
		if (seman == null || nameHash == 0)
		{
			return false;
		}
		if (HaveStatusEffectMethod != null)
		{
			object obj = HaveStatusEffectMethod.Invoke(seman, new object[1] { nameHash });
			if (obj is bool)
			{
				return (bool)obj;
			}
		}
		if (GetStatusEffectMethod != null)
		{
			return GetStatusEffectMethod.Invoke(seman, new object[1] { nameHash }) != null;
		}
		return false;
	}

	private static void ApplyStatusEffect(Humanoid humanoid, ItemDrop.ItemData item)
	{
		if (humanoid == null || item == null)
		{
			return;
		}
		StatusEffect statusEffect = item.m_shared?.m_equipStatusEffect;
		if (!statusEffect)
		{
			return;
		}
		SEMan sEMan = humanoid.GetSEMan();
		if (sEMan != null)
		{
			int nameHash = statusEffect.NameHash();
			if (!HasStatusEffect(sEMan, nameHash))
			{
				sEMan.AddStatusEffect(statusEffect, resetTime: false, 0, 0f, -1);
				Log("Applied status effect '" + statusEffect.name + "' from " + GetSafeItemName(item));
			}
		}
	}

	private static void RemoveStatusEffect(Humanoid humanoid, ItemDrop.ItemData item)
	{
		if (humanoid == null || item == null)
		{
			return;
		}
		StatusEffect statusEffect = item.m_shared?.m_equipStatusEffect;
		if (!statusEffect)
		{
			return;
		}
		SEMan sEMan = humanoid.GetSEMan();
		if (sEMan != null)
		{
			int num = statusEffect.NameHash();
			if (num != 0)
			{
				sEMan.RemoveStatusEffect(num);
				Log("Removed status effect '" + statusEffect.name + "' from " + GetSafeItemName(item));
			}
		}
	}

	private static void SetCustomVisualState(VisEquipment visEquipment, CustomSlotDefinition definition, string itemName, int variant)
	{
		if (visEquipment == null || definition == null)
		{
			return;
		}
		VisCustomSlotState visualState = GetVisualState(visEquipment, definition.SlotId);
		if (visualState.ItemName == itemName && visualState.Variant == variant)
		{
			return;
		}
		visualState.ItemName = itemName ?? "";
		visualState.Variant = variant;
		ZNetView visNView = GetVisNView(visEquipment);
		if (visNView != null && visNView.IsValid() && visNView.IsOwner())
		{
			ZDO zDO = visNView.GetZDO();
			if (zDO != null)
			{
				int value = ((!string.IsNullOrEmpty(itemName)) ? itemName.GetStableHashCode() : 0);
				zDO.Set(definition.VisualItemZdoKey, value);
				zDO.Set(definition.VisualVariantZdoKey, variant);
			}
		}
	}

	private static bool SetCustomVisualEquipped(VisEquipment visEquipment, CustomSlotDefinition definition, int itemHash, int variant)
	{
		if (visEquipment == null || definition == null)
		{
			return false;
		}
		VisCustomSlotState visualState = GetVisualState(visEquipment, definition.SlotId);
		if (visualState.ItemHash == itemHash && visualState.Variant == variant)
		{
			return false;
		}
		if (visualState.Instances != null)
		{
			LODGroup visLodGroup = GetVisLodGroup(visEquipment);
			for (int i = 0; i < visualState.Instances.Count; i++)
			{
				GameObject gameObject = visualState.Instances[i];
				if (!(gameObject == null))
				{
					if (visLodGroup != null)
					{
						Utils.RemoveFromLodgroup(visLodGroup, gameObject);
					}
					UnityEngine.Object.Destroy(gameObject);
				}
			}
			visualState.Instances = null;
		}
		visualState.ItemHash = itemHash;
		visualState.Variant = variant;
		if (itemHash != 0)
		{
			visualState.Instances = CallAttachArmor(visEquipment, itemHash, variant);
		}
		return true;
	}

	private static void UnequipSlotInternal(Humanoid humanoid, CustomSlotDefinition definition, ItemDrop.ItemData item, bool triggerEquipEffects)
	{
		if (!(humanoid == null) && definition != null && item != null)
		{
			RemoveStatusEffect(humanoid, item);
			item.m_equipped = false;
			SetEquippedItem(humanoid, definition.SlotId, null);
			if (humanoid is Player player)
			{
				ClearSavedEquippedGuid(player, definition);
			}
			item.m_shared?.m_unequipEffect?.Create(humanoid.transform.position, Quaternion.identity);
			RefreshEquipment(humanoid);
			if (triggerEquipEffects)
			{
				TriggerEquipRefresh(humanoid, item);
			}
			Log("Unequipped custom slot '" + definition.SlotId + "' item: " + GetSafeItemName(item));
		}
	}

	private static void EquipSlotInternal(Humanoid humanoid, CustomSlotDefinition definition, ItemDrop.ItemData item, bool triggerEquipEffects)
	{
		if (humanoid == null || definition == null || item == null)
		{
			return;
		}
		ItemDrop.ItemData equippedItem = GetEquippedItem(humanoid, definition.SlotId);
		if (equippedItem == item)
		{
			Log("Equip ignored: item already equipped in slot '" + definition.SlotId + "': " + GetSafeItemName(item));
			return;
		}
		if (equippedItem != null)
		{
			UnequipSlotInternal(humanoid, definition, equippedItem, triggerEquipEffects);
		}
		SetEquippedItem(humanoid, definition.SlotId, item);
		item.m_equipped = true;
		if (humanoid is Player player)
		{
			string orCreateItemGuid = GetOrCreateItemGuid(item);
			SetSavedEquippedGuid(player, definition, orCreateItemGuid);
		}
		ApplyStatusEffect(humanoid, item);
		RefreshEquipment(humanoid);
		Log("Equipped custom slot '" + definition.SlotId + "' item: " + GetSafeItemName(item));
	}

	private static void UnequipAllCustomSlots(Player player, bool triggerEquipEffects)
	{
		if (player == null)
		{
			return;
		}
		EnsureDefinitionsInitialized();
		for (int i = 0; i < SlotDefinitions.Count; i++)
		{
			CustomSlotDefinition customSlotDefinition = SlotDefinitions[i];
			ItemDrop.ItemData equippedItem = GetEquippedItem(player, customSlotDefinition.SlotId);
			if (equippedItem != null)
			{
				UnequipSlotInternal(player, customSlotDefinition, equippedItem, triggerEquipEffects);
			}
			else
			{
				ClearSavedEquippedGuid(player, customSlotDefinition);
			}
		}
	}

	public static void RestoreOrValidateCustomSlots(Player player)
	{
		if (!(player == null))
		{
			EnsureDefinitionsInitialized();
			for (int i = 0; i < SlotDefinitions.Count; i++)
			{
				ValidateSingleSlot(player, SlotDefinitions[i]);
			}
		}
	}

	private static void ValidateSingleSlot(Player player, CustomSlotDefinition definition)
	{
		if (player == null || definition == null)
		{
			return;
		}
		ItemDrop.ItemData equippedItem = GetEquippedItem(player, definition.SlotId);
		string savedEquippedGuid = GetSavedEquippedGuid(player, definition);
		if (string.IsNullOrWhiteSpace(savedEquippedGuid))
		{
			if (equippedItem != null)
			{
				LogWarning("Slot '" + definition.SlotId + "' had runtime item but no saved GUID. Cleaning up.");
				UnequipSlotInternal(player, definition, equippedItem, triggerEquipEffects: false);
			}
			return;
		}
		ItemDrop.ItemData itemData = FindInventoryItemByGuid(player, savedEquippedGuid, definition);
		if (itemData == null)
		{
			LogWarning("Saved custom slot item for slot '" + definition.SlotId + "' was not found in inventory. Cleaning up saved state.");
			if (equippedItem != null)
			{
				RemoveStatusEffect(player, equippedItem);
				equippedItem.m_equipped = false;
			}
			SetEquippedItem(player, definition.SlotId, null);
			ClearSavedEquippedGuid(player, definition);
			if (equippedItem != null)
			{
				RefreshEquipment(player);
			}
			return;
		}
		bool flag = equippedItem != itemData;
		bool flag2 = !itemData.m_equipped;
		if ((equippedItem != null) & flag)
		{
			LogWarning("Runtime item and saved item differed for slot '" + definition.SlotId + "'. Replacing runtime state.");
			RemoveStatusEffect(player, equippedItem);
			equippedItem.m_equipped = false;
		}
		if (flag)
		{
			SetEquippedItem(player, definition.SlotId, itemData);
		}
		if (flag2)
		{
			itemData.m_equipped = true;
		}
		ApplyStatusEffect(player, itemData);
		if (flag | flag2)
		{
			RefreshEquipment(player);
		}
		Log("Validated slot '" + definition.SlotId + "' with item: " + GetSafeItemName(itemData));
	}
}
