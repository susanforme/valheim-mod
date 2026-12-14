// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class NoCraftStationLevel
{
	private static FieldInfo _selected;

	private static PropertyInfo _selRecipe;

	private static PropertyInfo _selItem;

	internal static bool Enforce(Player player)
	{
		if (AllInOnePlugin.NoCraftCost == null || !AllInOnePlugin.NoCraftCost.Value)
		{
			return false;
		}
		if (player == null || player.NoCostCheat())
		{
			return false;
		}
		if (ZoneSystem.instance != null && ZoneSystem.instance.m_globalKeysEnums.Contains(GlobalKeys.NoCraftCost))
		{
			return false;
		}
		return true;
	}

	internal static bool LevelOk(Player player, Recipe recipe, ItemDrop.ItemData upgradeItem)
	{
		if (recipe == null)
		{
			return true;
		}
		int qualityLevel = ((upgradeItem == null) ? 1 : (upgradeItem.m_quality + 1));
		return player.RequiredCraftingStation(recipe, qualityLevel, checkLevel: true);
	}

	internal static bool Selected(InventoryGui gui, out Recipe recipe, out ItemDrop.ItemData item)
	{
		recipe = null;
		item = null;
		if (_selected == null)
		{
			_selected = AccessTools.Field(typeof(InventoryGui), "m_selectedRecipe");
			if (_selected == null)
			{
				return false;
			}
			_selRecipe = AccessTools.Property(_selected.FieldType, "Recipe");
			_selItem = AccessTools.Property(_selected.FieldType, "ItemData");
		}
		if (_selRecipe == null || _selItem == null)
		{
			return false;
		}
		object value = _selected.GetValue(gui);
		recipe = _selRecipe.GetValue(value, null) as Recipe;
		item = _selItem.GetValue(value, null) as ItemDrop.ItemData;
		return recipe != null;
	}
}

[HarmonyPatch(typeof(InventoryGui), "AddRecipeToList")]
internal static class Patch_InventoryGui_AddRecipeToList_StationLevel
{
	private static void Prefix(Player player, Recipe recipe, ItemDrop.ItemData item, ref bool canCraft)
	{
		if (canCraft && NoCraftStationLevel.Enforce(player) && !NoCraftStationLevel.LevelOk(player, recipe, item))
		{
			canCraft = false;
		}
	}
}

[HarmonyPatch(typeof(InventoryGui), "UpdateRecipe")]
internal static class Patch_InventoryGui_UpdateRecipe_StationLevel
{
	private static void Postfix(InventoryGui __instance, Player player, Color ___m_minStationLevelBasecolor)
	{
		if (!NoCraftStationLevel.Enforce(player) || !NoCraftStationLevel.Selected(__instance, out var recipe, out var item) || NoCraftStationLevel.LevelOk(player, recipe, item))
		{
			return;
		}
		if (__instance.m_craftButton != null)
		{
			__instance.m_craftButton.interactable = false;
			UITooltip component = __instance.m_craftButton.GetComponent<UITooltip>();
			if (component != null)
			{
				component.m_text = Localization.instance.Localize("$msg_missingstation");
			}
		}
		if (__instance.m_minStationLevelText != null && __instance.m_minStationLevelIcon != null && __instance.m_minStationLevelIcon.gameObject.activeSelf)
		{
			__instance.m_minStationLevelText.color = ((Mathf.Sin(Time.time * 10f) > 0f) ? Color.red : ___m_minStationLevelBasecolor);
		}
	}
}

[HarmonyPatch(typeof(InventoryGui), "DoCrafting")]
internal static class Patch_InventoryGui_DoCrafting_StationLevel
{
	private static bool Prefix(Player player, Recipe ___m_craftRecipe, ItemDrop.ItemData ___m_craftUpgradeItem)
	{
		if (___m_craftRecipe == null || !NoCraftStationLevel.Enforce(player))
		{
			return true;
		}
		return NoCraftStationLevel.LevelOk(player, ___m_craftRecipe, ___m_craftUpgradeItem);
	}
}
