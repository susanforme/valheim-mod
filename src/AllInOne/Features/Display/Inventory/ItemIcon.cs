// Adapted from shudnal My Little UI 1.2.35. See Modules.md.
using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.Display;

internal static class ItemIcon
{
	private static class DefaultQualityStyle
	{
		public static bool initialized;

		public static TextWrappingModes textWrappingMode;

		public static float fontSize;

		public static bool richText;

		public static Color color;

		public static bool isRightToLeftText;

		public static float lineSpacing;

		public static float characterSpacing;

		public static void Save(TMP_Text quality)
		{
			initialized = true;
			textWrappingMode = quality.textWrappingMode;
			fontSize = quality.fontSize;
			richText = quality.richText;
			color = quality.color;
			isRightToLeftText = quality.isRightToLeftText;
			lineSpacing = quality.lineSpacing;
			characterSpacing = quality.characterSpacing;
		}

		public static void Load(TMP_Text quality)
		{
			quality.textWrappingMode = textWrappingMode;
			quality.fontSize = fontSize;
			quality.richText = richText;
			quality.color = color;
			quality.isRightToLeftText = isRightToLeftText;
			quality.lineSpacing = lineSpacing;
			quality.characterSpacing = characterSpacing;
		}

		public static bool IsTextWasChanged(TMP_Text quality)
		{
			return quality.textWrappingMode != textWrappingMode || quality.fontSize != fontSize || quality.richText != richText || quality.color != color || quality.isRightToLeftText != isRightToLeftText || quality.lineSpacing != lineSpacing || quality.characterSpacing != characterSpacing;
		}
	}

	[HarmonyPatch(typeof(InventoryGrid), "UpdateGui")]
	private static class InventoryGrid_UpdateGui_DurabilityAndScale
	{
		private static readonly HashSet<ItemDrop.ItemData> filterItemQuality = new HashSet<ItemDrop.ItemData>();

		private static readonly HashSet<ItemDrop.ItemData> hideItemQuality = new HashSet<ItemDrop.ItemData>();

		private static readonly List<ItemDrop.ItemData> azuEpiSlotsItems = new List<ItemDrop.ItemData>();

		private static bool IsEAQSEquipmentGrid(InventoryGrid grid)
		{
			return grid.name == "EquipmentSlotGrid";
		}

		private static bool IsEAQSQuickSlotGrid(InventoryGrid grid)
		{
			return grid.name == "QuickSlotGrid";
		}

		private static List<ItemDrop.ItemData> GetAzuEPIEqupmentSlotsItems()
		{
			azuEpiSlotsItems.Clear();
			if (!Player.m_localPlayer)
			{
				return azuEpiSlotsItems;
			}
			Func<Player, ItemDrop.ItemData>[] getItemFuncs = AzuInventory.Items;
			if (getItemFuncs == null)
			{
				return azuEpiSlotsItems;
			}
			foreach (Func<Player, ItemDrop.ItemData> func in getItemFuncs)
			{
				if (func != null)
				{
					ItemDrop.ItemData itemData = func(Player.m_localPlayer);
					if (itemData != null)
					{
						azuEpiSlotsItems.Add(itemData);
					}
				}
			}
			return azuEpiSlotsItems;
		}

		private static void FillItemsToFilter()
		{
			if (AzuInventory.IsLoaded())
			{
				List<ItemDrop.ItemData> azuEPIEqupmentSlotsItems = GetAzuEPIEqupmentSlotsItems();
				if (DisplayModule.itemQualityIgnoreCustomSlots.Value)
				{
					for (int i = 0; i < azuEPIEqupmentSlotsItems.Count; i++)
					{
						filterItemQuality.Add(azuEPIEqupmentSlotsItems[i]);
					}
				}
				else if (DisplayModule.itemQualityIgnoreCustomEquipmentSlots.Value)
				{
					for (int j = 0; j < azuEPIEqupmentSlotsItems.Count; j++)
					{
						if (azuEPIEqupmentSlotsItems[j].IsEquipable())
						{
							filterItemQuality.Add(azuEPIEqupmentSlotsItems[j]);
						}
					}
				}
			}
			if (!global::ExtraSlots.API.IsReady())
			{
				return;
			}
			if (DisplayModule.itemQualityIgnoreCustomSlots.Value)
			{
				foreach (ItemDrop.ItemData allExtraSlotsItem in global::ExtraSlots.API.GetAllExtraSlotsItems())
				{
					filterItemQuality.Add(allExtraSlotsItem);
				}
				return;
			}
			if (!DisplayModule.itemQualityIgnoreCustomEquipmentSlots.Value)
			{
				return;
			}
			foreach (ItemDrop.ItemData equipmentSlotsItem in global::ExtraSlots.API.GetEquipmentSlotsItems())
			{
				filterItemQuality.Add(equipmentSlotsItem);
			}
		}

