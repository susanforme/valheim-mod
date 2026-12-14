// Adapted from Azumatt Recycle_N_Reclaim 1.4.5. See Modules.md.
using System;
using System.Collections.Generic;
using System.Linq;
using AllInOne.Reclaim;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;

namespace AllInOne;

internal static partial class ReclaimModule
{
	internal enum Toggle { On = 1, Off = 0 }
	internal static ManualLogSource Log => AllInOnePlugin.Log;
	internal static bool HasAuga, HasEpicLoot;
	internal static ConfigEntry<Toggle> ApplyCraftedBy, discardInvEnabled, lockToAdmin, returnUnknownResources,
		returnEnchantedResources, UnstackableItemsAlwaysReturnAtLeastOneResource, RequireExactCraftingStationForRecycling,
		returnEnchantedResourcesReclaiming, PreventZeroResourceYields, AllowRecyclingUnknownRecipes, ContainerRecyclingEnabled,
		NotifyOnSalvagingImpediments, EnableExperimentalCraftingTabUI, HideEquippedItemsInRecyclingTab, IgnoreItemsOnHotbar,
		StationFilterEnabled, DebugAlwaysDumpAnalysisContext, DebugAllowSpammyLogs;
	internal static ConfigEntry<KeyboardShortcut> hotKey, TrashingKeybind, TrashingModifierKeybind1, UndoRecycleKeybind;
	internal static ConfigEntry<float> returnResources, RecyclingRate, UndoRecycleGracePeriodSeconds, RecipeListScrollSpeedMultiplier;
	internal static ConfigEntry<Color> BorderColorTrashedSlot;
	internal static ConfigEntry<Vector3> ContainerRecyclingButtonPositionJsonString;
	internal static ConfigEntry<bool> DisplayTooltipHint, ShowRecycleYieldInTooltip;
	internal static ConfigEntry<string> TrashedSlotTooltip, StationFilterListString;
	internal static List<string> StationFilterList;
	internal static StationRecyclingTabHolder RecyclingTabButtonHolder;
	internal static bool InRecycleTab => RecyclingTabButtonHolder != null && RecyclingTabButtonHolder.InRecycleTab();
	internal static bool InventoryActive => Available && discardInvEnabled.Value.IsOn();
	internal static bool ContainerActive => Available && ContainerRecyclingEnabled.Value.IsOn();
	internal static bool TabActive => Available && EnableExperimentalCraftingTabUI.Value.IsOn();
	private static bool Available => !Settings.Dedicated && Settings.Ready && rulesValid && Player.m_localPlayer != null;

