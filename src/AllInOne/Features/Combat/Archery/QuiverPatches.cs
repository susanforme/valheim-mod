using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Combat;

[HarmonyPatch]
internal static class QuiverPatches
{
	private class QuiverSyncComponent : MonoBehaviour
	{
		internal Humanoid h;

		private int _nextFrame;

		private void Update()
		{
			if (Time.frameCount >= _nextFrame)
			{
				_nextFrame = Time.frameCount + 60;
				SyncQuiverFromZdo(h);
			}
		}
	}

	private const string QuiverSlotName = "quiver";

	private const string ZdoKeyQuiver = AllInOne.SaveKeys.Quiver;

	private static readonly Dictionary<Humanoid, GameObject> QuiverInstances = new Dictionary<Humanoid, GameObject>();

	[HarmonyPatch(typeof(ItemDrop.ItemData), "IsEquipable")]
	[HarmonyPostfix]
	private static void IsEquipablePostfix(ref bool __result, ref ItemDrop.ItemData __instance)
	{
		__result |= Settings.Ready && ArcheryModule.ConfigQuiverEnabled.Value && CustomSlotCreator.IsCustomSlotItem(__instance);
	}

	[HarmonyPatch(typeof(Humanoid), "Awake")]
	[HarmonyPostfix]
	private static void HumanoidEntryPostfix(ref Humanoid __instance)
	{
		if (__instance is not Player) return;
		CustomSlotCreator.customSlotItemData[__instance] = new Dictionary<string, ItemDrop.ItemData>();
		if (!AllInOne.Settings.Dedicated && !__instance.gameObject.GetComponent<QuiverSyncComponent>())
		{
			QuiverSyncComponent quiverSyncComponent = __instance.gameObject.AddComponent<QuiverSyncComponent>();
			quiverSyncComponent.h = __instance;
		}
	}

	[HarmonyPatch(typeof(Player), "Load")]
	[HarmonyPostfix]
	private static void InventoryLoadPostfix(ref Player __instance)
	{
		foreach (ItemDrop.ItemData equippedItem in __instance.m_inventory.GetEquippedItems())
		{
			if (CustomSlotCreator.IsCustomSlotItem(equippedItem))
			{
				string customSlotName = CustomSlotCreator.GetCustomSlotName(equippedItem);
				CustomSlotCreator.SetSlotItem(__instance, customSlotName, equippedItem);
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), "EquipItem")]
	[HarmonyPostfix]
	private static void EquipItemPostfix(ref bool __result, ref Humanoid __instance, ItemDrop.ItemData item, bool triggerEquipEffects = true)
	{
		if (AllInOne.Settings.Ready && ArcheryModule.ConfigQuiverEnabled.Value && __instance is Player && CustomSlotCreator.IsCustomSlotItem(item))
		{
			string customSlotName = CustomSlotCreator.GetCustomSlotName(item);
			if (CustomSlotCreator.IsSlotOccupied(__instance, customSlotName))
			{
				__instance.UnequipItem(CustomSlotCreator.GetSlotItem(__instance, customSlotName), triggerEquipEffects);
			}
			CustomSlotCreator.SetSlotItem(__instance, customSlotName, item);
			if (__instance.IsItemEquiped(item))
			{
				item.m_equipped = true;
			}
			__instance.SetupEquipment();
			if (triggerEquipEffects)
			{
				__instance.TriggerEquipEffect(item);
			}
			if (customSlotName == "quiver" && (bool)item.m_dropPrefab)
			{
				string name = item.m_dropPrefab.name;
				SetQuiverZdo(__instance, name);
				CreateOrUpdateQuiverVisual(__instance, name);
			}
			__result = true;
		}
	}

