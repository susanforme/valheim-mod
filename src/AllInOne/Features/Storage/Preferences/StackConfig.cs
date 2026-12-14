// Adapted from Goldenrevolver’s Quick Stack Store Sort Trash Restock 1.4.16 (Copyright © Goldenrevolver 2022).
using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne.Storage;

internal class StorageSettings
{
	internal class GeneralConfig
	{
		public static ConfigEntry<ConfigTemplate> ConfigTemplate;
		public static ConfigEntry<OverrideButtonDisplay> OverrideButtonDisplay;
		public static ConfigEntry<OverrideKeybindBehavior> OverrideKeybindBehavior;
		public static ConfigEntry<OverrideHotkeyBarBehavior> OverrideHotkeyBarBehavior;
		public static ConfigEntry<bool> UseTopDownLogicForEverything;
	}

	internal class ControllerConfig
	{
		public static ConfigEntry<DPadUsage> ControllerDPadUsageInInventoryGrid;
		public static ConfigEntry<KeyboardShortcut> ControllerDPadUsageModifierKeybind;
		public static ConfigEntry<bool> RemoveControllerButtonHintFromTakeAllButton;
		public static ConfigEntry<bool> UseHardcodedControllerSupport;
	}

	internal class FavoriteConfig
	{
		public static ConfigEntry<Color> BorderColorFavoritedItem;
		public static ConfigEntry<Color> BorderColorFavoritedItemOnFavoritedSlot;
		public static ConfigEntry<Color> BorderColorFavoritedSlot;
		public static ConfigEntry<Color> BorderColorTrashFlaggedItem;
		public static ConfigEntry<Color> BorderColorTrashFlaggedItemOnFavoritedSlot;
		public static ConfigEntry<FavoritingToggling> DisplayFavoriteToggleButton;
		public static ConfigEntry<bool> DisplayTooltipHint;
		public static ConfigEntry<KeyboardShortcut> FavoritingModifierKeybind1;
		public static ConfigEntry<KeyboardShortcut> FavoritingModifierKeybind2;
		public static ConfigEntry<FavoriteToggleButtonStyle> FavoriteToggleButtonStyle;
	}

	internal class QuickStackRestockConfig
	{

		public static ConfigEntry<bool> AllowAreaStackingInMultiplayerWithoutMUC;
		public static ConfigEntry<bool> AllowAreaStackingToNonPhysicalContainers;
		public static ConfigEntry<bool> AllowAreaStackingToPhysicalNonPlayerBuiltContainers;
		public static ConfigEntry<bool> SuppressContainerSoundAndVisuals;

	}

	internal class QuickStackConfig
	{
		public static ConfigEntry<bool> ChangeHoldToStackFeatureToUseModdedQuickStackingLogic;
		public static ConfigEntry<ShowTwoButtons> DisplayQuickStackButtons;
		public static ConfigEntry<bool> HideBaseGamePlaceStacksButton;
		public static ConfigEntry<QuickStackBehavior> QuickStackHotkeyBehaviorWhenContainerOpen;
		public static ConfigEntry<bool> QuickStackIncludesHotkeyBar;
		public static ConfigEntry<KeyboardShortcut> QuickStackKeybind;
		public static ConfigEntry<float> QuickStackToNearbyRange;
		public static ConfigEntry<bool> QuickStackTrophiesIntoSameContainer;
		public static ConfigEntry<bool> ShowQuickStackResultMessage;
	}

	internal class RestockConfig
	{
		public static ConfigEntry<ShowTwoButtons> DisplayRestockButtons;
		public static ConfigEntry<float> RestockFromNearbyRange;
		public static ConfigEntry<RestockBehavior> RestockHotkeyBehaviorWhenContainerOpen;
		public static ConfigEntry<bool> RestockIncludesHotkeyBar;
		public static ConfigEntry<KeyboardShortcut> RestockKeybind;
		public static ConfigEntry<bool> RestockOnlyAmmoAndConsumables;
		public static ConfigEntry<bool> RestockOnlyFavoritedItems;
		public static ConfigEntry<int> RestockStackSizeLimitAmmo;
		public static ConfigEntry<int> RestockStackSizeLimitConsumables;
		public static ConfigEntry<int> RestockStackSizeLimitGeneral;
		public static ConfigEntry<bool> ShowRestockResultMessage;
	}

	internal class StoreTakeAllConfig
	{
		public static ConfigEntry<bool> ChestsUseImprovedTakeAllLogic;
		public static ConfigEntry<bool> DisplayStoreAllButton;
		public static ConfigEntry<bool> NeverMoveTakeAllButton;
		public static ConfigEntry<KeyboardShortcut> StoreAllKeybind;
		public static ConfigEntry<bool> StoreAllIncludesEquippedItems;
		public static ConfigEntry<bool> StoreAllIncludesHotkeyBar;
		public static ConfigEntry<KeyboardShortcut> TakeAllKeybind;
	}

	internal class SortConfig
	{
		public static ConfigEntry<AutoSortBehavior> AutoSort;
		public static ConfigEntry<ShowTwoButtons> DisplaySortButtons;
		public static ConfigEntry<bool> DisplaySortCriteriaInLabel;
		public static ConfigEntry<SortCriteriaEnum> SortCriteria;
		public static ConfigEntry<SortBehavior> SortHotkeyBehaviorWhenContainerOpen;
		public static ConfigEntry<bool> SortInAscendingOrder;
		public static ConfigEntry<bool> SortIncludesHotkeyBar;
		public static ConfigEntry<KeyboardShortcut> SortKeybind;
		public static ConfigEntry<bool> SortLeavesEmptyFavoritedSlotsEmpty;
		public static ConfigEntry<bool> SortMergesStacks;
	}

	internal class TrashConfig
	{
		public static ConfigEntry<bool> AlwaysConsiderTrophiesTrashFlagged;
		public static ConfigEntry<bool> DisplayTrashCanUI;
		public static ConfigEntry<bool> EnableQuickTrash;
		public static ConfigEntry<bool> PreventAutoPickupOfTrashFlaggedItems;
		public static ConfigEntry<KeyboardShortcut> QuickTrashKeybind;
		public static ConfigEntry<ShowConfirmDialogOption> ShowConfirmDialogForNormalItem;
		public static ConfigEntry<bool> ShowConfirmDialogForQuickTrash;
		public static ConfigEntry<bool> TrashingCanAffectHotkeyBar;
		public static ConfigEntry<KeyboardShortcut> TrashKeybind;
		public static ConfigEntry<Color> TrashLabelColor;
	}

	internal class DebugConfig
	{
		public static ConfigEntry<DebugLevel> ShowDebugLogs;
		public static ConfigEntry<DebugSeverity> DebugSeverity;
		public static ConfigEntry<ResetFavoritingData> ResetAllFavoritingData;
	}

