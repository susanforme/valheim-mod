using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace ExtraSlots;

internal static class QueuedEquipIndicator
{
	[HarmonyPatch(typeof(InventoryGrid), "UpdateGui")]
	private static class InventoryGrid_UpdateGui_FadeQueuedIndicator
	{
		[HarmonyPriority(0)]
		private static void Postfix(InventoryGrid __instance, Player player)
		{
			if (!player || player.m_actionQueue.Count == 0 || __instance?.m_inventory == null || __instance.m_inventory != player.GetInventory())
			{
				return;
			}
			bool flag = IsFadeEnabled();
			foreach (InventoryElement element in __instance.m_elements)
			{
				if (element == null || element.m_queued == null || element.m_equiped == null || !element.m_used || !element.m_queued.enabled)
				{
					continue;
				}
				ItemDrop.ItemData itemAt = __instance.m_inventory.GetItemAt(element.Position.x, element.Position.y);
				if (itemAt != null && TryGetQueuedAction(player, itemAt, out var action, out var actionIndex))
				{
					element.m_equiped.enabled = action.m_type == Player.MinorActionData.ActionType.Equip;
					if (flag)
					{
						Update(element.m_queued, action, actionIndex);
					}
				}
			}
		}
	}

	[HarmonyPatch(typeof(Hud), "OnDestroy")]
	private static class Hud_OnDestroy_ClearQueuedIndicatorCache
	{
		private static void Postfix()
		{
			ClearCache();
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnDestroy")]
	private static class InventoryGui_OnDestroy_ClearQueuedIndicatorCache
	{
		private static void Postfix()
		{
			ClearCache();
		}
	}

	private static readonly Dictionary<Image, float> baseAlphas = new Dictionary<Image, float>();

	internal static void OnSettingChanged()
	{
		if (!ExtraSlots.queuedEquipFade.Value)
		{
			RestoreAndClearCache();
		}
	}

	private static bool IsFadeEnabled()
	{
		if (ExtraSlots.queuedEquipFade.Value)
		{
			return true;
		}
		if (baseAlphas.Count > 0)
		{
			RestoreAndClearCache();
		}
		return false;
	}

	internal static void Update(Image image, ItemDrop.ItemData item, Player player)
	{
		if (IsFadeEnabled() && !(image == null) && !(player == null) && item != null && player.m_actionQueue.Count != 0 && TryGetQueuedAction(player, item, out var action, out var actionIndex))
		{
			Update(image, action, actionIndex);
		}
	}

	private static void Update(Image image, Player.MinorActionData action, int actionIndex)
	{
		float baseAlpha = GetBaseAlpha(image);
		Color color = image.color;
		color.a = baseAlpha * GetAlpha(action, actionIndex);
		image.color = color;
	}

	private static float GetBaseAlpha(Image image)
	{
		if (baseAlphas.TryGetValue(image, out var value))
		{
			return value;
		}
		if (baseAlphas.Count > 256)
		{
			(from entry in baseAlphas
				where !entry.Key
				select entry.Key).ToList().ForEach(delegate(Image key)
			{
				baseAlphas.Remove(key);
			});
		}
		value = image.color.a;
		baseAlphas[image] = value;
		return value;
	}

	internal static void Update(GameObject queuedObject, ItemDrop.ItemData item, Player player)
	{
		if (IsFadeEnabled() && !(queuedObject == null) && !(player == null) && item != null && player.m_actionQueue.Count != 0)
		{
			Update(queuedObject.GetComponent<Image>(), item, player);
		}
	}

	private static bool TryGetQueuedAction(Player player, ItemDrop.ItemData item, out Player.MinorActionData action, out int actionIndex)
	{
		action = null;
		actionIndex = -1;
		for (int i = 0; i < player.m_actionQueue.Count; i++)
		{
			Player.MinorActionData minorActionData = player.m_actionQueue[i];
			if (minorActionData.m_item == item && (minorActionData.m_type == Player.MinorActionData.ActionType.Equip || minorActionData.m_type == Player.MinorActionData.ActionType.Unequip))
			{
				action = minorActionData;
				actionIndex = i;
				return true;
			}
		}
		return false;
	}

	private static float GetAlpha(Player.MinorActionData action, int actionIndex)
	{
		if (actionIndex != 0 || action.m_duration <= 0f)
		{
			return 1f;
		}
		return 1f - Mathf.Clamp01(action.m_time / action.m_duration);
	}

	internal static void UpdateHotbarElement(HotkeyBar.ElementData element, Image queuedImage, ItemDrop.ItemData item, Player player, bool updateEquippedState)
	{
		bool flag = IsFadeEnabled();
		if ((!flag && !updateEquippedState) || item == null || !TryGetQueuedAction(player, item, out var action, out var actionIndex))
		{
			return;
		}
		if (updateEquippedState && (bool)element.m_equiped)
		{
			bool flag2 = action.m_type == Player.MinorActionData.ActionType.Equip;
			if (element.m_equiped.activeSelf != flag2)
			{
				element.m_equiped.SetActive(flag2);
			}
		}
		if (flag && (bool)queuedImage)
		{
			Update(queuedImage, action, actionIndex);
		}
	}

	private static void RestoreAndClearCache()
	{
		foreach (KeyValuePair<Image, float> baseAlpha in baseAlphas)
		{
			if ((bool)baseAlpha.Key)
			{
				Color color = baseAlpha.Key.color;
				color.a = baseAlpha.Value;
				baseAlpha.Key.color = color;
			}
		}
		baseAlphas.Clear();
	}

	private static void ClearCache()
	{
		RestoreAndClearCache();
	}
}