	[HarmonyPatch(typeof(Humanoid), "UnequipItem")]
	[HarmonyPostfix]
	private static void UnequipItemPostfix(ref Humanoid __instance, ItemDrop.ItemData item, bool triggerEquipEffects = true)
	{
		if (__instance is Player && CustomSlotCreator.IsCustomSlotItem(item))
		{
			string customSlotName = CustomSlotCreator.GetCustomSlotName(item);
			if (item == CustomSlotCreator.GetSlotItem(__instance, customSlotName))
			{
				CustomSlotCreator.SetSlotItem(__instance, customSlotName, null);
			}
			if (!ArcheryModule.IsQuiverEquipped())
			{
				SetQuiverZdo(__instance, "");
				RemoveQuiverVisual(__instance);
			}
			__instance.UpdateEquipmentStatusEffects();
		}
	}

	[HarmonyPatch(typeof(Humanoid), "SetupEquipment")]
	[HarmonyPostfix]
	private static void SetupEquipmentPostfix(Humanoid __instance)
	{
		if (__instance is Player) SyncQuiverFromZdo(__instance);
	}

	[HarmonyPatch(typeof(Humanoid), "OnDestroy")]
	[HarmonyPrefix]
	private static void HumanoidOnDestroyPrefix(Humanoid __instance)
	{
		CustomSlotCreator.customSlotItemData.Remove(__instance);
		RemoveQuiverVisual(__instance);
	}

	private static void SetQuiverZdo(Humanoid h, string prefabName)
	{
		if ((bool)h && !(h.m_nview == null) && h.m_nview.IsValid() && h.m_nview.IsOwner())
		{
			ZDO zDO = h.m_nview.GetZDO();
			string text = zDO.GetString(ZdoKeyQuiver, null);
			if (!(text == prefabName))
			{
				zDO.Set(AllInOne.SaveKeys.Quiver, prefabName);
			}
		}
	}

	private static void SyncQuiverFromZdo(Humanoid h)
	{
		if (!h || h.m_nview == null || !h.m_nview.IsValid())
		{
			return;
		}
		ZDO zDO = h.m_nview.GetZDO();
		string text = zDO.GetString(ZdoKeyQuiver, null);
		if (text == null && h.m_nview.IsOwner())
		{
			text = zDO.GetString(AllInOne.SaveKeys.LegacyQuiver);
			zDO.Set(ZdoKeyQuiver, text);
		}
		if (string.IsNullOrEmpty(text))
		{
			RemoveQuiverVisual(h);
			return;
		}
		if (QuiverInstances.TryGetValue(h, out var value) && value != null)
		{
			if (value.name.StartsWith(text))
			{
				return;
			}
			RemoveQuiverVisual(h);
		}
		CreateOrUpdateQuiverVisual(h, text);
	}