	public enum OverrideButtonDisplay
	{
		DisableAllNewButtons,
		UseIndividualConfigOptions
	}

	public enum OverrideKeybindBehavior
	{
		DisableAllNewHotkeys,
		UseIndividualConfigOptions
	}

	public enum OverrideHotkeyBarBehavior
	{
		NeverAffectHotkeyBar,
		UseIndividualConfigOptions
	}

	public enum ShowConfirmDialogOption
	{
		Never,
		WhenNotTrashFlagged,
		Always
	}

	public enum ShowTwoButtons
	{
		Both,
		OnlyInventoryButton,
		OnlyContainerButton,
		BothButDependingOnContext,
		Disabled
	}

	public enum QuickStackBehavior
	{
		QuickStackOnlyToCurrentContainer,
		QuickStackToBoth
	}

	public enum RestockBehavior
	{
		RestockOnlyFromCurrentContainer,
		RestockFromBoth
	}

	public enum SortBehavior
	{
		OnlySortContainer,
		SortBoth
	}

	public enum SortCriteriaEnum
	{
		InternalName,
		TranslatedName,
		Value,
		Weight,
		Type
	}

	public enum AutoSortBehavior
	{
		Never,
		SortContainerOnOpen,
		SortPlayerInventoryOnOpen,
		Both
	}

	internal enum DebugLevel
	{
		Disabled,
		Log,
		Warning
	}

	internal enum DebugSeverity
	{
		Normal,
		AlsoSpeedTests,
		Everything
	}

	internal enum ResetFavoritingData
	{
		No,
		YesDeleteAllMyFavoritingData
	}

	internal enum FavoritingToggling
	{
		Disabled,
		EnabledTopButton,
		EnabledBottomButton
	}

	internal enum FavoriteToggleButtonStyle
	{
		DefaultTextStar,
		TextStarInItemFavoriteColor
	}

	internal enum DPadUsage
	{
		InventorySlotMovement,
		Keybinds,
		KeybindsWhileHoldingModifierKey
	}

	internal enum ConfigTemplate
	{
		NotCurrentlyLoadingTemplate,
		BasicControllerKeybinds,
		CustomControllerKeybinds,
		MouseAndKeyboardWithButtons,
		MouseAndKeyboardWithHotkeys,
		GoldensChoice,
		ResetToDefault
	}

	// Presets are limited to this module, never other AllInOne settings.
	private static readonly HashSet<ConfigEntryBase> localOptions = new();
	private static ConfigEntry<T> Bind<T>(string section, string key, T value, string group, string label, string help, bool local)
	{
		var entry = AllInOne.Settings.Module(section, key, value, group, label, help, local);
		if (local) localOptions.Add(entry);
		return entry;
	}

	internal static void LoadConfig()
	{
		localOptions.Clear();

		string section = "Stack - 0 - General";
		GeneralConfig.ConfigTemplate = Bind(section, "ConfigTemplate", ConfigTemplate.NotCurrentlyLoadingTemplate, Loc.T("StackConfig.Storage_General"), Loc.T("StackConfig.Config_Template"), Loc.T("config.StackConfig.ConfigTemplate.help"), local: true);
		GeneralConfig.ConfigTemplate.SettingChanged += ConfigTemplate_SettingChanged;
		GeneralConfig.OverrideButtonDisplay = Bind(section, "OverrideButtonDisplay", OverrideButtonDisplay.UseIndividualConfigOptions, Loc.T("StackConfig.Storage_General"), Loc.T("StackConfig.Override_Button_Display"), Loc.T("config.StackConfig.OverrideButtonDisplay.help"), local: true);
		GeneralConfig.OverrideButtonDisplay.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonRelevantSettingChanged(includeTrashButton: true);
		};
		GeneralConfig.OverrideHotkeyBarBehavior = Bind(section, "OverrideHotkeyBarBehavior", OverrideHotkeyBarBehavior.NeverAffectHotkeyBar, Loc.T("StackConfig.Storage_General"), Loc.T("StackConfig.Override_Hotkey_Bar_Behavior"), Loc.T("config.StackConfig.OverrideHotkeyBarBehavior.help"), local: false);
		GeneralConfig.OverrideKeybindBehavior = Bind(section, "OverrideKeybindBehavior", OverrideKeybindBehavior.UseIndividualConfigOptions, Loc.T("StackConfig.Storage_General"), Loc.T("StackConfig.Override_Keybind_Behavior"), Loc.T("config.StackConfig.OverrideKeybindBehavior.help"), local: true);
		GeneralConfig.UseTopDownLogicForEverything = Bind(section, "UseTopDownLogicForEverything", false, Loc.T("StackConfig.Storage_General"), Loc.T("StackConfig.Use_Top_Down_Logic_For_Everything"), Loc.T("config.StackConfig.UseTopDownLogicForEverything.help"), local: false);

