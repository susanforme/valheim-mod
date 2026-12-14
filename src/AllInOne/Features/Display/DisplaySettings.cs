// Adapted from shudnal My Little UI 1.2.35. See Modules.md.
using BepInEx.Configuration;
using TMPro;
using UnityEngine;
using AioSettings = AllInOne.Settings;

namespace AllInOne.Display;

public partial class DisplayModule
{
	public static ConfigEntry<bool> modEnabled;
	public static ConfigEntry<bool> loggingEnabled;
	public static ConfigEntry<bool> nonlocalizedButtons;
	public static ConfigEntry<bool> disableMinimap;
	public static ConfigEntry<bool> fixStatusEffectAndForecastPosition;
	public static ConfigEntry<bool> clockShowDay;
	public static ConfigEntry<bool> clockShowDayAtDawn;
	public static ConfigEntry<bool> clockShowTime;
	public static ConfigEntry<bool> clockTimeFormat24h;
	public static ConfigEntry<bool> clockShowBackground;
	public static ConfigEntry<Color> clockBackgroundColor;
	public static ConfigEntry<float> clockTextPadding;
	public static ConfigEntry<Vector2> clockPosition;
	public static ConfigEntry<ElementAnchor> clockPositionAnchor;
	public static ConfigEntry<Vector2> clockSize;
	public static ConfigEntry<bool> clockSwapDayTime;
	public static ConfigEntry<float> clockFontSize;
	public static ConfigEntry<Color> clockFontColor;
	public static ConfigEntry<ClockTimeType> clockTimeType;
	public static ConfigEntry<string> clockFuzzy;
	public static ConfigEntry<string> clockFormatGameAndRealTime;
	public static ConfigEntry<bool> forecastEnabled;
	public static ConfigEntry<bool> forecastShowBackground;
	public static ConfigEntry<Color> forecastBackgroundColor;
	public static ConfigEntry<ElementAnchor> forecastPositionAnchor;
	public static ConfigEntry<Vector2> forecastPosition;
	public static ConfigEntry<Vector2> forecastPositionNomap;
	public static ConfigEntry<Vector2> forecastSize;
	public static ConfigEntry<float> forecastFontSize;
	public static ConfigEntry<Color> forecastFontColor;
	public static ConfigEntry<float> forecastTextPadding;
	public static ConfigEntry<string> forecastListRain;
	public static ConfigEntry<string> forecastListSnow;
	public static ConfigEntry<string> forecastListThunder;
	public static ConfigEntry<string> forecastListMist;
	public static ConfigEntry<string> forecastListRainCinder;
	public static ConfigEntry<bool> windsEnabled;
	public static ConfigEntry<bool> windsShowBackground;
	public static ConfigEntry<bool> windsShowProgress;
	public static ConfigEntry<Color> windsBackgroundColor;
	public static ConfigEntry<Color> windsProgressColor;
	public static ConfigEntry<Color> windsArrowColor;
	public static ConfigEntry<float> windsMinimumAlpha;
	public static ConfigEntry<bool> windsAlphaIntensity;
	public static ConfigEntry<ElementAnchor> windsPositionAnchor;
	public static ConfigEntry<Vector2> windsPosition;
	public static ConfigEntry<Vector2> windsPositionNomap;
	public static ConfigEntry<Vector2> windsSize;
	public static ConfigEntry<Vector2> windsSizeNomap;
	public static ConfigEntry<int> windsCount;
	public static ConfigEntry<int> windsCountNomap;
	public static ConfigEntry<float> windsPositionSpacing;
	public static ConfigEntry<float> windsPositionSpacingNomap;
	public static ConfigEntry<ListDirection> windsFillingDirection;
	public static ConfigEntry<ListDirection> windsFillingDirectionNomap;
	public static ConfigEntry<bool> ammoCountEnabled;
	public static ConfigEntry<Color> ammoCountColor;
	public static ConfigEntry<Vector2> ammoCountPosition;
	public static ConfigEntry<int> ammoCountFontSize;
	public static ConfigEntry<HorizontalAlignmentOptions> ammoCountAlignment;
	public static ConfigEntry<bool> ammoIconEnabled;
	public static ConfigEntry<Vector2> ammoIconPosition;
	public static ConfigEntry<Vector2> ammoIconSize;
	public static ConfigEntry<bool> baitIconEnabled;
	public static ConfigEntry<bool> baitCountEnabled;
	public static ConfigEntry<bool> meadIconEnabled;
	public static ConfigEntry<bool> showAvailableItemsAmount;
	public static ConfigEntry<Color> availableItemsAmountColor;
	public static ConfigEntry<bool> showMulticraftButtons;
	public static ConfigEntry<bool> stopMulticraftOnCancellation;
	public static ConfigEntry<bool> multicraftButtonSounds;
	public static ConfigEntry<bool> craftingFilterEnabled;
	public static ConfigEntry<bool> craftingSortingEnabled;
	public static ConfigEntry<bool> craftingCraftableFirst;
	public static ConfigEntry<bool> craftingNewMarkEnabled;
	public static ConfigEntry<bool> craftingNewMarkShowOnlyWithUnlocks;
	public static ConfigEntry<string> craftingNewMarkText;
	public static ConfigEntry<Color> craftingNewMarkColor;
	public static ConfigEntry<float> craftingNewMarkFontSize;
	public static ConfigEntry<FontStyles> craftingNewMarkFontStyle;
	public static ConfigEntry<bool> durabilityEnabled;
	public static ConfigEntry<Color> durabilityFine;
	public static ConfigEntry<Color> durabilityWorn;
	public static ConfigEntry<Color> durabilityAtRisk;
	public static ConfigEntry<Color> durabilityBroken;
	public static ConfigEntry<float> itemIconScale;
	public static ConfigEntry<Color> itemEquippedColor;
	public static ConfigEntry<bool> itemTooltip;
	public static ConfigEntry<bool> itemTooltipOriginalShortcutEnabled;
	public static ConfigEntry<KeyboardShortcut> itemTooltipOriginalShortcut;
	public static ConfigEntry<bool> itemTooltipColored;
	public static ConfigEntry<float> itemTooltipRecipeFontSize;
	public static ConfigEntry<bool> itemQuality;
	public static ConfigEntry<string> itemQualitySymbol;
	public static ConfigEntry<Color> itemQualitySymbolColor;
	public static ConfigEntry<float> itemQualitySymbolSize;
	public static ConfigEntry<int> itemQualityMax;
	public static ConfigEntry<int> itemQualityNumericThreshold;
	public static ConfigEntry<int> itemQualityRows;
	public static ConfigEntry<int> itemQualityColumns;
	public static ConfigEntry<float> itemQualityLineSpacing;
	public static ConfigEntry<float> itemQualityCharacterSpacing;
	public static ConfigEntry<bool> itemQualityIgnoreCustomEquipmentSlots;
	public static ConfigEntry<bool> itemQualityIgnoreCustomSlots;
	public static ConfigEntry<bool> itemQualityHideLvl1;
	public static ConfigEntry<bool> itemQualityHideCustomEquipmentSlots;
	public static ConfigEntry<float> inventoryOpenCloseAnimationSpeed;
	public static ConfigEntry<bool> inventoryHideLongStack;
	public static ConfigEntry<bool> inventoryEnableRepairOnHold;
	public static ConfigEntry<bool> statsMainMenu;
	public static ConfigEntry<bool> statsMainMenuAdvanced;
	public static ConfigEntry<bool> statsMainMenuAll;
	public static ConfigEntry<bool> statsCharacterArmor;
	public static ConfigEntry<bool> statsCharacterEffects;
	public static ConfigEntry<bool> hoverFermenterEnabled;
	public static ConfigEntry<bool> hoverPlantEnabled;
	public static ConfigEntry<bool> hoverPickableEnabled;
	public static ConfigEntry<bool> hoverCookingEnabled;
	public static ConfigEntry<bool> hoverBeeHiveEnabled;
	public static ConfigEntry<StationHover> hoverFermenter;
	public static ConfigEntry<StationHover> hoverPlant;
	public static ConfigEntry<StationHover> hoverPickable;
	public static ConfigEntry<StationHover> hoverCooking;
	public static ConfigEntry<StationHover> hoverBeeHive;
	public static ConfigEntry<bool> hoverBeeHiveTotal;
	public static ConfigEntry<bool> hoverStumpGrowerEnabled;
	public static ConfigEntry<StationHover> hoverStumpGrower;
	public static ConfigEntry<bool> hoverHoldToMassRepair;
	public static ConfigEntry<float> hoverTextWidth;
	public static ConfigEntry<float> radialMenuInitialCursorDistance;
	public static ConfigEntry<bool> hoverRadialMenuHint;
	public static ConfigEntry<bool> hoverRadialMenuSuppressDefault;
	public static ConfigEntry<bool> radialMenuFermenterItemSelection;
	public static ConfigEntry<bool> radialMenuShieldGeneratorItemSelection;
	public static ConfigEntry<bool> radialMenuUseNativeItemSearch;
	public static ConfigEntry<StationHover> hoverCharacter;
	public static ConfigEntry<bool> hoverCharacterGrowth;
	public static ConfigEntry<bool> hoverCharacterProcreation;
	public static ConfigEntry<bool> hoverCharacterEggGrow;
	public static ConfigEntry<bool> hoverCharacterLovePoints;
	public static ConfigEntry<StationHover> hoverTame;
	public static ConfigEntry<bool> hoverTameTimeToTame;
	public static ConfigEntry<bool> hoverTameTimeToFed;
	public static ConfigEntry<bool> hoverSmelterEstimatedTime;
	public static ConfigEntry<bool> hoverSmelterShowFuelAndItem;
	public static ConfigEntry<bool> hoverSmelterShowQueuedItems;
	public static ConfigEntry<bool> hoverSmelterHoldToAddSeveral;
	public static ConfigEntry<ChestItemsHover> chestHoverItems;
	public static ConfigEntry<ChestNameHover> chestHoverName;
	public static ConfigEntry<bool> chestCustomName;
	public static ConfigEntry<bool> chestShowHoldToStack;
	public static ConfigEntry<bool> chestShowRename;
	public static ConfigEntry<bool> chestContentEnabled;
	public static ConfigEntry<int> chestContentLinesToShow;
	public static ConfigEntry<ContentSortType> chestContentSortType;
	public static ConfigEntry<ContentSortDir> chestContentSortDir;
	public static ConfigEntry<string> chestContentEntryFormat;
	public static ConfigEntry<Color> chestContentItemColor;
	public static ConfigEntry<Color> chestContentAmountColor;
	public static ConfigEntry<bool> statusEffectsPositionEnabled;
	public static ConfigEntry<Vector2> statusEffectsPositionAnchor;
	public static ConfigEntry<ListDirection> statusEffectsFillingDirection;
	public static ConfigEntry<int> statusEffectsPositionSpacing;
	public static ConfigEntry<bool> statusEffectsElementEnabled;
	public static ConfigEntry<int> statusEffectsElementSize;
	public static ConfigEntry<bool> statusEffectsPositionEnabledNomap;
	public static ConfigEntry<Vector2> statusEffectsPositionAnchorNomap;
	public static ConfigEntry<ListDirection> statusEffectsFillingDirectionNomap;
	public static ConfigEntry<int> statusEffectsPositionSpacingNomap;
	public static ConfigEntry<bool> statusEffectsElementEnabledNomap;
	public static ConfigEntry<int> statusEffectsElementSizeNomap;
	public static ConfigEntry<bool> sailingIndicatorEnabled;
	public static ConfigEntry<Vector2> sailingIndicatorPowerIconPosition;
	public static ConfigEntry<float> sailingIndicatorPowerIconScale;
	public static ConfigEntry<Vector2> sailingIndicatorWindIndicatorPosition;
	public static ConfigEntry<float> sailingIndicatorWindIndicatorScale;
	public static ConfigEntry<bool> sailingIndicatorEnabledNomap;
	public static ConfigEntry<Vector2> sailingIndicatorPowerIconPositionNomap;
	public static ConfigEntry<float> sailingIndicatorPowerIconScaleNomap;
	public static ConfigEntry<Vector2> sailingIndicatorWindIndicatorPositionNomap;
	public static ConfigEntry<float> sailingIndicatorWindIndicatorScaleNomap;
	public static ConfigEntry<bool> showWeight;
	public static ConfigEntry<bool> showSlots;
	public static ConfigEntry<Color> weightBackgroundColor;
	public static ConfigEntry<Color> slotsBackgroundColor;
	public static ConfigEntry<bool> showWeightLeft;
	public static ConfigEntry<bool> showSlotsTaken;
	public static ConfigEntry<Color> weightSlotsFine;
	public static ConfigEntry<Color> weightSlotsHalf;
	public static ConfigEntry<Color> weightSlotsALot;
	public static ConfigEntry<Color> weightSlotsFull;
	public static ConfigEntry<Vector2> weightPosition;
	public static ConfigEntry<Vector2> slotsPosition;
	public static ConfigEntry<ElementAnchor> weightPositionAnchor;
	public static ConfigEntry<ElementAnchor> slotsPositionAnchor;
	public static ConfigEntry<Color> weightFontColor;
	public static ConfigEntry<Color> slotsFontColor;
	public static ConfigEntry<bool> chatItemLinksEnabled;
	public static ConfigEntry<KeyboardShortcut> chatItemLinkModifier;
	public static ConfigEntry<KeyboardShortcut> chatItemLinkInspectModifier;
	public static ConfigEntry<Color> chatItemLinkColor;
	public static ConfigEntry<Color> chatItemLinkBracketsColor;
	public static ConfigEntry<ChatItemLinkStyle> chatItemLinkStyle;
	public static ConfigEntry<bool> inworldTextChanges;
	public static ConfigEntry<Color> inworldDefaultColor;
	public static ConfigEntry<Color> inworldWhisperColor;
	public static ConfigEntry<Color> inworldShoutColor;
	public static ConfigEntry<Color> inworldPingColor;
	public static ConfigEntry<string> inworldPingText;
	public static ConfigEntry<bool> inworldAddDarken;
	public static ConfigEntry<float> inworldDarkenIntensity;