		private static void FillItemsToHide()
		{
			if (AzuInventory.IsLoaded())
			{
				List<ItemDrop.ItemData> azuEPIEqupmentSlotsItems = GetAzuEPIEqupmentSlotsItems();
				for (int i = 0; i < azuEPIEqupmentSlotsItems.Count; i++)
				{
					hideItemQuality.Add(azuEPIEqupmentSlotsItems[i]);
				}
			}
			if (!global::ExtraSlots.API.IsReady())
			{
				return;
			}
			foreach (ItemDrop.ItemData equipmentSlotsItem in global::ExtraSlots.API.GetEquipmentSlotsItems())
			{
				hideItemQuality.Add(equipmentSlotsItem);
			}
		}

		private static bool IgnoreItemQuality(InventoryGrid grid, ItemDrop.ItemData item)
		{
			return filterItemQuality.Contains(item) || (DisplayModule.itemQualityIgnoreCustomEquipmentSlots.Value && IsEAQSEquipmentGrid(grid)) || (DisplayModule.itemQualityIgnoreCustomSlots.Value && (IsEAQSQuickSlotGrid(grid) || IsEAQSEquipmentGrid(grid)));
		}

		private static bool HideEquipmentSlotsQuality(InventoryGrid grid, ItemDrop.ItemData item)
		{
			return DisplayModule.itemQualityHideCustomEquipmentSlots.Value && (IsEAQSEquipmentGrid(grid) || hideItemQuality.Contains(item));
		}

		[HarmonyPostfix]
		[HarmonyPriority(0)]
		[HarmonyAfter(new string[] { "Azumatt.AzuExtendedPlayerInventory", "shudnal.ExtraSlots" })]
		private static void AllInOne_UpdateGridIcons(InventoryGrid __instance, Inventory ___m_inventory, List<InventoryElement> ___m_elements)
		{
			if (!DisplayModule.Enabled || ___m_inventory == null)
			{
				return;
			}
			filterItemQuality.Clear();
			if (DisplayModule.itemQualityIgnoreCustomEquipmentSlots.Value || DisplayModule.itemQualityIgnoreCustomSlots.Value)
			{
				FillItemsToFilter();
			}
			hideItemQuality.Clear();
			if (DisplayModule.itemQualityHideCustomEquipmentSlots.Value)
			{
				FillItemsToHide();
			}
			int width = ___m_inventory.GetWidth();
			foreach (ItemDrop.ItemData allItem in ___m_inventory.GetAllItems())
			{
				int num = allItem.m_gridPos.y * width + allItem.m_gridPos.x;
				if (0 > num || num >= ___m_elements.Count)
				{
					continue;
				}
				InventoryElement inventoryElement = ___m_elements[num];
				if (!inventoryElement)
				{
					continue;
				}
				UpdateItemIcon(inventoryElement.m_durability, inventoryElement.m_icon, inventoryElement.m_equiped);
				if ((bool)inventoryElement.m_quality)
				{
					if (HideEquipmentSlotsQuality(__instance, allItem) || HideLowQuality(allItem))
					{
						inventoryElement.m_quality.text = string.Empty;
					}
					else if (!IgnoreItemQuality(__instance, allItem))
					{
						UpdateItemQuality(inventoryElement.m_quality, allItem.m_quality);
					}
					else if (DefaultQualityStyle.initialized && DefaultQualityStyle.IsTextWasChanged(inventoryElement.m_quality))
					{
						DefaultQualityStyle.Load(inventoryElement.m_quality);
					}
				}
				if (DisplayModule.inventoryHideLongStack.Value && (bool)inventoryElement.m_amount && inventoryElement.m_amount.text.Length > 7)
				{
					int num2 = inventoryElement.m_amount.text.IndexOf('/');
					if (num2 > 0)
					{
						inventoryElement.m_amount.text = inventoryElement.m_amount.text.Substring(0, num2);
					}
				}
			}
		}
	}

	[HarmonyPatch(typeof(HotkeyBar), "UpdateIcons")]
	private class HotkeyBar_UpdateIcons_DurabilityAndScale
	{
		[HarmonyPriority(0)]
		[HarmonyAfter(new string[] { "Azumatt.AzuExtendedPlayerInventory", "shudnal.ExtraSlots" })]
		private static void Postfix(HotkeyBar __instance, Player player)
		{
			if (!DisplayModule.Enabled || !player || player.IsDead())
			{
				return;
			}
			foreach (HotkeyBar.ElementData element in __instance.m_elements)
			{
				UpdateItemIcon(element.m_durability, element.m_icon, element.m_equiped ? element.m_equiped.GetComponent<Image>() : null);
				if (DisplayModule.inventoryHideLongStack.Value && (bool)element.m_amount && element.m_amount.text.Length > 9)
				{
					element.m_amount.text = element.m_stackText.ToFastString();
				}
			}
		}
	}

	private static Vector3 itemIconScaleOriginal = Vector3.zero;

	private static Color itemEquippedColorOriginal = Color.clear;

	private static Gradient gradient;

	internal static readonly QualitySymbols Symbols = new();

