// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace AllInOne;

internal static class SlotStyles
{
	private static readonly Color[] QualityTint = new Color[5]
	{
		Color.white,
		new Color(0.45f, 0.95f, 0.45f),
		new Color(0.4f, 0.7f, 1f),
		new Color(0.8f, 0.5f, 1f),
		new Color(1f, 0.65f, 0.2f)
	};

	internal static bool Quality
	{
		get
		{
			if (AllInOnePlugin.QualityColors != null)
			{
				return AllInOnePlugin.QualityColors.Value;
			}
			return false;
		}
	}

	internal static bool Durability
	{
		get
		{
			if (AllInOnePlugin.DurabilityColors != null)
			{
				return AllInOnePlugin.DurabilityColors.Value;
			}
			return false;
		}
	}

	internal static bool Ammo
	{
		get
		{
			if (AllInOnePlugin.HotbarAmmoCount != null)
			{
				return AllInOnePlugin.HotbarAmmoCount.Value;
			}
			return false;
		}
	}

	internal static Color QualityColor(int q)
	{
		int num = Mathf.Clamp(q, 1, QualityTint.Length) - 1;
		return QualityTint[num];
	}

	internal static Color DurabilityColor(float pct)
	{
		if (pct > 0.5f)
		{
			return Color.Lerp(new Color(1f, 0.85f, 0.2f), new Color(0.35f, 0.9f, 0.35f), (pct - 0.5f) * 2f);
		}
		return Color.Lerp(new Color(0.95f, 0.25f, 0.2f), new Color(1f, 0.85f, 0.2f), pct * 2f);
	}

	internal static int AmmoCount(Inventory inv, ItemDrop.ItemData weapon)
	{
		if (inv == null || weapon == null || string.IsNullOrEmpty(weapon.m_shared.m_ammoType))
		{
			return -1;
		}
		ItemDrop.ItemData.ItemType itemType = weapon.m_shared.m_itemType;
		if (itemType == ItemDrop.ItemData.ItemType.Ammo || itemType == ItemDrop.ItemData.ItemType.AmmoNonEquipable)
		{
			return -1;
		}
		int num = 0;
		foreach (ItemDrop.ItemData allItem in inv.GetAllItems())
		{
			ItemDrop.ItemData.ItemType itemType2 = allItem.m_shared.m_itemType;
			if ((itemType2 == ItemDrop.ItemData.ItemType.Ammo || itemType2 == ItemDrop.ItemData.ItemType.AmmoNonEquipable) && allItem.m_shared.m_ammoType == weapon.m_shared.m_ammoType)
			{
				num += allItem.m_stack;
			}
		}
		return num;
	}
}

[HarmonyPatch(typeof(InventoryGrid), "UpdateGui")]
internal static class Patch_InventoryGrid_UpdateGui_Styles
{
	private static readonly AccessTools.FieldRef<InventoryGrid, Inventory> _inv = AccessTools.FieldRefAccess<InventoryGrid, Inventory>("m_inventory");

	private static readonly AccessTools.FieldRef<InventoryGrid, List<InventoryElement>> _elements = AccessTools.FieldRefAccess<InventoryGrid, List<InventoryElement>>("m_elements");

	private static void Postfix(InventoryGrid __instance)
	{
		if (!SlotStyles.Quality && !SlotStyles.Durability)
		{
			return;
		}
		Inventory inventory = _inv(__instance);
		List<InventoryElement> list = _elements(__instance);
		if (inventory == null || list == null)
		{
			return;
		}
		int width = inventory.GetWidth();
		foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
		{
			int num = allItem.m_gridPos.y * width + allItem.m_gridPos.x;
			if (num < 0 || num >= list.Count)
			{
				continue;
			}
			InventoryElement inventoryElement = list[num];
			if (!(inventoryElement == null))
			{
				if (SlotStyles.Quality && inventoryElement.m_quality != null && allItem.m_shared.m_maxQuality > 1)
				{
					inventoryElement.m_quality.color = SlotStyles.QualityColor(allItem.m_quality);
				}
				if (SlotStyles.Durability && inventoryElement.m_durability != null && inventoryElement.m_durability.gameObject.activeSelf && allItem.m_durability > 0f)
				{
					inventoryElement.m_durability.SetColor(SlotStyles.DurabilityColor(allItem.GetDurabilityPercentage()));
				}
			}
		}
	}
}

[HarmonyPatch(typeof(HotkeyBar), "UpdateIcons")]
internal static class Patch_HotkeyBar_UpdateIcons_Styles
{
	private static FieldInfo _elements;

	private static FieldInfo _items;

	private static FieldInfo _durability;

	private static FieldInfo _amount;

	private static FieldInfo _stackText;

	private static void Postfix(HotkeyBar __instance, Player player)
	{
		if ((!SlotStyles.Durability && !SlotStyles.Ammo) || player == null)
		{
			return;
		}
		if (_elements == null)
		{
			_elements = AccessTools.Field(typeof(HotkeyBar), "m_elements");
			_items = AccessTools.Field(typeof(HotkeyBar), "m_items");
			Type type = AccessTools.Inner(typeof(HotkeyBar), "ElementData");
			if (type != null)
			{
				_durability = AccessTools.Field(type, "m_durability");
				_amount = AccessTools.Field(type, "m_amount");
				_stackText = AccessTools.Field(type, "m_stackText");
			}
		}
		if (_elements == null || _items == null || _durability == null || _amount == null)
		{
			return;
		}
		IList list = _elements.GetValue(__instance) as IList;
		List<ItemDrop.ItemData> list2 = _items.GetValue(__instance) as List<ItemDrop.ItemData>;
		if (list == null || list2 == null)
		{
			return;
		}
		Inventory inventory = player.GetInventory();
		foreach (ItemDrop.ItemData item in list2)
		{
			int x = item.m_gridPos.x;
			if (x < 0 || x >= list.Count)
			{
				continue;
			}
			object obj = list[x];
			if (SlotStyles.Durability && item.m_durability > 0f)
			{
				GuiBar guiBar = _durability.GetValue(obj) as GuiBar;
				if (guiBar != null && guiBar.gameObject.activeSelf)
				{
					guiBar.SetColor(SlotStyles.DurabilityColor(item.GetDurabilityPercentage()));
				}
			}
			if (!SlotStyles.Ammo)
			{
				continue;
			}
			int num = SlotStyles.AmmoCount(inventory, item);
			if (num < 0)
			{
				continue;
			}
			TMP_Text tMP_Text = _amount.GetValue(obj) as TMP_Text;
			if (!(tMP_Text == null))
			{
				if (!tMP_Text.gameObject.activeSelf)
				{
					tMP_Text.gameObject.SetActive(value: true);
				}
				string text = num.ToString();
				if (tMP_Text.text != text)
				{
					tMP_Text.text = text;
				}
				if (_stackText != null)
				{
					_stackText.SetValue(obj, -1);
				}
			}
		}
	}
}