		section = "Stack - 0.1 - Controller General";
		ControllerConfig.ControllerDPadUsageInInventoryGrid = Bind(section, "ControllerDPadUsageInInventoryGrid", DPadUsage.Keybinds, Loc.T("StackConfig.Storage_Controller"), Loc.T("StackConfig.Controller_DPad_Usage_In_Inventory_Grid"), Loc.T("config.StackConfig.ControllerDPadUsageInInventoryGrid.help"), local: true);
		ControllerConfig.ControllerDPadUsageModifierKeybind = Bind(section, "ControllerDPadUsageModifierKeybind", new KeyboardShortcut(KeyCode.None), Loc.T("StackConfig.Storage_Controller"), Loc.T("StackConfig.Controller_DPad_Usage_Modifier_Keybind"), Loc.T("config.StackConfig.ControllerDPadUsageModifierKeybind.help"), local: true);
		ControllerConfig.RemoveControllerButtonHintFromTakeAllButton = Bind(section, "RemoveControllerButtonHintFromTakeAllButton", false, Loc.T("StackConfig.Storage_Controller"), Loc.T("StackConfig.Remove_Controller_Button_Hint_From_Take_All"), Loc.T("config.StackConfig.RemoveControllerButtonHintFromTakeAllButton.help"), local: true);
		ControllerConfig.RemoveControllerButtonHintFromTakeAllButton.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonRelevantSettingChanged();
		};
		ControllerConfig.UseHardcodedControllerSupport = Bind(section, "UseHardcodedControllerSupport", true, Loc.T("StackConfig.Storage_Controller"), Loc.T("StackConfig.Use_Hardcoded_Controller_Support"), Loc.T("config.StackConfig.UseHardcodedControllerSupport.help"), local: true);
		ControllerConfig.UseHardcodedControllerSupport.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonRelevantSettingChanged();
		};

		section = "Stack - 1 - Favoriting";
		FavoriteConfig.BorderColorFavoritedItem = Bind(section, "BorderColorFavoritedItem", new Color(1f, 0.8482759f, 0f), Loc.T("StackConfig.Storage_Favorites"), Loc.T("StackConfig.Border_Color_Favorited_Item"), Loc.T("config.StackConfig.BorderColorFavoritedItem.help"), local: true);
		FavoriteConfig.BorderColorFavoritedItem.SettingChanged += delegate
		{
			FavoritingMode.RefreshDisplay();
		};
		FavoriteConfig.BorderColorFavoritedItemOnFavoritedSlot = Bind(section, "BorderColorFavoritedItemOnFavoritedSlot", new Color(0.5f, 0.67413795f, 0.5f), Loc.T("StackConfig.Storage_Favorites"), Loc.T("StackConfig.Border_Color_Favorited_Item_On_Favorited_Slot"), Loc.T("config.StackConfig.BorderColorFavoritedItemOnFavoritedSlot.help"), local: true);
		FavoriteConfig.BorderColorFavoritedSlot = Bind(section, "BorderColorFavoritedSlot", new Color(0f, 0.5f, 1f), Loc.T("StackConfig.Storage_Favorites"), Loc.T("StackConfig.Border_Color_Favorited_Slot"), Loc.T("config.StackConfig.BorderColorFavoritedSlot.help"), local: true);
		FavoriteConfig.BorderColorTrashFlaggedItem = Bind(section, "BorderColorTrashFlaggedItem", new Color(0.5f, 0f, 0f), Loc.T("StackConfig.Storage_Favorites"), Loc.T("StackConfig.Border_Color_Trash_Flagged_Item"), Loc.T("config.StackConfig.BorderColorTrashFlaggedItem.help"), local: true);
		FavoriteConfig.BorderColorTrashFlaggedItemOnFavoritedSlot = Bind(section, "BorderColorTrashFlaggedItemOnFavoritedSlot", Color.black, Loc.T("StackConfig.Storage_Favorites"), Loc.T("StackConfig.Border_Color_Trash_Flagged_Item_On_Favorited"), Loc.T("config.StackConfig.BorderColorTrashFlaggedItemOnFavoritedSlot.help"), local: true);
		FavoriteConfig.DisplayFavoriteToggleButton = Bind(section, "DisplayFavoriteToggleButton", FavoritingToggling.EnabledTopButton, Loc.T("StackConfig.Storage_Favorites"), Loc.T("StackConfig.Display_Favorite_Toggle_Button"), Loc.T("config.StackConfig.DisplayFavoriteToggleButton.help"), local: true);
		FavoriteConfig.DisplayFavoriteToggleButton.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonRelevantSettingChanged();
		};
		FavoriteConfig.DisplayTooltipHint = Bind(section, "DisplayTooltipHint", true, Loc.T("StackConfig.Storage_Favorites"), Loc.T("StackConfig.Display_Tooltip_Hint"), Loc.T("config.StackConfig.DisplayTooltipHint.help"), local: true);
		FavoriteConfig.FavoritingModifierKeybind1 = Bind(section, "FavoritingModifierKeybind1", new KeyboardShortcut(KeyCode.LeftAlt), Loc.T("StackConfig.Storage_Favorites"), Loc.T("StackConfig.Favoriting_Modifier_Keybind1"), Loc.T("config.StackConfig.FavoritingModifierKeybind1.help"), local: true);
		FavoriteConfig.FavoritingModifierKeybind2 = Bind(section, "FavoritingModifierKeybind2", new KeyboardShortcut(KeyCode.RightAlt), Loc.T("StackConfig.Storage_Favorites"), Loc.T("StackConfig.Favoriting_Modifier_Keybind2"), Loc.T("config.StackConfig.FavoritingModifierKeybind2.help"), local: true);
		FavoriteConfig.FavoriteToggleButtonStyle = Bind(section, "FavoriteToggleButtonStyle", FavoriteToggleButtonStyle.TextStarInItemFavoriteColor, Loc.T("StackConfig.Storage_Favorites"), Loc.T("StackConfig.Favorite_Toggle_Button_Style"), Loc.T("config.StackConfig.FavoriteToggleButtonStyle.help"), local: true);
		FavoriteConfig.FavoriteToggleButtonStyle.SettingChanged += delegate
		{
			FavoritingMode.RefreshDisplay();
		};

		section = "Stack - 2 - Quick Stacking and Restocking";
		QuickStackRestockConfig.AllowAreaStackingInMultiplayerWithoutMUC = Bind(section, "AllowAreaStackingInMultiplayerWithoutMUC", false, Loc.T("StackConfig.Storage_Area_actions"), Loc.T("StackConfig.Allow_Area_Stacking_In_Multiplayer_Without_MUC"), Loc.T("config.StackConfig.AllowAreaStackingInMultiplayerWithoutMUC.help"), local: false);
		QuickStackRestockConfig.AllowAreaStackingInMultiplayerWithoutMUC.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonRelevantSettingChanged();
		};
		QuickStackRestockConfig.AllowAreaStackingToNonPhysicalContainers = Bind(section, "AllowAreaStackingToNonPhysicalContainers", true, Loc.T("StackConfig.Storage_Area_actions"), Loc.T("StackConfig.Allow_Area_Stacking_To_Non_Physical_Containers"), Loc.T("config.StackConfig.AllowAreaStackingToNonPhysicalContainers.help"), local: false);
		QuickStackRestockConfig.AllowAreaStackingToPhysicalNonPlayerBuiltContainers = Bind(section, "AllowAreaStackingToPhysicalNonPlayerBuiltContainers", false, Loc.T("StackConfig.Storage_Area_actions"), Loc.T("StackConfig.Allow_Area_Stacking_To_Physical_Non_Player"), Loc.T("config.StackConfig.AllowAreaStackingToPhysicalNonPlayerBuiltContainers.help"), local: false);
		QuickStackRestockConfig.SuppressContainerSoundAndVisuals = Bind(section, "SuppressContainerSoundAndVisuals", true, Loc.T("StackConfig.Storage_Area_actions"), Loc.T("StackConfig.Suppress_Container_Sound_And_Visuals"), Loc.T("config.StackConfig.SuppressContainerSoundAndVisuals.help"), local: false);

		section = "Stack - 2.1 - Quick Stacking";
		QuickStackConfig.ChangeHoldToStackFeatureToUseModdedQuickStackingLogic = Bind(section, "ChangeHoldToStackFeatureToUseModdedQuickStackingLogic", true, Loc.T("StackConfig.Storage_Deposit"), Loc.T("StackConfig.Change_Hold_To_Stack_Feature_To_Use"), Loc.T("config.StackConfig.ChangeHoldToStackFeatureToUseModdedQuickStackingLogic.help"), local: false);
		QuickStackConfig.DisplayQuickStackButtons = Bind(section, "DisplayQuickStackButtons", ShowTwoButtons.BothButDependingOnContext, Loc.T("StackConfig.Storage_Deposit"), Loc.T("StackConfig.Display_Quick_Stack_Buttons"), Loc.T("config.StackConfig.DisplayQuickStackButtons.help"), local: true);
		QuickStackConfig.DisplayQuickStackButtons.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonRelevantSettingChanged();
		};
		QuickStackConfig.HideBaseGamePlaceStacksButton = Bind(section, "HideBaseGamePlaceStacksButton", true, Loc.T("StackConfig.Storage_Deposit"), Loc.T("StackConfig.Hide_Base_Game_Place_Stacks_Button"), Loc.T("config.StackConfig.HideBaseGamePlaceStacksButton.help"), local: true);
		QuickStackConfig.HideBaseGamePlaceStacksButton.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonRelevantSettingChanged();
		};
		QuickStackConfig.QuickStackHotkeyBehaviorWhenContainerOpen = Bind(section, "QuickStackHotkeyBehaviorWhenContainerOpen", QuickStackBehavior.QuickStackOnlyToCurrentContainer, Loc.T("StackConfig.Storage_Deposit"), Loc.T("StackConfig.Quick_Stack_Hotkey_Behavior_When_Container_Open"), Loc.T("config.StackConfig.QuickStackHotkeyBehaviorWhenContainerOpen.help"), local: false);
		QuickStackConfig.QuickStackIncludesHotkeyBar = Bind(section, "QuickStackIncludesHotkeyBar", true, Loc.T("StackConfig.Storage_Deposit"), Loc.T("StackConfig.Quick_Stack_Includes_Hotkey_Bar"), Loc.T("config.StackConfig.QuickStackIncludesHotkeyBar.help"), local: false);
		QuickStackConfig.QuickStackKeybind = Bind(section, "QuickStackKeybind", new KeyboardShortcut(KeyCode.P), Loc.T("StackConfig.Storage_Deposit"), Loc.T("StackConfig.Quick_Stack_Keybind"), Loc.T("config.StackConfig.QuickStackKeybind.help"), local: true);
		QuickStackConfig.QuickStackToNearbyRange = Bind(section, "QuickStackToNearbyRange", 10f, Loc.T("StackConfig.Storage_Deposit"), Loc.T("StackConfig.Quick_Stack_To_Nearby_Range"), Loc.T("config.StackConfig.QuickStackToNearbyRange.help"), local: false);
		QuickStackConfig.QuickStackToNearbyRange.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonRelevantSettingChanged();
		};
		QuickStackConfig.QuickStackTrophiesIntoSameContainer = Bind(section, "QuickStackTrophiesIntoSameContainer", false, Loc.T("StackConfig.Storage_Deposit"), Loc.T("StackConfig.Quick_Stack_Trophies_Into_Same_Container"), Loc.T("config.StackConfig.QuickStackTrophiesIntoSameContainer.help"), local: false);
		QuickStackConfig.ShowQuickStackResultMessage = Bind(section, "ShowQuickStackResultMessage", true, Loc.T("StackConfig.Storage_Deposit"), Loc.T("StackConfig.Show_Quick_Stack_Result_Message"), Loc.T("config.StackConfig.ShowQuickStackResultMessage.help"), local: true);

		section = "Stack - 2.2 - Quick Restocking";
		RestockConfig.DisplayRestockButtons = Bind(section, "DisplayRestockButtons", ShowTwoButtons.BothButDependingOnContext, Loc.T("StackConfig.Storage_Restock"), Loc.T("StackConfig.Display_Restock_Buttons"), Loc.T("config.StackConfig.DisplayQuickStackButtons.help"), local: true);
		RestockConfig.DisplayRestockButtons.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonRelevantSettingChanged();
		};
		RestockConfig.RestockFromNearbyRange = Bind(section, "RestockFromNearbyRange", 10f, Loc.T("StackConfig.Storage_Restock"), Loc.T("StackConfig.Restock_From_Nearby_Range"), Loc.T("config.StackConfig.QuickStackToNearbyRange.help"), local: false);
		RestockConfig.RestockFromNearbyRange.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonRelevantSettingChanged();
		};
		RestockConfig.RestockHotkeyBehaviorWhenContainerOpen = Bind(section, "RestockHotkeyBehaviorWhenContainerOpen", RestockBehavior.RestockOnlyFromCurrentContainer, Loc.T("StackConfig.Storage_Restock"), Loc.T("StackConfig.Restock_Hotkey_Behavior_When_Container_Open"), Loc.T("config.StackConfig.RestockHotkeyBehaviorWhenContainerOpen.help"), local: false);
		RestockConfig.RestockIncludesHotkeyBar = Bind(section, "RestockIncludesHotkeyBar", true, Loc.T("StackConfig.Storage_Restock"), Loc.T("StackConfig.Restock_Includes_Hotkey_Bar"), Loc.T("config.StackConfig.RestockIncludesHotkeyBar.help"), local: false);
		RestockConfig.RestockKeybind = Bind(section, "RestockKeybind", new KeyboardShortcut(KeyCode.L), Loc.T("StackConfig.Storage_Restock"), Loc.T("StackConfig.Restock_Keybind"), Loc.T("config.StackConfig.RestockKeybind.help"), local: true);
		RestockConfig.RestockOnlyAmmoAndConsumables = Bind(section, "RestockOnlyAmmoAndConsumables", true, Loc.T("StackConfig.Storage_Restock"), Loc.T("StackConfig.Restock_Only_Ammo_And_Consumables"), Loc.T("config.StackConfig.RestockOnlyAmmoAndConsumables.help"), local: false);
		RestockConfig.RestockOnlyFavoritedItems = Bind(section, "RestockOnlyFavoritedItems", false, Loc.T("StackConfig.Storage_Restock"), Loc.T("StackConfig.Restock_Only_Favorited_Items"), Loc.T("config.StackConfig.RestockOnlyFavoritedItems.help"), local: false);
		RestockConfig.RestockStackSizeLimitAmmo = Bind(section, "RestockStackSizeLimitAmmo", 0, Loc.T("StackConfig.Storage_Restock"), Loc.T("StackConfig.Restock_Stack_Size_Limit_Ammo"), Loc.T("config.StackConfig.RestockStackSizeLimitAmmo.help"), local: false);
		RestockConfig.RestockStackSizeLimitConsumables = Bind(section, "RestockStackSizeLimitConsumables", 0, Loc.T("StackConfig.Storage_Restock"), Loc.T("StackConfig.Restock_Stack_Size_Limit_Consumables"), Loc.T("config.StackConfig.RestockStackSizeLimitConsumables.help"), local: false);
		RestockConfig.RestockStackSizeLimitGeneral = Bind(section, "RestockStackSizeLimitGeneral", 0, Loc.T("StackConfig.Storage_Restock"), Loc.T("StackConfig.Restock_Stack_Size_Limit_General"), Loc.T("config.StackConfig.RestockStackSizeLimitGeneral.help"), local: false);
		RestockConfig.ShowRestockResultMessage = Bind(section, "ShowRestockResultMessage", true, Loc.T("StackConfig.Storage_Restock"), Loc.T("StackConfig.Show_Restock_Result_Message"), Loc.T("config.StackConfig.ShowRestockResultMessage.help"), local: true);

		section = "Stack - 3 - Store and Take All";
		StoreTakeAllConfig.ChestsUseImprovedTakeAllLogic = Bind(section, "ChestsUseImprovedTakeAllLogic", true, Loc.T("StackConfig.Storage_Store_and_take_all"), Loc.T("StackConfig.Chests_Use_Improved_Take_All_Logic"), Loc.T("config.StackConfig.ChestsUseImprovedTakeAllLogic.help"), local: false);
		StoreTakeAllConfig.DisplayStoreAllButton = Bind(section, "DisplayStoreAllButton", true, Loc.T("StackConfig.Storage_Store_and_take_all"), Loc.T("StackConfig.Display_Store_All_Button"), Loc.T("config.StackConfig.DisplayStoreAllButton.help"), local: true);
		StoreTakeAllConfig.DisplayStoreAllButton.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonRelevantSettingChanged();
		};
		StoreTakeAllConfig.NeverMoveTakeAllButton = Bind(section, "NeverMoveTakeAllButton", false, Loc.T("StackConfig.Storage_Store_and_take_all"), Loc.T("StackConfig.Never_Move_Take_All_Button"), Loc.T("config.StackConfig.NeverMoveTakeAllButton.help"), local: true);
		StoreTakeAllConfig.StoreAllKeybind = Bind(section, "StoreAllKeybind", new KeyboardShortcut(KeyCode.None), Loc.T("StackConfig.Storage_Store_and_take_all"), Loc.T("StackConfig.Store_All_Keybind"), Loc.T("config.StackConfig.StoreAllKeybind.help"), local: true);
		StoreTakeAllConfig.StoreAllIncludesEquippedItems = Bind(section, "StoreAllIncludesEquippedItems", false, Loc.T("StackConfig.Storage_Store_and_take_all"), Loc.T("StackConfig.Store_All_Includes_Equipped_Items"), Loc.T("config.StackConfig.StoreAllIncludesEquippedItems.help"), local: false);
		StoreTakeAllConfig.StoreAllIncludesHotkeyBar = Bind(section, "StoreAllIncludesHotkeyBar", true, Loc.T("StackConfig.Storage_Store_and_take_all"), Loc.T("StackConfig.Store_All_Includes_Hotkey_Bar"), Loc.T("config.StackConfig.StoreAllIncludesHotkeyBar.help"), local: false);
		StoreTakeAllConfig.TakeAllKeybind = Bind(section, "TakeAllKeybind", new KeyboardShortcut(KeyCode.None), Loc.T("StackConfig.Storage_Store_and_take_all"), Loc.T("StackConfig.Take_All_Keybind"), Loc.T("config.StackConfig.TakeAllKeybind.help"), local: true);

		section = "Stack - 4 - Sorting";
		SortConfig.AutoSort = Bind(section, "AutoSort", AutoSortBehavior.Never, Loc.T("StackConfig.Storage_Sort"), Loc.T("StackConfig.Auto_Sort"), Loc.T("config.StackConfig.AutoSort.help"), local: false);
		SortConfig.DisplaySortButtons = Bind(section, "DisplaySortButtons", ShowTwoButtons.Both, Loc.T("StackConfig.Storage_Sort"), Loc.T("StackConfig.Display_Sort_Buttons"), Loc.T("config.StackConfig.DisplaySortButtons.help"), local: true);
		SortConfig.DisplaySortButtons.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonRelevantSettingChanged();
		};
		SortConfig.DisplaySortCriteriaInLabel = Bind(section, "DisplaySortCriteriaInLabel", false, Loc.T("StackConfig.Storage_Sort"), Loc.T("StackConfig.Display_Sort_Criteria_In_Label"), Loc.T("config.StackConfig.DisplaySortCriteriaInLabel.help"), local: true);
		SortConfig.DisplaySortCriteriaInLabel.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonRelevantSettingChanged();
		};
		SortConfig.SortCriteria = Bind(section, "SortCriteria", SortCriteriaEnum.Type, Loc.T("StackConfig.Storage_Sort"), Loc.T("StackConfig.Sort_Criteria"), Loc.T("config.StackConfig.SortCriteria.help"), local: false);
		SortConfig.SortHotkeyBehaviorWhenContainerOpen = Bind(section, "SortHotkeyBehaviorWhenContainerOpen", SortBehavior.OnlySortContainer, Loc.T("StackConfig.Storage_Sort"), Loc.T("StackConfig.Sort_Hotkey_Behavior_When_Container_Open"), Loc.T("config.StackConfig.SortHotkeyBehaviorWhenContainerOpen.help"), local: false);
		SortConfig.SortInAscendingOrder = Bind(section, "SortInAscendingOrder", true, Loc.T("StackConfig.Storage_Sort"), Loc.T("StackConfig.Sort_In_Ascending_Order"), Loc.T("config.StackConfig.SortInAscendingOrder.help"), local: false);
		SortConfig.SortIncludesHotkeyBar = Bind(section, "SortIncludesHotkeyBar", true, Loc.T("StackConfig.Storage_Sort"), Loc.T("StackConfig.Sort_Includes_Hotkey_Bar"), Loc.T("config.StackConfig.SortIncludesHotkeyBar.help"), local: false);
		SortConfig.SortKeybind = Bind(section, "SortKeybind", new KeyboardShortcut(KeyCode.O), Loc.T("StackConfig.Storage_Sort"), Loc.T("StackConfig.Sort_Keybind"), Loc.T("config.StackConfig.SortKeybind.help"), local: true);
		SortConfig.SortLeavesEmptyFavoritedSlotsEmpty = Bind(section, "SortLeavesEmptyFavoritedSlotsEmpty", true, Loc.T("StackConfig.Storage_Sort"), Loc.T("StackConfig.Sort_Leaves_Empty_Favorited_Slots_Empty"), Loc.T("config.StackConfig.SortLeavesEmptyFavoritedSlotsEmpty.help"), local: false);
		SortConfig.SortMergesStacks = Bind(section, "SortMergesStacks", true, Loc.T("StackConfig.Storage_Sort"), Loc.T("StackConfig.Sort_Merges_Stacks"), Loc.T("config.StackConfig.SortMergesStacks.help"), local: false);

		section = "Stack - 5 - Trashing";
		TrashConfig.AlwaysConsiderTrophiesTrashFlagged = Bind(section, "AlwaysConsiderTrophiesTrashFlagged", false, Loc.T("StackConfig.Storage_Trash"), Loc.T("StackConfig.Always_Consider_Trophies_Trash_Flagged"), Loc.T("config.StackConfig.AlwaysConsiderTrophiesTrashFlagged.help"), local: false);
		TrashConfig.DisplayTrashCanUI = Bind(section, "DisplayTrashCanUI", true, Loc.T("StackConfig.Storage_Trash"), Loc.T("StackConfig.Display_Trash_Can_UI"), Loc.T("config.StackConfig.DisplayTrashCanUI.help"), local: true);
		TrashConfig.DisplayTrashCanUI.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonRelevantSettingChanged(includeTrashButton: true);
		};
		TrashConfig.EnableQuickTrash = Bind(section, "EnableQuickTrash", true, Loc.T("StackConfig.Storage_Trash"), Loc.T("StackConfig.Enable_Quick_Trash"), Loc.T("config.StackConfig.EnableQuickTrash.help"), local: false);
		TrashConfig.PreventAutoPickupOfTrashFlaggedItems = Bind(section, "PreventAutoPickupOfTrashFlaggedItems", false, Loc.T("StackConfig.Storage_Trash"), Loc.T("StackConfig.Prevent_Auto_Pickup_Of_Trash_Flagged_Items"), Loc.T("config.StackConfig.PreventAutoPickupOfTrashFlaggedItems.help"), local: false);
		TrashConfig.QuickTrashKeybind = Bind(section, "QuickTrashKeybind", new KeyboardShortcut(KeyCode.None), Loc.T("StackConfig.Storage_Trash"), Loc.T("StackConfig.Trashing_Keybind"), Loc.T("config.StackConfig.QuickTrashKeybind.help"), local: true);
		TrashConfig.ShowConfirmDialogForNormalItem = Bind(section, "ShowConfirmDialogForNormalItem", ShowConfirmDialogOption.WhenNotTrashFlagged, Loc.T("StackConfig.Storage_Trash"), Loc.T("StackConfig.Show_Confirm_Dialog_For_Normal_Item"), Loc.T("config.StackConfig.ShowConfirmDialogForNormalItem.help"), local: true);
		TrashConfig.ShowConfirmDialogForQuickTrash = Bind(section, "ShowConfirmDialogForQuickTrash", true, Loc.T("StackConfig.Storage_Trash"), Loc.T("StackConfig.Show_Confirm_Dialog_For_Quick_Trash"), Loc.T("config.StackConfig.ShowConfirmDialogForQuickTrash.help"), local: true);
		TrashConfig.TrashingCanAffectHotkeyBar = Bind(section, "TrashingCanAffectHotkeyBar", true, Loc.T("StackConfig.Storage_Trash"), Loc.T("StackConfig.Trashing_Can_Affect_Hotkey_Bar"), Loc.T("config.StackConfig.TrashingCanAffectHotkeyBar.help"), local: false);
		TrashConfig.TrashKeybind = Bind(section, "TrashKeybind", new KeyboardShortcut(KeyCode.Delete), Loc.T("StackConfig.Storage_Trash"), Loc.T("StackConfig.Trash_Keybind"), Loc.T("config.StackConfig.TrashKeybind.help"), local: true);
		TrashConfig.TrashLabelColor = Bind(section, "TrashLabelColor", new Color(1f, 0.8482759f, 0f), Loc.T("StackConfig.Storage_Trash"), Loc.T("StackConfig.Trash_Label_Color"), Loc.T("config.StackConfig.TrashLabelColor.help"), local: true);

		section = "Stack - 8 - Debugging";
		DebugConfig.ShowDebugLogs = Bind(section, "ShowDebugLogs", DebugLevel.Disabled, Loc.T("StackConfig.Storage_Debug"), Loc.T("StackConfig.Show_Debug_Logs"), Loc.T("config.StackConfig.ShowDebugLogs.help"), local: true);
		DebugConfig.ResetAllFavoritingData = Bind(section, "ResetAllFavoritingData", ResetFavoritingData.No, Loc.T("StackConfig.Storage_Debug"), Loc.T("StackConfig.Reset_All_Favoriting_Data"), Loc.T("config.StackConfig.ResetAllFavoritingData.help"), local: true);
		DebugConfig.ResetAllFavoritingData.SettingChanged -= ResetAllFavoritingData_SettingChanged;
		DebugConfig.ResetAllFavoritingData.SettingChanged += ResetAllFavoritingData_SettingChanged;
		DebugConfig.DebugSeverity = Bind(section, "DebugSeverity", DebugSeverity.Normal, Loc.T("StackConfig.Storage_Debug"), Loc.T("StackConfig.Debug_Severity"), Loc.T("config.StackConfig.DebugSeverity.help"), local: true);

		section = "Stack - 9 - Localization";
		LocalizationConfig.TrashLabel = Bind(section, "TrashLabel", string.Empty, Loc.T("StackConfig.Storage_Button_labels"), Loc.T("StackConfig.Trash_Label"), Loc.T("config.StackConfig.TrashLabel.help"), local: true);
		LocalizationConfig.TrashLabel.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonTextTranslationSettingChanged();
		};
		LocalizationConfig.QuickStackLabel = Bind(section, "QuickStackLabel", string.Empty, Loc.T("StackConfig.Storage_Button_labels"), Loc.T("StackConfig.Quick_Stack_Label"), Loc.T("config.StackConfig.QuickStackLabel.help"), local: true);
		LocalizationConfig.QuickStackLabel.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonTextTranslationSettingChanged();
		};
		LocalizationConfig.StoreAllLabel = Bind(section, "StoreAllLabel", string.Empty, Loc.T("StackConfig.Storage_Button_labels"), Loc.T("StackConfig.Store_All_Label"), Loc.T("config.StackConfig.StoreAllLabel.help"), local: true);
		LocalizationConfig.StoreAllLabel.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonTextTranslationSettingChanged();
		};
		LocalizationConfig.TakeAllLabel = Bind(section, "TakeAllLabel", string.Empty, Loc.T("StackConfig.Storage_Button_labels"), Loc.T("StackConfig.Take_All_Label"), Loc.T("config.StackConfig.TakeAllLabel.help"), local: true);
		LocalizationConfig.TakeAllLabel.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonTextTranslationSettingChanged();
		};
		LocalizationConfig.RestockLabel = Bind(section, "RestockLabel", string.Empty, Loc.T("StackConfig.Storage_Button_labels"), Loc.T("StackConfig.Restock_Label"), Loc.T("config.StackConfig.RestockLabel.help"), local: true);
		LocalizationConfig.RestockLabel.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonTextTranslationSettingChanged();
		};
		LocalizationConfig.SortLabel = Bind(section, "SortLabel", string.Empty, Loc.T("StackConfig.Storage_Button_labels"), Loc.T("StackConfig.Sort_Label"), Loc.T("config.StackConfig.SortLabel.help"), local: true);
		LocalizationConfig.SortLabel.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonTextTranslationSettingChanged();
		};
		LocalizationConfig.QuickStackLabelCharacter = Bind(section, "QuickStackLabelCharacter", string.Empty, Loc.T("StackConfig.Storage_Button_labels"), Loc.T("StackConfig.Quick_Stack_Label_Character"), Loc.T("config.StackConfig.QuickStackLabelCharacter.help"), local: true);
		LocalizationConfig.QuickStackLabelCharacter.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonTextTranslationSettingChanged();
		};
		LocalizationConfig.SortLabelCharacter = Bind(section, "SortLabelCharacter", string.Empty, Loc.T("StackConfig.Storage_Button_labels"), Loc.T("StackConfig.Sort_Label_Character"), Loc.T("config.StackConfig.SortLabelCharacter.help"), local: true);
		LocalizationConfig.SortLabelCharacter.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonTextTranslationSettingChanged();
		};
		LocalizationConfig.RestockLabelCharacter = Bind(section, "RestockLabelCharacter", string.Empty, Loc.T("StackConfig.Storage_Button_labels"), Loc.T("StackConfig.Restock_Label_Character"), Loc.T("config.StackConfig.RestockLabelCharacter.help"), local: true);
		LocalizationConfig.RestockLabelCharacter.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonTextTranslationSettingChanged();
		};
		LocalizationConfig.SortByInternalNameLabel = Bind(section, "SortByInternalNameLabel", string.Empty, Loc.T("StackConfig.Storage_Button_labels"), Loc.T("StackConfig.Sort_By_Internal_Name_Label"), Loc.T("config.StackConfig.SortByInternalNameLabel.help"), local: true);
		LocalizationConfig.SortByInternalNameLabel.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonTextTranslationSettingChanged();
		};
		LocalizationConfig.SortByTranslatedNameLabel = Bind(section, "SortByTranslatedNameLabel", string.Empty, Loc.T("StackConfig.Storage_Button_labels"), Loc.T("StackConfig.Sort_By_Translated_Name_Label"), Loc.T("config.StackConfig.SortByTranslatedNameLabel.help"), local: true);
		LocalizationConfig.SortByTranslatedNameLabel.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonTextTranslationSettingChanged();
		};
		LocalizationConfig.SortByValueLabel = Bind(section, "SortByValueLabel", string.Empty, Loc.T("StackConfig.Storage_Button_labels"), Loc.T("StackConfig.Sort_By_Value_Label"), Loc.T("config.StackConfig.SortByValueLabel.help"), local: true);
		LocalizationConfig.SortByValueLabel.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonTextTranslationSettingChanged();
		};
		LocalizationConfig.SortByWeightLabel = Bind(section, "SortByWeightLabel", string.Empty, Loc.T("StackConfig.Storage_Button_labels"), Loc.T("StackConfig.Sort_By_Weight_Label"), Loc.T("config.StackConfig.SortByWeightLabel.help"), local: true);
		LocalizationConfig.SortByWeightLabel.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonTextTranslationSettingChanged();
		};
		LocalizationConfig.SortByTypeLabel = Bind(section, "SortByTypeLabel", string.Empty, Loc.T("StackConfig.Storage_Button_labels"), Loc.T("StackConfig.Sort_By_Type_Label"), Loc.T("config.StackConfig.SortByTypeLabel.help"), local: true);
		LocalizationConfig.SortByTypeLabel.SettingChanged += delegate
		{
			ButtonRenderer.OnButtonTextTranslationSettingChanged();
		};
		LocalizationConfig.QuickStackResultMessageNothing = Bind(section, "QuickStackResultMessageNothing", string.Empty, Loc.T("StackConfig.Storage_Messages"), Loc.T("StackConfig.Quick_Stack_Result_Message_Nothing"), Loc.T("config.StackConfig.QuickStackResultMessageNothing.help"), local: true);
		LocalizationConfig.QuickStackResultMessageNone = Bind(section, "QuickStackResultMessageNone", string.Empty, Loc.T("StackConfig.Storage_Messages"), Loc.T("StackConfig.Quick_Stack_Result_Message_None"), Loc.T("config.StackConfig.QuickStackResultMessageNone.help"), local: true);
		LocalizationConfig.QuickStackResultMessageOne = Bind(section, "QuickStackResultMessageOne", string.Empty, Loc.T("StackConfig.Storage_Messages"), Loc.T("StackConfig.Quick_Stack_Result_Message_One"), Loc.T("config.StackConfig.QuickStackResultMessageOne.help"), local: true);
		LocalizationConfig.QuickStackResultMessageMore = Bind(section, "QuickStackResultMessageMore", string.Empty, Loc.T("StackConfig.Storage_Messages"), Loc.T("StackConfig.Quick_Stack_Result_Message_More"), Loc.T("config.StackConfig.QuickStackResultMessageMore.help"), local: true);
		LocalizationConfig.RestockResultMessageNothing = Bind(section, "RestockResultMessageNothing", string.Empty, Loc.T("StackConfig.Storage_Messages"), Loc.T("StackConfig.Nothing_to_restock"), Loc.T("config.StackConfig.RestockResultMessageNothing.help"), local: true);
		LocalizationConfig.RestockResultMessageNone = Bind(section, "RestockResultMessageNone", string.Empty, Loc.T("StackConfig.Storage_Messages"), Loc.T("StackConfig.Restock_Result_Message_None"), Loc.T("config.StackConfig.RestockResultMessageNone.help"), local: true);
		LocalizationConfig.RestockResultMessagePartial = Bind(section, "RestockResultMessagePartial", string.Empty, Loc.T("StackConfig.Storage_Messages"), Loc.T("StackConfig.Restock_Result_Message_Partial"), Loc.T("config.StackConfig.RestockResultMessagePartial.help"), local: true);
		LocalizationConfig.RestockResultMessageFull = Bind(section, "RestockResultMessageFull", string.Empty, Loc.T("StackConfig.Storage_Messages"), Loc.T("StackConfig.Restock_Result_Message_Full"), Loc.T("config.StackConfig.RestockResultMessageFull.help"), local: true);
		LocalizationConfig.TrashConfirmationOkayButton = Bind(section, "TrashConfirmationOkayButton", string.Empty, Loc.T("StackConfig.Storage_Messages"), Loc.T("StackConfig.Trash_Confirmation_Okay_Button"), Loc.T("config.StackConfig.TrashConfirmationOkayButton.help"), local: true);
		LocalizationConfig.QuickTrashConfirmation = Bind(section, "QuickTrashConfirmation", string.Empty, Loc.T("StackConfig.Storage_Messages"), Loc.T("StackConfig.Show_Confirm_Dialog_For_Quick_Trash"), Loc.T("config.StackConfig.QuickTrashConfirmation.help"), local: true);
		LocalizationConfig.CantTrashFavoritedItemWarning = Bind(section, "CantTrashFavoritedItemWarning", string.Empty, Loc.T("StackConfig.Storage_Messages"), Loc.T("StackConfig.Cant_Trash_Favorited_Item_Warning"), Loc.T("config.StackConfig.CantTrashFavoritedItemWarning.help"), local: true);
		LocalizationConfig.CantTrashHotkeyBarItemWarning = Bind(section, "CantTrashHotkeyBarItemWarning", string.Empty, Loc.T("StackConfig.Storage_Messages"), Loc.T("StackConfig.Cant_Trash_Hotkey_Bar_Item_Warning"), Loc.T("config.StackConfig.CantTrashHotkeyBarItemWarning.help"), local: true);
		LocalizationConfig.CantTrashFlagFavoritedItemWarning = Bind(section, "CantTrashFlagFavoritedItemWarning", string.Empty, Loc.T("StackConfig.Storage_Messages"), Loc.T("StackConfig.Cant_Trash_Flag_Favorited_Item_Warning"), Loc.T("config.StackConfig.CantTrashFlagFavoritedItemWarning.help"), local: true);
		LocalizationConfig.CantFavoriteTrashFlaggedItemWarning = Bind(section, "CantFavoriteTrashFlaggedItemWarning", string.Empty, Loc.T("StackConfig.Storage_Messages"), Loc.T("StackConfig.Cant_Favorite_Trash_Flagged_Item_Warning"), Loc.T("config.StackConfig.CantFavoriteTrashFlaggedItemWarning.help"), local: true);
		LocalizationConfig.FavoritedItemTooltip = Bind(section, "FavoritedItemTooltip", string.Empty, Loc.T("StackConfig.Storage_Messages"), Loc.T("StackConfig.Favorited_Item_Tooltip"), Loc.T("config.StackConfig.FavoritedItemTooltip.help"), local: true);
		LocalizationConfig.TrashFlaggedItemTooltip = Bind(section, "TrashFlaggedItemTooltip", string.Empty, Loc.T("StackConfig.Storage_Messages"), Loc.T("StackConfig.Trash_Flagged_Item_Tooltip"), Loc.T("config.StackConfig.TrashFlaggedItemTooltip.help"), local: true);
	}

	internal static void ConfigTemplate_SettingChanged(object sender, EventArgs e)
	{
		GeneralConfig.ConfigTemplate.SettingChanged -= ConfigTemplate_SettingChanged;
		ApplyTemplate(GeneralConfig.ConfigTemplate.Value);
		GeneralConfig.ConfigTemplate.Value = ConfigTemplate.NotCurrentlyLoadingTemplate;
		GeneralConfig.ConfigTemplate.SettingChanged += ConfigTemplate_SettingChanged;
	}

	internal static void ApplyTemplate(ConfigTemplate template)
	{
		if (template == ConfigTemplate.NotCurrentlyLoadingTemplate)
		{
			return;
		}

		foreach (var pair in AllInOne.Settings.File)
		{
			if (!AllInOne.ConfigSchema.InGroup(pair.Key.Section, AllInOne.ConfigSchema.Stack) ||
				pair.Value.SettingType == typeof(KeyboardShortcut) || pair.Value == GeneralConfig.ConfigTemplate ||
				(AllInOne.Settings.Remote && !localOptions.Contains(pair.Value))) continue;
			pair.Value.BoxedValue = pair.Value.DefaultValue;
		}
		switch (template)
		{
		case ConfigTemplate.BasicControllerKeybinds:
			GeneralConfig.OverrideKeybindBehavior.Value = OverrideKeybindBehavior.DisableAllNewHotkeys;
			ControllerConfig.UseHardcodedControllerSupport.Value = true;
			ControllerConfig.ControllerDPadUsageInInventoryGrid.Value = DPadUsage.Keybinds;
			ControllerConfig.RemoveControllerButtonHintFromTakeAllButton.Value = false;
			break;
		case ConfigTemplate.CustomControllerKeybinds:
			GeneralConfig.OverrideKeybindBehavior.Value = OverrideKeybindBehavior.UseIndividualConfigOptions;
			FavoriteConfig.DisplayFavoriteToggleButton.Value = FavoritingToggling.Disabled;
			ControllerConfig.UseHardcodedControllerSupport.Value = false;
			ControllerConfig.ControllerDPadUsageInInventoryGrid.Value = DPadUsage.InventorySlotMovement;
			ControllerConfig.RemoveControllerButtonHintFromTakeAllButton.Value = true;
			break;
		case ConfigTemplate.MouseAndKeyboardWithButtons:
			GeneralConfig.OverrideKeybindBehavior.Value = OverrideKeybindBehavior.DisableAllNewHotkeys;
			break;
		case ConfigTemplate.MouseAndKeyboardWithHotkeys:
			GeneralConfig.OverrideButtonDisplay.Value = OverrideButtonDisplay.DisableAllNewButtons;
			GeneralConfig.OverrideKeybindBehavior.Value = OverrideKeybindBehavior.UseIndividualConfigOptions;
			break;
		case ConfigTemplate.GoldensChoice:
			GeneralConfig.OverrideKeybindBehavior.Value = OverrideKeybindBehavior.DisableAllNewHotkeys;
			GeneralConfig.OverrideButtonDisplay.Value = OverrideButtonDisplay.UseIndividualConfigOptions;
			if (AllInOne.Settings.Remote) break;
			GeneralConfig.OverrideHotkeyBarBehavior.Value = OverrideHotkeyBarBehavior.UseIndividualConfigOptions;
			QuickStackRestockConfig.AllowAreaStackingInMultiplayerWithoutMUC.Value = true;
			RestockConfig.RestockOnlyAmmoAndConsumables.Value = false;
			RestockConfig.RestockOnlyFavoritedItems.Value = true;
			break;
		}
	}

	internal static void ResetAllFavoritingData_SettingChanged(object sender, EventArgs e)
	{
		ConfigEntry<ResetFavoritingData> resetAllFavoritingData = DebugConfig.ResetAllFavoritingData;
		if (resetAllFavoritingData != null && resetAllFavoritingData.Value == ResetFavoritingData.YesDeleteAllMyFavoritingData)
		{
			DebugConfig.ResetAllFavoritingData.SettingChanged -= ResetAllFavoritingData_SettingChanged;
			DebugConfig.ResetAllFavoritingData.Value = ResetFavoritingData.No;
			DebugConfig.ResetAllFavoritingData.SettingChanged += ResetAllFavoritingData_SettingChanged;
			if (Player.m_localPlayer != null)
			{
				UserConfig playerConfig = UserConfig.GetPlayerConfig(Player.m_localPlayer.GetPlayerID());
				playerConfig.ResetAllFavoriting();
			}
		}
	}
}