	private static void UpdateItemIcon(GuiBar durability, Image icon, Image equiped)
	{
		if (!icon)
		{
			return;
		}
		if (itemIconScaleOriginal == Vector3.zero)
		{
			itemIconScaleOriginal = icon.transform.localScale;
		}
		var targetScale = itemIconScaleOriginal * Mathf.Clamp(DisplayModule.itemIconScale.Value, 0.2f, 2f);
		var iconTransform = icon.transform;
		if (iconTransform.localScale != targetScale) iconTransform.localScale = targetScale;
		if (equiped != null)
		{
			if (itemEquippedColorOriginal == Color.clear)
			{
				itemEquippedColorOriginal = equiped.color;
			}
			if (DisplayModule.itemEquippedColor.Value != Color.clear)
			{
				equiped.color = DisplayModule.itemEquippedColor.Value;
			}
			else if (itemEquippedColorOriginal != Color.clear)
			{
				equiped.color = itemEquippedColorOriginal;
			}
		}
		if (!DisplayModule.durabilityEnabled.Value || !durability || !durability.gameObject.activeSelf)
		{
			return;
		}
		if (!durability.m_barImage && (bool)durability.m_bar)
		{
			durability.m_barImage = durability.m_bar.GetComponent<Image>();
		}
		UpdateGradient(force: false);
		if (durability.GetSmoothValue() >= 1f)
		{
			if (durability.GetColor() == Color.red)
			{
				durability.SetColor(DisplayModule.durabilityBroken.Value);
			}
			else if (durability.GetColor() != Color.clear)
			{
				durability.gameObject.SetActive(value: false);
			}
		}
		else
		{
			durability.SetColor(gradient.Evaluate(durability.GetSmoothValue()));
		}
	}

	public static void UpdateGradient(bool force = true)
	{
		if (gradient == null || force)
		{
			gradient = new Gradient();
			gradient.SetKeys(new GradientColorKey[4]
			{
				new GradientColorKey(DisplayModule.durabilityBroken.Value, 0f),
				new GradientColorKey(DisplayModule.durabilityAtRisk.Value, 0.33f),
				new GradientColorKey(DisplayModule.durabilityWorn.Value, 0.66f),
				new GradientColorKey(DisplayModule.durabilityFine.Value, 1f)
			}, Array.Empty<GradientAlphaKey>());
		}
	}

	private static char GetQualitySymbol()
	{
		return DisplayModule.itemQualitySymbol.Value.IsNullOrWhiteSpace() ? '★' : DisplayModule.itemQualitySymbol.Value[0];
	}

	public static void FillItemQualityCache() =>
		Symbols.Refresh(GetQualitySymbol(), DisplayModule.itemQualityMax.Value,
			DisplayModule.itemQualityNumericThreshold.Value, DisplayModule.itemQualityColumns.Value,
			DisplayModule.itemQualityRows.Value);

	private static bool HideLowQuality(ItemDrop.ItemData item) =>
		DisplayModule.itemQualityHideLvl1.Value && item.m_quality < 2;

	internal static bool ShowHotbarQuality(ItemDrop.ItemData item) =>
		item?.m_shared?.m_maxQuality > 1 && item.m_quality > 0 && DisplayModule.Enabled &&
		DisplayModule.itemQuality.Value && !HideLowQuality(item) &&
		!(DisplayModule.itemQualityIgnoreCustomSlots.Value && global::ExtraSlots.API.IsReady() &&
			global::ExtraSlots.API.IsItemInSlot(item));

	internal static void UpdateItemQuality(TMP_Text quality, int m_quality, bool compact = false)
	{
		if (!quality || !quality.enabled)
		{
			return;
		}
		if (!DefaultQualityStyle.initialized)
		{
			DefaultQualityStyle.Save(quality);
		}
		if (!DisplayModule.itemQuality.Value || m_quality <= 0)
		{
			if (m_quality <= 0 && DisplayModule.itemQuality.Value)
			{
				quality.text = string.Empty;
			}
			if (DefaultQualityStyle.IsTextWasChanged(quality))
			{
				DefaultQualityStyle.Load(quality);
			}
		}
		else
		{
			string value = compact ? null : Symbols.Stars(m_quality);
			bool flag = value != null;
			float value2 = DisplayModule.itemQualitySymbolSize.Value;
			quality.text = (flag ? value : $"{m_quality}<size={value2.ToString(CultureInfo.InvariantCulture)}>{GetQualitySymbol()}</size>");
			quality.textWrappingMode = TextWrappingModes.PreserveWhitespaceNoWrap;
			quality.fontSize = (flag ? value2 : DefaultQualityStyle.fontSize);
			quality.richText = !flag || DefaultQualityStyle.richText;
			quality.color = DisplayModule.itemQualitySymbolColor.Value;
			quality.isRightToLeftText = flag;
			quality.lineSpacing = DisplayModule.itemQualityLineSpacing.Value;
			quality.characterSpacing = DisplayModule.itemQualityCharacterSpacing.Value;
		}
	}
}