	internal static void Bind()
	{
		const string general = "Reclaim - 1 - General";
		const string inv = "Reclaim - 2 - Inventory Recycle";
		const string station = "Reclaim - 3 - Reclaiming";
		const string ui = "Reclaim - 4 - UI";
		const string debug = "Reclaim - zDebug";
		string bag = Loc.T("ReclaimModule.Inventory_recycling");
		string marks = Loc.T("ReclaimModule.Recycling_markers_and_hints");
		string craft = Loc.T("ReclaimModule.Station_recycling");
		string display = Loc.T("ReclaimModule.Recycling_panel_and_containers");
		var rate = new AcceptableValueRange<float>(0f, 1f);
		ApplyCraftedBy = Settings.Module(general, "Apply Crafted By", Toggle.On, bag, Loc.T("ReclaimModule.Apply_Crafted_By"), Loc.T("config.ReclaimModule.Apply_Crafted_By.help"));
		discardInvEnabled = Settings.Module(inv, "Enabled", Toggle.On, bag, Loc.T("ReclaimModule.Enabled"), Loc.T("config.ReclaimModule.Enabled.help"));
		lockToAdmin = Settings.Module(inv, "Lock to Admin", Toggle.On, bag, Loc.T("ReclaimModule.Lock_to_Admin"), Loc.T("config.ReclaimModule.Lock_to_Admin.help"));
		hotKey = Settings.Module(inv, "DiscardHotkey(s)", new KeyboardShortcut(KeyCode.Delete), bag, Loc.T("ReclaimModule.Discard_Hotkey_s"), Loc.T("config.ReclaimModule.DiscardHotkey_s.help"), true);
		returnUnknownResources = Settings.Module(inv, "ReturnUnknownResources", Toggle.Off, bag, Loc.T("ReclaimModule.Return_Unknown_Resources"), Loc.T("config.ReclaimModule.ReturnUnknownResources.help"));
		returnEnchantedResources = Settings.Module(inv, "ReturnEnchantedResources", Toggle.On, bag, Loc.T("ReclaimModule.Return_Enchanted_Resources"), Loc.T("config.ReclaimModule.ReturnEnchantedResources.help"));
		returnResources = Settings.Module(inv, "ReturnResources", 1f, bag, Loc.T("ReclaimModule.Return_Resources"), Loc.T("config.ReclaimModule.ReturnResources.help"), range: rate);
		BorderColorTrashedSlot = Settings.Module(inv, "BorderColorTrashedItem", Color.red, marks, Loc.T("ReclaimModule.Border_Color_Trashed_Item"), Loc.T("config.ReclaimModule.BorderColorTrashedItem.help"), true);
		DisplayTooltipHint = Settings.Module(inv, "DisplayTooltipHint", true, marks, Loc.T("ReclaimModule.Display_Tooltip_Hint"), Loc.T("config.ReclaimModule.DisplayTooltipHint.help"), true);
		ShowRecycleYieldInTooltip = Settings.Module(inv, "ShowRecycleYieldInTooltip", false, marks, Loc.T("ReclaimModule.Show_Recycle_Yield_In_Tooltip"), Loc.T("config.ReclaimModule.ShowRecycleYieldInTooltip.help"), true);
		TrashingModifierKeybind1 = Settings.Module(inv, "TrashingModifierKeybind1", new KeyboardShortcut(KeyCode.X), marks, Loc.T("ReclaimModule.Trashing_Modifier_Keybind1"), Loc.T("config.ReclaimModule.TrashingModifierKeybind1.help"), true);
		TrashingKeybind = Settings.Module(inv, "TrashingKeybind", new KeyboardShortcut(KeyCode.Mouse2), marks, Loc.T("ReclaimModule.Trashing_Keybind"), Loc.T("config.ReclaimModule.TrashingKeybind.help"), true);
		TrashedSlotTooltip = Settings.Module(inv, "TrashedSlotTooltip", Loc.T("ReclaimModule.Slot_is_Trashed_and_will_be_a"), marks, Loc.T("ReclaimModule.Trashed_Slot_Tooltip"), Loc.T("config.ReclaimModule.TrashedSlotTooltip.help"), true);
		RecyclingRate = Settings.Module(station, "RecyclingRate", 0.5f, craft, Loc.T("ReclaimModule.Recycling_Rate"), Loc.T("config.ReclaimModule.RecyclingRate.help"), range: rate);
		UnstackableItemsAlwaysReturnAtLeastOneResource = Settings.Module(station, "UnstackableItemsAlwaysReturnAtLeastOneResource", Toggle.On, craft, Loc.T("ReclaimModule.Unstackable_Items_Always_Return_At_Least_One"), Loc.T("config.ReclaimModule.UnstackableItemsAlwaysReturnAtLeastOneResource.help"));
		RequireExactCraftingStationForRecycling = Settings.Module(station, "RequireExactCraftingStationForRecycling", Toggle.On, craft, Loc.T("ReclaimModule.Require_Exact_Crafting_Station_For_Recycling"), Loc.T("config.ReclaimModule.RequireExactCraftingStationForRecycling.help"));
		returnEnchantedResourcesReclaiming = Settings.Module(station, "ReturnEnchantedResources", Toggle.On, craft, Loc.T("ReclaimModule.Return_Enchanted_Resources_2"), Loc.T("ReclaimModule.If_on_and_Epic_Loot_or_Jewelcrafting"));
		PreventZeroResourceYields = Settings.Module(station, "PreventZeroResourceYields", Toggle.On, craft, Loc.T("ReclaimModule.Prevent_Zero_Resource_Yields"), Loc.T("config.ReclaimModule.PreventZeroResourceYields.help"));
		AllowRecyclingUnknownRecipes = Settings.Module(station, "AllowRecyclingUnknownRecipes", Toggle.Off, craft, Loc.T("ReclaimModule.Allow_Recycling_Unknown_Recipes"), Loc.T("config.ReclaimModule.AllowRecyclingUnknownRecipes.help"));
		UndoRecycleKeybind = Settings.Module(station, "UndoRecycleKeybind", new KeyboardShortcut(KeyCode.Z, KeyCode.LeftControl), craft, Loc.T("ReclaimModule.Undo_Recycle_Keybind"), Loc.T("config.ReclaimModule.UndoRecycleKeybind.help"), true);
		UndoRecycleGracePeriodSeconds = Settings.Module(station, "UndoRecycleGracePeriodSeconds", 20f, craft, Loc.T("ReclaimModule.Undo_Recycle_Grace_Period_Seconds"), Loc.T("config.ReclaimModule.UndoRecycleGracePeriodSeconds.help"));
		ContainerRecyclingButtonPositionJsonString = Settings.Module(ui, "ContainerButtonPosition", new Vector3(496f, -374f, -1f), display, Loc.T("ReclaimModule.Container_Button_Position"), Loc.T("config.ReclaimModule.ContainerButtonPosition.help"), true);
		ContainerRecyclingEnabled = Settings.Module(ui, "ContainerRecyclingEnabled", Toggle.On, display, Loc.T("ReclaimModule.Container_Recycling_Enabled"), Loc.T("config.ReclaimModule.ContainerRecyclingEnabled.help"));
		NotifyOnSalvagingImpediments = Settings.Module(ui, "NotifyOnSalvagingImpediments", Toggle.On, display, Loc.T("ReclaimModule.Notify_On_Salvaging_Impediments"), Loc.T("config.ReclaimModule.NotifyOnSalvagingImpediments.help"), true);
		EnableExperimentalCraftingTabUI = Settings.Module(ui, "EnableExperimentalCraftingTabUI", Toggle.On, display, Loc.T("ReclaimModule.Enable_Experimental_Crafting_Tab_UI"), Loc.T("config.ReclaimModule.EnableExperimentalCraftingTabUI.help"));
		HideEquippedItemsInRecyclingTab = Settings.Module(ui, "HideRecipesForEquippedItems", Toggle.On, display, Loc.T("ReclaimModule.Hide_Recipes_For_Equipped_Items"), Loc.T("config.ReclaimModule.HideRecipesForEquippedItems.help"));
		IgnoreItemsOnHotbar = Settings.Module(ui, "IgnoreItemsOnHotbar", Toggle.On, display, Loc.T("ReclaimModule.Ignore_Items_On_Hotbar"), Loc.T("config.ReclaimModule.IgnoreItemsOnHotbar.help"));
		RecipeListScrollSpeedMultiplier = Settings.Module(ui, "RecipeListScrollSpeedMultiplier", 10f, display, Loc.T("ReclaimModule.Recipe_List_Scroll_Speed_Multiplier"), Loc.T("config.ReclaimModule.RecipeListScrollSpeedMultiplier.help"), true, new AcceptableValueRange<float>(1f, 20f));
		RecipeListScrollSpeedMultiplier.SettingChanged += (_, _) => { if (!Settings.Dedicated) RecipeListScroll.Apply(); };
		StationFilterEnabled = Settings.Module(ui, "StationFilterEnabled", Toggle.On, display, Loc.T("ReclaimModule.Station_Filter_Enabled"), Loc.T("config.ReclaimModule.StationFilterEnabled.help"));
		StationFilterListString = Settings.Module(ui, "StationFilterList", "piece_cauldron", display, Loc.T("ReclaimModule.Station_Filter_List"), Loc.T("config.ReclaimModule.StationFilterList.help"));
		void RefreshFilter()
		{
			StationFilterList = StationFilterListString.Value.Split(',').Select(s => s.Trim()).ToList();
			refreshPanel = true;
		}
		foreach (var setting in new[] { StationFilterEnabled, HideEquippedItemsInRecyclingTab, IgnoreItemsOnHotbar, EnableExperimentalCraftingTabUI })
			setting.SettingChanged += (_, _) => refreshPanel = true;
		StationFilterListString.SettingChanged += (_, _) => RefreshFilter();
		RefreshFilter();
		DebugAlwaysDumpAnalysisContext = Settings.Module(debug, "DebugAlwaysDumpAnalysisContext", Toggle.Off, display, Loc.T("ReclaimModule.Debug_Always_Dump_Analysis_Context"), Loc.T("config.ReclaimModule.DebugAlwaysDumpAnalysisContext.help"), true);
		DebugAllowSpammyLogs = Settings.Module(debug, "DebugAllowSpammyLogs", Toggle.Off, display, Loc.T("ReclaimModule.Debug_Allow_Spammy_Logs"), Loc.T("config.ReclaimModule.DebugAllowSpammyLogs.help"), true);
		BindRules();
	}
}
