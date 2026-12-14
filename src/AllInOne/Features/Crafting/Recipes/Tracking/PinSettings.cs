// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne.RecipePins;

internal sealed partial class PinModule
{
	public enum PinLayoutMode
	{
		[AllInOne.LocalizedDescription("PinLayoutMode.Auto")] Auto,
		[AllInOne.LocalizedDescription("PinLayoutMode.Vertical")] Vertical,
		[AllInOne.LocalizedDescription("PinLayoutMode.MapHorizontal")] MapHorizontal,
		[AllInOne.LocalizedDescription("PinLayoutMode.BottomRightHorizontal")] BottomRightHorizontal
	}

	public static PinModule Instance;

	internal readonly LocalizationManager LocalizationMgr = new();

	public RecipeManager RecipeMgr;

	public PinScanner ContainerMgr;

	public UIManager UIMgr;

	public DataPersistence DataMgr;

	internal bool _mluiInstalled => global::AllInOne.Display.DisplayModule.Enabled;

	private string _lastLanguage = "";

	private string _currentSessionPlayer;

	private string _pinsLoadedFor;

	private const float LoadRetryInterval = 5f;

	private float _nextLoadRetry;

	private const float ClearAllConfirmWindow = 2f;

	private float _clearAllArmedUntil;

	private const float PinHoldSeconds = 0.3f;

	private bool _pinKeyTracking;

	private bool _pinHoldFired;

	private float _pinKeyDownTime;

	private Vector2 _pinKeyDownPos;

	private static bool _isUiVisible = true;

	internal static ConfigEntry<bool> EnableMod;

	internal static ConfigEntry<PinLayoutMode> LayoutModeConfig;

	internal static ConfigEntry<int> MaximumPins;

	internal static ConfigEntry<int> PinsPerPage;

	internal static ConfigEntry<bool> AutoUnpinAfterCrafting;

	internal static ConfigEntry<bool> AutoUnpinAfterBuilding;

	internal static ConfigEntry<KeyCode> HotkeyPin;

	internal static ConfigEntry<KeyCode> HotkeyUnpin;

	internal static ConfigEntry<KeyCode> HotkeyClearAll;

	internal static ConfigEntry<KeyCode> HotkeyPageSwitch;

	internal static ConfigEntry<KeyCode> HotkeyGatheringList;

	internal static ConfigEntry<KeyCode> HotkeyPinCount;

	internal static ConfigEntry<bool> FitKeyHintBar;

	internal static ConfigEntry<bool> EnableChestScanning;

	internal static ConfigEntry<float> ChestScanRange;

	internal static ConfigEntry<float> ChestScanInterval;

	internal static ConfigEntry<float> UIScale;

	internal static ConfigEntry<float> BackgroundOpacity;

	internal static ConfigEntry<int> FontSizeRecipeName;

	internal static ConfigEntry<int> FontSizeMaterials;

	internal static ConfigEntry<int> HudRecipeIconSize;

	internal static ConfigEntry<int> HudMaterialIconSize;

	internal static ConfigEntry<int> HudGroupIconSize;

	internal static ConfigEntry<bool> EnableCraftReadiness;

	internal static ConfigEntry<bool> ShowSingleUnitRequirement;

	internal static ConfigEntry<bool> ShowStationRequirement;

	internal static ConfigEntry<bool> ShowPinsOnlyWithInventory;

	internal static ConfigEntry<bool> InventoryBackground;

	internal static ConfigEntry<Color> ColorHeader;

	internal static ConfigEntry<Color> ColorEnoughInInventory;

	internal static ConfigEntry<Color> ColorEnoughWithChests;

	internal static ConfigEntry<Color> ColorMissing;

	internal static ConfigEntry<Color> ColorCraftReady;

	internal static ConfigEntry<Color> ColorCraftNotReady;

	internal static ConfigEntry<Color> ColorPaginationActive;

	internal static ConfigEntry<float> PaginationInactiveOpacity;

	internal static ConfigEntry<int> PaginationDotSize;

	internal static ConfigEntry<int> PaginationDotSpacing;

	internal static ConfigEntry<bool> EnableGatheringList;

	internal static ConfigEntry<int> AutoOpenGatheringListAt;

	internal static ConfigEntry<int> GatheringListColumns;

	internal static ConfigEntry<int> GatheringListFontSizeTitle;

	internal static ConfigEntry<int> GatheringListFontSizeMaterials;

	internal static ConfigEntry<Vector2> ContainerGatheringListPosition;

	internal static ConfigEntry<bool> SinglePinBesideChest;

	internal static ConfigEntry<int> GroupCompactThreshold;

	internal static ConfigEntry<int> GroupCompactMaxRows;

	internal static ConfigEntry<int> GroupIconFontSize;

	internal static ConfigEntry<float> MyPinsPanelWidth;

	internal static ConfigEntry<float> MyPinsPanelHeight;

