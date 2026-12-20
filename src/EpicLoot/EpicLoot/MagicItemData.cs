using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using EpicLoot.MagicItemEffects;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot;

public static class MagicItemData
{
	[HarmonyPatch(typeof(Inventory), "AddItem", new Type[] { typeof(ItemDrop.ItemData) })]
	private static class Inventory_AddItem_Patch
	{
		[UsedImplicitly]
		private static void Prefix(ItemDrop.ItemData item, out ItemDrop.ItemData __state)
		{
			__state = _adding;
			_adding = item;
		}

		[UsedImplicitly]
		private static void Finalizer(ItemDrop.ItemData __state)
		{
			_adding = __state;
		}
	}

	[HarmonyPatch(typeof(Inventory), "AddItem", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(Vector2i)
	})]
	private static class Inventory_AddItemAtPosition_Patch
	{
		[UsedImplicitly]
		private static void Prefix(ItemDrop.ItemData item, out ItemDrop.ItemData __state)
		{
			__state = _adding;
			_adding = item;
		}

		[UsedImplicitly]
		private static void Finalizer(ItemDrop.ItemData __state)
		{
			_adding = __state;
		}
	}

	[HarmonyPatch(typeof(Inventory), "CanAddItem", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(int)
	})]
	private static class Inventory_CanAddItem_Patch
	{
		[UsedImplicitly]
		private static void Prefix(ItemDrop.ItemData item, out ItemDrop.ItemData __state)
		{
			__state = _adding;
			_adding = item;
		}

		[UsedImplicitly]
		private static void Finalizer(ItemDrop.ItemData __state)
		{
			_adding = __state;
		}
	}

	[HarmonyPatch(typeof(Inventory), "FindFreeStackItem")]
	private static class Inventory_FindFreeStackItem_Patch
	{
		[UsedImplicitly]
		private static bool Prefix(Inventory __instance, string name, int quality, float worldLevel, ref ItemDrop.ItemData __result, bool __runOriginal)
		{
			ItemDrop.ItemData adding = _adding;
			if (adding == null || !__runOriginal)
			{
				return __runOriginal;
			}
			foreach (ItemDrop.ItemData item in __instance.m_inventory)
			{
				if (item.m_shared.m_name == name && item.m_quality == quality && item.m_stack < item.m_shared.m_maxStackSize && (float)item.m_worldLevel == worldLevel && StacksWith(item, adding))
				{
					__result = item;
					return false;
				}
			}
			__result = null;
			return false;
		}
	}

	[HarmonyPatch(typeof(Inventory), "FindFreeStackSpace")]
	private static class Inventory_FindFreeStackSpace_Patch
	{
		[UsedImplicitly]
		private static bool Prefix(Inventory __instance, string name, float worldLevel, ref int __result, bool __runOriginal)
		{
			ItemDrop.ItemData adding = _adding;
			if (adding == null || !__runOriginal)
			{
				return __runOriginal;
			}
			int num = 0;
			foreach (ItemDrop.ItemData item in __instance.m_inventory)
			{
				if (item.m_shared.m_name == name && item.m_stack < item.m_shared.m_maxStackSize && (float)item.m_worldLevel == worldLevel && StacksWith(item, adding))
				{
					num += item.m_shared.m_maxStackSize - item.m_stack;
				}
			}
			__result = num;
			return false;
		}
	}

	[HarmonyPatch(typeof(Inventory), "AddItem", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(int),
		typeof(int),
		typeof(int),
		typeof(bool)
	})]
	private static class Inventory_AddItemToCell_Patch
	{
		[UsedImplicitly]
		private static bool Prefix(Inventory __instance, ItemDrop.ItemData item, int x, int y, ref bool __result, bool __runOriginal)
		{
			if (!__runOriginal)
			{
				return false;
			}
			ItemDrop.ItemData itemAt = __instance.GetItemAt(x, y);
			if (itemAt == null || itemAt == item || StacksWith(itemAt, item))
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(ItemDrop), "AutoStackItems")]
	private static class ItemDrop_AutoStackItems_Patch
	{
		[UsedImplicitly]
		private static bool Prefix(ItemDrop __instance, bool __runOriginal)
		{
			if (!__runOriginal)
			{
				return false;
			}
			ItemDrop.ItemData itemData = __instance.m_itemData;
			if (itemData.m_shared.m_maxStackSize <= 1 || itemData.m_stack >= itemData.m_shared.m_maxStackSize || __instance.m_haveAutoStacked)
			{
				return false;
			}
			__instance.m_haveAutoStacked = true;
			if (ItemDrop.s_itemMask == 0)
			{
				ItemDrop.s_itemMask = LayerMask.GetMask("item");
			}
			bool flag = false;
			Collider[] array = Physics.OverlapSphere(__instance.transform.position, 4f, ItemDrop.s_itemMask);
			foreach (Collider collider in array)
			{
				if (!collider.attachedRigidbody)
				{
					continue;
				}
				ItemDrop component = collider.attachedRigidbody.GetComponent<ItemDrop>();
				if (!(component == null) && !(component == __instance) && component.m_itemData.m_shared.m_autoStack && !(component.m_nview == null) && component.m_nview.IsValid() && component.m_nview.IsOwner() && !(component.m_itemData.m_shared.m_name != itemData.m_shared.m_name) && component.m_itemData.m_quality == itemData.m_quality)
				{
					int num = itemData.m_shared.m_maxStackSize - itemData.m_stack;
					if (num == 0)
					{
						break;
					}
					if (component.m_itemData.m_stack <= num && StacksWith(itemData, component.m_itemData))
					{
						itemData.m_stack += component.m_itemData.m_stack;
						flag = true;
						component.m_nview.Destroy();
					}
				}
			}
			if (flag)
			{
				__instance.Save();
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "DoCrafting")]
	private static class InventoryGui_DoCrafting_Patch
	{
		internal static ItemDrop.ItemData Upgrading;

		[UsedImplicitly]
		[HarmonyPriority(800)]
		private static void Prefix(InventoryGui __instance)
		{
			Upgrading = __instance.m_craftUpgradeItem;
		}

		[UsedImplicitly]
		private static void Finalizer()
		{
			Upgrading = null;
		}
	}

	[HarmonyPatch(typeof(Inventory), "AddItem", new Type[]
	{
		typeof(string),
		typeof(int),
		typeof(int),
		typeof(int),
		typeof(long),
		typeof(string),
		typeof(Vector2i),
		typeof(bool),
		typeof(bool),
		typeof(bool)
	})]
	private static class Inventory_AddItemByName_Patch
	{
		[UsedImplicitly]
		private static void Postfix(ItemDrop.ItemData __result)
		{
			ItemDrop.ItemData upgrading = InventoryGui_DoCrafting_Patch.Upgrading;
			if (upgrading != null && __result != null && !(__result.m_shared?.m_name != upgrading.m_shared?.m_name))
			{
				InventoryGui_DoCrafting_Patch.Upgrading = null;
				if (upgrading.m_customData != null && upgrading.m_customData.Count > 0)
				{
					__result.m_customData = new Dictionary<string, string>(upgrading.m_customData);
				}
			}
		}
	}

	public const string Key = "randyknapp.mods.epicloot#EpicLoot.MagicItemComponent";

	private static readonly ConditionalWeakTable<ItemDrop.ItemData, MagicItemComponent> Components = new ConditionalWeakTable<ItemDrop.ItemData, MagicItemComponent>();

	private static ItemDrop.ItemData _adding;

	public static string RawOf(ItemDrop.ItemData item)
	{
		Dictionary<string, string> dictionary = item?.m_customData;
		if (dictionary == null || dictionary.Count == 0 || !dictionary.TryGetValue("randyknapp.mods.epicloot#EpicLoot.MagicItemComponent", out var value) || string.IsNullOrEmpty(value) || value == "null")
		{
			return null;
		}
		return value;
	}

	public static bool HasMagicData(ItemDrop.ItemData item)
	{
		return RawOf(item) != null;
	}

	public static MagicItemComponent Get(ItemDrop.ItemData item)
	{
		MagicItemComponent magicItemComponent = Resolve(item, create: false);
		if (magicItemComponent?.MagicItem == null)
		{
			return null;
		}
		return magicItemComponent;
	}

	public static MagicItemComponent GetOrCreate(ItemDrop.ItemData item)
	{
		return Resolve(item, create: true);
	}

	internal static void RefreshSocketValues(ItemDrop.ItemData item)
	{
		if (item != null && Components.TryGetValue(item, out var value))
		{
			value.RefreshSocketValues();
		}
	}

	private static MagicItemComponent Resolve(ItemDrop.ItemData item, bool create)
	{
		if (item == null)
		{
			return null;
		}
		string text = RawOf(item);
		if (text == null && !create)
		{
			return null;
		}
		if (Components.TryGetValue(item, out var value))
		{
			if ((object)value.Raw != text)
			{
				value.Reload(text);
			}
			value.RefreshSocketValues();
			return value;
		}
		value = new MagicItemComponent(item);
		Components.Add(item, value);
		value.Reload(text);
		value.RefreshSocketValues();
		return value;
	}

	public static bool Remove(ItemDrop.ItemData item)
	{
		if (item?.m_customData == null)
		{
			return false;
		}
		if (Components.TryGetValue(item, out var value))
		{
			value.Unload();
			Components.Remove(item);
		}
		else
		{
			Indestructible.Revert(item);
		}
		return item.m_customData.Remove("randyknapp.mods.epicloot#EpicLoot.MagicItemComponent");
	}

	internal static void Store(ItemDrop.ItemData item, string json)
	{
		item.m_customData["randyknapp.mods.epicloot#EpicLoot.MagicItemComponent"] = json;
	}

	public static void CopyFromPrefab(ItemDrop.ItemData item, ItemDrop.ItemData prefabItem)
	{
		if (item?.m_customData != null && RawOf(item) == null)
		{
			string text = RawOf(prefabItem);
			if (text != null)
			{
				item.m_customData["randyknapp.mods.epicloot#EpicLoot.MagicItemComponent"] = text;
			}
		}
	}

	internal static bool StacksWith(ItemDrop.ItemData existing, ItemDrop.ItemData item)
	{
		if (existing == item)
		{
			return true;
		}
		if ((existing.m_customData == null || existing.m_customData.Count == 0) && (item.m_customData == null || item.m_customData.Count == 0))
		{
			return true;
		}
		string text = RawOf(existing);
		string text2 = RawOf(item);
		if (text != null)
		{
			if (text2 != null)
			{
				return string.Equals(text, text2, StringComparison.Ordinal);
			}
			return false;
		}
		return text2 == null;
	}
}