	private static void ConfigInit()
	{
		modEnabled = AioSettings.Module("LittleUI - General", "Enabled", true, Loc.T("LittleUISettings.Little_UI_General"), Loc.T("LittleUISettings.Enable"), Loc.T("config.LittleUISettings.Enabled.help"), local: false);
		loggingEnabled = AioSettings.Module("LittleUI - General", "Logging enabled", false, Loc.T("LittleUISettings.Little_UI_General"), Loc.T("LittleUISettings.Logging_enabled"), Loc.T("config.LittleUISettings.Logging_enabled.help"), local: true);
		nonlocalizedButtons = AioSettings.Module("LittleUI - General", "Nonlocalized button keys", true, Loc.T("LittleUISettings.Little_UI_General"), Loc.T("LittleUISettings.Nonlocalized_button_keys"), Loc.T("config.LittleUISettings.Nonlocalized_button_keys.help"), local: true);
		disableMinimap = AioSettings.Module("LittleUI - General", "Disable minimap", false, Loc.T("LittleUISettings.Little_UI_General"), Loc.T("LittleUISettings.Disable_minimap"), Loc.T("config.LittleUISettings.Disable_minimap.help"), local: false);
		fixStatusEffectAndForecastPosition = AioSettings.Module("LittleUI - General", "Status effects and forecast position fix", true, Loc.T("LittleUISettings.Little_UI_General"), Loc.T("LittleUISettings.Status_effects_and_forecast_position_fix"), Loc.T("config.LittleUISettings.Status_effects_and_forecast_position_fix.help"), local: false);
		clockShowDay = AioSettings.Module("LittleUI - Info - Clock", "Show day", true, Loc.T("LittleUISettings.Little_UI_Clock"), Loc.T("LittleUISettings.Show_day"), Loc.T("config.LittleUISettings.Show_day.help"), local: false);
		clockShowDayAtDawn = AioSettings.Module("LittleUI - Info - Clock", "Show day at dawn", true, Loc.T("LittleUISettings.Little_UI_Clock"), Loc.T("LittleUISettings.Show_day_at_dawn"), Loc.T("config.LittleUISettings.Show_day_at_dawn.help"), local: false);
		clockShowTime = AioSettings.Module("LittleUI - Info - Clock", "Show time", true, Loc.T("LittleUISettings.Little_UI_Clock"), Loc.T("LittleUISettings.Show_time"), Loc.T("config.LittleUISettings.Show_time.help"), local: false);
		clockTimeFormat24h = AioSettings.Module("LittleUI - Info - Clock", "Time format 24h", true, Loc.T("LittleUISettings.Little_UI_Clock"), Loc.T("LittleUISettings.Time_format_24h"), Loc.T("config.LittleUISettings.Time_format_24h.help"), local: true);
		clockShowBackground = AioSettings.Module("LittleUI - Info - Clock", "Background enabled", false, Loc.T("LittleUISettings.Little_UI_Clock"), Loc.T("LittleUISettings.Background_enabled"), Loc.T("config.LittleUISettings.Background_enabled.help"), local: true);
		clockBackgroundColor = AioSettings.Module("LittleUI - Info - Clock", "Background color", Color.clear, Loc.T("LittleUISettings.Little_UI_Clock"), Loc.T("LittleUISettings.Background_color"), Loc.T("config.LittleUISettings.Background_color.help"), local: true);
		clockTextPadding = AioSettings.Module("LittleUI - Info - Clock", "Padding", 5f, Loc.T("LittleUISettings.Little_UI_Clock"), Loc.T("LittleUISettings.Padding"), Loc.T("config.LittleUISettings.Padding.help"), local: true);
		clockPosition = AioSettings.Module("LittleUI - Info - Clock", "Position", new Vector2(-140f, -25f), Loc.T("LittleUISettings.Little_UI_Clock"), Loc.T("LittleUISettings.Position"), Loc.T("config.LittleUISettings.Position.help"), local: true);
		clockPositionAnchor = AioSettings.Module("LittleUI - Info - Clock", "Position Anchor", ElementAnchor.TopRight, Loc.T("LittleUISettings.Little_UI_Clock"), Loc.T("LittleUISettings.Position_Anchor"), Loc.T("config.LittleUISettings.Position_Anchor.help"), local: true);
		clockSize = AioSettings.Module("LittleUI - Info - Clock", "Size", new Vector2(200f, 25f), Loc.T("LittleUISettings.Little_UI_Clock"), Loc.T("LittleUISettings.Size"), Loc.T("config.LittleUISettings.Size.help"), local: true);
		clockSwapDayTime = AioSettings.Module("LittleUI - Info - Clock", "Swap day and time", false, Loc.T("LittleUISettings.Little_UI_Clock"), Loc.T("LittleUISettings.Swap_day_and_time"), Loc.T("config.LittleUISettings.Swap_day_and_time.help"), local: true);
		clockFontSize = AioSettings.Module("LittleUI - Info - Clock", "Font size", 0f, Loc.T("LittleUISettings.Little_UI_Clock"), Loc.T("LittleUISettings.Font_size"), Loc.T("config.LittleUISettings.Font_size.help"), local: true);
		clockFontColor = AioSettings.Module("LittleUI - Info - Clock", "Font color", Color.clear, Loc.T("LittleUISettings.Little_UI_Clock"), Loc.T("LittleUISettings.Font_color"), Loc.T("config.LittleUISettings.Font_size.help"), local: true);
		clockTimeType = AioSettings.Module("LittleUI - Info - Clock", "Time type", ClockTimeType.GameTime, Loc.T("LittleUISettings.Little_UI_Clock"), Loc.T("LittleUISettings.Time_type"), Loc.T("config.LittleUISettings.Time_type.help"), local: true);
		clockFuzzy = AioSettings.Module("LittleUI - Info - Clock", "Time fuzzy words", Loc.T("LittleUISettings.Midnight_Early_Morning_Before_Dawn_Dawn_Morning"), Loc.T("LittleUISettings.Little_UI_Clock"), Loc.T("LittleUISettings.Time_fuzzy_words"), Loc.T("config.LittleUISettings.Time_fuzzy_words.help"), local: true);
		clockFormatGameAndRealTime = AioSettings.Module("LittleUI - Info - Clock", "Time format game and real time", "{0} ({1})", Loc.T("LittleUISettings.Little_UI_Clock"), Loc.T("LittleUISettings.Time_format_game_and_real_time"), Loc.T("config.LittleUISettings.Time_format_game_and_real_time.help"), local: true);
		forecastEnabled = AioSettings.Module("LittleUI - Info - Forecast", "Enabled", true, Loc.T("LittleUISettings.Little_UI_Forecast"), Loc.T("LittleUISettings.Enable"), Loc.T("LittleUISettings.Enable_next_change_of_weather"), local: false);
		forecastShowBackground = AioSettings.Module("LittleUI - Info - Forecast", "Weather background enabled", false, Loc.T("LittleUISettings.Little_UI_Forecast"), Loc.T("LittleUISettings.Weather_background_enabled"), Loc.T("config.LittleUISettings.Weather_background_enabled.help"), local: true);
		forecastBackgroundColor = AioSettings.Module("LittleUI - Info - Forecast", "Weather background color", Color.clear, Loc.T("LittleUISettings.Little_UI_Forecast"), Loc.T("LittleUISettings.Weather_background_color"), Loc.T("config.LittleUISettings.Weather_background_color.help"), local: true);
		forecastPositionAnchor = AioSettings.Module("LittleUI - Info - Forecast", "Position Anchor", ElementAnchor.TopRight, Loc.T("LittleUISettings.Little_UI_Forecast"), Loc.T("LittleUISettings.Position_Anchor"), Loc.T("LittleUISettings.Anchor_point_of_winds_object_transform"), local: true);
		forecastPosition = AioSettings.Module("LittleUI - Info - Forecast", "Position", new Vector2(-78f, -255f), Loc.T("LittleUISettings.Little_UI_Forecast"), Loc.T("LittleUISettings.Position"), Loc.T("LittleUISettings.Anchored_position_of_list"), local: true);
		forecastPositionNomap = AioSettings.Module("LittleUI - Info - Forecast", "Position in nomap", new Vector2(-78f, -55f), Loc.T("LittleUISettings.Little_UI_Forecast"), Loc.T("LittleUISettings.Position_in_nomap"), Loc.T("config.LittleUISettings.Position_in_nomap.help"), local: true);
		forecastSize = AioSettings.Module("LittleUI - Info - Forecast", "Size", new Vector2(75f, 25f), Loc.T("LittleUISettings.Little_UI_Forecast"), Loc.T("LittleUISettings.Size"), Loc.T("LittleUISettings.Vertical_capsule_size"), local: true);
		forecastFontSize = AioSettings.Module("LittleUI - Info - Forecast", "Font size", 0f, Loc.T("LittleUISettings.Little_UI_Forecast"), Loc.T("LittleUISettings.Font_size"), Loc.T("config.LittleUISettings.Font_size.help"), local: true);
		forecastFontColor = AioSettings.Module("LittleUI - Info - Forecast", "Font color", Color.clear, Loc.T("LittleUISettings.Little_UI_Forecast"), Loc.T("LittleUISettings.Font_color"), Loc.T("config.LittleUISettings.Font_size.help"), local: true);
		forecastTextPadding = AioSettings.Module("LittleUI - Info - Forecast", "Text padding", 2f, Loc.T("LittleUISettings.Little_UI_Forecast"), Loc.T("LittleUISettings.Text_padding"), Loc.T("config.LittleUISettings.Text_padding.help"), local: true);
		forecastListRain = AioSettings.Module("LittleUI - Info - Forecast - Lists", "Rain", "Rain,LightRain,MistlandsRain,SlimeRain", Loc.T("LittleUISettings.Little_UI_Forecast_lists"), Loc.T("LittleUISettings.Rain"), Loc.T("config.LittleUISettings.Rain.help"), local: false);
		forecastListSnow = AioSettings.Module("LittleUI - Info - Forecast - Lists", "Snow", "SnowStorm", Loc.T("LittleUISettings.Little_UI_Forecast_lists"), Loc.T("LittleUISettings.Snow"), Loc.T("config.LittleUISettings.Snow.help"), local: false);
		forecastListThunder = AioSettings.Module("LittleUI - Info - Forecast - Lists", "Thunder", "Thunder,MistlandsThunder,AshlandsThunder", Loc.T("LittleUISettings.Little_UI_Forecast_lists"), Loc.T("LittleUISettings.Thunder"), Loc.T("config.LittleUISettings.Thunder.help"), local: false);
		forecastListMist = AioSettings.Module("LittleUI - Info - Forecast - Lists", "Mist", "Mist,Ashlands_Misty", Loc.T("LittleUISettings.Little_UI_Forecast_lists"), Loc.T("LittleUISettings.Mist"), Loc.T("config.LittleUISettings.Mist.help"), local: false);
		forecastListRainCinder = AioSettings.Module("LittleUI - Info - Forecast - Lists", "Ash Rain", "Ashlands_RainCinder,Ashlands_CinderRain", Loc.T("LittleUISettings.Little_UI_Forecast_lists"), Loc.T("LittleUISettings.Ash_Rain"), Loc.T("config.LittleUISettings.Ash_Rain.help"), local: false);
		windsEnabled = AioSettings.Module("LittleUI - Info - Winds", "Enabled", true, Loc.T("LittleUISettings.Little_UI_Winds"), Loc.T("LittleUISettings.Enable"), Loc.T("LittleUISettings.Enable_next_winds"), local: false);
		windsShowBackground = AioSettings.Module("LittleUI - Info - Winds", "Winds background enabled", true, Loc.T("LittleUISettings.Little_UI_Winds"), Loc.T("LittleUISettings.Winds_background_enabled"), Loc.T("config.LittleUISettings.Winds_background_enabled.help"), local: true);
		windsBackgroundColor = AioSettings.Module("LittleUI - Info - Winds", "Winds background color", Color.clear, Loc.T("LittleUISettings.Little_UI_Winds"), Loc.T("LittleUISettings.Winds_background_color"), Loc.T("config.LittleUISettings.Winds_background_color.help"), local: true);
		windsShowProgress = AioSettings.Module("LittleUI - Info - Winds", "Progress enabled", true, Loc.T("LittleUISettings.Little_UI_Winds"), Loc.T("LittleUISettings.Progress_enabled"), Loc.T("config.LittleUISettings.Progress_enabled.help"), local: true);
		windsProgressColor = AioSettings.Module("LittleUI - Info - Winds", "Progress color", Color.clear, Loc.T("LittleUISettings.Little_UI_Winds"), Loc.T("LittleUISettings.Progress_color"), Loc.T("config.LittleUISettings.Progress_color.help"), local: true);
		windsArrowColor = AioSettings.Module("LittleUI - Info - Winds", "Winds arrow color", Color.white, Loc.T("LittleUISettings.Little_UI_Winds"), Loc.T("LittleUISettings.Winds_arrow_color"), Loc.T("config.LittleUISettings.Winds_arrow_color.help"), local: true);
		windsMinimumAlpha = AioSettings.Module("LittleUI - Info - Winds", "Minimum wind arrow alpha", 0.5f, Loc.T("LittleUISettings.Little_UI_Winds"), Loc.T("LittleUISettings.Minimum_wind_arrow_alpha"), Loc.T("config.LittleUISettings.Minimum_wind_arrow_alpha.help"), local: true);
		windsAlphaIntensity = AioSettings.Module("LittleUI - Info - Winds", "Set wind arrow alpha as intensity", true, Loc.T("LittleUISettings.Little_UI_Winds"), Loc.T("LittleUISettings.Set_wind_arrow_alpha_as_intensity"), Loc.T("config.LittleUISettings.Set_wind_arrow_alpha_as_intensity.help"), local: true);
		windsCount = AioSettings.Module("LittleUI - Info - Winds - List", "Wind arrows amount", 5, Loc.T("LittleUISettings.Little_UI_Wind_lists"), Loc.T("LittleUISettings.Wind_arrows_amount"), Loc.T("config.LittleUISettings.Wind_arrows_amount.help"), local: false);
		windsFillingDirection = AioSettings.Module("LittleUI - Info - Winds - List", "Direction", ListDirection.LeftToRight, Loc.T("LittleUISettings.Little_UI_Wind_lists"), Loc.T("LittleUISettings.Direction_of_filling"), Loc.T("LittleUISettings.Direction_of_filling"), local: true);
		windsPositionSpacing = AioSettings.Module("LittleUI - Info - Winds - List", "Spacing", 1f, Loc.T("LittleUISettings.Little_UI_Wind_lists"), Loc.T("LittleUISettings.Spacing"), Loc.T("config.LittleUISettings.Spacing.help"), local: true);
		windsPositionAnchor = AioSettings.Module("LittleUI - Info - Winds - List", "Position Anchor", ElementAnchor.TopRight, Loc.T("LittleUISettings.Little_UI_Wind_lists"), Loc.T("LittleUISettings.Position_Anchor"), Loc.T("LittleUISettings.Anchor_point_of_winds_object_transform_2"), local: true);
		windsPosition = AioSettings.Module("LittleUI - Info - Winds - List", "Position", new Vector2(-180f, -255f), Loc.T("LittleUISettings.Little_UI_Wind_lists"), Loc.T("LittleUISettings.Position"), Loc.T("LittleUISettings.Anchored_position_of_list_2"), local: true);
		windsSize = AioSettings.Module("LittleUI - Info - Winds - List", "Size", new Vector2(119f, 25f), Loc.T("LittleUISettings.Little_UI_Wind_lists"), Loc.T("LittleUISettings.Size"), Loc.T("LittleUISettings.Vertical_capsule_size_2"), local: true);
		windsCountNomap = AioSettings.Module("LittleUI - Info - Winds - List", "Nomap Wind arrows amount", 5, Loc.T("LittleUISettings.Little_UI_Wind_lists"), Loc.T("LittleUISettings.Nomap_Wind_arrows_amount"), Loc.T("config.LittleUISettings.Wind_arrows_amount.help"), local: false);
		windsFillingDirectionNomap = AioSettings.Module("LittleUI - Info - Winds - List", "Nomap Direction", ListDirection.LeftToRight, Loc.T("LittleUISettings.Little_UI_Wind_lists"), Loc.T("LittleUISettings.Nomap_Direction"), Loc.T("LittleUISettings.Direction_of_filling"), local: true);
		windsPositionSpacingNomap = AioSettings.Module("LittleUI - Info - Winds - List", "Nomap Spacing", 1f, Loc.T("LittleUISettings.Little_UI_Wind_lists"), Loc.T("LittleUISettings.Nomap_Spacing"), Loc.T("config.LittleUISettings.Spacing.help"), local: true);
		windsPositionNomap = AioSettings.Module("LittleUI - Info - Winds - List", "Nomap Position", new Vector2(-180f, -55f), Loc.T("LittleUISettings.Little_UI_Wind_lists"), Loc.T("LittleUISettings.Nomap_Position"), Loc.T("config.LittleUISettings.Nomap_Position.help"), local: true);
		windsSizeNomap = AioSettings.Module("LittleUI - Info - Winds - List", "Nomap Size", new Vector2(119f, 25f), Loc.T("LittleUISettings.Little_UI_Wind_lists"), Loc.T("LittleUISettings.Nomap_Size"), Loc.T("LittleUISettings.Vertical_capsule_size_2"), local: true);
		ammoCountEnabled = AioSettings.Module("LittleUI - Item - Ammo icon and count", "Ammo count Enabled", true, Loc.T("LittleUISettings.Little_UI_Ammo_icons_and_counts"), Loc.T("LittleUISettings.Ammo_count_Enabled"), Loc.T("config.LittleUISettings.Ammo_count_Enabled.help"), local: false);
		ammoCountColor = AioSettings.Module("LittleUI - Item - Ammo icon and count", "Ammo count Color", Color.clear, Loc.T("LittleUISettings.Little_UI_Ammo_icons_and_counts"), Loc.T("LittleUISettings.Ammo_count_Color"), Loc.T("config.LittleUISettings.Ammo_count_Color.help"), local: true);
		ammoCountPosition = AioSettings.Module("LittleUI - Item - Ammo icon and count", "Ammo count Position", new Vector2(0f, -14f), Loc.T("LittleUISettings.Little_UI_Ammo_icons_and_counts"), Loc.T("LittleUISettings.Ammo_count_Position"), Loc.T("config.LittleUISettings.Ammo_count_Position.help"), local: true);
		ammoCountFontSize = AioSettings.Module("LittleUI - Item - Ammo icon and count", "Ammo count FontSize", 14, Loc.T("LittleUISettings.Little_UI_Ammo_icons_and_counts"), Loc.T("LittleUISettings.Ammo_count_FontSize"), Loc.T("config.LittleUISettings.Ammo_count_Enabled.help"), local: true);
		ammoCountAlignment = AioSettings.Module("LittleUI - Item - Ammo icon and count", "Ammo count Alignment", HorizontalAlignmentOptions.Center, Loc.T("LittleUISettings.Little_UI_Ammo_icons_and_counts"), Loc.T("LittleUISettings.Ammo_count_Alignment"), Loc.T("config.LittleUISettings.Ammo_count_Alignment.help"), local: true);
		ammoIconEnabled = AioSettings.Module("LittleUI - Item - Ammo icon and count", "Ammo icon Enabled", true, Loc.T("LittleUISettings.Little_UI_Ammo_icons_and_counts"), Loc.T("LittleUISettings.Ammo_icon_Enabled"), Loc.T("config.LittleUISettings.Ammo_icon_Enabled.help"), local: false);
		ammoIconPosition = AioSettings.Module("LittleUI - Item - Ammo icon and count", "Ammo icon Position", new Vector2(0f, -40f), Loc.T("LittleUISettings.Little_UI_Ammo_icons_and_counts"), Loc.T("LittleUISettings.Ammo_icon_Position"), Loc.T("config.LittleUISettings.Ammo_icon_Position.help"), local: true);
		ammoIconSize = AioSettings.Module("LittleUI - Item - Ammo icon and count", "Ammo icon Size", new Vector2(-10f, -10f), Loc.T("LittleUISettings.Little_UI_Ammo_icons_and_counts"), Loc.T("LittleUISettings.Ammo_icon_Size"), Loc.T("config.LittleUISettings.Ammo_icon_Size.help"), local: true);
		baitIconEnabled = AioSettings.Module("LittleUI - Item - Ammo icon and count", "Bait icon Enabled", true, Loc.T("LittleUISettings.Little_UI_Ammo_icons_and_counts"), Loc.T("LittleUISettings.Bait_icon_Enabled"), Loc.T("config.LittleUISettings.Bait_icon_Enabled.help"), local: false);
		baitCountEnabled = AioSettings.Module("LittleUI - Item - Ammo icon and count", "Bait ammo Enabled", true, Loc.T("LittleUISettings.Little_UI_Ammo_icons_and_counts"), Loc.T("LittleUISettings.Bait_ammo_Enabled"), Loc.T("config.LittleUISettings.Ammo_count_Enabled.help"), local: false);
		meadIconEnabled = AioSettings.Module("LittleUI - Item - Ammo icon and count", "Mead icon Enabled", true, Loc.T("LittleUISettings.Little_UI_Ammo_icons_and_counts"), Loc.T("LittleUISettings.Mead_icon_Enabled"), Loc.T("config.LittleUISettings.Mead_icon_Enabled.help"), local: false);
		showAvailableItemsAmount = AioSettings.Module("LittleUI - Item - Available resources amount", "Enabled", true, Loc.T("LittleUISettings.Little_UI_Available_materials"), Loc.T("LittleUISettings.Enable"), Loc.T("LittleUISettings.Show_amount_of_available_resources_for_crafting"), local: false);
		availableItemsAmountColor = AioSettings.Module("LittleUI - Item - Available resources amount", "Color", new Color(0.68f, 0.85f, 0.9f), Loc.T("LittleUISettings.Little_UI_Available_materials"), Loc.T("LittleUISettings.Color"), Loc.T("config.LittleUISettings.Color.help"), local: true);
		showMulticraftButtons = AioSettings.Module("LittleUI - Item - Available resources amount", "Multicraft", false, Loc.T("LittleUISettings.Little_UI_Available_materials"), Loc.T("LittleUISettings.Multicraft"), Loc.T("config.LittleUISettings.Multicraft.help"), local: false);
		stopMulticraftOnCancellation = AioSettings.Module("LittleUI - Item - Available resources amount", "Stop multicraft on cancellation", true, Loc.T("LittleUISettings.Little_UI_Available_materials"), Loc.T("LittleUISettings.Stop_multicraft_on_cancellation"), Loc.T("config.LittleUISettings.Stop_multicraft_on_cancellation.help"), local: false);
		multicraftButtonSounds = AioSettings.Module("LittleUI - Item - Available resources amount", "Multicraft button sounds", true, Loc.T("LittleUISettings.Little_UI_Available_materials"), Loc.T("LittleUISettings.Multicraft_button_sounds"), Loc.T("config.LittleUISettings.Multicraft_button_sounds.help"), local: true);
		craftingFilterEnabled = AioSettings.Module("LittleUI - Item - Crafting - Filter", "Enabled", false, Loc.T("LittleUISettings.Little_UI_Crafting_filter"), Loc.T("LittleUISettings.Enable"), Loc.T("LittleUISettings.Enable_changes_of_inworld_floating_texts"), local: false);
		craftingSortingEnabled = AioSettings.Module("LittleUI - Item - Crafting - Filter", "Enable sorting panels", true, Loc.T("LittleUISettings.Little_UI_Crafting_filter"), Loc.T("LittleUISettings.Enable_sorting_panels"), Loc.T("config.LittleUISettings.Enable_sorting_panels.help"), local: false);
		craftingCraftableFirst = AioSettings.Module("LittleUI - Item - Crafting - Filter", "Craftable recipes first", true, Loc.T("LittleUISettings.Little_UI_Crafting_filter"), Loc.T("LittleUISettings.Craftable_recipes_first"), Loc.T("config.LittleUISettings.Craftable_recipes_first.help"), local: false);
		craftingNewMarkEnabled = AioSettings.Module("LittleUI - Item - Crafting - New Mark", "Enabled", true, Loc.T("LittleUISettings.Little_UI_New_recipes"), Loc.T("LittleUISettings.Enable"), Loc.T("LittleUISettings.Enable_mark_of_new_items_in_craft"), local: false);
		craftingNewMarkShowOnlyWithUnlocks = AioSettings.Module("LittleUI - Item - Crafting - New Mark", "Show only unlocks", true, Loc.T("LittleUISettings.Little_UI_New_recipes"), Loc.T("LittleUISettings.Show_only_unlocks"), Loc.T("config.LittleUISettings.Show_only_unlocks.help"), local: false);
		craftingNewMarkText = AioSettings.Module("LittleUI - Item - Crafting - New Mark", "Text", "?", Loc.T("LittleUISettings.Little_UI_New_recipes"), Loc.T("LittleUISettings.Text"), Loc.T("config.LittleUISettings.Text.help"), local: true);
		craftingNewMarkColor = AioSettings.Module("LittleUI - Item - Crafting - New Mark", "Color", new Color(1f, 0.64f, 0f), Loc.T("LittleUISettings.Little_UI_New_recipes"), Loc.T("LittleUISettings.Color"), Loc.T("LittleUISettings.Text_color"), local: true);
		craftingNewMarkFontSize = AioSettings.Module("LittleUI - Item - Crafting - New Mark", "Font size", 16f, Loc.T("LittleUISettings.Little_UI_New_recipes"), Loc.T("LittleUISettings.Font_size"), Loc.T("LittleUISettings.Text_size"), local: true);
		craftingNewMarkFontStyle = AioSettings.Module("LittleUI - Item - Crafting - New Mark", "Font style", FontStyles.Bold, Loc.T("LittleUISettings.Little_UI_New_recipes"), Loc.T("LittleUISettings.Font_style"), Loc.T("config.LittleUISettings.Font_style.help"), local: true);
		durabilityEnabled = AioSettings.Module("LittleUI - Item - Durability", "0 - Enabled", true, Loc.T("LittleUISettings.Little_UI_Durability"), Loc.T("LittleUISettings.0_Enabled"), Loc.T("config.LittleUISettings.0_Enabled.help"), local: false);
		durabilityFine = AioSettings.Module("LittleUI - Item - Durability", "1 - Fine", new Color(0.11765f, 0.72941f, 0.03529f, 1f), Loc.T("LittleUISettings.Little_UI_Durability"), Loc.T("LittleUISettings.1_Fine"), Loc.T("config.LittleUISettings.1_Fine.help"), local: true);
		durabilityWorn = AioSettings.Module("LittleUI - Item - Durability", "2 - Worn", new Color(0.72941f, 0.72941f, 0.03529f, 1f), Loc.T("LittleUISettings.Little_UI_Durability"), Loc.T("LittleUISettings.2_Worn"), Loc.T("config.LittleUISettings.2_Worn.help"), local: true);
		durabilityAtRisk = AioSettings.Module("LittleUI - Item - Durability", "3 - At risk", new Color(0.72941f, 0.34902f, 0.03529f, 1f), Loc.T("LittleUISettings.Little_UI_Durability"), Loc.T("LittleUISettings.3_At_risk"), Loc.T("config.LittleUISettings.3_At_risk.help"), local: true);
		durabilityBroken = AioSettings.Module("LittleUI - Item - Durability", "4 - Broken", new Color(0.72941f, 0.03529f, 0.03529f, 1f), Loc.T("LittleUISettings.Little_UI_Durability"), Loc.T("LittleUISettings.4_Broken"), Loc.T("config.LittleUISettings.4_Broken.help"), local: true);
		itemIconScale = AioSettings.Module("LittleUI - Item - Icon", "Icon scale", 1f, Loc.T("LittleUISettings.Little_UI_Icons"), Loc.T("Window.Icon_scale"), Loc.T("config.LittleUISettings.Icon_scale.help"), local: true);
		itemEquippedColor = AioSettings.Module("LittleUI - Item - Icon", "Equipped color", Color.clear, Loc.T("LittleUISettings.Little_UI_Icons"), Loc.T("LittleUISettings.Equipped_color"), Loc.T("config.LittleUISettings.Equipped_color.help"), local: true);
		itemTooltip = AioSettings.Module("LittleUI - Item - Tooltip", "Enabled", true, Loc.T("LittleUISettings.Little_UI_Tooltips"), Loc.T("LittleUISettings.Enable"), Loc.T("LittleUISettings.Updated_item_tooltip_Hold_Alt_to_see"), local: false);
		itemTooltipOriginalShortcutEnabled = AioSettings.Module("LittleUI - Item - Tooltip", "Original tooltip shortcut enabled", false, Loc.T("LittleUISettings.Little_UI_Tooltips"), Loc.T("LittleUISettings.Original_tooltip_shortcut_enabled"), Loc.T("config.LittleUISettings.Original_tooltip_shortcut_enabled.help"), local: true);
		itemTooltipOriginalShortcut = AioSettings.Module("LittleUI - Item - Tooltip", "Original tooltip shortcut", new KeyboardShortcut(KeyCode.LeftAlt), Loc.T("LittleUISettings.Little_UI_Tooltips"), Loc.T("LittleUISettings.Original_tooltip_shortcut"), Loc.T("config.LittleUISettings.Original_tooltip_shortcut.help"), local: true);
		itemTooltipColored = AioSettings.Module("LittleUI - Item - Tooltip", "Colored numbers", true, Loc.T("LittleUISettings.Little_UI_Tooltips"), Loc.T("LittleUISettings.Colored_numbers"), Loc.T("config.LittleUISettings.Colored_numbers.help"), local: true);
		itemTooltipRecipeFontSize = AioSettings.Module("LittleUI - Item - Tooltip", "Recipe description min font size", 9f, Loc.T("LittleUISettings.Little_UI_Tooltips"), Loc.T("LittleUISettings.Recipe_description_min_font_size"), Loc.T("config.LittleUISettings.Recipe_description_min_font_size.help"), local: true);
		itemQuality = AioSettings.Module("LittleUI - Item - Quality", "Enabled", true, Loc.T("LittleUISettings.Little_UI_Quality"), Loc.T("LittleUISettings.Enable"), Loc.T("LittleUISettings.Show_item_quality_as_symbol"), local: false);
		itemQualitySymbol = AioSettings.Module("LittleUI - Item - Quality", "Symbol", "★", Loc.T("LittleUISettings.Little_UI_Quality"), Loc.T("LittleUISettings.Symbol"), Loc.T("config.LittleUISettings.Symbol.help"), local: true);
		itemQualitySymbolColor = AioSettings.Module("LittleUI - Item - Quality", "Symbol Color", new Color(1f, 0.65f, 0f, 1f), Loc.T("LittleUISettings.Little_UI_Quality"), Loc.T("LittleUISettings.Symbol_color"), Loc.T("LittleUISettings.Symbol_color"), local: true);
		itemQualitySymbolSize = AioSettings.Module("LittleUI - Item - Quality", "Symbol Size", 10f, Loc.T("LittleUISettings.Little_UI_Quality"), Loc.T("LittleUISettings.Symbol_size"), Loc.T("LittleUISettings.Symbol_size"), local: true);
		itemQualityMax = AioSettings.Module("LittleUI - Item - Quality", "Maximum symbols", 8, Loc.T("LittleUISettings.Little_UI_Quality"), Loc.T("LittleUISettings.Maximum_symbols"), Loc.T("config.LittleUISettings.Maximum_symbols.help"), local: true);
		itemQualityNumericThreshold = AioSettings.Module("LittleUI - Item - Quality", "Numeric quality above level", 8, Loc.T("LittleUISettings.Little_UI_Quality"), Loc.T("LittleUISettings.Numeric_quality_above_level"), Loc.T("config.LittleUISettings.Numeric_quality_above_level.help"), local: true);
		itemQualityRows = AioSettings.Module("LittleUI - Item - Quality", "Maximum rows", 2, Loc.T("LittleUISettings.Little_UI_Quality"), Loc.T("LittleUISettings.Maximum_rows"), Loc.T("config.LittleUISettings.Maximum_rows.help"), local: true);
		itemQualityColumns = AioSettings.Module("LittleUI - Item - Quality", "Maximum columns", 4, Loc.T("LittleUISettings.Little_UI_Quality"), Loc.T("LittleUISettings.Maximum_columns"), Loc.T("config.LittleUISettings.Maximum_columns.help"), local: true);
		itemQualityLineSpacing = AioSettings.Module("LittleUI - Item - Quality", "Space between lines", -35f, Loc.T("LittleUISettings.Little_UI_Quality"), Loc.T("LittleUISettings.Space_between_lines"), Loc.T("config.LittleUISettings.Space_between_lines.help"), local: true);
		itemQualityCharacterSpacing = AioSettings.Module("LittleUI - Item - Quality", "Space between characters", 8f, Loc.T("LittleUISettings.Little_UI_Quality"), Loc.T("LittleUISettings.Space_between_characters"), Loc.T("config.LittleUISettings.Space_between_characters.help"), local: true);
		itemQualityIgnoreCustomEquipmentSlots = AioSettings.Module("LittleUI - Item - Quality", "Ignore equipment slots", false, Loc.T("LittleUISettings.Little_UI_Quality"), Loc.T("LittleUISettings.Ignore_equipment_slots"), Loc.T("config.LittleUISettings.Ignore_equipment_slots.help"), local: true);
		itemQualityIgnoreCustomSlots = AioSettings.Module("LittleUI - Item - Quality", "Ignore any custom slot", false, Loc.T("LittleUISettings.Little_UI_Quality"), Loc.T("LittleUISettings.Ignore_any_custom_slot"), Loc.T("config.LittleUISettings.Ignore_any_custom_slot.help"), local: true);
		itemQualityHideLvl1 = AioSettings.Module("LittleUI - Item - Quality - Display", "Hide quality on lvl 1 items", false, Loc.T("LittleUISettings.Little_UI_Quality_display"), Loc.T("LittleUISettings.Hide_quality_on_lvl_1_items"), Loc.T("config.LittleUISettings.Hide_quality_on_lvl_1_items.help"), local: true);
		itemQualityHideCustomEquipmentSlots = AioSettings.Module("LittleUI - Item - Quality - Display", "Hide quality on equipment slots", false, Loc.T("LittleUISettings.Little_UI_Quality_display"), Loc.T("LittleUISettings.Hide_quality_on_equipment_slots"), Loc.T("config.LittleUISettings.Hide_quality_on_equipment_slots.help"), local: true);
		inventoryOpenCloseAnimationSpeed = AioSettings.Module("LittleUI - Inventory", "Animation speed", 1f, Loc.T("LittleUISettings.Little_UI_Inventory"), Loc.T("LittleUISettings.Animation_speed"), Loc.T("config.LittleUISettings.Animation_speed.help"), local: true);
		inventoryHideLongStack = AioSettings.Module("LittleUI - Inventory", "Hide long stacks", true, Loc.T("LittleUISettings.Little_UI_Inventory"), Loc.T("LittleUISettings.Hide_long_stacks"), Loc.T("config.LittleUISettings.Hide_long_stacks.help"), local: true);
		inventoryEnableRepairOnHold = AioSettings.Module("LittleUI - Inventory", "Enable repair on hold", true, Loc.T("LittleUISettings.Little_UI_Inventory"), Loc.T("LittleUISettings.Enable_repair_on_hold"), Loc.T("config.LittleUISettings.Enable_repair_on_hold.help"), local: false);
		statsMainMenu = AioSettings.Module("LittleUI - Stats - Main menu", "Show stats in main menu", true, Loc.T("LittleUISettings.Little_UI_Main_menu_stats"), Loc.T("LittleUISettings.Show_stats_in_main_menu"), Loc.T("config.LittleUISettings.Show_stats_in_main_menu.help"), local: false);
		statsMainMenuAdvanced = AioSettings.Module("LittleUI - Stats - Main menu", "Show advanced stats in main menu", true, Loc.T("LittleUISettings.Little_UI_Main_menu_stats"), Loc.T("LittleUISettings.Show_advanced_stats_in_main_menu"), Loc.T("config.LittleUISettings.Show_advanced_stats_in_main_menu.help"), local: false);
		statsMainMenuAll = AioSettings.Module("LittleUI - Stats - Main menu", "Show all stats in main menu", false, Loc.T("LittleUISettings.Little_UI_Main_menu_stats"), Loc.T("LittleUISettings.Show_all_stats_in_main_menu"), Loc.T("config.LittleUISettings.Show_all_stats_in_main_menu.help"), local: false);
		statsCharacterArmor = AioSettings.Module("LittleUI - Stats - Character", "Show character stats on armor hover", true, Loc.T("LittleUISettings.Little_UI_Character_stats"), Loc.T("LittleUISettings.Show_character_stats_on_armor_hover"), Loc.T("config.LittleUISettings.Show_character_stats_on_armor_hover.help"), local: false);
		statsCharacterEffects = AioSettings.Module("LittleUI - Stats - Character", "Show character active effects on weight hover", true, Loc.T("LittleUISettings.Little_UI_Character_stats"), Loc.T("LittleUISettings.Show_character_active_effects_on_weight_hover"), Loc.T("config.LittleUISettings.Show_character_active_effects_on_weight_hover.help"), local: false);
		hoverCharacter = AioSettings.Module("LittleUI - Hover - Character", "Character Hover", StationHover.Vanilla, Loc.T("LittleUISettings.Little_UI_Character_hover"), Loc.T("LittleUISettings.Character_Hover"), Loc.T("config.LittleUISettings.Character_Hover.help"), local: false);
		hoverCharacterGrowth = AioSettings.Module("LittleUI - Hover - Character", "Show baby growth", true, Loc.T("LittleUISettings.Little_UI_Character_hover"), Loc.T("LittleUISettings.Show_baby_growth"), Loc.T("config.LittleUISettings.Show_baby_growth.help"), local: false);
		hoverCharacterProcreation = AioSettings.Module("LittleUI - Hover - Character", "Show offspring", true, Loc.T("LittleUISettings.Little_UI_Character_hover"), Loc.T("LittleUISettings.Show_offspring"), Loc.T("config.LittleUISettings.Show_offspring.help"), local: false);
		hoverCharacterEggGrow = AioSettings.Module("LittleUI - Hover - Character", "Show egg hatching", true, Loc.T("LittleUISettings.Little_UI_Character_hover"), Loc.T("LittleUISettings.Show_egg_hatching"), Loc.T("config.LittleUISettings.Show_egg_hatching.help"), local: false);
		hoverCharacterLovePoints = AioSettings.Module("LittleUI - Hover - Character", "Show love points", true, Loc.T("LittleUISettings.Little_UI_Character_hover"), Loc.T("LittleUISettings.Show_love_points"), Loc.T("config.LittleUISettings.Show_love_points.help"), local: false);
		hoverFermenterEnabled = AioSettings.Module("LittleUI - Hover - Stations", "Fermenter Hover Enabled", true, Loc.T("LittleUISettings.Little_UI_Production_hover"), Loc.T("LittleUISettings.Fermenter_Hover_Enabled"), Loc.T("config.LittleUISettings.Fermenter_Hover_Enabled.help"), local: false);
		hoverPlantEnabled = AioSettings.Module("LittleUI - Hover - Stations", "Plants Hover Enabled", true, Loc.T("LittleUISettings.Little_UI_Production_hover"), Loc.T("LittleUISettings.Plants_Hover_Enabled"), Loc.T("config.LittleUISettings.Plants_Hover_Enabled.help"), local: false);
		hoverPickableEnabled = AioSettings.Module("LittleUI - Hover - Stations", "Pickables Hover Enabled", true, Loc.T("LittleUISettings.Little_UI_Production_hover"), Loc.T("LittleUISettings.Pickables_Hover_Enabled"), Loc.T("config.LittleUISettings.Pickables_Hover_Enabled.help"), local: false);
		hoverCookingEnabled = AioSettings.Module("LittleUI - Hover - Stations", "Cooking stations Hover Enabled", true, Loc.T("LittleUISettings.Little_UI_Production_hover"), Loc.T("LittleUISettings.Cooking_stations_Hover_Enabled"), Loc.T("config.LittleUISettings.Cooking_stations_Hover_Enabled.help"), local: false);
		hoverBeeHiveEnabled = AioSettings.Module("LittleUI - Hover - Stations", "Bee Hive Hover Enabled", true, Loc.T("LittleUISettings.Little_UI_Production_hover"), Loc.T("LittleUISettings.Bee_Hive_Hover_Enabled"), Loc.T("config.LittleUISettings.Bee_Hive_Hover_Enabled.help"), local: false);
		hoverFermenter = AioSettings.Module("LittleUI - Hover - Stations", "Fermenter Hover", StationHover.Vanilla, Loc.T("LittleUISettings.Little_UI_Production_hover"), Loc.T("LittleUISettings.Fermenter_Hover"), Loc.T("config.LittleUISettings.Fermenter_Hover.help"), local: true);
		hoverPlant = AioSettings.Module("LittleUI - Hover - Stations", "Plants Hover", StationHover.Vanilla, Loc.T("LittleUISettings.Little_UI_Production_hover"), Loc.T("LittleUISettings.Plants_Hover"), Loc.T("config.LittleUISettings.Plants_Hover.help"), local: true);
		hoverPickable = AioSettings.Module("LittleUI - Hover - Stations", "Pickables Hover", StationHover.Vanilla, Loc.T("LittleUISettings.Little_UI_Production_hover"), Loc.T("LittleUISettings.Pickables_Hover"), Loc.T("config.LittleUISettings.Pickables_Hover.help"), local: true);
		hoverCooking = AioSettings.Module("LittleUI - Hover - Stations", "Cooking stations Hover", StationHover.Vanilla, Loc.T("LittleUISettings.Little_UI_Production_hover"), Loc.T("LittleUISettings.Cooking_stations_Hover"), Loc.T("config.LittleUISettings.Cooking_stations_Hover.help"), local: true);
		hoverBeeHive = AioSettings.Module("LittleUI - Hover - Stations", "Bee Hive Hover", StationHover.Vanilla, Loc.T("LittleUISettings.Little_UI_Production_hover"), Loc.T("LittleUISettings.Bee_Hive_Hover"), Loc.T("config.LittleUISettings.Bee_Hive_Hover.help"), local: true);
		hoverBeeHiveTotal = AioSettings.Module("LittleUI - Hover - Stations", "Bee Hive Show total", true, Loc.T("LittleUISettings.Little_UI_Production_hover"), Loc.T("LittleUISettings.Bee_Hive_Show_total"), Loc.T("config.LittleUISettings.Bee_Hive_Show_total.help"), local: false);
		hoverStumpGrowerEnabled = AioSettings.Module("LittleUI - Hover - Stations", "Stump Hover Enabled", true, Loc.T("LittleUISettings.Little_UI_Production_hover"), Loc.T("LittleUISettings.Stump_Hover_Enabled"), Loc.T("config.LittleUISettings.Stump_Hover_Enabled.help"), local: false);
		hoverStumpGrower = AioSettings.Module("LittleUI - Hover - Stations", "Stump Hover", StationHover.Vanilla, Loc.T("LittleUISettings.Little_UI_Production_hover"), Loc.T("LittleUISettings.Stump_Hover"), Loc.T("config.LittleUISettings.Stump_Hover.help"), local: true);
		hoverHoldToMassRepair = AioSettings.Module("LittleUI - Hover - Stations", "Hold to mass repair", true, Loc.T("LittleUISettings.Little_UI_Production_hover"), Loc.T("LittleUISettings.Hold_to_mass_repair"), Loc.T("config.LittleUISettings.Hold_to_mass_repair.help"), local: false);
		hoverTextWidth = AioSettings.Module("LittleUI - Hover - General", "Hover text width", 500f, Loc.T("LittleUISettings.Little_UI_General_hover"), Loc.T("LittleUISettings.Hover_text_width"), Loc.T("config.LittleUISettings.Hover_text_width.help"), local: true, range: new AcceptableValueRange<float>(200f, 1000f));
		radialMenuInitialCursorDistance = AioSettings.Module("LittleUI - Radial Menu", "Initial cursor distance", 0.5f, Loc.T("LittleUISettings.Little_UI_Radial_menu"), Loc.T("LittleUISettings.Initial_cursor_distance"), Loc.T("config.LittleUISettings.Initial_cursor_distance.help"), local: true, range: new AcceptableValueRange<float>(0f, 2f));
		hoverRadialMenuHint = AioSettings.Module("LittleUI - Radial Menu", "Show radial menu hint", true, Loc.T("LittleUISettings.Little_UI_Radial_menu"), Loc.T("LittleUISettings.Show_radial_menu_hint"), Loc.T("config.LittleUISettings.Show_radial_menu_hint.help"), local: false);
		hoverRadialMenuSuppressDefault = AioSettings.Module("LittleUI - Radial Menu", "Suppress default radial while hovering", false, Loc.T("LittleUISettings.Little_UI_Radial_menu"), Loc.T("LittleUISettings.Suppress_default_radial_while_hovering"), Loc.T("config.LittleUISettings.Suppress_default_radial_while_hovering.help"), local: false);
		radialMenuFermenterItemSelection = AioSettings.Module("LittleUI - Radial Menu", "Fermenter item selection", true, Loc.T("LittleUISettings.Little_UI_Radial_menu"), Loc.T("LittleUISettings.Fermenter_item_selection"), Loc.T("config.LittleUISettings.Fermenter_item_selection.help"), local: false);
		radialMenuShieldGeneratorItemSelection = AioSettings.Module("LittleUI - Radial Menu", "Shield generator item selection", true, Loc.T("LittleUISettings.Little_UI_Radial_menu"), Loc.T("LittleUISettings.Shield_generator_item_selection"), Loc.T("config.LittleUISettings.Shield_generator_item_selection.help"), local: false);
		radialMenuUseNativeItemSearch = AioSettings.Module("LittleUI - Radial Menu", "Use native item search", false, Loc.T("LittleUISettings.Little_UI_Radial_menu"), Loc.T("LittleUISettings.Use_native_item_search"), Loc.T("config.LittleUISettings.Use_native_item_search.help"), local: false);
		hoverTame = AioSettings.Module("LittleUI - Hover - Tameable", "Tameable Hover", StationHover.Vanilla, Loc.T("LittleUISettings.Little_UI_Taming_hover"), Loc.T("LittleUISettings.Tameable_Hover"), Loc.T("config.LittleUISettings.Tameable_Hover.help"), local: false);
		hoverTameTimeToTame = AioSettings.Module("LittleUI - Hover - Tameable", "Show time to tame", true, Loc.T("LittleUISettings.Little_UI_Taming_hover"), Loc.T("LittleUISettings.Show_time_to_tame"), Loc.T("config.LittleUISettings.Show_time_to_tame.help"), local: false);
		hoverTameTimeToFed = AioSettings.Module("LittleUI - Hover - Tameable", "Show time to stay fed", true, Loc.T("LittleUISettings.Little_UI_Taming_hover"), Loc.T("LittleUISettings.Show_time_to_stay_fed"), Loc.T("config.LittleUISettings.Show_time_to_stay_fed.help"), local: false);
		hoverSmelterEstimatedTime = AioSettings.Module("LittleUI - Hover - Smelters", "Show estimated time", true, Loc.T("LittleUISettings.Little_UI_Smelter_hover"), Loc.T("LittleUISettings.Show_estimated_time"), Loc.T("config.LittleUISettings.Show_estimated_time.help"), local: false);
		hoverSmelterShowFuelAndItem = AioSettings.Module("LittleUI - Hover - Smelters", "Always show fuel and item", true, Loc.T("LittleUISettings.Little_UI_Smelter_hover"), Loc.T("LittleUISettings.Always_show_fuel_and_item"), Loc.T("config.LittleUISettings.Always_show_fuel_and_item.help"), local: false);
		hoverSmelterShowQueuedItems = AioSettings.Module("LittleUI - Hover - Smelters", "Show queued items", true, Loc.T("LittleUISettings.Little_UI_Smelter_hover"), Loc.T("LittleUISettings.Show_queued_items"), Loc.T("config.LittleUISettings.Show_queued_items.help"), local: false);
		hoverSmelterHoldToAddSeveral = AioSettings.Module("LittleUI - Hover - Smelters", "Hold E to add several items", true, Loc.T("LittleUISettings.Little_UI_Smelter_hover"), Loc.T("LittleUISettings.Hold_E_to_add_several_items"), Loc.T("config.LittleUISettings.Hold_E_to_add_several_items.help"), local: false);
		chestCustomName = AioSettings.Module("LittleUI - Hover - Chests", "Enable custom names", true, Loc.T("LittleUISettings.Little_UI_Chest_hover"), Loc.T("LittleUISettings.Enable_custom_names"), Loc.T("config.LittleUISettings.Enable_custom_names.help"), local: false);
		chestHoverItems = AioSettings.Module("LittleUI - Hover - Chests", "Hover items format", ChestItemsHover.Vanilla, Loc.T("LittleUISettings.Little_UI_Chest_hover"), Loc.T("LittleUISettings.Hover_items_format"), Loc.T("config.LittleUISettings.Hover_items_format.help"), local: true);
		chestHoverName = AioSettings.Module("LittleUI - Hover - Chests", "Hover name format", ChestNameHover.TypeThenCustomName, Loc.T("LittleUISettings.Little_UI_Chest_hover"), Loc.T("LittleUISettings.Hover_name_format"), Loc.T("config.LittleUISettings.Hover_name_format.help"), local: true);
		chestShowRename = AioSettings.Module("LittleUI - Hover - Chests", "Show rename hint in hover", true, Loc.T("LittleUISettings.Little_UI_Chest_hover"), Loc.T("LittleUISettings.Show_rename_hint_in_hover"), Loc.T("config.LittleUISettings.Show_rename_hint_in_hover.help"), local: true);
		chestShowHoldToStack = AioSettings.Module("LittleUI - Hover - Chests", "Show hold to stack hint in hover", true, Loc.T("LittleUISettings.Little_UI_Chest_hover"), Loc.T("LittleUISettings.Show_hold_to_stack_hint_in_hover"), Loc.T("config.LittleUISettings.Show_hold_to_stack_hint_in_hover.help"), local: true);
		chestContentEnabled = AioSettings.Module("LittleUI - Hover - Chests - Content", "Enable chest content", false, Loc.T("LittleUISettings.Little_UI_Chest_contents"), Loc.T("LittleUISettings.Enable_chest_content"), Loc.T("config.LittleUISettings.Enable_chest_content.help"), local: false);
		chestContentLinesToShow = AioSettings.Module("LittleUI - Hover - Chests - Content", "Lines to show", 11, Loc.T("LittleUISettings.Little_UI_Chest_contents"), Loc.T("LittleUISettings.Lines_to_show"), Loc.T("config.LittleUISettings.Lines_to_show.help"), local: false);
		chestContentSortType = AioSettings.Module("LittleUI - Hover - Chests - Content", "Sorting type", ContentSortType.Position, Loc.T("LittleUISettings.Little_UI_Chest_contents"), Loc.T("MenuModule.Sorting_type"), Loc.T("config.LittleUISettings.Sorting_type.help"), local: true);
		chestContentSortDir = AioSettings.Module("LittleUI - Hover - Chests - Content", "Sorting direction", ContentSortDir.Asc, Loc.T("LittleUISettings.Little_UI_Chest_contents"), Loc.T("LittleUISettings.Sorting_direction"), Loc.T("config.LittleUISettings.Sorting_direction.help"), local: true);
		chestContentEntryFormat = AioSettings.Module("LittleUI - Hover - Chests - Content", "Entry format", "{1} {0}", Loc.T("LittleUISettings.Little_UI_Chest_contents"), Loc.T("LittleUISettings.Entry_format"), Loc.T("config.LittleUISettings.Entry_format.help"), local: true);
		chestContentAmountColor = AioSettings.Module("LittleUI - Hover - Chests - Content", "Entry amount color", new Color(1f, 1f, 0f, 0.6f), Loc.T("LittleUISettings.Little_UI_Chest_contents"), Loc.T("LittleUISettings.Entry_amount_color"), Loc.T("config.LittleUISettings.Entry_amount_color.help"), local: true);
		chestContentItemColor = AioSettings.Module("LittleUI - Hover - Chests - Content", "Entry item name color", new Color(0.75f, 0.75f, 0.75f, 0.6f), Loc.T("LittleUISettings.Little_UI_Chest_contents"), Loc.T("LittleUISettings.Entry_item_name_color"), Loc.T("config.LittleUISettings.Entry_item_name_color.help"), local: true);
		statusEffectsPositionEnabled = AioSettings.Module("LittleUI - Status effects - Map - List", "Enable", true, Loc.T("LittleUISettings.Little_UI_Map_status_list"), Loc.T("LittleUISettings.Enable"), Loc.T("config.LittleUISettings.Enable.help"), local: false);
		statusEffectsPositionAnchor = AioSettings.Module("LittleUI - Status effects - Map - List", "Position", new Vector2(-170f, -265f), Loc.T("LittleUISettings.Little_UI_Map_status_list"), Loc.T("LittleUISettings.Position"), Loc.T("LittleUISettings.Anchored_position_of_list_3"), local: true);
		statusEffectsFillingDirection = AioSettings.Module("LittleUI - Status effects - Map - List", "Direction", ListDirection.TopToBottom, Loc.T("LittleUISettings.Little_UI_Map_status_list"), Loc.T("LittleUISettings.Direction_of_filling"), Loc.T("LittleUISettings.Direction_of_filling"), local: true);
		statusEffectsPositionSpacing = AioSettings.Module("LittleUI - Status effects - Map - List", "Spacing", 8, Loc.T("LittleUISettings.Little_UI_Map_status_list"), Loc.T("LittleUISettings.Spacing"), Loc.T("LittleUISettings.Spacing_between_status_effects"), local: true);
		statusEffectsElementEnabled = AioSettings.Module("LittleUI - Status effects - Map - List element", "Custom element enabled", true, Loc.T("LittleUISettings.Little_UI_Map_status_entries"), Loc.T("LittleUISettings.Custom_element_enabled"), Loc.T("config.LittleUISettings.Custom_element_enabled.help"), local: false);
		statusEffectsElementSize = AioSettings.Module("LittleUI - Status effects - Map - List element", "Size", 32, Loc.T("LittleUISettings.Little_UI_Map_status_entries"), Loc.T("LittleUISettings.Size"), Loc.T("LittleUISettings.Vertical_capsule_size_3"), local: true);
		sailingIndicatorEnabled = AioSettings.Module("LittleUI - Status effects - Map - Sailing indicator", "Enabled", true, Loc.T("LittleUISettings.Little_UI_Map_sailing_effects"), Loc.T("LittleUISettings.Enable"), Loc.T("LittleUISettings.Enable_changing_of_sailing_indicator"), local: false);
		sailingIndicatorPowerIconPosition = AioSettings.Module("LittleUI - Status effects - Map - Sailing indicator", "Sail power indicator position", new Vector2(-350f, -290f), Loc.T("LittleUISettings.Little_UI_Map_sailing_effects"), Loc.T("LittleUISettings.Sail_power_indicator_position"), Loc.T("config.LittleUISettings.Sail_power_indicator_position.help"), local: true);
		sailingIndicatorPowerIconScale = AioSettings.Module("LittleUI - Status effects - Map - Sailing indicator", "Sail power indicator scale", 1f, Loc.T("LittleUISettings.Little_UI_Map_sailing_effects"), Loc.T("LittleUISettings.Sail_power_indicator_scale"), Loc.T("config.LittleUISettings.Sail_power_indicator_scale.help"), local: true);
		sailingIndicatorWindIndicatorPosition = AioSettings.Module("LittleUI - Status effects - Map - Sailing indicator", "Wind indicator position", new Vector2(-350f, -140f), Loc.T("LittleUISettings.Little_UI_Map_sailing_effects"), Loc.T("LittleUISettings.Wind_indicator_position"), Loc.T("config.LittleUISettings.Wind_indicator_position.help"), local: true);
		sailingIndicatorWindIndicatorScale = AioSettings.Module("LittleUI - Status effects - Map - Sailing indicator", "Wind indicator scale", 1f, Loc.T("LittleUISettings.Little_UI_Map_sailing_effects"), Loc.T("LittleUISettings.Wind_indicator_scale"), Loc.T("config.LittleUISettings.Wind_indicator_scale.help"), local: true);
		statusEffectsPositionEnabledNomap = AioSettings.Module("LittleUI - Status effects - Nomap - List", "Enable", true, Loc.T("LittleUISettings.Little_UI_No_map_status_list"), Loc.T("LittleUISettings.Enable"), Loc.T("config.LittleUISettings.Enable.help"), local: false);
		statusEffectsPositionAnchorNomap = AioSettings.Module("LittleUI - Status effects - Nomap - List", "Position", new Vector2(-170f, -70f), Loc.T("LittleUISettings.Little_UI_No_map_status_list"), Loc.T("LittleUISettings.Position"), Loc.T("LittleUISettings.Anchored_position_of_list_3"), local: true);
		statusEffectsFillingDirectionNomap = AioSettings.Module("LittleUI - Status effects - Nomap - List", "Direction", ListDirection.TopToBottom, Loc.T("LittleUISettings.Little_UI_No_map_status_list"), Loc.T("LittleUISettings.Direction_of_filling"), Loc.T("LittleUISettings.Direction_of_filling"), local: true);
		statusEffectsPositionSpacingNomap = AioSettings.Module("LittleUI - Status effects - Nomap - List", "Spacing", 10, Loc.T("LittleUISettings.Little_UI_No_map_status_list"), Loc.T("LittleUISettings.Spacing"), Loc.T("LittleUISettings.Spacing_between_status_effects"), local: true);
		statusEffectsElementEnabledNomap = AioSettings.Module("LittleUI - Status effects - Nomap - List element", "Custom element enabled", true, Loc.T("LittleUISettings.Little_UI_No_map_status_entries"), Loc.T("LittleUISettings.Custom_element_enabled"), Loc.T("config.LittleUISettings.Custom_element_enabled.help"), local: false);
		statusEffectsElementSizeNomap = AioSettings.Module("LittleUI - Status effects - Nomap - List element", "Size", 36, Loc.T("LittleUISettings.Little_UI_No_map_status_entries"), Loc.T("LittleUISettings.Size"), Loc.T("LittleUISettings.Vertical_capsule_size_3"), local: true);
		sailingIndicatorEnabledNomap = AioSettings.Module("LittleUI - Status effects - Nomap - Sailing indicator", "Enabled", true, Loc.T("LittleUISettings.Little_UI_No_map_sailing_effects"), Loc.T("LittleUISettings.Enable"), Loc.T("LittleUISettings.Enable_changing_of_sailing_indicator"), local: false);
		sailingIndicatorPowerIconPositionNomap = AioSettings.Module("LittleUI - Status effects - Nomap - Sailing indicator", "Sail power indicator position", new Vector2(-350f, -320f), Loc.T("LittleUISettings.Little_UI_No_map_sailing_effects"), Loc.T("LittleUISettings.Sail_power_indicator_position"), Loc.T("config.LittleUISettings.Sail_power_indicator_position.help"), local: true);
		sailingIndicatorPowerIconScaleNomap = AioSettings.Module("LittleUI - Status effects - Nomap - Sailing indicator", "Sail power indicator scale", 1.1f, Loc.T("LittleUISettings.Little_UI_No_map_sailing_effects"), Loc.T("LittleUISettings.Sail_power_indicator_scale"), Loc.T("config.LittleUISettings.Sail_power_indicator_scale.help"), local: true);
		sailingIndicatorWindIndicatorPositionNomap = AioSettings.Module("LittleUI - Status effects - Nomap - Sailing indicator", "Wind indicator position", new Vector2(-350f, -170f), Loc.T("LittleUISettings.Little_UI_No_map_sailing_effects"), Loc.T("LittleUISettings.Wind_indicator_position"), Loc.T("config.LittleUISettings.Wind_indicator_position.help"), local: true);
		sailingIndicatorWindIndicatorScaleNomap = AioSettings.Module("LittleUI - Status effects - Nomap - Sailing indicator", "Wind indicator scale", 1.1f, Loc.T("LittleUISettings.Little_UI_No_map_sailing_effects"), Loc.T("LittleUISettings.Wind_indicator_scale"), Loc.T("config.LittleUISettings.Wind_indicator_scale.help"), local: true);
		showWeight = AioSettings.Module("LittleUI - Info - Inventory", "Show current weight", true, Loc.T("LittleUISettings.Little_UI_Inventory_info"), Loc.T("LittleUISettings.Show_current_weight"), Loc.T("config.LittleUISettings.Show_current_weight.help"), local: false);
		showSlots = AioSettings.Module("LittleUI - Info - Inventory", "Show current slots", true, Loc.T("LittleUISettings.Little_UI_Inventory_info"), Loc.T("LittleUISettings.Show_current_slots"), Loc.T("config.LittleUISettings.Show_current_slots.help"), local: false);
		weightBackgroundColor = AioSettings.Module("LittleUI - Info - Inventory", "Weight background", new Color(0f, 0f, 0f, 0.5f), Loc.T("LittleUISettings.Little_UI_Inventory_info"), Loc.T("LittleUISettings.Weight_background"), Loc.T("config.LittleUISettings.Weight_background.help"), local: true);
		slotsBackgroundColor = AioSettings.Module("LittleUI - Info - Inventory", "Slots background", new Color(0f, 0f, 0f, 0.5f), Loc.T("LittleUISettings.Little_UI_Inventory_info"), Loc.T("LittleUISettings.Slots_background"), Loc.T("config.LittleUISettings.Slots_background.help"), local: true);
		showWeightLeft = AioSettings.Module("LittleUI - Info - Inventory", "Show weight left until encumbered", false, Loc.T("LittleUISettings.Little_UI_Inventory_info"), Loc.T("LittleUISettings.Show_weight_left_until_encumbered"), Loc.T("config.LittleUISettings.Show_weight_left_until_encumbered.help"), local: true);
		showSlotsTaken = AioSettings.Module("LittleUI - Info - Inventory", "Show slots space taken", false, Loc.T("LittleUISettings.Little_UI_Inventory_info"), Loc.T("LittleUISettings.Show_slots_space_taken"), Loc.T("config.LittleUISettings.Show_slots_space_taken.help"), local: true);
		weightSlotsFine = AioSettings.Module("LittleUI - Info - Inventory - Colors", "1 - Fine", new Color(0.11765f, 0.72941f, 0.03529f, 1f), Loc.T("LittleUISettings.Little_UI_Inventory_info_colors"), Loc.T("LittleUISettings.1_Fine"), Loc.T("LittleUISettings.Color_of_amount_50"), local: true);
		weightSlotsHalf = AioSettings.Module("LittleUI - Info - Inventory - Colors", "2 - Half", new Color(0.72941f, 0.72941f, 0.03529f, 1f), Loc.T("LittleUISettings.Little_UI_Inventory_info_colors"), Loc.T("LittleUISettings.2_Half"), Loc.T("config.LittleUISettings.2_Half.help"), local: true);
		weightSlotsALot = AioSettings.Module("LittleUI - Info - Inventory - Colors", "3 - A lot", new Color(0.72941f, 0.34902f, 0.03529f, 1f), Loc.T("LittleUISettings.Little_UI_Inventory_info_colors"), Loc.T("LittleUISettings.3_A_lot"), Loc.T("config.LittleUISettings.3_A_lot.help"), local: true);
		weightSlotsFull = AioSettings.Module("LittleUI - Info - Inventory - Colors", "4 - Full", new Color(0.72941f, 0.03529f, 0.03529f, 1f), Loc.T("LittleUISettings.Little_UI_Inventory_info_colors"), Loc.T("LittleUISettings.4_Full"), Loc.T("config.LittleUISettings.4_Full.help"), local: true);
		weightPositionAnchor = AioSettings.Module("LittleUI - Info - Inventory", "Weight position Anchor", ElementAnchor.BottomLeft, Loc.T("LittleUISettings.Little_UI_Inventory_info"), Loc.T("LittleUISettings.Weight_position_Anchor"), Loc.T("config.LittleUISettings.Weight_position_Anchor.help"), local: true);
		slotsPositionAnchor = AioSettings.Module("LittleUI - Info - Inventory", "Slots position Anchor", ElementAnchor.BottomLeft, Loc.T("LittleUISettings.Little_UI_Inventory_info"), Loc.T("LittleUISettings.Slots_position_Anchor"), Loc.T("config.LittleUISettings.Weight_position_Anchor.help"), local: true);
		weightPosition = AioSettings.Module("LittleUI - Info - Inventory", "Weight position", new Vector2(62f, 332f), Loc.T("LittleUISettings.Little_UI_Inventory_info"), Loc.T("LittleUISettings.Weight_position"), Loc.T("config.LittleUISettings.Weight_position.help"), local: true);
		slotsPosition = AioSettings.Module("LittleUI - Info - Inventory", "Slots position", new Vector2(62f, 265f), Loc.T("LittleUISettings.Little_UI_Inventory_info"), Loc.T("LittleUISettings.Slots_position"), Loc.T("config.LittleUISettings.Weight_position.help"), local: true);
		weightFontColor = AioSettings.Module("LittleUI - Info - Inventory", "Weight font color", new Color(1f, 0.848f, 0f, 1f), Loc.T("LittleUISettings.Little_UI_Inventory_info"), Loc.T("LittleUISettings.Weight_font_color"), Loc.T("config.LittleUISettings.Weight_font_color.help"), local: true);
		slotsFontColor = AioSettings.Module("LittleUI - Info - Inventory", "Slots font color", new Color(1f, 0.848f, 0f, 1f), Loc.T("LittleUISettings.Little_UI_Inventory_info"), Loc.T("LittleUISettings.Slots_font_color"), Loc.T("config.LittleUISettings.Weight_font_color.help"), local: true);
		chatItemLinksEnabled = AioSettings.Module("LittleUI - Chat - Item links", "Enabled", true, Loc.T("LittleUISettings.Little_UI_Chat_item_links"), Loc.T("LittleUISettings.Enable"), Loc.T("LittleUISettings.Enable_localized_item_links_in_chat"), local: false);
		chatItemLinkModifier = AioSettings.Module("LittleUI - Chat - Item links", "Link item modifier", new KeyboardShortcut(KeyCode.LeftAlt), Loc.T("LittleUISettings.Little_UI_Chat_item_links"), Loc.T("LittleUISettings.Link_item_modifier"), Loc.T("config.LittleUISettings.Link_item_modifier.help"), local: true);
		chatItemLinkInspectModifier = AioSettings.Module("LittleUI - Chat - Item links", "Hold to inspect chat modifier", new KeyboardShortcut(KeyCode.LeftAlt, KeyCode.LeftControl), Loc.T("LittleUISettings.Little_UI_Chat_item_links"), Loc.T("LittleUISettings.Hold_to_inspect_chat_modifier"), Loc.T("config.LittleUISettings.Hold_to_inspect_chat_modifier.help"), local: true);
		chatItemLinkColor = AioSettings.Module("LittleUI - Chat - Item links", "Link color", new Color(1f, 0.75f, 0f, 1f), Loc.T("LittleUISettings.Little_UI_Chat_item_links"), Loc.T("LittleUISettings.Link_color"), Loc.T("config.LittleUISettings.Link_color.help"), local: true);
		chatItemLinkBracketsColor = AioSettings.Module("LittleUI - Chat - Item links", "Brackets color", new Color(1f, 0.75f, 0f, 1f), Loc.T("LittleUISettings.Little_UI_Chat_item_links"), Loc.T("LittleUISettings.Brackets_color"), Loc.T("config.LittleUISettings.Brackets_color.help"), local: true);
		chatItemLinkStyle = AioSettings.Module("LittleUI - Chat - Item links", "Text style", ChatItemLinkStyle.Underline, Loc.T("LittleUISettings.Little_UI_Chat_item_links"), Loc.T("LittleUISettings.Text_style"), Loc.T("config.LittleUISettings.Text_style.help"), local: true);
		inworldTextChanges = AioSettings.Module("LittleUI - Chat - Inworld text", "Enabled", false, Loc.T("LittleUISettings.Little_UI_World_chat"), Loc.T("LittleUISettings.Enable"), Loc.T("LittleUISettings.Enable_changes_of_inworld_floating_texts_2"), local: true);
		inworldDefaultColor = AioSettings.Module("LittleUI - Chat - Inworld text", "Default font color", Color.white, Loc.T("LittleUISettings.Little_UI_World_chat"), Loc.T("LittleUISettings.Default_font_color"), Loc.T("config.LittleUISettings.Weight_font_color.help"), local: true);
		inworldWhisperColor = AioSettings.Module("LittleUI - Chat - Inworld text", "Whisper font color", new Color(1f, 1f, 1f, 0.75f), Loc.T("LittleUISettings.Little_UI_World_chat"), Loc.T("LittleUISettings.Whisper_font_color"), Loc.T("config.LittleUISettings.Weight_font_color.help"), local: true);
		inworldShoutColor = AioSettings.Module("LittleUI - Chat - Inworld text", "Shout font color", Color.yellow, Loc.T("LittleUISettings.Little_UI_World_chat"), Loc.T("LittleUISettings.Shout_font_color"), Loc.T("config.LittleUISettings.Weight_font_color.help"), local: true);
		inworldPingColor = AioSettings.Module("LittleUI - Chat - Inworld text", "Ping font color", new Color(0.6f, 0.7f, 1f, 1f), Loc.T("LittleUISettings.Little_UI_World_chat"), Loc.T("LittleUISettings.Ping_font_color"), Loc.T("config.LittleUISettings.Weight_font_color.help"), local: true);
		inworldPingText = AioSettings.Module("LittleUI - Chat - Inworld text", "Ping text", Loc.T("LittleUISettings.PING"), Loc.T("LittleUISettings.Little_UI_World_chat"), Loc.T("LittleUISettings.Ping_text"), Loc.T("config.LittleUISettings.Ping_text.help"), local: true);
		inworldAddDarken = AioSettings.Module("LittleUI - Chat - Inworld text", "Add a darker backking", true, Loc.T("LittleUISettings.Little_UI_World_chat"), Loc.T("LittleUISettings.Add_a_darker_backking"), Loc.T("config.LittleUISettings.Add_a_darker_backking.help"), local: true);
		inworldDarkenIntensity = AioSettings.Module("LittleUI - Chat - Inworld text", "Darker backking intensity", 0.8f, Loc.T("LittleUISettings.Little_UI_World_chat"), Loc.T("LittleUISettings.Darker_backking_intensity"), Loc.T("config.LittleUISettings.Darker_backking_intensity.help"), local: true);
		if (AioSettings.Dedicated) return;
		chestCustomName.SettingChanged += (_, _) => ChestHoverText.ResetHoverCache();
		chestShowHoldToStack.SettingChanged += (_, _) => ChestHoverText.ResetHoverCache();
		chestShowRename.SettingChanged += (_, _) => ChestHoverText.ResetHoverCache();
		chestHoverName.SettingChanged += (_, _) => ChestHoverText.ResetHoverCache();
		chestHoverItems.SettingChanged += (_, _) => ChestHoverText.ResetHoverCache();
		foreach (var weather in new[] { forecastListRain, forecastListSnow, forecastListThunder, forecastListMist, forecastListRainCinder })
			weather.SettingChanged += (_, _) => WeatherForecast.environmentPeriod = -1;
		disableMinimap.SettingChanged += delegate
		{
			InfoBlocks.ApplyMinimapToggle();
			InfoBlocks.UpdateVisibility();
			InfoBlocks.UpdateWindsBlock(forceRebuildList: true);
			CustomStatusEffectsList.UpdateStatusEffectList();
		};
		nonlocalizedButtons.SettingChanged += delegate
		{
			ZInput_GetBoundKeyString_NonlocalizedButtons.OnChange();
		};
		clockShowBackground.SettingChanged += delegate
		{
			InfoBlocks.UpdateDayTimeBackground();
		};
		clockBackgroundColor.SettingChanged += delegate
		{
			InfoBlocks.UpdateDayTimeBackground();
		};
		clockShowDay.SettingChanged += delegate
		{
			InfoBlocks.UpdateDayTimeText();
		};
		clockShowTime.SettingChanged += delegate
		{
			InfoBlocks.UpdateDayTimeText();
		};
		clockTextPadding.SettingChanged += delegate
		{
			InfoBlocks.UpdateDayTimeText();
		};
		clockPosition.SettingChanged += delegate
		{
			InfoBlocks.UpdateDayTimeText();
		};
		clockPositionAnchor.SettingChanged += delegate
		{
			InfoBlocks.UpdateDayTimeText();
		};
		clockSize.SettingChanged += delegate
		{
			InfoBlocks.UpdateDayTimeText();
		};
		clockSwapDayTime.SettingChanged += delegate
		{
			InfoBlocks.UpdateDayTimeText();
		};
		clockFontSize.SettingChanged += delegate
		{
			InfoBlocks.UpdateDayTimeText();
		};
		clockFontColor.SettingChanged += delegate
		{
			InfoBlocks.UpdateDayTimeText();
		};
		clockTimeFormat24h.SettingChanged += delegate
		{
			InfoBlocks.UpdateClock();
		};
		clockTimeType.SettingChanged += delegate
		{
			InfoBlocks.UpdateClock();
		};
		clockFuzzy.SettingChanged += delegate
		{
			InfoBlocks.FuzzyWordsOnChange();
		};
		clockFormatGameAndRealTime.SettingChanged += delegate
		{
			InfoBlocks.UpdateClock();
		};
		forecastShowBackground.SettingChanged += delegate
		{
			InfoBlocks.UpdateForecastBackground();
		};
		forecastBackgroundColor.SettingChanged += delegate
		{
			InfoBlocks.UpdateForecastBackground();
		};
		forecastEnabled.SettingChanged += delegate
		{
			InfoBlocks.UpdateForecastBlock();
		};
		forecastPositionAnchor.SettingChanged += delegate
		{
			InfoBlocks.UpdateForecastBlock();
		};
		forecastPosition.SettingChanged += delegate
		{
			InfoBlocks.UpdateForecastBlock();
		};
		forecastPositionNomap.SettingChanged += delegate
		{
			InfoBlocks.UpdateForecastBlock();
		};
		forecastSize.SettingChanged += delegate
		{
			InfoBlocks.UpdateForecastBlock();
		};
		forecastFontSize.SettingChanged += delegate
		{
			InfoBlocks.UpdateForecastBlock();
		};
		forecastFontColor.SettingChanged += delegate
		{
			InfoBlocks.UpdateForecastBlock();
		};
		forecastTextPadding.SettingChanged += delegate
		{
			InfoBlocks.UpdateForecastBlock();
		};
		windsShowBackground.SettingChanged += delegate
		{
			InfoBlocks.UpdateWindsBackground();
		};
		windsBackgroundColor.SettingChanged += delegate
		{
			InfoBlocks.UpdateWindsBackground();
		};
		windsShowProgress.SettingChanged += delegate
		{
			InfoBlocks.UpdateWindsBackground();
		};
		windsProgressColor.SettingChanged += delegate
		{
			InfoBlocks.UpdateWindsBackground();
		};
		windsEnabled.SettingChanged += delegate
		{
			InfoBlocks.UpdateWindsBlock();
		};
		windsArrowColor.SettingChanged += delegate
		{
			InfoBlocks.UpdateWindsBlock();
		};
		windsMinimumAlpha.SettingChanged += delegate
		{
			WeatherForecast.UpdateNextWinds(forceRebuildList: true);
		};
		windsAlphaIntensity.SettingChanged += delegate
		{
			WeatherForecast.UpdateNextWinds(forceRebuildList: true);
		};
		windsPositionAnchor.SettingChanged += delegate
		{
			InfoBlocks.UpdateWindsBlock();
		};
		windsPosition.SettingChanged += delegate
		{
			InfoBlocks.UpdateWindsBlock();
		};
		windsPositionNomap.SettingChanged += delegate
		{
			InfoBlocks.UpdateWindsBlock();
		};
		windsSize.SettingChanged += delegate
		{
			InfoBlocks.UpdateWindsBlock(forceRebuildList: true);
		};
		windsSizeNomap.SettingChanged += delegate
		{
			InfoBlocks.UpdateWindsBlock(forceRebuildList: true);
		};
		windsCount.SettingChanged += delegate
		{
			WeatherForecast.UpdateNextWinds();
		};
		windsCountNomap.SettingChanged += delegate
		{
			WeatherForecast.UpdateNextWinds();
		};
		windsFillingDirection.SettingChanged += delegate
		{
			WeatherForecast.UpdateNextWinds(forceRebuildList: true);
		};
		windsFillingDirectionNomap.SettingChanged += delegate
		{
			WeatherForecast.UpdateNextWinds(forceRebuildList: true);
		};
		windsPositionSpacing.SettingChanged += delegate
		{
			WeatherForecast.UpdateNextWinds(forceRebuildList: true);
		};
		windsPositionSpacingNomap.SettingChanged += delegate
		{
			WeatherForecast.UpdateNextWinds(forceRebuildList: true);
		};
		ammoCountEnabled.SettingChanged += delegate
		{
			AmmoCountIcon.UpdateVisibility();
		};
		ammoCountColor.SettingChanged += delegate
		{
			AmmoCountIcon.UpdateVisibility();
		};
		ammoCountPosition.SettingChanged += delegate
		{
			AmmoCountIcon.UpdateVisibility();
		};
		ammoCountFontSize.SettingChanged += delegate
		{
			AmmoCountIcon.UpdateVisibility();
		};
		ammoCountAlignment.SettingChanged += delegate
		{
			AmmoCountIcon.UpdateVisibility();
		};
		ammoIconEnabled.SettingChanged += delegate
		{
			AmmoCountIcon.UpdateVisibility();
		};
		ammoIconPosition.SettingChanged += delegate
		{
			AmmoCountIcon.UpdateVisibility();
		};
		ammoIconSize.SettingChanged += delegate
		{
			AmmoCountIcon.UpdateVisibility();
		};
		baitIconEnabled.SettingChanged += delegate
		{
			AmmoCountIcon.UpdateVisibility();
		};
		baitCountEnabled.SettingChanged += delegate
		{
			AmmoCountIcon.UpdateVisibility();
		};
		meadIconEnabled.SettingChanged += delegate
		{
			AmmoCountIcon.UpdateVisibility();
		};
		showMulticraftButtons.SettingChanged += delegate
		{
			MultiCraft.UpdateMulticraftPanel();
		};
		multicraftButtonSounds.SettingChanged += delegate
		{
			MultiCraft.UpdateMulticraftButtonSounds();
		};
		craftingFilterEnabled.SettingChanged += delegate
		{
			CraftFilter.UpdateVisibility();
		};
		craftingSortingEnabled.SettingChanged += delegate
		{
			CraftSort.CheckPanels();
		};
		craftingCraftableFirst.SettingChanged += delegate
		{
			if ((bool)InventoryGui.instance && (bool)Player.m_localPlayer)
			{
				InventoryGui.instance.UpdateCraftingPanel();
			}
		};
		craftingNewMarkEnabled.SettingChanged += delegate
		{
			InventoryGui.instance?.UpdateCraftingPanel();
		};
		craftingNewMarkShowOnlyWithUnlocks.SettingChanged += delegate
		{
			InventoryGui.instance?.UpdateCraftingPanel();
		};
		craftingNewMarkText.SettingChanged += delegate
		{
			InventoryGui.instance?.UpdateCraftingPanel();
		};
		craftingNewMarkFontSize.SettingChanged += delegate
		{
			InventoryGui.instance?.UpdateCraftingPanel();
		};
		craftingNewMarkFontStyle.SettingChanged += delegate
		{
			InventoryGui.instance?.UpdateCraftingPanel();
		};
		durabilityFine.SettingChanged += delegate
		{
			ItemIcon.UpdateGradient();
		};
		durabilityWorn.SettingChanged += delegate
		{
			ItemIcon.UpdateGradient();
		};
		durabilityAtRisk.SettingChanged += delegate
		{
			ItemIcon.UpdateGradient();
		};
		durabilityBroken.SettingChanged += delegate
		{
			ItemIcon.UpdateGradient();
		};
		itemTooltipRecipeFontSize.SettingChanged += delegate
		{
			ItemTooltip.UpdateRecipeDescriptionFontSize();
		};
		itemQualitySymbol.SettingChanged += delegate
		{
			if (!string.IsNullOrEmpty(itemQualitySymbol.Value) && itemQualitySymbol.Value.Length > 1)
			{
				itemQualitySymbol.Value = itemQualitySymbol.Value[0].ToString();
			}
		};
		itemQualitySymbol.SettingChanged += delegate
		{
			ItemIcon.FillItemQualityCache();
		};
		itemQualityMax.SettingChanged += delegate
		{
			ItemIcon.FillItemQualityCache();
		};
		itemQualityNumericThreshold.SettingChanged += delegate
		{
			ItemIcon.FillItemQualityCache();
		};
		itemQualityRows.SettingChanged += delegate
		{
			ItemIcon.FillItemQualityCache();
		};
		itemQualityColumns.SettingChanged += delegate
		{
			ItemIcon.FillItemQualityCache();
		};
		ItemIcon.FillItemQualityCache();
		itemQualityHideLvl1.SettingChanged += delegate
		{
			AmmoCountIcon.UpdateVisibility();
		};
		inventoryOpenCloseAnimationSpeed.SettingChanged += delegate
		{
			SetInventoryAnimationSpeed();
		};
		statsCharacterArmor.SettingChanged += delegate
		{
			InventoryCharacterStats.UpdateTooltipState();
		};
		statsCharacterEffects.SettingChanged += delegate
		{
			InventoryCharacterStats.UpdateTooltipState();
		};
		hoverTextWidth.SettingChanged += delegate
		{
			RadialMenuHover.ApplyHoverTextWidth();
		};
		chestContentEnabled.SettingChanged += delegate
		{
			ChestHoverText.ResetHoverCache();
		};
		chestContentLinesToShow.SettingChanged += delegate
		{
			ChestHoverText.ResetHoverCache();
		};
		chestContentSortType.SettingChanged += delegate
		{
			ChestHoverText.ResetHoverCache();
		};
		chestContentSortDir.SettingChanged += delegate
		{
			ChestHoverText.ResetHoverCache();
		};
		chestContentEntryFormat.SettingChanged += delegate
		{
			ChestHoverText.ResetHoverCache();
		};
		chestContentItemColor.SettingChanged += delegate
		{
			ChestHoverText.ResetHoverCache();
		};
		chestContentAmountColor.SettingChanged += delegate
		{
			ChestHoverText.ResetHoverCache();
		};
		statusEffectsPositionEnabled.SettingChanged += delegate
		{
			CustomStatusEffectsList.InitializeStatusEffectTemplate();
		};
		statusEffectsPositionAnchor.SettingChanged += delegate
		{
			CustomStatusEffectsList.InitializeStatusEffectTemplate();
		};
		statusEffectsElementEnabled.SettingChanged += delegate
		{
			CustomStatusEffectsList.InitializeStatusEffectTemplate();
		};
		statusEffectsElementSize.SettingChanged += delegate
		{
			CustomStatusEffectsList.InitializeStatusEffectTemplate();
		};
		sailingIndicatorEnabled.SettingChanged += delegate
		{
			CustomStatusEffectsList.ChangeSailingIndicator();
		};
		sailingIndicatorPowerIconPosition.SettingChanged += delegate
		{
			CustomStatusEffectsList.ChangeSailingIndicator();
		};
		sailingIndicatorPowerIconScale.SettingChanged += delegate
		{
			CustomStatusEffectsList.ChangeSailingIndicator();
		};
		sailingIndicatorWindIndicatorPosition.SettingChanged += delegate
		{
			CustomStatusEffectsList.ChangeSailingIndicator();
		};
		sailingIndicatorWindIndicatorScale.SettingChanged += delegate
		{
			CustomStatusEffectsList.ChangeSailingIndicator();
		};
		statusEffectsPositionEnabledNomap.SettingChanged += delegate
		{
			CustomStatusEffectsList.InitializeStatusEffectTemplate();
		};
		statusEffectsPositionAnchorNomap.SettingChanged += delegate
		{
			CustomStatusEffectsList.InitializeStatusEffectTemplate();
		};
		statusEffectsFillingDirectionNomap.SettingChanged += delegate
		{
			CustomStatusEffectsList.InitializeStatusEffectTemplate();
		};
		statusEffectsPositionSpacingNomap.SettingChanged += delegate
		{
			CustomStatusEffectsList.InitializeStatusEffectTemplate();
		};
		statusEffectsElementEnabledNomap.SettingChanged += delegate
		{
			CustomStatusEffectsList.InitializeStatusEffectTemplate();
		};
		statusEffectsElementSizeNomap.SettingChanged += delegate
		{
			CustomStatusEffectsList.InitializeStatusEffectTemplate();
		};
		sailingIndicatorEnabledNomap.SettingChanged += delegate
		{
			CustomStatusEffectsList.ChangeSailingIndicator();
		};
		sailingIndicatorPowerIconPositionNomap.SettingChanged += delegate
		{
			CustomStatusEffectsList.ChangeSailingIndicator();
		};
		sailingIndicatorPowerIconScaleNomap.SettingChanged += delegate
		{
			CustomStatusEffectsList.ChangeSailingIndicator();
		};
		sailingIndicatorWindIndicatorPositionNomap.SettingChanged += delegate
		{
			CustomStatusEffectsList.ChangeSailingIndicator();
		};
		sailingIndicatorWindIndicatorScaleNomap.SettingChanged += delegate
		{
			CustomStatusEffectsList.ChangeSailingIndicator();
		};
		showWeightLeft.SettingChanged += delegate
		{
			InventoryPanel.UpdateStats();
		};
		showSlotsTaken.SettingChanged += delegate
		{
			InventoryPanel.UpdateStats();
		};
		weightSlotsFine.SettingChanged += delegate
		{
			InventoryPanel.UpdateGradient();
		};
		weightSlotsHalf.SettingChanged += delegate
		{
			InventoryPanel.UpdateGradient();
		};
		weightSlotsALot.SettingChanged += delegate
		{
			InventoryPanel.UpdateGradient();
		};
		weightSlotsFull.SettingChanged += delegate
		{
			InventoryPanel.UpdateGradient();
		};
		if (weightPosition.Value == new Vector2(-898f, -276.1f))
		{
			weightPosition.Value = (Vector2)weightPosition.DefaultValue;
		}
		if (slotsPosition.Value == new Vector2(-898f, -209.9f))
		{
			slotsPosition.Value = (Vector2)slotsPosition.DefaultValue;
		}
	}
}