	internal static ConfigEntry<Vector2> MyPinsPanelPosition;

	internal static ConfigEntry<Color> ButtonTextColor;

	internal static ConfigEntry<Vector2> MyPinsButtonPosition;

	internal static ConfigEntry<int> MyPinsButtonSize;

	internal static ConfigEntry<float> MaterialIconSize;

	internal static ConfigEntry<int> MaterialFontSize;

	internal static ConfigEntry<float> MaterialStripHeight;

	internal static bool GatheringListOpen { get => PlayerPrefs.GetInt(SaveKeys.RecipePins + ".GatheringOpen") == 1; set => PlayerPrefs.SetInt(SaveKeys.RecipePins + ".GatheringOpen", value ? 1 : 0); }

	internal static bool GatheringListClosedByHand { get => PlayerPrefs.GetInt(SaveKeys.RecipePins + ".GatheringClosed") == 1; set => PlayerPrefs.SetInt(SaveKeys.RecipePins + ".GatheringClosed", value ? 1 : 0); }

	internal static ConfigEntry<float> VerticalListWidth;

	internal static ConfigEntry<float> VerticalPinSpacing;

	internal static ConfigEntry<Vector2> VerticalPosition;

	internal static ConfigEntry<float> HorizontalColumnWidth;

	internal static ConfigEntry<float> HorizontalPinSpacing;

	internal static ConfigEntry<Vector2> HorizontalPosition;

	internal static ConfigEntry<float> BottomRightColumnWidth;

	internal static ConfigEntry<float> BottomRightPinSpacing;

	internal static ConfigEntry<Vector2> BottomRightPosition;

	internal static ConfigEntry<bool> AvoidKeyHintBar;

	internal static ConfigEntry<float> KeyHintBarOffset;

	internal static ConfigEntry<bool> EnableDebugLogging;

	internal bool _mluiMapListEnabled => global::AllInOne.Display.DisplayModule.statusEffectsPositionEnabled?.Value ?? true;
	internal bool _mluiNoMapListEnabled => global::AllInOne.Display.DisplayModule.statusEffectsPositionEnabledNomap?.Value ?? true;

	public static bool IsUiVisible => _isUiVisible;