	private static void CreateOrUpdateQuiverVisual(Humanoid h, string prefabName)
	{
		if (string.IsNullOrEmpty(prefabName) || h == null || ZNetScene.instance == null)
		{
			return;
		}
		try
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(prefabName);
			if (prefab == null)
			{
				ArcheryModule.Log("Quiver prefab '" + prefabName + "' not found.");
				return;
			}
			Transform transform = Utils.FindChild(prefab.transform, "attach");
			if (transform == null)
			{
				ArcheryModule.Log("Quiver prefab '" + prefabName + "' missing child 'attach'.");
				return;
			}
			Transform transform2 = Utils.FindChild(h.transform, "BackBow_attach");
			if (transform2 == null)
			{
				ArcheryModule.Log("BackBow_attach not found on humanoid.");
				return;
			}
			GameObject gameObject = UnityEngine.Object.Instantiate(transform.gameObject, transform2.position, transform2.rotation, transform2.transform);
			gameObject.name = prefabName + "_QuiverInstance";
			ApplyQuiverTransform(gameObject.transform);
			BoxCollider component = gameObject.GetComponent<BoxCollider>();
			if ((bool)component)
			{
				UnityEngine.Object.DestroyImmediate(component);
			}
			QuiverInstances[h] = gameObject;
		}
		catch (Exception arg)
		{
			ArcheryModule.Log($"Failed to create quiver visual: {arg}", 0);
		}
	}

	private static void ApplyQuiverTransform(Transform t)
	{
		t.localPosition = ArcheryModule.QuiverModelPosition.Value;
		t.localScale = ArcheryModule.QuiverModelScale.Value * 0.01f;
		t.localEulerAngles = ArcheryModule.QuiverModelRotation.Value;
	}

	internal static void RefreshQuiverVisualTransforms()
	{
		foreach (GameObject value in QuiverInstances.Values)
		{
			if ((bool)value)
			{
				ApplyQuiverTransform(value.transform);
			}
		}
	}

	private static void RemoveQuiverVisual(Humanoid h)
	{
		if (!QuiverInstances.TryGetValue(h, out var value)) return;
		QuiverInstances.Remove(h);
		if (!value) return;
		try
		{
			if ((bool)ZNetScene.instance)
			{
				ZNetScene.instance.Destroy(value);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate(value);
			}
		}
		catch
		{
			UnityEngine.Object.DestroyImmediate(value);
		}
	}

	[HarmonyPatch(typeof(Humanoid), "IsItemEquiped")]
	[HarmonyPostfix]
	private static void IsItemEquipedPostfix(ref bool __result, ref Humanoid __instance, ItemDrop.ItemData item)
	{
		if (__instance is Player && CustomSlotCreator.IsCustomSlotItem(item))
		{
			string customSlotName = CustomSlotCreator.GetCustomSlotName(item);
			bool flag = CustomSlotCreator.DoesSlotExist(__instance, customSlotName) && CustomSlotCreator.GetSlotItem(__instance, customSlotName) == item;
			__result |= flag;
		}
	}

	[HarmonyPatch(typeof(Humanoid), "GetEquipmentWeight")]
	[HarmonyPostfix]
	private static void GetEquipmentWeightPostfix(ref float __result, ref Humanoid __instance)
	{
		if (!CustomSlotCreator.customSlotItemData.TryGetValue(__instance, out var slots)) return;
		foreach (string key in slots.Keys)
		{
			if (CustomSlotCreator.IsSlotOccupied(__instance, key))
			{
				__result += CustomSlotCreator.GetSlotItem(__instance, key).m_shared.m_weight;
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), "UnequipAllItems")]
	[HarmonyPostfix]
	private static void UnequipAllItemsPostfix(ref Humanoid __instance)
	{
		if (!CustomSlotCreator.customSlotItemData.TryGetValue(__instance, out var slots) || slots.Count == 0) return;
		foreach (string item in slots.Keys.ToList())
		{
			if (CustomSlotCreator.IsSlotOccupied(__instance, item))
			{
				__instance.UnequipItem(CustomSlotCreator.GetSlotItem(__instance, item), triggerEquipEffects: false);
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), "GetSetCount")]
	[HarmonyPostfix]
	private static void GetSetCountPostfix(ref int __result, ref Humanoid __instance, string setName)
	{
		if (!CustomSlotCreator.customSlotItemData.TryGetValue(__instance, out var slots) || slots.Count == 0) return;
		foreach (string item in slots.Keys.ToList())
		{
			if (CustomSlotCreator.IsSlotOccupied(__instance, item) && CustomSlotCreator.GetSlotItem(__instance, item).m_shared.m_setName == setName)
			{
				__result++;
			}
		}
	}

	public static HashSet<StatusEffect> GetStatusEffectsFromCustomSlotItems(Humanoid __instance)
	{
		HashSet<StatusEffect> hashSet = new HashSet<StatusEffect>();
		if (!CustomSlotCreator.customSlotItemData.TryGetValue(__instance, out var slots)) return hashSet;
		foreach (string key in slots.Keys)
		{
			if (CustomSlotCreator.IsSlotOccupied(__instance, key))
			{
				if ((bool)CustomSlotCreator.GetSlotItem(__instance, key).m_shared.m_equipStatusEffect)
				{
					StatusEffect equipStatusEffect = CustomSlotCreator.GetSlotItem(__instance, key).m_shared.m_equipStatusEffect;
					hashSet.Add(equipStatusEffect);
				}
				if (__instance.HaveSetEffect(CustomSlotCreator.GetSlotItem(__instance, key)))
				{
					StatusEffect setStatusEffect = CustomSlotCreator.GetSlotItem(__instance, key).m_shared.m_setStatusEffect;
					hashSet.Add(setStatusEffect);
				}
			}
		}
		return hashSet;
	}
}