	internal bool IsPinDataLoaded
	{
		get
		{
			if (_pinsLoadedFor == null)
			{
				return false;
			}
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer != null)
			{
				return localPlayer.GetPlayerID() == _playerId && localPlayer.GetPlayerName() == _pinsLoadedFor;
			}
			return false;
		}
	}

	public bool IsHorizontalMode => LayoutModeConfig.Value switch
	{
		PinLayoutMode.BottomRightHorizontal or PinLayoutMode.MapHorizontal => true,
		PinLayoutMode.Vertical => false,
		_ => _mluiInstalled && (Game.m_noMap ? _mluiNoMapListEnabled : _mluiMapListEnabled)
	};

	private void BindConfigs()
	{
		EnableMod = Settings.Module("BatchCraft - Pins - 01 - General", "EnableMod", true, Loc.T("PinSettings.Recipe_pins_General"), Loc.T("PinSettings.Enable_Recipe_Pinning"), Loc.T("config.PinSettings.EnableMod.help"), local: false);
		LayoutModeConfig = Settings.Module("BatchCraft - Pins - 01 - General", "LayoutMode", PinLayoutMode.Auto, Loc.T("PinSettings.Recipe_pins_General"), Loc.T("PinSettings.Layout_Mode"), Loc.T("config.PinSettings.LayoutMode.help"), local: true);
		LayoutModeConfig.SettingChanged += delegate
		{
			if (Settings.Dedicated) return;
			UIMgr?.DestroyUI();
		};
		MaximumPins = Settings.Module("BatchCraft - Pins - 01 - General", "MaximumPins", 10, Loc.T("PinSettings.Recipe_pins_General"), Loc.T("PinSettings.Maximum_Pins"), Loc.T("config.PinSettings.MaximumPins.help"), local: true, range: new AcceptableValueRange<int>(1, 20));
		PinsPerPage = Settings.Module("BatchCraft - Pins - 01 - General", "PinsPerPage", 5, Loc.T("PinSettings.Recipe_pins_General"), Loc.T("PinSettings.Pins_Per_Page"), Loc.T("config.PinSettings.PinsPerPage.help"), local: true, range: new AcceptableValueRange<int>(1, 10));
		PinsPerPage.SettingChanged += delegate
		{
			UIMgr?.ResetPage();
			UIMgr?.DestroyUI();
		};
		AutoUnpinAfterCrafting = Settings.Module("BatchCraft - Pins - 01 - General", "AutoUnpinAfterCrafting", true, Loc.T("PinSettings.Recipe_pins_General"), Loc.T("PinSettings.Auto_Unpin_After_Crafting"), Loc.T("config.PinSettings.AutoUnpinAfterCrafting.help"), local: true);
		AutoUnpinAfterBuilding = Settings.Module("BatchCraft - Pins - 01 - General", "AutoUnpinAfterBuilding", true, Loc.T("PinSettings.Recipe_pins_General"), Loc.T("PinSettings.Auto_Unpin_After_Building"), Loc.T("config.PinSettings.AutoUnpinAfterBuilding.help"), local: true);
		HotkeyPin = Settings.Module("BatchCraft - Pins - 02 - Controls", "HotkeyPin", KeyCode.Insert, Loc.T("PinSettings.Recipe_pins_Controls"), Loc.T("PinSettings.Hotkey_Pin"), Loc.T("config.PinSettings.HotkeyPin.help"), local: true);
		HotkeyPin.SettingChanged += delegate
		{
			if (Settings.Dedicated) return;
			KeyHintInjector.RefreshKeys();
		};
		HotkeyUnpin = Settings.Module("BatchCraft - Pins - 02 - Controls", "HotkeyUnpin", KeyCode.LeftShift, Loc.T("PinSettings.Recipe_pins_Controls"), Loc.T("PinSettings.Hotkey_Unpin"), Loc.T("config.PinSettings.HotkeyUnpin.help"), local: true);
		HotkeyUnpin.SettingChanged += delegate
		{
			if (Settings.Dedicated) return;
			KeyHintInjector.RefreshKeys();
		};
		HotkeyGatheringList = Settings.Module("BatchCraft - Pins - 02 - Controls", "HotkeyGatheringList", KeyCode.PageDown, Loc.T("PinSettings.Recipe_pins_Controls"), Loc.T("PinSettings.Hotkey_Gathering_List"), Loc.T("config.PinSettings.HotkeyGatheringList.help"), local: true);
		HotkeyPageSwitch = Settings.Module("BatchCraft - Pins - 02 - Controls", "HotkeyPageSwitch", KeyCode.End, Loc.T("PinSettings.Recipe_pins_Controls"), Loc.T("PinSettings.Hotkey_Page_Switch"), Loc.T("config.PinSettings.HotkeyPageSwitch.help"), local: true);
		HotkeyClearAll = Settings.Module("BatchCraft - Pins - 02 - Controls", "HotkeyClearAll", KeyCode.None, Loc.T("PinSettings.Recipe_pins_Controls"), Loc.T("PinSettings.Hotkey_Clear_All"), Loc.T("config.PinSettings.HotkeyClearAll.help"), local: true);
		FitKeyHintBar = Settings.Module("BatchCraft - Pins - 02 - Controls", "FitKeyHintBar", true, Loc.T("PinSettings.Recipe_pins_Controls"), Loc.T("PinSettings.Fit_Key_Hint_Bar"), Loc.T("config.PinSettings.FitKeyHintBar.help"), local: true);
		HotkeyPinCount = Settings.Module("BatchCraft - Pins - 02 - Controls", "HotkeyPinCount", KeyCode.None, Loc.T("PinSettings.Recipe_pins_Controls"), Loc.T("PinSettings.Hotkey_Pin_Count"), Loc.T("config.PinSettings.HotkeyPinCount.help"), local: true);
		EnableChestScanning = Settings.Module("BatchCraft - Pins - 03 - Chest Scanner", "EnableChestScanning", true, Loc.T("PinSettings.Recipe_pins_Chest_scan"), Loc.T("PinSettings.Enable_Chest_Scanning"), Loc.T("config.PinSettings.EnableChestScanning.help"), local: false);
		ChestScanRange = Settings.Module("BatchCraft - Pins - 03 - Chest Scanner", "ChestScanRange", 25f, Loc.T("PinSettings.Recipe_pins_Chest_scan"), Loc.T("PinSettings.Chest_Scan_Range"), Loc.T("config.PinSettings.ChestScanRange.help"), local: false, range: new AcceptableValueRange<float>(5f, 100f));
		ChestScanInterval = Settings.Module("BatchCraft - Pins - 03 - Chest Scanner", "ChestScanInterval", 1f, Loc.T("PinSettings.Recipe_pins_Chest_scan"), Loc.T("PinSettings.Chest_Scan_Interval"), Loc.T("config.PinSettings.ChestScanInterval.help"), local: false, range: new AcceptableValueRange<float>(0.5f, 10f));
		UIScale = Settings.Module("BatchCraft - Pins - 04 - HUD Appearance", "UIScale", 0.75f, Loc.T("PinSettings.Recipe_pins_HUD_appearance"), Loc.T("PinSettings.UIScale"), Loc.T("config.PinSettings.UIScale.help"), local: true, range: new AcceptableValueRange<float>(0.3f, 3f));
		UIScale.SettingChanged += delegate
		{
			UIMgr?.DestroyUI();
		};
		BackgroundOpacity = Settings.Module("BatchCraft - Pins - 04 - HUD Appearance", "BackgroundOpacity", 0.5f, Loc.T("PinSettings.Recipe_pins_HUD_appearance"), Loc.T("Bindings.Background_Opacity"), Loc.T("config.PinSettings.BackgroundOpacity.help"), local: true, range: new AcceptableValueRange<float>(0f, 1f));
		FontSizeRecipeName = Settings.Module("BatchCraft - Pins - 04 - HUD Appearance", "FontSizeRecipeName", 16, Loc.T("PinSettings.Recipe_pins_HUD_appearance"), Loc.T("PinSettings.Font_Size_Recipe_Name"), Loc.T("config.PinSettings.FontSizeRecipeName.help"), local: true, range: new AcceptableValueRange<int>(8, 40));
		FontSizeRecipeName.SettingChanged += delegate
		{
			RecipeMgr?.RefreshRecipeCache();
		};
		FontSizeMaterials = Settings.Module("BatchCraft - Pins - 04 - HUD Appearance", "FontSizeMaterials", 15, Loc.T("PinSettings.Recipe_pins_HUD_appearance"), Loc.T("PinSettings.Font_Size_Materials"), Loc.T("config.PinSettings.FontSizeMaterials.help"), local: true, range: new AcceptableValueRange<int>(8, 40));
		FontSizeMaterials.SettingChanged += delegate
		{
			RecipeMgr?.RefreshRecipeCache();
		};
		HudRecipeIconSize = Settings.Module("BatchCraft - Pins - 04 - HUD Appearance", "HudRecipeIconSize", 28, Loc.T("PinSettings.Recipe_pins_HUD_appearance"), Loc.T("PinSettings.Hud_Recipe_Icon_Size"), Loc.T("config.PinSettings.HudRecipeIconSize.help"), local: true, range: new AcceptableValueRange<int>(12, 64));
		HudRecipeIconSize.SettingChanged += delegate
		{
			UIMgr?.DestroyUI();
		};
		HudMaterialIconSize = Settings.Module("BatchCraft - Pins - 04 - HUD Appearance", "HudMaterialIconSize", 20, Loc.T("PinSettings.Recipe_pins_HUD_appearance"), Loc.T("PinSettings.Material_Icon_Size"), Loc.T("config.PinSettings.HudMaterialIconSize.help"), local: true, range: new AcceptableValueRange<int>(10, 48));
		HudMaterialIconSize.SettingChanged += delegate
		{
			UIMgr?.DestroyUI();
		};
		HudGroupIconSize = Settings.Module("BatchCraft - Pins - 04 - HUD Appearance", "HudGroupIconSize", 28, Loc.T("PinSettings.Recipe_pins_HUD_appearance"), Loc.T("PinSettings.Hud_Group_Icon_Size"), Loc.T("config.PinSettings.HudGroupIconSize.help"), local: true, range: new AcceptableValueRange<int>(12, 64));
		HudGroupIconSize.SettingChanged += delegate
		{
			UIMgr?.DestroyUI();
		};
		EnableCraftReadiness = Settings.Module("BatchCraft - Pins - 04 - HUD Appearance", "EnableCraftReadiness", true, Loc.T("PinSettings.Recipe_pins_HUD_appearance"), Loc.T("PinSettings.Enable_Craft_Readiness"), Loc.T("config.PinSettings.EnableCraftReadiness.help"), local: true);
		EnableCraftReadiness.SettingChanged += delegate
		{
			RecipeMgr?.RefreshRecipeCache();
		};
		ShowSingleUnitRequirement = Settings.Module("BatchCraft - Pins - 04 - HUD Appearance", "ShowSingleUnitRequirement", true, Loc.T("PinSettings.Recipe_pins_HUD_appearance"), Loc.T("PinSettings.Show_Single_Unit_Requirement"), Loc.T("config.PinSettings.ShowSingleUnitRequirement.help"), local: true);
		ShowSingleUnitRequirement.SettingChanged += delegate
		{
			RecipeMgr?.RefreshRecipeCache();
		};
		ShowPinsOnlyWithInventory = Settings.Module("BatchCraft - Pins - 04 - HUD Appearance", "ShowPinsOnlyWithInventory", false, Loc.T("PinSettings.Recipe_pins_HUD_appearance"), Loc.T("PinSettings.Show_Pins_Only_With_Inventory"), Loc.T("config.PinSettings.ShowPinsOnlyWithInventory.help"), local: true);
		InventoryBackground = Settings.Module("BatchCraft - Pins - 04 - HUD Appearance", "InventoryBackground", true, Loc.T("PinSettings.Recipe_pins_HUD_appearance"), Loc.T("PinSettings.Inventory_Background"), Loc.T("config.PinSettings.InventoryBackground.help"), local: true);
		ShowStationRequirement = Settings.Module("BatchCraft - Pins - 04 - HUD Appearance", "ShowStationRequirement", true, Loc.T("PinSettings.Recipe_pins_HUD_appearance"), Loc.T("PinSettings.Show_Station_Requirement"), Loc.T("config.PinSettings.ShowStationRequirement.help"), local: true);
		ShowStationRequirement.SettingChanged += delegate
		{
			RecipeMgr?.RefreshRecipeCache();
		};
		ColorHeader = Settings.Module("BatchCraft - Pins - 05 - Colors", "ColorHeader", new Color(1f, 0.808f, 0f, 1f), Loc.T("PinSettings.Recipe_pins_Colors"), Loc.T("PinSettings.Color_Header"), Loc.T("config.PinSettings.ColorHeader.help"), local: true);
		ColorHeader.SettingChanged += delegate
		{
			RecipeMgr?.RefreshRecipeCache();
			UIMgr?.DestroyUI();
		};
		ColorEnoughInInventory = Settings.Module("BatchCraft - Pins - 05 - Colors", "ColorEnoughInInventory", new Color(0f, 1f, 0f, 1f), Loc.T("PinSettings.Recipe_pins_Colors"), Loc.T("PinSettings.Color_Enough_In_Inventory"), Loc.T("config.PinSettings.ColorEnoughInInventory.help"), local: true);
		ColorEnoughInInventory.SettingChanged += delegate
		{
			RecipeMgr?.RefreshRecipeCache();
		};
		ColorEnoughWithChests = Settings.Module("BatchCraft - Pins - 05 - Colors", "ColorEnoughWithChests", new Color(1f, 1f, 0f, 1f), Loc.T("PinSettings.Recipe_pins_Colors"), Loc.T("PinSettings.Color_Enough_With_Chests"), Loc.T("config.PinSettings.ColorEnoughWithChests.help"), local: true);
		ColorEnoughWithChests.SettingChanged += delegate
		{
			RecipeMgr?.RefreshRecipeCache();
		};
		ColorMissing = Settings.Module("BatchCraft - Pins - 05 - Colors", "ColorMissing", new Color(1f, 0.33f, 0.33f, 1f), Loc.T("PinSettings.Recipe_pins_Colors"), Loc.T("PinSettings.Color_Missing"), Loc.T("config.PinSettings.ColorMissing.help"), local: true);
		ColorMissing.SettingChanged += delegate
		{
			RecipeMgr?.RefreshRecipeCache();
		};
		ColorCraftReady = Settings.Module("BatchCraft - Pins - 05 - Colors", "ColorCraftReady", new Color(0.2f, 0.9f, 0.3f, 0.85f), Loc.T("PinSettings.Recipe_pins_Colors"), Loc.T("PinSettings.Color_Craft_Ready"), Loc.T("config.PinSettings.ColorCraftReady.help"), local: true);
		ColorCraftReady.SettingChanged += delegate
		{
			RecipeMgr?.RefreshRecipeCache();
		};
		ColorCraftNotReady = Settings.Module("BatchCraft - Pins - 05 - Colors", "ColorCraftNotReady", new Color(0.9f, 0.25f, 0.25f, 0.5f), Loc.T("PinSettings.Recipe_pins_Colors"), Loc.T("PinSettings.Color_Craft_Not_Ready"), Loc.T("config.PinSettings.ColorCraftNotReady.help"), local: true);
		ColorCraftNotReady.SettingChanged += delegate
		{
			RecipeMgr?.RefreshRecipeCache();
		};
		ColorPaginationActive = Settings.Module("BatchCraft - Pins - 06 - Pagination", "ColorPaginationActive", new Color(1f, 0.717f, 0.368f, 1f), Loc.T("PinSettings.Recipe_pins_Pages"), Loc.T("PinSettings.Color_Pagination_Active"), Loc.T("config.PinSettings.ColorPaginationActive.help"), local: true);
		ColorPaginationActive.SettingChanged += delegate
		{
			UIMgr?.UpdateUI(isVisible: true);
		};
		PaginationInactiveOpacity = Settings.Module("BatchCraft - Pins - 06 - Pagination", "PaginationInactiveOpacity", 0.3f, Loc.T("PinSettings.Recipe_pins_Pages"), Loc.T("PinSettings.Pagination_Inactive_Opacity"), Loc.T("config.PinSettings.PaginationInactiveOpacity.help"), local: true, range: new AcceptableValueRange<float>(0.1f, 1f));
		PaginationInactiveOpacity.SettingChanged += delegate
		{
			UIMgr?.UpdateUI(isVisible: true);
		};
		PaginationDotSize = Settings.Module("BatchCraft - Pins - 06 - Pagination", "PaginationDotSize", 10, Loc.T("PinSettings.Recipe_pins_Pages"), Loc.T("PinSettings.Pagination_Dot_Size"), Loc.T("config.PinSettings.PaginationDotSize.help"), local: true, range: new AcceptableValueRange<int>(5, 20));
		PaginationDotSize.SettingChanged += delegate
		{
			UIMgr?.UpdateUI(isVisible: true);
		};
		PaginationDotSpacing = Settings.Module("BatchCraft - Pins - 06 - Pagination", "PaginationDotSpacing", 8, Loc.T("PinSettings.Recipe_pins_Pages"), Loc.T("PinSettings.Pagination_Dot_Spacing"), Loc.T("config.PinSettings.PaginationDotSpacing.help"), local: true, range: new AcceptableValueRange<int>(0, 20));
		PaginationDotSpacing.SettingChanged += delegate
		{
			UIMgr?.UpdateUI(isVisible: true);
		};
		EnableGatheringList = Settings.Module("BatchCraft - Pins - 07 - Gathering List", "EnableGatheringList", true, Loc.T("PinSettings.Recipe_pins_Gathering_list"), Loc.T("PinSettings.Enable_Gathering_List"), Loc.T("config.PinSettings.EnableGatheringList.help"), local: true);
		EnableGatheringList.SettingChanged += delegate
		{
			UIMgr?.DestroyUI();
		};
		AutoOpenGatheringListAt = Settings.Module("BatchCraft - Pins - 07 - Gathering List", "AutoOpenGatheringListAt", 2, Loc.T("PinSettings.Recipe_pins_Gathering_list"), Loc.T("PinSettings.Auto_Open_Gathering_List_At"), Loc.T("config.PinSettings.AutoOpenGatheringListAt.help"), local: true, range: new AcceptableValueRange<int>(0, 20));
		GatheringListColumns = Settings.Module("BatchCraft - Pins - 07 - Gathering List", "GatheringListColumns", 4, Loc.T("PinSettings.Recipe_pins_Gathering_list"), Loc.T("PinSettings.Gathering_List_Columns"), Loc.T("config.PinSettings.GatheringListColumns.help"), local: true, range: new AcceptableValueRange<int>(1, 10));
		GatheringListColumns.SettingChanged += delegate
		{
			UIMgr?.DestroyUI();
		};
		GatheringListFontSizeTitle = Settings.Module("BatchCraft - Pins - 07 - Gathering List", "GatheringListFontSizeTitle", 20, Loc.T("PinSettings.Recipe_pins_Gathering_list"), Loc.T("PinSettings.Gathering_List_Font_Size_Title"), Loc.T("config.PinSettings.GatheringListFontSizeTitle.help"), local: true, range: new AcceptableValueRange<int>(8, 40));
		GatheringListFontSizeTitle.SettingChanged += delegate
		{
			UIMgr?.DestroyUI();
		};
		GatheringListFontSizeMaterials = Settings.Module("BatchCraft - Pins - 07 - Gathering List", "GatheringListFontSizeMaterials", 15, Loc.T("PinSettings.Recipe_pins_Gathering_list"), Loc.T("PinSettings.Gathering_List_Font_Size_Materials"), Loc.T("config.PinSettings.GatheringListFontSizeMaterials.help"), local: true, range: new AcceptableValueRange<int>(8, 40));
		GatheringListFontSizeMaterials.SettingChanged += delegate
		{
			UIMgr?.DestroyUI();
		};
		ContainerGatheringListPosition = Settings.Module("BatchCraft - Pins - 07 - Gathering List", "ContainerGatheringListPosition", new Vector2(90f, 10f), Loc.T("PinSettings.Recipe_pins_Gathering_list"), Loc.T("PinSettings.Container_Gathering_List_Position"), Loc.T("config.PinSettings.ContainerGatheringListPosition.help"), local: true);
		SinglePinBesideChest = Settings.Module("BatchCraft - Pins - 07 - Gathering List", "SinglePinBesideChest", true, Loc.T("PinSettings.Recipe_pins_Gathering_list"), Loc.T("PinSettings.Single_Pin_Beside_Chest"), Loc.T("config.PinSettings.SinglePinBesideChest.help"), local: true);
		GroupCompactThreshold = Settings.Module("BatchCraft - Pins - 08 - Groups", "GroupCompactThreshold", 4, Loc.T("PinSettings.Recipe_pins_Groups"), Loc.T("PinSettings.Group_Compact_Threshold"), Loc.T("config.PinSettings.GroupCompactThreshold.help"), local: true, range: new AcceptableValueRange<int>(1, 10));
		GroupCompactThreshold.SettingChanged += delegate
		{
			RecipeMgr?.RefreshRecipeCache();
		};
		GroupCompactMaxRows = Settings.Module("BatchCraft - Pins - 08 - Groups", "GroupCompactMaxRows", 3, Loc.T("PinSettings.Recipe_pins_Groups"), Loc.T("PinSettings.Group_Compact_Max_Rows"), Loc.T("config.PinSettings.GroupCompactMaxRows.help"), local: true, range: new AcceptableValueRange<int>(1, 10));
		GroupCompactMaxRows.SettingChanged += delegate
		{
			RecipeMgr?.RefreshRecipeCache();
		};
		GroupIconFontSize = Settings.Module("BatchCraft - Pins - 08 - Groups", "GroupIconFontSize", 16, Loc.T("PinSettings.Recipe_pins_Groups"), Loc.T("PinSettings.Group_Icon_Font_Size"), Loc.T("config.PinSettings.GroupIconFontSize.help"), local: true, range: new AcceptableValueRange<int>(8, 32));
		GroupIconFontSize.SettingChanged += delegate
		{
			UIMgr?.DestroyUI();
		};
		MyPinsPanelWidth = Settings.Module("BatchCraft - Pins - 09 - My Pins Panel", "PanelWidth", 375f, Loc.T("PinSettings.Recipe_pins_My_pins"), Loc.T("PinSettings.Panel_Width"), Loc.T("config.PinSettings.PanelWidth.help"), local: true, range: new AcceptableValueRange<float>(200f, 600f));
		MyPinsPanelWidth.SettingChanged += delegate
		{
			UIMgr?.DestroyMyPinsUI();
		};
		MyPinsPanelHeight = Settings.Module("BatchCraft - Pins - 09 - My Pins Panel", "PanelHeight", 480f, Loc.T("PinSettings.Recipe_pins_My_pins"), Loc.T("PinSettings.Panel_Height"), Loc.T("config.PinSettings.PanelHeight.help"), local: true, range: new AcceptableValueRange<float>(200f, 800f));
		MyPinsPanelHeight.SettingChanged += delegate
		{
			UIMgr?.DestroyMyPinsUI();
		};
		MyPinsPanelPosition = Settings.Module("BatchCraft - Pins - 09 - My Pins Panel", "PanelPosition", Vector2.zero, Loc.T("PinSettings.Recipe_pins_My_pins"), Loc.T("PinSettings.Panel_Position"), Loc.T("config.PinSettings.PanelPosition.help"), local: true);
		MyPinsPanelPosition.SettingChanged += delegate
		{
			UIMgr?.DestroyMyPinsUI();
		};
		ButtonTextColor = Settings.Module("BatchCraft - Pins - 09 - My Pins Panel", "ButtonIconColor", new Color(1f, 0.631f, 0.239f, 1f), Loc.T("PinSettings.Recipe_pins_My_pins"), Loc.T("PinSettings.Button_Icon_Color"), Loc.T("config.PinSettings.ButtonIconColor.help"), local: true);
		ButtonTextColor.SettingChanged += delegate
		{
			UIMgr?.DestroyMyPinsUI();
		};
		MyPinsButtonPosition = Settings.Module("BatchCraft - Pins - 09 - My Pins Panel", "MyPinsButtonPosition", new Vector2(-520f, 507f), Loc.T("PinSettings.Recipe_pins_My_pins"), Loc.T("PinSettings.My_Pins_Button_Position"), Loc.T("config.PinSettings.MyPinsButtonPosition.help"), local: true);
		MyPinsButtonPosition.SettingChanged += delegate
		{
			UIMgr?.DestroyMyPinsUI();
		};
		MyPinsButtonSize = Settings.Module("BatchCraft - Pins - 09 - My Pins Panel", "MyPinsButtonSize", 30, Loc.T("PinSettings.Recipe_pins_My_pins"), Loc.T("PinSettings.My_Pins_Button_Size"), Loc.T("config.PinSettings.MyPinsButtonSize.help"), local: true, range: new AcceptableValueRange<int>(20, 200));
		MyPinsButtonSize.SettingChanged += delegate
		{
			UIMgr?.DestroyMyPinsUI();
		};
		MaterialIconSize = Settings.Module("BatchCraft - Pins - 09 - My Pins Panel", "MaterialIconSize", 18f, Loc.T("PinSettings.Recipe_pins_My_pins"), Loc.T("PinSettings.Material_Icon_Size"), Loc.T("config.PinSettings.MaterialIconSize.help"), local: true, range: new AcceptableValueRange<float>(8f, 64f));
		MaterialIconSize.SettingChanged += delegate
		{
			UIMgr?.DestroyMyPinsUI();
		};
		MaterialFontSize = Settings.Module("BatchCraft - Pins - 09 - My Pins Panel", "MaterialFontSize", 12, Loc.T("PinSettings.Recipe_pins_My_pins"), Loc.T("PinSettings.Material_Font_Size"), Loc.T("config.PinSettings.MaterialFontSize.help"), local: true, range: new AcceptableValueRange<int>(6, 32));
		MaterialFontSize.SettingChanged += delegate
		{
			UIMgr?.DestroyMyPinsUI();
		};
		MaterialStripHeight = Settings.Module("BatchCraft - Pins - 09 - My Pins Panel", "MaterialStripHeight", 24f, Loc.T("PinSettings.Recipe_pins_My_pins"), Loc.T("PinSettings.Material_Strip_Height"), Loc.T("config.PinSettings.MaterialStripHeight.help"), local: true, range: new AcceptableValueRange<float>(12f, 80f));
		MaterialStripHeight.SettingChanged += delegate
		{
			UIMgr?.DestroyMyPinsUI();
		};
		VerticalListWidth = Settings.Module("BatchCraft - Pins - 10 - Layout (Vertical Mode)", "ListWidth", 265f, Loc.T("PinSettings.Recipe_pins_Vertical_layout"), Loc.T("PinSettings.List_Width"), Loc.T("config.PinSettings.ListWidth.help"), local: true, range: new AcceptableValueRange<float>(50f, 1000f));
		VerticalPinSpacing = Settings.Module("BatchCraft - Pins - 10 - Layout (Vertical Mode)", "PinSpacing", 10f, Loc.T("PinSettings.Recipe_pins_Vertical_layout"), Loc.T("PinSettings.Pin_Spacing"), Loc.T("config.PinSettings.PinSpacing.help"), local: true, range: new AcceptableValueRange<float>(0f, 200f));
		VerticalPosition = Settings.Module("BatchCraft - Pins - 10 - Layout (Vertical Mode)", "Position", new Vector2(-40f, -250f), Loc.T("PinSettings.Recipe_pins_Vertical_layout"), Loc.T("PinSettings.Position"), Loc.T("config.PinSettings.Position.help"), local: true);
		HorizontalColumnWidth = Settings.Module("BatchCraft - Pins - 11 - Layout (Horizontal - Map Side)", "ColumnWidth", 265f, Loc.T("PinSettings.Recipe_pins_Horizontal_beside_map"), Loc.T("PinSettings.Column_Width"), Loc.T("config.PinSettings.ColumnWidth.help"), local: true, range: new AcceptableValueRange<float>(50f, 1000f));
		HorizontalPinSpacing = Settings.Module("BatchCraft - Pins - 11 - Layout (Horizontal - Map Side)", "PinSpacing", 10f, Loc.T("PinSettings.Recipe_pins_Horizontal_beside_map"), Loc.T("PinSettings.Pin_Spacing"), Loc.T("PinSettings.Spacing_between_pin_cards_in_the_column"), local: true, range: new AcceptableValueRange<float>(0f, 200f));
		HorizontalPosition = Settings.Module("BatchCraft - Pins - 11 - Layout (Horizontal - Map Side)", "Position", new Vector2(-250f, -40f), Loc.T("PinSettings.Recipe_pins_Horizontal_beside_map"), Loc.T("PinSettings.Position"), Loc.T("config.PinSettings.Position.help"), local: true);
		BottomRightColumnWidth = Settings.Module("BatchCraft - Pins - 12 - Layout (Horizontal - Bottom Right)", "ColumnWidth", 265f, Loc.T("PinSettings.Recipe_pins_Horizontal_bottom_right"), Loc.T("PinSettings.Column_Width"), Loc.T("config.PinSettings.ColumnWidth.help"), local: true, range: new AcceptableValueRange<float>(50f, 1000f));
		BottomRightPinSpacing = Settings.Module("BatchCraft - Pins - 12 - Layout (Horizontal - Bottom Right)", "PinSpacing", 10f, Loc.T("PinSettings.Recipe_pins_Horizontal_bottom_right"), Loc.T("PinSettings.Pin_Spacing"), Loc.T("PinSettings.Spacing_between_pin_cards_in_the_column"), local: true, range: new AcceptableValueRange<float>(0f, 200f));
		BottomRightPosition = Settings.Module("BatchCraft - Pins - 12 - Layout (Horizontal - Bottom Right)", "Position", new Vector2(-30f, 30f), Loc.T("PinSettings.Recipe_pins_Horizontal_bottom_right"), Loc.T("PinSettings.Position"), Loc.T("config.PinSettings.Position.help"), local: true);
		AvoidKeyHintBar = Settings.Module("BatchCraft - Pins - 12 - Layout (Horizontal - Bottom Right)", "AvoidKeyHintBar", true, Loc.T("PinSettings.Recipe_pins_Horizontal_bottom_right"), Loc.T("PinSettings.Avoid_Key_Hint_Bar"), Loc.T("config.PinSettings.AvoidKeyHintBar.help"), local: true);
		KeyHintBarOffset = Settings.Module("BatchCraft - Pins - 12 - Layout (Horizontal - Bottom Right)", "KeyHintBarOffset", 40f, Loc.T("PinSettings.Recipe_pins_Horizontal_bottom_right"), Loc.T("PinSettings.Key_Hint_Bar_Offset"), Loc.T("config.PinSettings.KeyHintBarOffset.help"), local: true, range: new AcceptableValueRange<float>(0f, 300f));
		EnableDebugLogging = Settings.Module("BatchCraft - Pins - 13 - Debug", "EnableDebugLogging", false, Loc.T("PinSettings.Recipe_pins_Debug"), Loc.T("PinSettings.Enable_Logging"), Loc.T("config.PinSettings.EnableDebugLogging.help"), local: true);
	}
}
