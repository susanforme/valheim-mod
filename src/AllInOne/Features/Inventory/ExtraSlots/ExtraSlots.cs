using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using AllInOne;
using ExtraSlots.Compatibility;
using ExtraSlots.HotBars;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace ExtraSlots;

// Adapted from shudnal’s Extra Slots 1.2.25. AllInOne owns plugin and configuration lifetime.
public sealed class ExtraSlots
{
	public enum SlotsAlignment
	{
		VerticalTopHorizontalLeft,
		VerticalTopHorizontalMiddle,
		VerticalMiddleHorizontalLeft
	}

	public const string pluginID = "shudnal.ExtraSlots";

	public const string pluginName = "Extra Slots";

	public const string pluginVersion = "1.2.25";

	internal readonly Harmony harmony = new Harmony("shudnal.ExtraSlots");

	internal static ExtraSlots instance;
	private AllInOnePlugin host;
	private ExtraSlots() { }

	internal static ConfigEntry<bool> loggingEnabled;

	internal static ConfigEntry<bool> loggingDebugEnabled;

	public static ConfigEntry<bool> fixContainerPosition;

	public static ConfigEntry<bool> hotbarPreventStackAll;

	public static ConfigEntry<bool> preventAutoPickup;

	public static ConfigEntry<int> extraRows;

	public static ConfigEntry<int> quickSlotsAmount;

	public static ConfigEntry<int> extraUtilitySlotsAmount;

	public static ConfigEntry<bool> regularEquipmentSlotsEnabled;

	public static ConfigEntry<bool> foodSlotsEnabled;

	public static ConfigEntry<bool> miscSlotsEnabled;

	public static ConfigEntry<bool> ammoSlotsEnabled;

	public static ConfigEntry<bool> backupEnabled;

	public static ConfigEntry<string> preventUniqueUtilityItemsEquip;

	public static ConfigEntry<bool> useSingleHotbarItem;

	public static ConfigEntry<bool> showExtraUtilityItems;

	public static ConfigEntry<bool> customSlotItemsCanUseRegularEquipmentSlots;

	public static ConfigEntry<bool> slotsTombstoneAutoEquipWeaponShield;

	public static ConfigEntry<bool> slotsTombstoneAutoEquipEnabled;

	public static ConfigEntry<bool> slotsTombstoneAutoEquipCarryWeightItemsEnabled;

	public static ConfigEntry<bool> slotsTombstoneAutoEquipManualTakeAll;

	public static ConfigEntry<string> slotsTombstoneAutoEquipWhiteList;

	public static ConfigEntry<string> slotsTombstoneAutoEquipBlackList;

	public static ConfigEntry<string> slotsTombstoneAutoEquipItemList;

	public static ConfigEntry<bool> keepOnDeathEquipmentSlots;

	public static ConfigEntry<bool> keepOnDeathQuickSlots;

	public static ConfigEntry<bool> keepOnDeathFoodSlots;

	public static ConfigEntry<bool> keepOnDeathAmmoSlots;

	public static ConfigEntry<bool> keepOnDeathMiscSlots;

	public static ConfigEntry<bool> keepOnDeathEquippedState;

	public static ConfigEntry<string> keepOnDeathItemList;

	public static ConfigEntry<string> keepOnDeathWhiteList;

	public static ConfigEntry<string> keepOnDeathBlackList;

	public static ConfigEntry<float> itemWeightFactorEquipmentSlots;

	public static ConfigEntry<float> itemWeightFactorQuickSlots;

	public static ConfigEntry<float> itemWeightFactorFoodSlots;

	public static ConfigEntry<float> itemWeightFactorAmmoSlots;

	public static ConfigEntry<float> itemWeightFactorMiscSlots;

	public static ConfigEntry<int> lightenedSlotsStartIndex;

	public static ConfigEntry<float> lightenedSlotsWeightFactor;

	public static ConfigEntry<bool> lightenedSlotsOnlyExtraRows;

	public static ConfigEntry<string> lightenedSlotsPlayerKey;

	public static ConfigEntry<string> lightenedSlotsItemDiscovered;

	public static ConfigEntry<bool> lightenedSlotsShowHintImage;

	public static ConfigEntry<bool> lightenedSlotsShowTooltip;

	public static ConfigEntry<string> vanillaSlotsOrder;

	public static ConfigEntry<SlotsAlignment> equipmentSlotsAlignment;

	public static ConfigEntry<Vector2> equipmentPanelOffset;

	public static ConfigEntry<bool> equipmentPanelSticky;

	public static ConfigEntry<float> equipmentPanelStickyDistance;

	public static ConfigEntry<Vector2> equipmentPanelTooltipOffset;

	public static ConfigEntry<bool> panelsDraggable;

	public static ConfigEntry<KeyboardShortcut> panelsDragKey;

	public static ConfigEntry<bool> vanillaHotbarRowsEnabled;

	public static ConfigEntry<bool> vanillaHotbarGamepadRowSwitching;

	public static ConfigEntry<HotbarRows.RowMode> vanillaHotbarRowMode;

	public static ConfigEntry<KeyboardShortcut> vanillaHotbarRowModifier;

	public static ConfigEntry<int> vanillaHotbarHoldRow;

	public static ConfigEntry<bool> vanillaHotbarScrollToSwitch;

	public static ConfigEntry<KeyboardShortcut> vanillaHotbarPreviousRow;

	public static ConfigEntry<KeyboardShortcut> vanillaHotbarNextRow;

	public static ConfigEntry<bool> queuedEquipFade;

	public static ConfigEntry<bool> quickSlotsAlwaysShowEmpty;

	public static ConfigEntry<bool> ammoSlotsAlwaysShowEmpty;

	public static ConfigEntry<bool> foodSlotsAlwaysShowEmpty;

	public static ConfigEntry<bool> quickSlotsAlignmentCenter;

	public static ConfigEntry<bool> equipmentSlotsShowTooltip;

	public static ConfigEntry<bool> equipmentSlotsPreventStackAll;

	public static ConfigEntry<bool> foodSlotsHotBarEnabled;

	public static ConfigEntry<bool> foodSlotsHotBarHidden;

	public static ConfigEntry<Vector2> foodSlotsHotBarOffset;

	public static ConfigEntry<RectTransformExtensions.ElementAnchor> foodSlotsHotBarAnchor;

	public static ConfigEntry<float> foodSlotsHotBarScale;

	public static ConfigEntry<bool> foodSlotsShowLabel;

	public static ConfigEntry<bool> foodSlotsShowHintImage;

	public static ConfigEntry<bool> foodSlotsShowTooltip;

	public static ConfigEntry<bool> foodSlotsHideStackSize;

	public static ConfigEntry<int> foodSlotsWidthInElements;

	public static ConfigEntry<bool> foodSlotsFillDirectionUp;

	public static ConfigEntry<float> foodSlotsElementSpace;

	public static ConfigEntry<string> foodSlotsTooltipNameFormat;

	public static ConfigEntry<Color> foodSlotsStackColor;

	public static ConfigEntry<bool> foodSlotsPreventStackAll;

	public static ConfigEntry<string> foodSlotsItemList;

	public static ConfigEntry<string> foodSlotsItemBlackList;

	public static ConfigEntry<KeyboardShortcut> foodSlotHotKey1;

	public static ConfigEntry<KeyboardShortcut> foodSlotHotKey2;

	public static ConfigEntry<KeyboardShortcut> foodSlotHotKey3;

	public static ConfigEntry<string> foodSlotHotKey1Text;

	public static ConfigEntry<string> foodSlotHotKey2Text;

	public static ConfigEntry<string> foodSlotHotKey3Text;

	public static ConfigEntry<bool> miscSlotsShowLabel;

	public static ConfigEntry<bool> miscSlotsShowHintImage;

	public static ConfigEntry<bool> miscSlotsShowTooltip;

	public static ConfigEntry<Color> miscSlotsStackColor;

	public static ConfigEntry<bool> miscSlotsPreventStackAll;

	public static ConfigEntry<string> miscSlotsItemList;

	public static ConfigEntry<string> miscSlotsItemBlackList;

	public static ConfigEntry<bool> ammoSlotsHotBarEnabled;

	public static ConfigEntry<bool> ammoSlotsHotBarHidden;

	public static ConfigEntry<Vector2> ammoSlotsHotBarOffset;

	public static ConfigEntry<RectTransformExtensions.ElementAnchor> ammoSlotsHotBarAnchor;

	public static ConfigEntry<float> ammoSlotsHotBarScale;

	public static ConfigEntry<bool> ammoSlotsShowLabel;

	public static ConfigEntry<bool> ammoSlotsShowHintImage;

	public static ConfigEntry<bool> ammoSlotsShowTooltip;

	public static ConfigEntry<bool> ammoSlotsHideStackSize;

	public static ConfigEntry<int> ammoSlotsWidthInElements;

	public static ConfigEntry<bool> ammoSlotsFillDirectionUp;

	public static ConfigEntry<float> ammoSlotsElementSpace;

	public static ConfigEntry<string> ammoSlotsTooltipNameFormat;

	public static ConfigEntry<Color> ammoSlotsStackColor;

	public static ConfigEntry<bool> ammoSlotsPreventStackAll;

	public static ConfigEntry<string> ammoSlotsItemList;

	public static ConfigEntry<bool> ammoSlotsAllowThrowables;

	public static ConfigEntry<string> ammoSlotsItemBlackList;

	public static ConfigEntry<KeyboardShortcut> ammoSlotHotKey1;

	public static ConfigEntry<KeyboardShortcut> ammoSlotHotKey2;

	public static ConfigEntry<KeyboardShortcut> ammoSlotHotKey3;

	public static ConfigEntry<string> ammoSlotHotKey1Text;

	public static ConfigEntry<string> ammoSlotHotKey2Text;

	public static ConfigEntry<string> ammoSlotHotKey3Text;

	public static ConfigEntry<bool> quickSlotsHotBarEnabled;

	public static ConfigEntry<bool> quickSlotsHotBarHidden;

	public static ConfigEntry<Vector2> quickSlotsHotBarOffset;

	public static ConfigEntry<RectTransformExtensions.ElementAnchor> quickSlotsHotBarAnchor;

	public static ConfigEntry<float> quickSlotsHotBarScale;

	public static ConfigEntry<bool> quickSlotsShowLabel;

	public static ConfigEntry<bool> quickSlotsShowHintImage;

	public static ConfigEntry<bool> quickSlotsShowTooltip;

	public static ConfigEntry<bool> quickSlotsHideStackSize;

	public static ConfigEntry<int> quickSlotsWidthInElements;

	public static ConfigEntry<bool> quickSlotsFillDirectionUp;

	public static ConfigEntry<float> quickSlotsElementSpace;

	public static ConfigEntry<string> quickSlotsTooltipNameFormat;

	public static ConfigEntry<Color> quickSlotsStackColor;

	public static ConfigEntry<bool> quickSlotsPreventStackAll;

	public static ConfigEntry<KeyboardShortcut> quickSlotHotKey1;

	public static ConfigEntry<KeyboardShortcut> quickSlotHotKey2;

	public static ConfigEntry<KeyboardShortcut> quickSlotHotKey3;

	public static ConfigEntry<KeyboardShortcut> quickSlotHotKey4;

	public static ConfigEntry<KeyboardShortcut> quickSlotHotKey5;

	public static ConfigEntry<KeyboardShortcut> quickSlotHotKey6;

	public static ConfigEntry<string> quickSlotHotKey1Text;

	public static ConfigEntry<string> quickSlotHotKey2Text;

	public static ConfigEntry<string> quickSlotHotKey3Text;

	public static ConfigEntry<string> quickSlotHotKey4Text;

	public static ConfigEntry<string> quickSlotHotKey5Text;

	public static ConfigEntry<string> quickSlotHotKey6Text;

	public static ConfigEntry<HorizontalAlignmentOptions> equipmentSlotLabelAlignment;

	public static ConfigEntry<TextWrappingModes> equipmentSlotLabelWrappingMode;

	public static ConfigEntry<Vector4> equipmentSlotLabelMargin;

	public static ConfigEntry<Vector2> equipmentSlotLabelFontSize;

	public static ConfigEntry<Color> equipmentSlotLabelFontColor;

	public static ConfigEntry<HorizontalAlignmentOptions> quickSlotLabelAlignment;

	public static ConfigEntry<TextWrappingModes> quickSlotLabelWrappingMode;

	public static ConfigEntry<Vector4> quickSlotLabelMargin;

	public static ConfigEntry<Vector2> quickSlotLabelFontSize;

	public static ConfigEntry<Color> quickSlotLabelFontColor;

	public static ConfigEntry<HorizontalAlignmentOptions> ammoSlotLabelAlignment;

	public static ConfigEntry<TextWrappingModes> ammoSlotLabelWrappingMode;

	public static ConfigEntry<Vector4> ammoSlotLabelMargin;

	public static ConfigEntry<Vector2> ammoSlotLabelFontSize;

	public static ConfigEntry<Color> ammoSlotLabelFontColor;

	public static ConfigEntry<bool> slotsProgressionEnabled;

	public static ConfigEntry<string> quickSlotGlobalKey1;

	public static ConfigEntry<string> quickSlotGlobalKey2;

	public static ConfigEntry<string> quickSlotGlobalKey3;

	public static ConfigEntry<string> quickSlotGlobalKey4;

	public static ConfigEntry<string> quickSlotGlobalKey5;

	public static ConfigEntry<string> quickSlotGlobalKey6;

	public static ConfigEntry<string> ammoSlotsGlobalKey;

	public static ConfigEntry<string> foodSlotsGlobalKey;

	public static ConfigEntry<string> miscSlotsGlobalKey;

	public static ConfigEntry<string> utilitySlotGlobalKey1;

	public static ConfigEntry<string> utilitySlotGlobalKey2;

	public static ConfigEntry<string> utilitySlotGlobalKey3;

	public static ConfigEntry<string> utilitySlotGlobalKey4;

	public static ConfigEntry<string> utilitySlotItemDiscovered1;

	public static ConfigEntry<string> utilitySlotItemDiscovered2;

	public static ConfigEntry<string> utilitySlotItemDiscovered3;

	public static ConfigEntry<string> utilitySlotItemDiscovered4;

	public static ConfigEntry<string> quickSlotItemDiscovered1;

	public static ConfigEntry<string> quickSlotItemDiscovered2;

	public static ConfigEntry<string> quickSlotItemDiscovered3;

	public static ConfigEntry<string> quickSlotItemDiscovered4;

	public static ConfigEntry<string> quickSlotItemDiscovered5;

	public static ConfigEntry<string> quickSlotItemDiscovered6;

	public static ConfigEntry<bool> ammoSlotsAvailableAfterDiscovery;

	public static ConfigEntry<bool> utilitySlotAvailableAfterDiscovery;

	public static ConfigEntry<bool> foodSlotsAvailableAfterDiscovery;

	public static ConfigEntry<bool> equipmentSlotsAvailableAfterDiscovery;

	public static ConfigEntry<bool> rowsProgressionEnabled;

	public static ConfigEntry<string> extraRowPlayerKeyMinus2;

	public static ConfigEntry<string> extraRowPlayerKeyMinus1;

	public static ConfigEntry<string> extraRowPlayerKeyVanilla;

	public static ConfigEntry<string> extraRowPlayerKey1;

	public static ConfigEntry<string> extraRowPlayerKey2;

	public static ConfigEntry<string> extraRowPlayerKey3;

	public static ConfigEntry<string> extraRowPlayerKey4;

	public static ConfigEntry<string> extraRowPlayerKey5;

	public static ConfigEntry<string> extraRowItemDiscoveredMinus2;

	public static ConfigEntry<string> extraRowItemDiscoveredMinus1;

	public static ConfigEntry<string> extraRowItemDiscoveredVanilla;

	public static ConfigEntry<string> extraRowItemDiscovered1;

	public static ConfigEntry<string> extraRowItemDiscovered2;

	public static ConfigEntry<string> extraRowItemDiscovered3;

	public static ConfigEntry<string> extraRowItemDiscovered4;

	public static ConfigEntry<string> extraRowItemDiscovered5;

	public static ConfigEntry<float> epicLootMagicItemUnequippedAlpha;

	public static ConfigEntry<bool> epicLootExcludeMiscItemsFromSacrifice;

	public static ConfigEntry<bool> bbhArrowsFindingAndCounting;

	public static ConfigEntry<bool> recycle_N_ReclaimExcludeExtraSlots;

	public static ConfigEntry<KeyCode> rebindConnectPanel;

	public static ConfigEntry<string> reducedInventoryPanel1;

	public static ConfigEntry<string> reducedInventoryPanel2;

	public static ConfigEntry<string> reducedInventoryPanel3;

	public static ConfigEntry<string> reducedInventoryPanelVisibility1;

	public static ConfigEntry<string> reducedInventoryPanelVisibility2;

	public static ConfigEntry<string> reducedInventoryPanelVisibility3;

	public static string configDirectory;

	private IEnumerator slotsUpdater;

	private static readonly WaitForEndOfFrame waitForFrame = new WaitForEndOfFrame();

	public static bool HasServerCharactersActive => !ZNet.IsSinglePlayer && Chainloader.PluginInfos.ContainsKey("org.bepinex.plugins.servercharacters");

	public static bool IsDedicated => AllInOne.Settings.Dedicated;

	internal static void Initialize(AllInOnePlugin host)
	{
		instance = new ExtraSlots { host = host };
		instance.ConfigInit();
		CompatibilityHelper.BindSettings();
		PathOfValheimanCompat.BindSettings();
		if (!IsDedicated)
		{
			SlotEditors.Register();
			configDirectory = Path.Combine(Paths.ConfigPath, pluginID);
			instance.LoadIcons();
		}
		Slots.InitializeSlots();
		if (!IsDedicated)
		{
			EquipmentPanel.ReorderVanillaSlots();
			CompatibilityHelper.CheckForCompatibility();
		}

		foreach (var type in AccessTools.GetTypesFromAssembly(typeof(ExtraSlots).Assembly))
		{
			if (type.Namespace is not ("ExtraSlots" or "ExtraSlots.Compatibility" or "ExtraSlots.HotBars" or "ExtraSlots.Radial")) continue;
			if (!type.IsDefined(typeof(HarmonyPatch), false)) continue;
			// Players own character inventories. A dedicated server may own unattended graves.
			if (IsDedicated && !TombStoneInteraction.ServerPatch(type)) continue;
			instance.harmony.CreateClassProcessor(type).Patch();
		}
	}

	internal static void Tick()
	{
		if (!SlotSession.ApplyPending()) return;
		if (InventoryGui.instance && !IsAwaitingForSlotsUpdate() && ItemsSlotsValidation.HasPendingValidation)
			ItemsSlotsValidation.Validate();
	}

	internal static void Shutdown()
	{
		if (instance == null) return;
		if (!IsDedicated)
		{
			CancelPendingUpdate();
			BBHCompat.Restore();
			CompatibilityHelper.RestoreOverrides();
			PathOfValheimanCompat.Shutdown();
			EpicLootCompat.UnregisterCompatibility();
		}
		instance.harmony.UnpatchSelf();
		instance = null;
	}

	public void ConfigInit()
	{
		loggingEnabled = AllInOne.Settings.Module("ExtraSlots - General", "Logging enabled", false, Loc.T("ExtraSlots.Extra_slots_General"), Loc.T("ExtraSlots.Logging_enabled"), Loc.T("config.LittleUISettings.Logging_enabled.help"), local: true);
		loggingDebugEnabled = AllInOne.Settings.Module("ExtraSlots - General", "Logging debug enabled", false, Loc.T("ExtraSlots.Extra_slots_General"), Loc.T("ExtraSlots.Logging_debug_enabled"), Loc.T("config.ExtraSlots.Logging_debug_enabled.help"), local: true);
		fixContainerPosition = AllInOne.Settings.Module("ExtraSlots - General", "Fix container position for extra rows", true, Loc.T("ExtraSlots.Extra_slots_General"), Loc.T("ExtraSlots.Fix_container_position_for_extra_rows"), Loc.T("config.ExtraSlots.Fix_container_position_for_extra_rows.help"), local: true);
		hotbarPreventStackAll = AllInOne.Settings.Module("ExtraSlots - General", "Prevent Stack All of hotbar items", true, Loc.T("ExtraSlots.Extra_slots_General"), Loc.T("ExtraSlots.Prevent_Stack_All_of_hotbar_items"), Loc.T("config.ExtraSlots.Prevent_Stack_All_of_hotbar_items.help"));
		preventAutoPickup = AllInOne.Settings.Module("ExtraSlots - General", "Prevent items auto pickup in extra slots", false, Loc.T("ExtraSlots.Extra_slots_General"), Loc.T("ExtraSlots.Prevent_items_auto_pickup_in_extra_slots"), Loc.T("config.ExtraSlots.Prevent_items_auto_pickup_in_extra_slots.help"));
		quickSlotsAmount = AllInOne.Settings.Module("ExtraSlots - Extra slots", "Amount of quick slots", 3, Loc.T("ExtraSlots.Extra_slots"), Loc.T("ExtraSlots.Amount_of_quick_slots"), Loc.T("config.ExtraSlots.Amount_of_quick_slots.help"), range: new AcceptableValueRange<int>(0, 6));
		extraUtilitySlotsAmount = AllInOne.Settings.Module("ExtraSlots - Extra slots", "Amount of extra utility slots", 2, Loc.T("ExtraSlots.Extra_slots"), Loc.T("ExtraSlots.Amount_of_extra_utility_slots"), Loc.T("config.ExtraSlots.Amount_of_extra_utility_slots.help"), range: new AcceptableValueRange<int>(0, 4));
		extraRows = AllInOne.Settings.Module("ExtraSlots - Extra slots", "Amount of extra inventory rows", 0, Loc.T("ExtraSlots.Extra_slots"), Loc.T("ExtraSlots.Amount_of_extra_inventory_rows"), Loc.T("config.ExtraSlots.Amount_of_extra_inventory_rows.help"), range: new AcceptableValueRange<int>(-3, 5));
		ammoSlotsEnabled = AllInOne.Settings.Module("ExtraSlots - Extra slots", "Enable ammo slots", true, Loc.T("ExtraSlots.Extra_slots"), Loc.T("ExtraSlots.Enable_ammo_slots"), Loc.T("config.ExtraSlots.Enable_ammo_slots.help"));
		foodSlotsEnabled = AllInOne.Settings.Module("ExtraSlots - Extra slots", "Enable food slots", true, Loc.T("ExtraSlots.Extra_slots"), Loc.T("ExtraSlots.Enable_food_slots"), Loc.T("config.ExtraSlots.Enable_food_slots.help"));
		miscSlotsEnabled = AllInOne.Settings.Module("ExtraSlots - Extra slots", "Enable misc slots", true, Loc.T("ExtraSlots.Extra_slots"), Loc.T("ExtraSlots.Enable_misc_slots"), Loc.T("config.ExtraSlots.Enable_misc_slots.help"));
		backupEnabled = AllInOne.Settings.Module("ExtraSlots - Extra slots", "Slots backup enabled", true, Loc.T("ExtraSlots.Extra_slots"), Loc.T("ExtraSlots.Slots_backup_enabled"), Loc.T("config.ExtraSlots.Slots_backup_enabled.help"));
		slotsProgressionEnabled = AllInOne.Settings.Module("ExtraSlots - Extra slots", "Slots progression enabled", false, Loc.T("ExtraSlots.Extra_slots"), Loc.T("ExtraSlots.Slots_progression_enabled"), Loc.T("config.ExtraSlots.Slots_progression_enabled.help"));
		rowsProgressionEnabled = AllInOne.Settings.Module("ExtraSlots - Extra slots", "Inventory rows progression enabled", false, Loc.T("ExtraSlots.Extra_slots"), Loc.T("ExtraSlots.Inventory_rows_progression_enabled"), Loc.T("config.ExtraSlots.Inventory_rows_progression_enabled.help"));
		preventUniqueUtilityItemsEquip = AllInOne.Settings.Module("ExtraSlots - Extra slots", "Unique utility items", "BeltStrength:BeltYmir_TW:InfusedBeltStrength", Loc.T("ExtraSlots.Extra_slots"), Loc.T("ExtraSlots.Unique_utility_items"), Loc.T("config.ExtraSlots.Unique_utility_items.help"));
		useSingleHotbarItem = AllInOne.Settings.Module("ExtraSlots - Extra slots", "Use single hotbar item", true, Loc.T("ExtraSlots.Extra_slots"), Loc.T("ExtraSlots.Use_single_hotbar_item"), Loc.T("config.ExtraSlots.Use_single_hotbar_item.help"));
		showExtraUtilityItems = AllInOne.Settings.Module("ExtraSlots - Extra slots", "Show extra utility items", true, Loc.T("ExtraSlots.Extra_slots"), Loc.T("ExtraSlots.Show_extra_utility_items"), Loc.T("config.ExtraSlots.Show_extra_utility_items.help"));
		regularEquipmentSlotsEnabled = AllInOne.Settings.Module("ExtraSlots - Extra slots", "Enable regular equipment slots", true, Loc.T("ExtraSlots.Extra_slots"), Loc.T("ExtraSlots.Enable_regular_equipment_slots"), Loc.T("config.ExtraSlots.Enable_regular_equipment_slots.help"));
		customSlotItemsCanUseRegularEquipmentSlots = AllInOne.Settings.Module("ExtraSlots - Extra slots", "Custom slot items can use regular equipment slots", false, Loc.T("ExtraSlots.Extra_slots"), Loc.T("ExtraSlots.Custom_slot_items_can_use_regular_equipment"), Loc.T("config.ExtraSlots.Custom_slot_items_can_use_regular_equipment_slots.help"));
		slotsTombstoneAutoEquipEnabled = AllInOne.Settings.Module("ExtraSlots - Extra slots - Auto equip on tombstone pickup", "Equip all equipment slots", false, Loc.T("ExtraSlots.Extra_slots_Auto_equip_on_tombstone_pickup"), Loc.T("ExtraSlots.Equip_all_equipment_slots"), Loc.T("config.ExtraSlots.Equip_all_equipment_slots.help"));
		slotsTombstoneAutoEquipCarryWeightItemsEnabled = AllInOne.Settings.Module("ExtraSlots - Extra slots - Auto equip on tombstone pickup", "Equip items increasing carry weight", true, Loc.T("ExtraSlots.Extra_slots_Auto_equip_on_tombstone_pickup"), Loc.T("ExtraSlots.Equip_items_increasing_carry_weight"), Loc.T("config.ExtraSlots.Equip_items_increasing_carry_weight.help"));
		slotsTombstoneAutoEquipManualTakeAll = AllInOne.Settings.Module("ExtraSlots - Extra slots - Auto equip on tombstone pickup", "Apply after manual Take All", false, Loc.T("ExtraSlots.Extra_slots_Auto_equip_on_tombstone_pickup"), Loc.T("ExtraSlots.Apply_after_manual_Take_All"), Loc.T("config.ExtraSlots.Apply_after_manual_Take_All.help"));
		slotsTombstoneAutoEquipWeaponShield = AllInOne.Settings.Module("ExtraSlots - Extra slots - Auto equip on tombstone pickup", "Equip previous weapon and shield", false, Loc.T("ExtraSlots.Extra_slots_Auto_equip_on_tombstone_pickup"), Loc.T("ExtraSlots.Equip_previous_weapon_and_shield"), Loc.T("config.ExtraSlots.Equip_previous_weapon_and_shield.help"));
		slotsTombstoneAutoEquipWhiteList = AllInOne.Settings.Module("ExtraSlots - Extra slots - Auto equip on tombstone pickup", "Items white list", "", Loc.T("ExtraSlots.Extra_slots_Auto_equip_on_tombstone_pickup"), Loc.T("ExtraSlots.Items_white_list"), Loc.T("config.ExtraSlots.Items_white_list.help"));
		slotsTombstoneAutoEquipBlackList = AllInOne.Settings.Module("ExtraSlots - Extra slots - Auto equip on tombstone pickup", "Items black list", "", Loc.T("ExtraSlots.Extra_slots_Auto_equip_on_tombstone_pickup"), Loc.T("ExtraSlots.Items_black_list"), Loc.T("config.ExtraSlots.Items_black_list.help"));
		slotsTombstoneAutoEquipItemList = AllInOne.Settings.Module("ExtraSlots - Extra slots - Auto equip on tombstone pickup", "Items list to always equip", "", Loc.T("ExtraSlots.Extra_slots_Auto_equip_on_tombstone_pickup"), Loc.T("ExtraSlots.Items_list_to_always_equip"), Loc.T("config.ExtraSlots.Items_list_to_always_equip.help"));
		keepOnDeathEquipmentSlots = AllInOne.Settings.Module("ExtraSlots - Extra slots - Death tweaks", "Keep items at equipment slots", false, Loc.T("ExtraSlots.Extra_slots_Death_tweaks"), Loc.T("ExtraSlots.Keep_items_at_equipment_slots"), Loc.T("config.ExtraSlots.Keep_items_at_equipment_slots.help"));
		keepOnDeathQuickSlots = AllInOne.Settings.Module("ExtraSlots - Extra slots - Death tweaks", "Keep items at quick slots", false, Loc.T("ExtraSlots.Extra_slots_Death_tweaks"), Loc.T("ExtraSlots.Keep_items_at_quick_slots"), Loc.T("config.ExtraSlots.Keep_items_at_quick_slots.help"));
		keepOnDeathFoodSlots = AllInOne.Settings.Module("ExtraSlots - Extra slots - Death tweaks", "Keep items at food slots", false, Loc.T("ExtraSlots.Extra_slots_Death_tweaks"), Loc.T("ExtraSlots.Keep_items_at_food_slots"), Loc.T("config.ExtraSlots.Keep_items_at_food_slots.help"));
		keepOnDeathAmmoSlots = AllInOne.Settings.Module("ExtraSlots - Extra slots - Death tweaks", "Keep items at ammo slots", false, Loc.T("ExtraSlots.Extra_slots_Death_tweaks"), Loc.T("ExtraSlots.Keep_items_at_ammo_slots"), Loc.T("config.ExtraSlots.Keep_items_at_ammo_slots.help"));
		keepOnDeathMiscSlots = AllInOne.Settings.Module("ExtraSlots - Extra slots - Death tweaks", "Keep items at misc slots", false, Loc.T("ExtraSlots.Extra_slots_Death_tweaks"), Loc.T("ExtraSlots.Keep_items_at_misc_slots"), Loc.T("config.ExtraSlots.Keep_items_at_misc_slots.help"));
		keepOnDeathEquippedState = AllInOne.Settings.Module("ExtraSlots - Extra slots - Death tweaks", "Keep equipped state", false, Loc.T("ExtraSlots.Extra_slots_Death_tweaks"), Loc.T("ExtraSlots.Keep_equipped_state"), Loc.T("config.ExtraSlots.Keep_equipped_state.help"));
		keepOnDeathItemList = AllInOne.Settings.Module("ExtraSlots - Extra slots - Death tweaks", "Keep items fixed list", "", Loc.T("ExtraSlots.Extra_slots_Death_tweaks"), Loc.T("ExtraSlots.Keep_items_fixed_list"), Loc.T("config.ExtraSlots.Keep_items_fixed_list.help"));
		keepOnDeathWhiteList = AllInOne.Settings.Module("ExtraSlots - Extra slots - Death tweaks", "Keep items white list", "", Loc.T("ExtraSlots.Extra_slots_Death_tweaks"), Loc.T("ExtraSlots.Keep_items_white_list"), Loc.T("config.ExtraSlots.Keep_items_white_list.help"));
		keepOnDeathBlackList = AllInOne.Settings.Module("ExtraSlots - Extra slots - Death tweaks", "Keep items black list", "", Loc.T("ExtraSlots.Extra_slots_Death_tweaks"), Loc.T("ExtraSlots.Keep_items_black_list"), Loc.T("config.ExtraSlots.Keep_items_black_list.help"));
		itemWeightFactorEquipmentSlots = AllInOne.Settings.Module("ExtraSlots - Extra slots - Item weight factor", "Equipment slots", 1f, Loc.T("ExtraSlots.Extra_slots_Item_weight_factor"), Loc.T("ExtraSlots.Equipment_slots"), Loc.T("config.ExtraSlots.Equipment_slots.help"), range: new AcceptableValueRange<float>(0f, 1f));
		itemWeightFactorQuickSlots = AllInOne.Settings.Module("ExtraSlots - Extra slots - Item weight factor", "Quick slots", 1f, Loc.T("ExtraSlots.Extra_slots_Item_weight_factor"), Loc.T("ExtraSlots.Quick_slots"), Loc.T("config.ExtraSlots.Quick_slots.help"), range: new AcceptableValueRange<float>(0f, 1f));
		itemWeightFactorFoodSlots = AllInOne.Settings.Module("ExtraSlots - Extra slots - Item weight factor", "Food slots", 1f, Loc.T("ExtraSlots.Extra_slots_Item_weight_factor"), Loc.T("ExtraSlots.Food_slots"), Loc.T("config.ExtraSlots.Food_slots.help"), range: new AcceptableValueRange<float>(0f, 1f));
		itemWeightFactorAmmoSlots = AllInOne.Settings.Module("ExtraSlots - Extra slots - Item weight factor", "Ammo slots", 1f, Loc.T("ExtraSlots.Extra_slots_Item_weight_factor"), Loc.T("ExtraSlots.Ammo_slots"), Loc.T("config.ExtraSlots.Ammo_slots.help"), range: new AcceptableValueRange<float>(0f, 1f));
		itemWeightFactorMiscSlots = AllInOne.Settings.Module("ExtraSlots - Extra slots - Item weight factor", "Misc slots", 1f, Loc.T("ExtraSlots.Extra_slots_Item_weight_factor"), Loc.T("ExtraSlots.Misc_slots"), Loc.T("config.ExtraSlots.Misc_slots.help"), range: new AcceptableValueRange<float>(0f, 1f));
		lightenedSlotsStartIndex = AllInOne.Settings.Module("ExtraSlots - Extra slots - Lightened slots", "First row index", -2, Loc.T("ExtraSlots.Extra_slots_Lightened_slots"), Loc.T("ExtraSlots.First_row_index"), Loc.T("config.ExtraSlots.First_row_index.help"), range: new AcceptableValueRange<int>(-9, 9));
		lightenedSlotsWeightFactor = AllInOne.Settings.Module("ExtraSlots - Extra slots - Lightened slots", "Weight factor. Item weight will be multiplied by this value.", 0.5f, Loc.T("ExtraSlots.Extra_slots_Lightened_slots"), Loc.T("ExtraSlots.Weight_factor_Item_weight_will_be_multiplied"), Loc.T("config.ExtraSlots.Weight_factor_Item_weight_will_be_multiplied_by_this_value.help"), range: new AcceptableValueRange<float>(0f, 1f));
		lightenedSlotsOnlyExtraRows = AllInOne.Settings.Module("ExtraSlots - Extra slots - Lightened slots", "Only extra rows", false, Loc.T("ExtraSlots.Extra_slots_Lightened_slots"), Loc.T("ExtraSlots.Only_extra_rows"), Loc.T("config.ExtraSlots.Only_extra_rows.help"));
		lightenedSlotsPlayerKey = AllInOne.Settings.Module("ExtraSlots - Extra slots - Lightened slots", "Progression - Player key", "GP_Yagluth", Loc.T("ExtraSlots.Extra_slots_Lightened_slots"), Loc.T("ExtraSlots.Progression_Player_key"), Loc.T("config.ExtraSlots.Progression_Player_key.help"));
		lightenedSlotsItemDiscovered = AllInOne.Settings.Module("ExtraSlots - Extra slots - Lightened slots", "Progression - Item", "YagluthDrop", Loc.T("ExtraSlots.Extra_slots_Lightened_slots"), Loc.T("ExtraSlots.Progression_Item"), Loc.T("config.ExtraSlots.Progression_Item.help"));
		lightenedSlotsShowHintImage = AllInOne.Settings.Module("ExtraSlots - Extra slots - Lightened slots", "Show hint image", true, Loc.T("ExtraSlots.Extra_slots_Lightened_slots"), Loc.T("ExtraSlots.Show_hint_image"), Loc.T("config.ExtraSlots.Show_hint_image.help"), local: true);
		lightenedSlotsShowTooltip = AllInOne.Settings.Module("ExtraSlots - Extra slots - Lightened slots", "Show help tooltip", true, Loc.T("ExtraSlots.Extra_slots_Lightened_slots"), Loc.T("ExtraSlots.Show_help_tooltip"), Loc.T("config.ExtraSlots.Show_help_tooltip.help"), local: true);
		quickSlotHotKey1 = AllInOne.Settings.Module("ExtraSlots - Hotkeys", "Quickslot 1", new KeyboardShortcut(KeyCode.Z, KeyCode.LeftAlt), Loc.T("ExtraSlots.Extra_slots_Shortcuts"), Loc.T("ExtraSlots.Quickslot_1"), Loc.T("config.ExtraSlots.Quickslot_1.help"), local: true);
		quickSlotHotKey2 = AllInOne.Settings.Module("ExtraSlots - Hotkeys", "Quickslot 2", new KeyboardShortcut(KeyCode.X, KeyCode.LeftAlt), Loc.T("ExtraSlots.Extra_slots_Shortcuts"), Loc.T("ExtraSlots.Quickslot_2"), Loc.T("config.ExtraSlots.Quickslot_1.help"), local: true);
		quickSlotHotKey3 = AllInOne.Settings.Module("ExtraSlots - Hotkeys", "Quickslot 3", new KeyboardShortcut(KeyCode.C, KeyCode.LeftAlt), Loc.T("ExtraSlots.Extra_slots_Shortcuts"), Loc.T("ExtraSlots.Quickslot_3"), Loc.T("config.ExtraSlots.Quickslot_1.help"), local: true);
		quickSlotHotKey4 = AllInOne.Settings.Module("ExtraSlots - Hotkeys", "Quickslot 4", new KeyboardShortcut(KeyCode.V, KeyCode.LeftAlt), Loc.T("ExtraSlots.Extra_slots_Shortcuts"), Loc.T("ExtraSlots.Quickslot_4"), Loc.T("config.ExtraSlots.Quickslot_1.help"), local: true);
		quickSlotHotKey5 = AllInOne.Settings.Module("ExtraSlots - Hotkeys", "Quickslot 5", new KeyboardShortcut(KeyCode.Q, KeyCode.LeftAlt), Loc.T("ExtraSlots.Extra_slots_Shortcuts"), Loc.T("ExtraSlots.Quickslot_5"), Loc.T("config.ExtraSlots.Quickslot_1.help"), local: true);
		quickSlotHotKey6 = AllInOne.Settings.Module("ExtraSlots - Hotkeys", "Quickslot 6", new KeyboardShortcut(KeyCode.R, KeyCode.LeftAlt), Loc.T("ExtraSlots.Extra_slots_Shortcuts"), Loc.T("ExtraSlots.Quickslot_6"), Loc.T("config.ExtraSlots.Quickslot_1.help"), local: true);
		quickSlotHotKey1Text = AllInOne.Settings.Module("ExtraSlots - Hotkeys", "Quickslot 1 Text", "Alt + Z", Loc.T("ExtraSlots.Extra_slots_Shortcuts"), Loc.T("ExtraSlots.Quickslot_1_Text"), Loc.T("config.ExtraSlots.Quickslot_1_Text.help"), local: true);
		quickSlotHotKey2Text = AllInOne.Settings.Module("ExtraSlots - Hotkeys", "Quickslot 2 Text", "Alt + X", Loc.T("ExtraSlots.Extra_slots_Shortcuts"), Loc.T("ExtraSlots.Quickslot_2_Text"), Loc.T("config.ExtraSlots.Quickslot_2_Text.help"), local: true);
		quickSlotHotKey3Text = AllInOne.Settings.Module("ExtraSlots - Hotkeys", "Quickslot 3 Text", "Alt + C", Loc.T("ExtraSlots.Extra_slots_Shortcuts"), Loc.T("ExtraSlots.Quickslot_3_Text"), Loc.T("config.ExtraSlots.Quickslot_3_Text.help"), local: true);
		quickSlotHotKey4Text = AllInOne.Settings.Module("ExtraSlots - Hotkeys", "Quickslot 4 Text", "Alt + V", Loc.T("ExtraSlots.Extra_slots_Shortcuts"), Loc.T("ExtraSlots.Quickslot_4_Text"), Loc.T("config.ExtraSlots.Quickslot_4_Text.help"), local: true);
		quickSlotHotKey5Text = AllInOne.Settings.Module("ExtraSlots - Hotkeys", "Quickslot 5 Text", "Alt + Q", Loc.T("ExtraSlots.Extra_slots_Shortcuts"), Loc.T("ExtraSlots.Quickslot_5_Text"), Loc.T("config.ExtraSlots.Quickslot_5_Text.help"), local: true);
		quickSlotHotKey6Text = AllInOne.Settings.Module("ExtraSlots - Hotkeys", "Quickslot 6 Text", "Alt + R", Loc.T("ExtraSlots.Extra_slots_Shortcuts"), Loc.T("ExtraSlots.Quickslot_6_Text"), Loc.T("config.ExtraSlots.Quickslot_6_Text.help"), local: true);
		ammoSlotHotKey1 = AllInOne.Settings.Module("ExtraSlots - Hotkeys", "Ammo 1", new KeyboardShortcut(KeyCode.Alpha1, KeyCode.LeftAlt), Loc.T("ExtraSlots.Extra_slots_Shortcuts"), Loc.T("ExtraSlots.Ammo_1"), Loc.T("config.ExtraSlots.Quickslot_1.help"), local: true);
		ammoSlotHotKey2 = AllInOne.Settings.Module("ExtraSlots - Hotkeys", "Ammo 2", new KeyboardShortcut(KeyCode.Alpha2, KeyCode.LeftAlt), Loc.T("ExtraSlots.Extra_slots_Shortcuts"), Loc.T("ExtraSlots.Ammo_2"), Loc.T("config.ExtraSlots.Quickslot_1.help"), local: true);
		ammoSlotHotKey3 = AllInOne.Settings.Module("ExtraSlots - Hotkeys", "Ammo 3", new KeyboardShortcut(KeyCode.Alpha3, KeyCode.LeftAlt), Loc.T("ExtraSlots.Extra_slots_Shortcuts"), Loc.T("ExtraSlots.Ammo_3"), Loc.T("config.ExtraSlots.Quickslot_1.help"), local: true);
		ammoSlotHotKey1Text = AllInOne.Settings.Module("ExtraSlots - Hotkeys", "Ammo 1 Text", "Alt + 1", Loc.T("ExtraSlots.Extra_slots_Shortcuts"), Loc.T("ExtraSlots.Ammo_1_Text"), Loc.T("config.ExtraSlots.Quickslot_1_Text.help"), local: true);
		ammoSlotHotKey2Text = AllInOne.Settings.Module("ExtraSlots - Hotkeys", "Ammo 2 Text", "Alt + 2", Loc.T("ExtraSlots.Extra_slots_Shortcuts"), Loc.T("ExtraSlots.Ammo_2_Text"), Loc.T("config.ExtraSlots.Quickslot_2_Text.help"), local: true);
		ammoSlotHotKey3Text = AllInOne.Settings.Module("ExtraSlots - Hotkeys", "Ammo 3 Text", "Alt + 3", Loc.T("ExtraSlots.Extra_slots_Shortcuts"), Loc.T("ExtraSlots.Ammo_3_Text"), Loc.T("config.ExtraSlots.Quickslot_3_Text.help"), local: true);
		foodSlotHotKey1 = AllInOne.Settings.Module("ExtraSlots - Hotkeys", "Food 1", new KeyboardShortcut(KeyCode.Q, KeyCode.LeftAlt), Loc.T("ExtraSlots.Extra_slots_Shortcuts"), Loc.T("ExtraSlots.Food_1"), Loc.T("config.ExtraSlots.Quickslot_1.help"), local: true);
		foodSlotHotKey2 = AllInOne.Settings.Module("ExtraSlots - Hotkeys", "Food 2", new KeyboardShortcut(KeyCode.E, KeyCode.LeftAlt), Loc.T("ExtraSlots.Extra_slots_Shortcuts"), Loc.T("ExtraSlots.Food_2"), Loc.T("config.ExtraSlots.Quickslot_1.help"), local: true);
		foodSlotHotKey3 = AllInOne.Settings.Module("ExtraSlots - Hotkeys", "Food 3", new KeyboardShortcut(KeyCode.R, KeyCode.LeftAlt), Loc.T("ExtraSlots.Extra_slots_Shortcuts"), Loc.T("ExtraSlots.Food_3"), Loc.T("config.ExtraSlots.Quickslot_1.help"), local: true);
		foodSlotHotKey1Text = AllInOne.Settings.Module("ExtraSlots - Hotkeys", "Food 1 Text", "Alt + Q", Loc.T("ExtraSlots.Extra_slots_Shortcuts"), Loc.T("ExtraSlots.Food_1_Text"), Loc.T("config.ExtraSlots.Quickslot_1_Text.help"), local: true);
		foodSlotHotKey2Text = AllInOne.Settings.Module("ExtraSlots - Hotkeys", "Food 2 Text", "Alt + E", Loc.T("ExtraSlots.Extra_slots_Shortcuts"), Loc.T("ExtraSlots.Food_2_Text"), Loc.T("config.ExtraSlots.Quickslot_2_Text.help"), local: true);
		foodSlotHotKey3Text = AllInOne.Settings.Module("ExtraSlots - Hotkeys", "Food 3 Text", "Alt + R", Loc.T("ExtraSlots.Extra_slots_Shortcuts"), Loc.T("ExtraSlots.Food_3_Text"), Loc.T("config.ExtraSlots.Quickslot_3_Text.help"), local: true);
		vanillaHotbarRowsEnabled = AllInOne.Settings.Module("ExtraSlots - Panels - Vanilla hotbar", "Switch inventory rows", false, Loc.T("ExtraSlots.Extra_slots_Standard_hotbar"), Loc.T("ExtraSlots.Switch_inventory_rows"), Loc.T("config.ExtraSlots.Switch_inventory_rows.help"));
		vanillaHotbarGamepadRowSwitching = AllInOne.Settings.Module("ExtraSlots - Panels - Vanilla hotbar", "Switch inventory rows with gamepad", false, Loc.T("ExtraSlots.Extra_slots_Standard_hotbar"), Loc.T("ExtraSlots.Switch_inventory_rows_with_gamepad"), Loc.T("config.ExtraSlots.Switch_inventory_rows_with_gamepad.help"));
		vanillaHotbarRowMode = AllInOne.Settings.Module("ExtraSlots - Panels - Vanilla hotbar", "Switch mode", HotbarRows.RowMode.Hold, Loc.T("ExtraSlots.Extra_slots_Standard_hotbar"), Loc.T("ExtraSlots.Switch_mode"), Loc.T("config.ExtraSlots.Switch_mode.help"), local: true);
		vanillaHotbarRowModifier = AllInOne.Settings.Module("ExtraSlots - Panels - Vanilla hotbar", "Modifier shortcut", new KeyboardShortcut(KeyCode.LeftAlt), Loc.T("ExtraSlots.Extra_slots_Standard_hotbar"), Loc.T("ExtraSlots.Alt_Modifier"), Loc.T("config.ExtraSlots.Modifier_shortcut.help"), local: true);
		vanillaHotbarHoldRow = AllInOne.Settings.Module("ExtraSlots - Panels - Vanilla hotbar", "Hold mode row", 2, Loc.T("ExtraSlots.Extra_slots_Standard_hotbar"), Loc.T("ExtraSlots.Hold_mode_row"), Loc.T("config.ExtraSlots.Hold_mode_row.help"), local: true);
		vanillaHotbarScrollToSwitch = AllInOne.Settings.Module("ExtraSlots - Panels - Vanilla hotbar", "Switch rows with mouse wheel", true, Loc.T("ExtraSlots.Extra_slots_Standard_hotbar"), Loc.T("ExtraSlots.Switch_rows_with_mouse_wheel"), Loc.T("config.ExtraSlots.Switch_rows_with_mouse_wheel.help"), local: true);
		vanillaHotbarPreviousRow = AllInOne.Settings.Module("ExtraSlots - Panels - Vanilla hotbar", "Previous row shortcut", new KeyboardShortcut(KeyCode.PageUp), Loc.T("ExtraSlots.Extra_slots_Standard_hotbar"), Loc.T("ExtraSlots.Previous_row_shortcut"), Loc.T("config.ExtraSlots.Previous_row_shortcut.help"), local: true);
		vanillaHotbarNextRow = AllInOne.Settings.Module("ExtraSlots - Panels - Vanilla hotbar", "Next row shortcut", new KeyboardShortcut(KeyCode.PageDown), Loc.T("ExtraSlots.Extra_slots_Standard_hotbar"), Loc.T("ExtraSlots.Next_row_shortcut"), Loc.T("config.ExtraSlots.Next_row_shortcut.help"), local: true);
		vanillaSlotsOrder = AllInOne.Settings.Module("ExtraSlots - Panels - Equipment slots", "Regular equipment slots order", Slots.VanillaOrder, Loc.T("ExtraSlots.Extra_slots_Equipment"), Loc.T("ExtraSlots.Regular_equipment_slots_order"), Loc.T("config.ExtraSlots.Regular_equipment_slots_order.help"));
		equipmentSlotsAlignment = AllInOne.Settings.Module("ExtraSlots - Panels - Equipment slots", "Equipment slots alignment", SlotsAlignment.VerticalTopHorizontalLeft, Loc.T("ExtraSlots.Extra_slots_Equipment"), Loc.T("ExtraSlots.Equipment_slots_alignment"), Loc.T("ExtraSlots.Equipment_slots_alignment"), local: true);
		equipmentPanelOffset = AllInOne.Settings.Module("ExtraSlots - Panels - Equipment slots", "Offset", Vector2.zero, Loc.T("ExtraSlots.Extra_slots_Equipment"), Loc.T("ExtraSlots.Offset"), Loc.T("config.ExtraSlots.Offset.help"), local: true);
		equipmentPanelSticky = AllInOne.Settings.Module("ExtraSlots - Panels - Equipment slots", "Sticky", true, Loc.T("ExtraSlots.Extra_slots_Equipment"), Loc.T("ExtraSlots.Sticky"), Loc.T("config.ExtraSlots.Sticky.help"), local: true);
		equipmentPanelStickyDistance = AllInOne.Settings.Module("ExtraSlots - Panels - Equipment slots", "Sticky distance", 20f, Loc.T("ExtraSlots.Extra_slots_Equipment"), Loc.T("ExtraSlots.Sticky_distance"), Loc.T("config.ExtraSlots.Sticky_distance.help"), local: true, range: new AcceptableValueRange<float>(0f, 100f));
		quickSlotsAlignmentCenter = AllInOne.Settings.Module("ExtraSlots - Panels - Equipment slots", "Quick slots alignment middle", false, Loc.T("ExtraSlots.Extra_slots_Equipment"), Loc.T("ExtraSlots.Quick_slots_alignment_middle"), Loc.T("config.ExtraSlots.Quick_slots_alignment_middle.help"), local: true);
		equipmentSlotsShowTooltip = AllInOne.Settings.Module("ExtraSlots - Panels - Equipment slots", "Show help tooltip", true, Loc.T("ExtraSlots.Extra_slots_Equipment"), Loc.T("ExtraSlots.Show_help_tooltip"), Loc.T("config.ExtraSlots.Show_help_tooltip.help"), local: true);
		equipmentPanelTooltipOffset = AllInOne.Settings.Module("ExtraSlots - Panels - Equipment slots", "Gamepad Tooltip Offset", Vector2.zero, Loc.T("ExtraSlots.Extra_slots_Equipment"), Loc.T("ExtraSlots.Gamepad_Tooltip_Offset"), Loc.T("config.ExtraSlots.Gamepad_Tooltip_Offset.help"), local: true);
		equipmentSlotsPreventStackAll = AllInOne.Settings.Module("ExtraSlots - Panels - Equipment slots", "Prevent Stack All", true, Loc.T("ExtraSlots.Extra_slots_Equipment"), Loc.T("ExtraSlots.Prevent_Stack_All"), Loc.T("config.ExtraSlots.Prevent_Stack_All.help"));
		panelsDraggable = AllInOne.Settings.Module("ExtraSlots - Panels - Equipment slots", "Always allow dragging", false, Loc.T("ExtraSlots.Extra_slots_Equipment"), Loc.T("ExtraSlots.Always_allow_dragging"), Loc.T("config.ExtraSlots.Always_allow_dragging.help"), local: true);
		panelsDragKey = AllInOne.Settings.Module("ExtraSlots - Panels - Equipment slots", "Drag key", new KeyboardShortcut(KeyCode.LeftAlt), Loc.T("ExtraSlots.Extra_slots_Equipment"), Loc.T("ExtraSlots.Drag_key"), Loc.T("config.ExtraSlots.Drag_key.help"), local: true);
		queuedEquipFade = AllInOne.Settings.Module("ExtraSlots - Panels - Item indicators", "Fade queued equip indicator", true, Loc.T("ExtraSlots.Extra_slots_Item_indicators"), Loc.T("ExtraSlots.Fade_queued_equip_indicator"), Loc.T("config.ExtraSlots.Fade_queued_equip_indicator.help"), local: true);
		miscSlotsShowLabel = AllInOne.Settings.Module("ExtraSlots - Panels - Misc slots", "Show label", false, Loc.T("ExtraSlots.Extra_slots_Miscellaneous"), Loc.T("ExtraSlots.Show_label"), Loc.T("config.ExtraSlots.Show_label.help"), local: true);
		miscSlotsShowHintImage = AllInOne.Settings.Module("ExtraSlots - Panels - Misc slots", "Show hint image", true, Loc.T("ExtraSlots.Extra_slots_Miscellaneous"), Loc.T("ExtraSlots.Show_hint_image"), Loc.T("config.ExtraSlots.Show_hint_image.help"), local: true);
		miscSlotsShowTooltip = AllInOne.Settings.Module("ExtraSlots - Panels - Misc slots", "Show help tooltip", true, Loc.T("ExtraSlots.Extra_slots_Miscellaneous"), Loc.T("ExtraSlots.Show_help_tooltip"), Loc.T("config.ExtraSlots.Show_help_tooltip.help"), local: true);
		miscSlotsStackColor = AllInOne.Settings.Module("ExtraSlots - Panels - Misc slots", "Stack size color", Color.clear, Loc.T("ExtraSlots.Extra_slots_Miscellaneous"), Loc.T("ExtraSlots.Stack_size_color"), Loc.T("config.ExtraSlots.Stack_size_color.help"), local: true);
		miscSlotsPreventStackAll = AllInOne.Settings.Module("ExtraSlots - Panels - Misc slots", "Prevent Stack All", true, Loc.T("ExtraSlots.Extra_slots_Miscellaneous"), Loc.T("ExtraSlots.Prevent_Stack_All"), Loc.T("ExtraSlots.Prevent_items_from_misc_slots_to_be"));
		miscSlotsItemList = AllInOne.Settings.Module("ExtraSlots - Panels - Misc slots", "Custom item list", "AncientSeed,WitheredBone,BellFragment,DvergrKeyFragment", Loc.T("ExtraSlots.Extra_slots_Miscellaneous"), Loc.T("ExtraSlots.Custom_item_list"), Loc.T("config.ExtraSlots.Custom_item_list.help"));
		miscSlotsItemBlackList = AllInOne.Settings.Module("ExtraSlots - Panels - Misc slots", "Custom item black list", "", Loc.T("ExtraSlots.Extra_slots_Miscellaneous"), Loc.T("ExtraSlots.Custom_item_black_list"), Loc.T("config.ExtraSlots.Custom_item_black_list.help"));
		quickSlotsHotBarEnabled = AllInOne.Settings.Module("ExtraSlots - Panels - Quick slots", "Enabled", true, Loc.T("ExtraSlots.Extra_slots_Quick_slots"), Loc.T("LittleUISettings.Enable"), Loc.T("config.ExtraSlots.Enabled.help"));
		quickSlotsHotBarHidden = AllInOne.Settings.Module("ExtraSlots - Panels - Quick slots", "Hide hotbar", false, Loc.T("ExtraSlots.Extra_slots_Quick_slots"), Loc.T("ExtraSlots.Hide_hotbar"), Loc.T("config.ExtraSlots.Hide_hotbar.help"), local: true);
		quickSlotsHotBarOffset = AllInOne.Settings.Module("ExtraSlots - Panels - Quick slots", "Offset", new Vector2(230f, 156f), Loc.T("ExtraSlots.Extra_slots_Quick_slots"), Loc.T("ExtraSlots.Offset"), Loc.T("ExtraSlots.On_screen_position_of_quick_slots_hotbar"), local: true);
		quickSlotsHotBarAnchor = AllInOne.Settings.Module("ExtraSlots - Panels - Quick slots", "Offset Anchor", RectTransformExtensions.ElementAnchor.BottomLeft, Loc.T("ExtraSlots.Extra_slots_Quick_slots"), Loc.T("ExtraSlots.Offset_Anchor"), Loc.T("config.ExtraSlots.Offset_Anchor.help"), local: true);
		quickSlotsHotBarScale = AllInOne.Settings.Module("ExtraSlots - Panels - Quick slots", "Scale", 1f, Loc.T("ExtraSlots.Extra_slots_Quick_slots"), Loc.T("ExtraSlots.Scale"), Loc.T("config.ExtraSlots.Scale.help"), local: true);
		quickSlotsAlwaysShowEmpty = AllInOne.Settings.Module("ExtraSlots - Panels - Quick slots", "Always show empty slots", false, Loc.T("ExtraSlots.Extra_slots_Quick_slots"), Loc.T("ExtraSlots.Always_show_empty_slots"), Loc.T("config.ExtraSlots.Always_show_empty_slots.help"), local: true);
		quickSlotsShowLabel = AllInOne.Settings.Module("ExtraSlots - Panels - Quick slots", "Show label", false, Loc.T("ExtraSlots.Extra_slots_Quick_slots"), Loc.T("ExtraSlots.Show_label"), Loc.T("config.ExtraSlots.Show_label.help"), local: true);
		quickSlotsShowHintImage = AllInOne.Settings.Module("ExtraSlots - Panels - Quick slots", "Show hint image", true, Loc.T("ExtraSlots.Extra_slots_Quick_slots"), Loc.T("ExtraSlots.Show_hint_image"), Loc.T("config.ExtraSlots.Show_hint_image.help"), local: true);
		quickSlotsShowTooltip = AllInOne.Settings.Module("ExtraSlots - Panels - Quick slots", "Show help tooltip", true, Loc.T("ExtraSlots.Extra_slots_Quick_slots"), Loc.T("ExtraSlots.Show_help_tooltip"), Loc.T("config.ExtraSlots.Show_help_tooltip.help"), local: true);
		quickSlotsHideStackSize = AllInOne.Settings.Module("ExtraSlots - Panels - Quick slots", "Hide stack size in hotbar", false, Loc.T("ExtraSlots.Extra_slots_Quick_slots"), Loc.T("ExtraSlots.Hide_stack_size_in_hotbar"), Loc.T("config.ExtraSlots.Hide_stack_size_in_hotbar.help"), local: true);
		quickSlotsWidthInElements = AllInOne.Settings.Module("ExtraSlots - Panels - Quick slots", "Hotbar width in elements", 6, Loc.T("ExtraSlots.Extra_slots_Quick_slots"), Loc.T("ExtraSlots.Hotbar_width_in_elements"), Loc.T("config.ExtraSlots.Hotbar_width_in_elements.help"), local: true, range: new AcceptableValueRange<int>(1, 6));
		quickSlotsFillDirectionUp = AllInOne.Settings.Module("ExtraSlots - Panels - Quick slots", "Hotbar fill direction is up", false, Loc.T("ExtraSlots.Extra_slots_Quick_slots"), Loc.T("ExtraSlots.Hotbar_fill_direction_is_up"), Loc.T("config.ExtraSlots.Hotbar_fill_direction_is_up.help"), local: true);
		quickSlotsElementSpace = AllInOne.Settings.Module("ExtraSlots - Panels - Quick slots", "Hotbar element space", 70f, Loc.T("ExtraSlots.Extra_slots_Quick_slots"), Loc.T("ExtraSlots.Hotbar_element_space"), Loc.T("config.ExtraSlots.Hotbar_element_space.help"), local: true);
		quickSlotsTooltipNameFormat = AllInOne.Settings.Module("ExtraSlots - Panels - Quick slots", "Tooltip name format", "{0} ({1})", Loc.T("ExtraSlots.Extra_slots_Quick_slots"), Loc.T("ExtraSlots.Tooltip_name_format"), Loc.T("config.ExtraSlots.Tooltip_name_format.help"), local: true);
		quickSlotsStackColor = AllInOne.Settings.Module("ExtraSlots - Panels - Quick slots", "Stack size color", Color.clear, Loc.T("ExtraSlots.Extra_slots_Quick_slots"), Loc.T("ExtraSlots.Stack_size_color"), Loc.T("config.ExtraSlots.Stack_size_color.help"), local: true);
		quickSlotsPreventStackAll = AllInOne.Settings.Module("ExtraSlots - Panels - Quick slots", "Prevent Stack All", true, Loc.T("ExtraSlots.Extra_slots_Quick_slots"), Loc.T("ExtraSlots.Prevent_Stack_All"), Loc.T("ExtraSlots.Prevent_items_from_quick_slots_to_be"));
		ammoSlotsHotBarEnabled = AllInOne.Settings.Module("ExtraSlots - Panels - Ammo slots", "Enabled", true, Loc.T("ExtraSlots.Extra_slots_Ammo"), Loc.T("LittleUISettings.Enable"), Loc.T("ExtraSlots.Enable_hotbar_with_Food_slots"));
		ammoSlotsHotBarHidden = AllInOne.Settings.Module("ExtraSlots - Panels - Ammo slots", "Hide hotbar", false, Loc.T("ExtraSlots.Extra_slots_Ammo"), Loc.T("ExtraSlots.Hide_hotbar"), Loc.T("ExtraSlots.Hide_the_ammo_slots_hotbar_without_disabling"), local: true);
		ammoSlotsHotBarOffset = AllInOne.Settings.Module("ExtraSlots - Panels - Ammo slots", "Offset", new Vector2(230f, 228f), Loc.T("ExtraSlots.Extra_slots_Ammo"), Loc.T("ExtraSlots.Offset"), Loc.T("ExtraSlots.On_screen_position_of_ammo_slots_hotbar"), local: true);
		ammoSlotsHotBarAnchor = AllInOne.Settings.Module("ExtraSlots - Panels - Ammo slots", "Offset Anchor", RectTransformExtensions.ElementAnchor.BottomLeft, Loc.T("ExtraSlots.Extra_slots_Ammo"), Loc.T("ExtraSlots.Offset_Anchor"), Loc.T("ExtraSlots.Anchor_point_for_ammo_slots_hotbar_panel"), local: true);
		ammoSlotsHotBarScale = AllInOne.Settings.Module("ExtraSlots - Panels - Ammo slots", "Scale", 1f, Loc.T("ExtraSlots.Extra_slots_Ammo"), Loc.T("ExtraSlots.Scale"), Loc.T("config.ExtraSlots.Scale.help"), local: true);
		ammoSlotsAlwaysShowEmpty = AllInOne.Settings.Module("ExtraSlots - Panels - Ammo slots", "Always show empty slots", false, Loc.T("ExtraSlots.Extra_slots_Ammo"), Loc.T("ExtraSlots.Always_show_empty_slots"), Loc.T("ExtraSlots.Keep_all_currently_available_ammo_hotbar_slots"), local: true);
		ammoSlotsShowLabel = AllInOne.Settings.Module("ExtraSlots - Panels - Ammo slots", "Show label", false, Loc.T("ExtraSlots.Extra_slots_Ammo"), Loc.T("ExtraSlots.Show_label"), Loc.T("config.ExtraSlots.Show_label.help"), local: true);
		ammoSlotsShowHintImage = AllInOne.Settings.Module("ExtraSlots - Panels - Ammo slots", "Show hint image", true, Loc.T("ExtraSlots.Extra_slots_Ammo"), Loc.T("ExtraSlots.Show_hint_image"), Loc.T("config.ExtraSlots.Show_hint_image.help"), local: true);
		ammoSlotsShowTooltip = AllInOne.Settings.Module("ExtraSlots - Panels - Ammo slots", "Show help tooltip", true, Loc.T("ExtraSlots.Extra_slots_Ammo"), Loc.T("ExtraSlots.Show_help_tooltip"), Loc.T("config.ExtraSlots.Show_help_tooltip.help"), local: true);
		ammoSlotsHideStackSize = AllInOne.Settings.Module("ExtraSlots - Panels - Ammo slots", "Hide stack size in hotbar", false, Loc.T("ExtraSlots.Extra_slots_Ammo"), Loc.T("ExtraSlots.Hide_stack_size_in_hotbar"), Loc.T("config.ExtraSlots.Hide_stack_size_in_hotbar.help"), local: true);
		ammoSlotsWidthInElements = AllInOne.Settings.Module("ExtraSlots - Panels - Ammo slots", "Hotbar width in elements", 3, Loc.T("ExtraSlots.Extra_slots_Ammo"), Loc.T("ExtraSlots.Hotbar_width_in_elements"), Loc.T("ExtraSlots.How_much_ammo_slots_should_be_displayed"), local: true, range: new AcceptableValueRange<int>(1, 3));
		ammoSlotsFillDirectionUp = AllInOne.Settings.Module("ExtraSlots - Panels - Ammo slots", "Hotbar fill direction is up", false, Loc.T("ExtraSlots.Extra_slots_Ammo"), Loc.T("ExtraSlots.Hotbar_fill_direction_is_up"), Loc.T("ExtraSlots.Ammo_slots_hotbar_will_fill_from_bottom"), local: true);
		ammoSlotsElementSpace = AllInOne.Settings.Module("ExtraSlots - Panels - Ammo slots", "Hotbar element space", 70f, Loc.T("ExtraSlots.Extra_slots_Ammo"), Loc.T("ExtraSlots.Hotbar_element_space"), Loc.T("ExtraSlots.Ammo_slots_hotbar_element_size_Defines_space"), local: true);
		ammoSlotsTooltipNameFormat = AllInOne.Settings.Module("ExtraSlots - Panels - Ammo slots", "Tooltip name format", "{0} ({1})", Loc.T("ExtraSlots.Extra_slots_Ammo"), Loc.T("ExtraSlots.Tooltip_name_format"), Loc.T("config.ExtraSlots.Tooltip_name_format.help"), local: true);
		ammoSlotsStackColor = AllInOne.Settings.Module("ExtraSlots - Panels - Ammo slots", "Stack size color", Color.clear, Loc.T("ExtraSlots.Extra_slots_Ammo"), Loc.T("ExtraSlots.Stack_size_color"), Loc.T("config.ExtraSlots.Stack_size_color.help"), local: true);
		ammoSlotsPreventStackAll = AllInOne.Settings.Module("ExtraSlots - Panels - Ammo slots", "Prevent Stack All", true, Loc.T("ExtraSlots.Extra_slots_Ammo"), Loc.T("ExtraSlots.Prevent_Stack_All"), Loc.T("ExtraSlots.Prevent_items_from_ammo_slots_to_be"));
		ammoSlotsAllowThrowables = AllInOne.Settings.Module("ExtraSlots - Panels - Ammo slots", "Allow throwables", true, Loc.T("ExtraSlots.Extra_slots_Ammo"), Loc.T("ExtraSlots.Allow_throwables"), Loc.T("config.ExtraSlots.Allow_throwables.help"));
		ammoSlotsItemList = AllInOne.Settings.Module("ExtraSlots - Panels - Ammo slots", "Custom item list", "", Loc.T("ExtraSlots.Extra_slots_Ammo"), Loc.T("ExtraSlots.Custom_item_list"), Loc.T("ExtraSlots.Comma_separated_list_of_items_that_should"));
		ammoSlotsItemBlackList = AllInOne.Settings.Module("ExtraSlots - Panels - Ammo slots", "Custom item black list", "", Loc.T("ExtraSlots.Extra_slots_Ammo"), Loc.T("ExtraSlots.Custom_item_black_list"), Loc.T("ExtraSlots.Comma_separated_list_of_items_that_should_2"));
		foodSlotsHotBarEnabled = AllInOne.Settings.Module("ExtraSlots - Panels - Food slots", "Enabled", true, Loc.T("ExtraSlots.Extra_slots_Food"), Loc.T("LittleUISettings.Enable"), Loc.T("ExtraSlots.Enable_hotbar_with_Food_slots_2"));
		foodSlotsHotBarHidden = AllInOne.Settings.Module("ExtraSlots - Panels - Food slots", "Hide hotbar", false, Loc.T("ExtraSlots.Extra_slots_Food"), Loc.T("ExtraSlots.Hide_hotbar"), Loc.T("ExtraSlots.Hide_the_food_slots_hotbar_without_disabling"), local: true);
		foodSlotsHotBarOffset = AllInOne.Settings.Module("ExtraSlots - Panels - Food slots", "Offset", new Vector2(230f, 84f), Loc.T("ExtraSlots.Extra_slots_Food"), Loc.T("ExtraSlots.Offset"), Loc.T("ExtraSlots.On_screen_position_of_Food_slots_hotbar"), local: true);
		foodSlotsHotBarAnchor = AllInOne.Settings.Module("ExtraSlots - Panels - Food slots", "Offset Anchor", RectTransformExtensions.ElementAnchor.BottomLeft, Loc.T("ExtraSlots.Extra_slots_Food"), Loc.T("ExtraSlots.Offset_Anchor"), Loc.T("ExtraSlots.Anchor_point_for_Food_slots_hotbar_panel"), local: true);
		foodSlotsHotBarScale = AllInOne.Settings.Module("ExtraSlots - Panels - Food slots", "Scale", 1f, Loc.T("ExtraSlots.Extra_slots_Food"), Loc.T("ExtraSlots.Scale"), Loc.T("config.ExtraSlots.Scale.help"), local: true);
		foodSlotsAlwaysShowEmpty = AllInOne.Settings.Module("ExtraSlots - Panels - Food slots", "Always show empty slots", false, Loc.T("ExtraSlots.Extra_slots_Food"), Loc.T("ExtraSlots.Always_show_empty_slots"), Loc.T("ExtraSlots.Keep_all_currently_available_food_hotbar_slots"), local: true);
		foodSlotsShowLabel = AllInOne.Settings.Module("ExtraSlots - Panels - Food slots", "Show label", false, Loc.T("ExtraSlots.Extra_slots_Food"), Loc.T("ExtraSlots.Show_label"), Loc.T("config.ExtraSlots.Show_label.help"), local: true);
		foodSlotsShowHintImage = AllInOne.Settings.Module("ExtraSlots - Panels - Food slots", "Show hint image", true, Loc.T("ExtraSlots.Extra_slots_Food"), Loc.T("ExtraSlots.Show_hint_image"), Loc.T("config.ExtraSlots.Show_hint_image.help"), local: true);
		foodSlotsShowTooltip = AllInOne.Settings.Module("ExtraSlots - Panels - Food slots", "Show help tooltip", true, Loc.T("ExtraSlots.Extra_slots_Food"), Loc.T("ExtraSlots.Show_help_tooltip"), Loc.T("config.ExtraSlots.Show_help_tooltip.help"), local: true);
		foodSlotsHideStackSize = AllInOne.Settings.Module("ExtraSlots - Panels - Food slots", "Hide stack size in hotbar", false, Loc.T("ExtraSlots.Extra_slots_Food"), Loc.T("ExtraSlots.Hide_stack_size_in_hotbar"), Loc.T("config.ExtraSlots.Hide_stack_size_in_hotbar.help"), local: true);
		foodSlotsWidthInElements = AllInOne.Settings.Module("ExtraSlots - Panels - Food slots", "Hotbar width in elements", 3, Loc.T("ExtraSlots.Extra_slots_Food"), Loc.T("ExtraSlots.Hotbar_width_in_elements"), Loc.T("ExtraSlots.How_much_Food_slots_should_be_displayed"), local: true, range: new AcceptableValueRange<int>(1, 3));
		foodSlotsFillDirectionUp = AllInOne.Settings.Module("ExtraSlots - Panels - Food slots", "Hotbar fill direction is up", false, Loc.T("ExtraSlots.Extra_slots_Food"), Loc.T("ExtraSlots.Hotbar_fill_direction_is_up"), Loc.T("ExtraSlots.Food_slots_hotbar_will_fill_from_bottom"), local: true);
		foodSlotsElementSpace = AllInOne.Settings.Module("ExtraSlots - Panels - Food slots", "Hotbar element space", 70f, Loc.T("ExtraSlots.Extra_slots_Food"), Loc.T("ExtraSlots.Hotbar_element_space"), Loc.T("ExtraSlots.Food_slots_hotbar_element_size_Defines_space"), local: true);
		foodSlotsTooltipNameFormat = AllInOne.Settings.Module("ExtraSlots - Panels - Food slots", "Tooltip name format", "{0} ({1})", Loc.T("ExtraSlots.Extra_slots_Food"), Loc.T("ExtraSlots.Tooltip_name_format"), Loc.T("config.ExtraSlots.Tooltip_name_format.help"), local: true);
		foodSlotsStackColor = AllInOne.Settings.Module("ExtraSlots - Panels - Food slots", "Stack size color", Color.clear, Loc.T("ExtraSlots.Extra_slots_Food"), Loc.T("ExtraSlots.Stack_size_color"), Loc.T("config.ExtraSlots.Stack_size_color.help"), local: true);
		foodSlotsPreventStackAll = AllInOne.Settings.Module("ExtraSlots - Panels - Food slots", "Prevent Stack All", true, Loc.T("ExtraSlots.Extra_slots_Food"), Loc.T("ExtraSlots.Prevent_Stack_All"), Loc.T("ExtraSlots.Prevent_items_from_food_slots_to_be"));
		foodSlotsItemList = AllInOne.Settings.Module("ExtraSlots - Panels - Food slots", "Custom item list", "", Loc.T("ExtraSlots.Extra_slots_Food"), Loc.T("ExtraSlots.Custom_item_list"), Loc.T("ExtraSlots.Comma_separated_list_of_items_that_should_3"));
		foodSlotsItemBlackList = AllInOne.Settings.Module("ExtraSlots - Panels - Food slots", "Custom item black list", "", Loc.T("ExtraSlots.Extra_slots_Food"), Loc.T("ExtraSlots.Custom_item_black_list"), Loc.T("ExtraSlots.Comma_separated_list_of_items_that_should_4"));
		equipmentSlotLabelAlignment = AllInOne.Settings.Module("ExtraSlots - Panels - Equipment slots - Label style", "Horizontal alignment", HorizontalAlignmentOptions.Left, Loc.T("ExtraSlots.Extra_slots_Equipment_labels"), Loc.T("ExtraSlots.Horizontal_alignment"), Loc.T("config.ExtraSlots.Horizontal_alignment.help"), local: true);
		equipmentSlotLabelWrappingMode = AllInOne.Settings.Module("ExtraSlots - Panels - Equipment slots - Label style", "Text wrapping mode", TextWrappingModes.Normal, Loc.T("ExtraSlots.Extra_slots_Equipment_labels"), Loc.T("ExtraSlots.Text_wrapping_mode"), Loc.T("config.ExtraSlots.Text_wrapping_mode.help"), local: true);
		equipmentSlotLabelMargin = AllInOne.Settings.Module("ExtraSlots - Panels - Equipment slots - Label style", "Margin", new Vector4(5f, 0f, 5f, 0f), Loc.T("ExtraSlots.Extra_slots_Equipment_labels"), Loc.T("ExtraSlots.Margin"), Loc.T("config.ExtraSlots.Margin.help"), local: true);
		equipmentSlotLabelFontSize = AllInOne.Settings.Module("ExtraSlots - Panels - Equipment slots - Label style", "Font size", new Vector2(10f, 14f), Loc.T("ExtraSlots.Extra_slots_Equipment_labels"), Loc.T("LittleUISettings.Font_size"), Loc.T("config.ExtraSlots.Font_size.help"), local: true);
		equipmentSlotLabelFontColor = AllInOne.Settings.Module("ExtraSlots - Panels - Equipment slots - Label style", "Font color", new Color(0.596f, 0.816f, 1f), Loc.T("ExtraSlots.Extra_slots_Equipment_labels"), Loc.T("LittleUISettings.Font_color"), Loc.T("config.ExtraSlots.Font_color.help"), local: true);
		quickSlotLabelAlignment = AllInOne.Settings.Module("ExtraSlots - Panels - Quick slots - Label style", "Horizontal alignment", HorizontalAlignmentOptions.Left, Loc.T("ExtraSlots.Extra_slots_Quick_labels"), Loc.T("ExtraSlots.Horizontal_alignment"), Loc.T("ExtraSlots.Horizontal_alignment_of_text_component_in_slot"), local: true);
		quickSlotLabelWrappingMode = AllInOne.Settings.Module("ExtraSlots - Panels - Quick slots - Label style", "Text wrapping mode", TextWrappingModes.Normal, Loc.T("ExtraSlots.Extra_slots_Quick_labels"), Loc.T("ExtraSlots.Text_wrapping_mode"), Loc.T("config.ExtraSlots.Text_wrapping_mode.help"), local: true);
		quickSlotLabelMargin = AllInOne.Settings.Module("ExtraSlots - Panels - Quick slots - Label style", "Margin", new Vector4(3f, 0f, 3f, 0f), Loc.T("ExtraSlots.Extra_slots_Quick_labels"), Loc.T("ExtraSlots.Margin"), Loc.T("config.ExtraSlots.Margin.help"), local: true);
		quickSlotLabelFontSize = AllInOne.Settings.Module("ExtraSlots - Panels - Quick slots - Label style", "Font size", new Vector2(10f, 14f), Loc.T("ExtraSlots.Extra_slots_Quick_labels"), Loc.T("LittleUISettings.Font_size"), Loc.T("config.ExtraSlots.Font_size.help"), local: true);
		quickSlotLabelFontColor = AllInOne.Settings.Module("ExtraSlots - Panels - Quick slots - Label style", "Font color", new Color(0.596f, 0.816f, 1f), Loc.T("ExtraSlots.Extra_slots_Quick_labels"), Loc.T("LittleUISettings.Font_color"), Loc.T("config.ExtraSlots.Font_color.help"), local: true);
		ammoSlotLabelAlignment = AllInOne.Settings.Module("ExtraSlots - Panels - Ammo slots - Label style", "Horizontal alignment", HorizontalAlignmentOptions.Left, Loc.T("ExtraSlots.Extra_slots_Ammo_labels"), Loc.T("ExtraSlots.Horizontal_alignment"), Loc.T("ExtraSlots.Horizontal_alignment_of_text_component_in_slot"), local: true);
		ammoSlotLabelWrappingMode = AllInOne.Settings.Module("ExtraSlots - Panels - Ammo slots - Label style", "Text wrapping mode", TextWrappingModes.Normal, Loc.T("ExtraSlots.Extra_slots_Ammo_labels"), Loc.T("ExtraSlots.Text_wrapping_mode"), Loc.T("config.ExtraSlots.Text_wrapping_mode.help"), local: true);
		ammoSlotLabelMargin = AllInOne.Settings.Module("ExtraSlots - Panels - Ammo slots - Label style", "Margin", new Vector4(3f, 0f, 3f, 0f), Loc.T("ExtraSlots.Extra_slots_Ammo_labels"), Loc.T("ExtraSlots.Margin"), Loc.T("config.ExtraSlots.Margin.help"), local: true);
		ammoSlotLabelFontSize = AllInOne.Settings.Module("ExtraSlots - Panels - Ammo slots - Label style", "Font size", new Vector2(10f, 14f), Loc.T("ExtraSlots.Extra_slots_Ammo_labels"), Loc.T("LittleUISettings.Font_size"), Loc.T("config.ExtraSlots.Font_size.help"), local: true);
		ammoSlotLabelFontColor = AllInOne.Settings.Module("ExtraSlots - Panels - Ammo slots - Label style", "Font color", new Color(0.596f, 0.816f, 1f), Loc.T("ExtraSlots.Extra_slots_Ammo_labels"), Loc.T("LittleUISettings.Font_color"), Loc.T("config.ExtraSlots.Font_color.help"), local: true);
		quickSlotGlobalKey1 = AllInOne.Settings.Module("ExtraSlots - Progression - Global keys", "Quickslot 1", "defeated_gdking", Loc.T("ExtraSlots.Extra_slots_Global_keys"), Loc.T("ExtraSlots.Quickslot_1"), Loc.T("ExtraSlots.Comma_separated_list_of_items_Slot_will"));
		quickSlotGlobalKey2 = AllInOne.Settings.Module("ExtraSlots - Progression - Global keys", "Quickslot 2", "defeated_gdking", Loc.T("ExtraSlots.Extra_slots_Global_keys"), Loc.T("ExtraSlots.Quickslot_2"), Loc.T("ExtraSlots.Comma_separated_list_of_items_Slot_will"));
		quickSlotGlobalKey3 = AllInOne.Settings.Module("ExtraSlots - Progression - Global keys", "Quickslot 3", "defeated_bonemass", Loc.T("ExtraSlots.Extra_slots_Global_keys"), Loc.T("ExtraSlots.Quickslot_3"), Loc.T("ExtraSlots.Comma_separated_list_of_items_Slot_will"));
		quickSlotGlobalKey4 = AllInOne.Settings.Module("ExtraSlots - Progression - Global keys", "Quickslot 4", "defeated_dragon", Loc.T("ExtraSlots.Extra_slots_Global_keys"), Loc.T("ExtraSlots.Quickslot_4"), Loc.T("ExtraSlots.Comma_separated_list_of_items_Slot_will"));
		quickSlotGlobalKey5 = AllInOne.Settings.Module("ExtraSlots - Progression - Global keys", "Quickslot 5", "defeated_goblinking", Loc.T("ExtraSlots.Extra_slots_Global_keys"), Loc.T("ExtraSlots.Quickslot_5"), Loc.T("ExtraSlots.Comma_separated_list_of_items_Slot_will"));
		quickSlotGlobalKey6 = AllInOne.Settings.Module("ExtraSlots - Progression - Global keys", "Quickslot 6", "defeated_queen", Loc.T("ExtraSlots.Extra_slots_Global_keys"), Loc.T("ExtraSlots.Quickslot_6"), Loc.T("ExtraSlots.Comma_separated_list_of_items_Slot_will"));
		ammoSlotsGlobalKey = AllInOne.Settings.Module("ExtraSlots - Progression - Global keys", "Ammo slots", "", Loc.T("ExtraSlots.Extra_slots_Global_keys"), Loc.T("ExtraSlots.Ammo_slots"), Loc.T("ExtraSlots.Comma_separated_list_of_items_Slot_will"));
		foodSlotsGlobalKey = AllInOne.Settings.Module("ExtraSlots - Progression - Global keys", "Food slots", "", Loc.T("ExtraSlots.Extra_slots_Global_keys"), Loc.T("ExtraSlots.Food_slots"), Loc.T("ExtraSlots.Comma_separated_list_of_items_Slot_will"));
		miscSlotsGlobalKey = AllInOne.Settings.Module("ExtraSlots - Progression - Global keys", "Misc slots", "", Loc.T("ExtraSlots.Extra_slots_Global_keys"), Loc.T("ExtraSlots.Misc_slots"), Loc.T("ExtraSlots.Comma_separated_list_of_items_Slot_will"));
		utilitySlotGlobalKey1 = AllInOne.Settings.Module("ExtraSlots - Progression - Global keys", "Extra utility slot 1", "defeated_bonemass", Loc.T("ExtraSlots.Extra_slots_Global_keys"), Loc.T("ExtraSlots.Extra_utility_slot_1"), Loc.T("ExtraSlots.Comma_separated_list_of_items_Slot_will"));
		utilitySlotGlobalKey2 = AllInOne.Settings.Module("ExtraSlots - Progression - Global keys", "Extra utility slot 2", "defeated_goblinking", Loc.T("ExtraSlots.Extra_slots_Global_keys"), Loc.T("ExtraSlots.Extra_utility_slot_2"), Loc.T("ExtraSlots.Comma_separated_list_of_items_Slot_will"));
		utilitySlotGlobalKey3 = AllInOne.Settings.Module("ExtraSlots - Progression - Global keys", "Extra utility slot 3", "defeated_queen", Loc.T("ExtraSlots.Extra_slots_Global_keys"), Loc.T("ExtraSlots.Extra_utility_slot_3"), Loc.T("ExtraSlots.Comma_separated_list_of_items_Slot_will"));
		utilitySlotGlobalKey4 = AllInOne.Settings.Module("ExtraSlots - Progression - Global keys", "Extra utility slot 4", "defeated_queen", Loc.T("ExtraSlots.Extra_slots_Global_keys"), Loc.T("ExtraSlots.Extra_utility_slot_4"), Loc.T("ExtraSlots.Comma_separated_list_of_items_Slot_will"));
		ammoSlotsAvailableAfterDiscovery = AllInOne.Settings.Module("ExtraSlots - Progression - Discovery", "Ammo slots", true, Loc.T("ExtraSlots.Extra_slots_Exploration"), Loc.T("ExtraSlots.Ammo_slots"), Loc.T("ExtraSlots.Ammo_slots_will_be_active_after_acquiring"));
		utilitySlotAvailableAfterDiscovery = AllInOne.Settings.Module("ExtraSlots - Progression - Discovery", "Utility slots", true, Loc.T("ExtraSlots.Extra_slots_Exploration"), Loc.T("ExtraSlots.Utility_slots"), Loc.T("config.ExtraSlots.Utility_slots.help"));
		foodSlotsAvailableAfterDiscovery = AllInOne.Settings.Module("ExtraSlots - Progression - Discovery", "Food slots", true, Loc.T("ExtraSlots.Extra_slots_Exploration"), Loc.T("ExtraSlots.Food_slots"), Loc.T("ExtraSlots.Food_slots_will_be_active_after_acquiring"));
		equipmentSlotsAvailableAfterDiscovery = AllInOne.Settings.Module("ExtraSlots - Progression - Discovery", "Equipment slots", true, Loc.T("ExtraSlots.Extra_slots_Exploration"), Loc.T("ExtraSlots.Equipment_slots"), Loc.T("ExtraSlots.Corresponding_equipment_slot_will_be_active_after"));
		utilitySlotItemDiscovered1 = AllInOne.Settings.Module("ExtraSlots - Progression - Items", "Extra utility slot 1", "Wishbone", Loc.T("ExtraSlots.Extra_slots_Items"), Loc.T("ExtraSlots.Extra_utility_slot_1"), Loc.T("config.ExtraSlots.Extra_utility_slot_1.help"));
		utilitySlotItemDiscovered2 = AllInOne.Settings.Module("ExtraSlots - Progression - Items", "Extra utility slot 2", "Demister,GoldRubyRing,SilverRing", Loc.T("ExtraSlots.Extra_slots_Items"), Loc.T("ExtraSlots.Extra_utility_slot_2"), Loc.T("config.ExtraSlots.Extra_utility_slot_1.help"));
		utilitySlotItemDiscovered3 = AllInOne.Settings.Module("ExtraSlots - Progression - Items", "Extra utility slot 3", "", Loc.T("ExtraSlots.Extra_slots_Items"), Loc.T("ExtraSlots.Extra_utility_slot_3"), Loc.T("config.ExtraSlots.Extra_utility_slot_1.help"));
		utilitySlotItemDiscovered4 = AllInOne.Settings.Module("ExtraSlots - Progression - Items", "Extra utility slot 4", "", Loc.T("ExtraSlots.Extra_slots_Items"), Loc.T("ExtraSlots.Extra_utility_slot_4"), Loc.T("config.ExtraSlots.Extra_utility_slot_1.help"));
		quickSlotItemDiscovered1 = AllInOne.Settings.Module("ExtraSlots - Progression - Items", "Quickslot 1", "CryptKey", Loc.T("ExtraSlots.Extra_slots_Items"), Loc.T("ExtraSlots.Quickslot_1"), Loc.T("config.ExtraSlots.Extra_utility_slot_1.help"));
		quickSlotItemDiscovered2 = AllInOne.Settings.Module("ExtraSlots - Progression - Items", "Quickslot 2", "CryptKey", Loc.T("ExtraSlots.Extra_slots_Items"), Loc.T("ExtraSlots.Quickslot_2"), Loc.T("config.ExtraSlots.Extra_utility_slot_1.help"));
		quickSlotItemDiscovered3 = AllInOne.Settings.Module("ExtraSlots - Progression - Items", "Quickslot 3", "Wishbone", Loc.T("ExtraSlots.Extra_slots_Items"), Loc.T("ExtraSlots.Quickslot_3"), Loc.T("config.ExtraSlots.Extra_utility_slot_1.help"));
		quickSlotItemDiscovered4 = AllInOne.Settings.Module("ExtraSlots - Progression - Items", "Quickslot 4", "", Loc.T("ExtraSlots.Extra_slots_Items"), Loc.T("ExtraSlots.Quickslot_4"), Loc.T("config.ExtraSlots.Extra_utility_slot_1.help"));
		quickSlotItemDiscovered5 = AllInOne.Settings.Module("ExtraSlots - Progression - Items", "Quickslot 5", "", Loc.T("ExtraSlots.Extra_slots_Items"), Loc.T("ExtraSlots.Quickslot_5"), Loc.T("config.ExtraSlots.Extra_utility_slot_1.help"));
		quickSlotItemDiscovered6 = AllInOne.Settings.Module("ExtraSlots - Progression - Items", "Quickslot 6", "", Loc.T("ExtraSlots.Extra_slots_Items"), Loc.T("ExtraSlots.Quickslot_6"), Loc.T("config.ExtraSlots.Extra_utility_slot_1.help"));
		extraRowPlayerKey1 = AllInOne.Settings.Module("ExtraSlots - Progression - Inventory - Player keys", "Extra row 1", "GP_Bonemass", Loc.T("ExtraSlots.Extra_slots_Inventory_player_keys"), Loc.T("ExtraSlots.Extra_row_1"), Loc.T("config.ExtraSlots.Extra_row_1.help"));
		extraRowPlayerKey2 = AllInOne.Settings.Module("ExtraSlots - Progression - Inventory - Player keys", "Extra row 2", "GP_Moder", Loc.T("ExtraSlots.Extra_slots_Inventory_player_keys"), Loc.T("ExtraSlots.Extra_row_2"), Loc.T("config.ExtraSlots.Extra_row_1.help"));
		extraRowPlayerKey3 = AllInOne.Settings.Module("ExtraSlots - Progression - Inventory - Player keys", "Extra row 3", "GP_Yagluth", Loc.T("ExtraSlots.Extra_slots_Inventory_player_keys"), Loc.T("ExtraSlots.Extra_row_3"), Loc.T("config.ExtraSlots.Extra_row_1.help"));
		extraRowPlayerKey4 = AllInOne.Settings.Module("ExtraSlots - Progression - Inventory - Player keys", "Extra row 4", "GP_Queen", Loc.T("ExtraSlots.Extra_slots_Inventory_player_keys"), Loc.T("ExtraSlots.Extra_row_4"), Loc.T("config.ExtraSlots.Extra_row_1.help"));
		extraRowPlayerKey5 = AllInOne.Settings.Module("ExtraSlots - Progression - Inventory - Player keys", "Extra row 5", "GP_Fader", Loc.T("ExtraSlots.Extra_slots_Inventory_player_keys"), Loc.T("ExtraSlots.Extra_row_5"), Loc.T("config.ExtraSlots.Extra_row_1.help"));
		extraRowPlayerKeyMinus2 = AllInOne.Settings.Module("ExtraSlots - Progression - Inventory - Player keys", "Regular row 2", "", Loc.T("ExtraSlots.Extra_slots_Inventory_player_keys"), Loc.T("ExtraSlots.Regular_row_2"), Loc.T("config.ExtraSlots.Regular_row_2.help"));
		extraRowPlayerKeyMinus1 = AllInOne.Settings.Module("ExtraSlots - Progression - Inventory - Player keys", "Regular row 3", "GP_Eikthyr", Loc.T("ExtraSlots.Extra_slots_Inventory_player_keys"), Loc.T("ExtraSlots.Regular_row_3"), Loc.T("config.ExtraSlots.Regular_row_2.help"));
		extraRowPlayerKeyVanilla = AllInOne.Settings.Module("ExtraSlots - Progression - Inventory - Player keys", "Regular row 4", "GP_TheElder", Loc.T("ExtraSlots.Extra_slots_Inventory_player_keys"), Loc.T("ExtraSlots.Regular_row_4"), Loc.T("config.ExtraSlots.Regular_row_2.help"));
		extraRowItemDiscovered1 = AllInOne.Settings.Module("ExtraSlots - Progression - Inventory - Items", "Extra row 1", "Wishbone", Loc.T("ExtraSlots.Extra_slots_Inventory_items"), Loc.T("ExtraSlots.Extra_row_1"), Loc.T("ExtraSlots.Comma_separated_list_of_items_Extra_inventory"));
		extraRowItemDiscovered2 = AllInOne.Settings.Module("ExtraSlots - Progression - Inventory - Items", "Extra row 2", "DragonTear", Loc.T("ExtraSlots.Extra_slots_Inventory_items"), Loc.T("ExtraSlots.Extra_row_2"), Loc.T("ExtraSlots.Comma_separated_list_of_items_Extra_inventory"));
		extraRowItemDiscovered3 = AllInOne.Settings.Module("ExtraSlots - Progression - Inventory - Items", "Extra row 3", "YagluthDrop", Loc.T("ExtraSlots.Extra_slots_Inventory_items"), Loc.T("ExtraSlots.Extra_row_3"), Loc.T("ExtraSlots.Comma_separated_list_of_items_Extra_inventory"));
		extraRowItemDiscovered4 = AllInOne.Settings.Module("ExtraSlots - Progression - Inventory - Items", "Extra row 4", "QueenDrop", Loc.T("ExtraSlots.Extra_slots_Inventory_items"), Loc.T("ExtraSlots.Extra_row_4"), Loc.T("ExtraSlots.Comma_separated_list_of_items_Extra_inventory"));
		extraRowItemDiscovered5 = AllInOne.Settings.Module("ExtraSlots - Progression - Inventory - Items", "Extra row 5", "FaderDrop", Loc.T("ExtraSlots.Extra_slots_Inventory_items"), Loc.T("ExtraSlots.Extra_row_5"), Loc.T("ExtraSlots.Comma_separated_list_of_items_Extra_inventory"));
		extraRowItemDiscoveredMinus2 = AllInOne.Settings.Module("ExtraSlots - Progression - Inventory - Items", "Regular row 2", "", Loc.T("ExtraSlots.Extra_slots_Inventory_items"), Loc.T("ExtraSlots.Regular_row_2"), Loc.T("ExtraSlots.Comma_separated_list_of_items_Regular_inventory"));
		extraRowItemDiscoveredMinus1 = AllInOne.Settings.Module("ExtraSlots - Progression - Inventory - Items", "Regular row 3", "HardAntler", Loc.T("ExtraSlots.Extra_slots_Inventory_items"), Loc.T("ExtraSlots.Regular_row_3"), Loc.T("ExtraSlots.Comma_separated_list_of_items_Regular_inventory"));
		extraRowItemDiscoveredVanilla = AllInOne.Settings.Module("ExtraSlots - Progression - Inventory - Items", "Regular row 4", "CryptKey", Loc.T("ExtraSlots.Extra_slots_Inventory_items"), Loc.T("ExtraSlots.Regular_row_4"), Loc.T("ExtraSlots.Comma_separated_list_of_items_Regular_inventory"));
		epicLootMagicItemUnequippedAlpha = AllInOne.Settings.Module("ExtraSlots - Mods compatibility", "EpicLoot unequipped item alpha", 0.2f, Loc.T("CompatibilityHelper.Extra_slots_Mod_compatibility"), Loc.T("ExtraSlots.EpicLoot_unequipped_item_alpha"), Loc.T("config.ExtraSlots.EpicLoot_unequipped_item_alpha.help"), local: true);
		epicLootExcludeMiscItemsFromSacrifice = AllInOne.Settings.Module("ExtraSlots - Mods compatibility", "EpicLoot exclude misc items from sacrifice", true, Loc.T("CompatibilityHelper.Extra_slots_Mod_compatibility"), Loc.T("ExtraSlots.EpicLoot_exclude_misc_items_from_sacrifice"), Loc.T("config.ExtraSlots.EpicLoot_exclude_misc_items_from_sacrifice.help"));
		bbhArrowsFindingAndCounting = AllInOne.Settings.Module("ExtraSlots - Mods compatibility", "Fix best fit arrows finding when using BowsBeforeHoes Quiver", true, Loc.T("CompatibilityHelper.Extra_slots_Mod_compatibility"), Loc.T("ExtraSlots.Fix_best_fit_arrows_finding_when_using"), Loc.T("config.ExtraSlots.Fix_best_fit_arrows_finding_when_using_BowsBeforeHoes_Quiver.help"));
		recycle_N_ReclaimExcludeExtraSlots = AllInOne.Settings.Module("ExtraSlots - Mods compatibility", "Prevent Recycle_N_Reclaim from recycling items in extra slots", true, Loc.T("CompatibilityHelper.Extra_slots_Mod_compatibility"), Loc.T("ExtraSlots.Prevent_Recycle_N_Reclaim_from_recycling_items"), Loc.T("config.ExtraSlots.Prevent_Recycle_N_Reclaim_from_recycling_items_in_extra_slots.help"));
		rebindConnectPanel = AllInOne.Settings.Module("ExtraSlots - Mods compatibility", "Rebind Connect Panel", KeyCode.F2, Loc.T("CompatibilityHelper.Extra_slots_Mod_compatibility"), Loc.T("ExtraSlots.Rebind_Connect_Panel"), Loc.T("config.ExtraSlots.Rebind_Connect_Panel.help"), local: true);
		reducedInventoryPanel1 = AllInOne.Settings.Module("ExtraSlots - Mods compatibility - Reduced inventory size", "Side panels group 1", "Armor", Loc.T("ExtraSlots.Extra_slots_Reduced_inventory_compatibility"), Loc.T("ExtraSlots.Side_panels_group_1"), Loc.T("config.ExtraSlots.Side_panels_group_1.help"), local: true);
		reducedInventoryPanel2 = AllInOne.Settings.Module("ExtraSlots - Mods compatibility - Reduced inventory size", "Side panels group 2", "Jewelcrafting Synergy,Trash", Loc.T("ExtraSlots.Extra_slots_Reduced_inventory_compatibility"), Loc.T("ExtraSlots.Side_panels_group_2"), Loc.T("config.ExtraSlots.Side_panels_group_2.help"), local: true);
		reducedInventoryPanel3 = AllInOne.Settings.Module("ExtraSlots - Mods compatibility - Reduced inventory size", "Side panels group 3", "Weight", Loc.T("ExtraSlots.Extra_slots_Reduced_inventory_compatibility"), Loc.T("ExtraSlots.Side_panels_group_3"), Loc.T("config.ExtraSlots.Side_panels_group_3.help"), local: true);
		reducedInventoryPanelVisibility1 = AllInOne.Settings.Module("ExtraSlots - Mods compatibility - Reduced inventory size", "Panels to show with 1 row", "Weight", Loc.T("ExtraSlots.Extra_slots_Reduced_inventory_compatibility"), Loc.T("ExtraSlots.Panels_to_show_with_1_row"), Loc.T("config.ExtraSlots.Panels_to_show_with_1_row.help"), local: true);
		reducedInventoryPanelVisibility2 = AllInOne.Settings.Module("ExtraSlots - Mods compatibility - Reduced inventory size", "Panels to show with 2 rows", "Armor,Weight", Loc.T("ExtraSlots.Extra_slots_Reduced_inventory_compatibility"), Loc.T("ExtraSlots.Panels_to_show_with_2_rows"), Loc.T("config.ExtraSlots.Panels_to_show_with_1_row.help"), local: true);
		reducedInventoryPanelVisibility3 = AllInOne.Settings.Module("ExtraSlots - Mods compatibility - Reduced inventory size", "Panels to show with 3 rows", "Armor,Weight,Jewelcrafting Synergy,Trash", Loc.T("ExtraSlots.Extra_slots_Reduced_inventory_compatibility"), Loc.T("ExtraSlots.Panels_to_show_with_3_rows"), Loc.T("config.ExtraSlots.Panels_to_show_with_1_row.help"), local: true);
		if (IsDedicated) return;

		SlotSession.Watch(LogCurrentLogLevel, loggingEnabled, loggingDebugEnabled);
		SlotSession.Watch(API.UpdateSlotActivation, regularEquipmentSlotsEnabled, foodSlotsEnabled, miscSlotsEnabled, ammoSlotsEnabled,
			slotsProgressionEnabled, customSlotItemsCanUseRegularEquipmentSlots, ammoSlotsAvailableAfterDiscovery, utilitySlotAvailableAfterDiscovery,
			foodSlotsAvailableAfterDiscovery, equipmentSlotsAvailableAfterDiscovery, ammoSlotsAllowThrowables);
		SlotSession.Watch(API.UpdateSlots, extraRows);
		SlotSession.Watch(API.UpdateSlots, rowsProgressionEnabled);
		SlotSession.Watch(API.UpdateSlotActivation, extraUtilitySlotsAmount, quickSlotsAmount);
		SlotSession.Watch(ExtraUtilitySlots.UpdateUniqueEquipped, preventUniqueUtilityItemsEquip);
		SlotSession.Watch(() => Player.m_localPlayer?.SetupEquipment(), showExtraUtilityItems);
		SlotSession.Watch(TombStoneInteraction.UpdateItemLists, slotsTombstoneAutoEquipWhiteList, slotsTombstoneAutoEquipBlackList, slotsTombstoneAutoEquipItemList, keepOnDeathItemList,
			keepOnDeathWhiteList, keepOnDeathBlackList);
		SlotSession.Watch(InventoryInteraction.UpdateTotalWeight, itemWeightFactorEquipmentSlots, itemWeightFactorQuickSlots, itemWeightFactorFoodSlots, itemWeightFactorAmmoSlots,
			itemWeightFactorMiscSlots, lightenedSlotsWeightFactor);
		SlotSession.Watch(LightenedSlots.UpdateState, lightenedSlotsStartIndex);
		SlotSession.Watch(LightenedSlots.UpdateState, lightenedSlotsOnlyExtraRows);
		SlotSession.Watch(LightenedSlots.UpdateState, lightenedSlotsPlayerKey, lightenedSlotsItemDiscovered);
		SlotSession.Watch(QueuedEquipIndicator.OnSettingChanged, queuedEquipFade);
		SlotSession.Watch(EquipmentPanel.ReorderVanillaSlots, vanillaSlotsOrder);
		SlotSession.Watch(EquipmentPanel.UpdatePanel, equipmentSlotsAlignment);
		SlotSession.Watch(EquipmentPanel.UpdatePanel, equipmentPanelOffset);
		SlotSession.Watch(EquipmentPanel.MarkDirty, equipmentPanelSticky);
		SlotSession.Watch(EquipmentPanel.MarkDirty, equipmentPanelStickyDistance);
		SlotSession.Watch(EquipmentPanel.MarkDirty, equipmentPanelTooltipOffset, equipmentSlotLabelFontSize, quickSlotLabelFontSize, ammoSlotLabelFontSize);
		SlotSession.Watch(UpdateCustomSlots, miscSlotsItemList, miscSlotsItemBlackList, ammoSlotsItemList, ammoSlotsItemBlackList,
			foodSlotsItemList, foodSlotsItemBlackList);
		SlotSession.Watch(QuickBars.InvalidateRendering, quickSlotsAlwaysShowEmpty, quickSlotsHideStackSize, ammoSlotsAlwaysShowEmpty, ammoSlotsHideStackSize,
			foodSlotsAlwaysShowEmpty, foodSlotsHideStackSize);
		SlotSession.Watch(QuickSlotsHotBar.MarkDirty, quickSlotsHotBarEnabled, quickSlotsHotBarHidden);
		SlotSession.Watch(QuickSlotsHotBar.MarkDirty, quickSlotsHotBarOffset);
		SlotSession.Watch(QuickSlotsHotBar.MarkDirty, quickSlotsHotBarAnchor);
		SlotSession.Watch(QuickSlotsHotBar.MarkDirty, quickSlotsHotBarScale);
		SlotSession.Watch(AmmoSlotsHotBar.MarkDirty, ammoSlotsHotBarEnabled, ammoSlotsHotBarHidden);
		SlotSession.Watch(AmmoSlotsHotBar.MarkDirty, ammoSlotsHotBarOffset);
		SlotSession.Watch(AmmoSlotsHotBar.MarkDirty, ammoSlotsHotBarAnchor);
		SlotSession.Watch(AmmoSlotsHotBar.MarkDirty, ammoSlotsHotBarScale);
		SlotSession.Watch(FoodSlotsHotBar.MarkDirty, foodSlotsHotBarEnabled, foodSlotsHotBarHidden);
		SlotSession.Watch(FoodSlotsHotBar.MarkDirty, foodSlotsHotBarOffset);
		SlotSession.Watch(FoodSlotsHotBar.MarkDirty, foodSlotsHotBarAnchor);
		SlotSession.Watch(FoodSlotsHotBar.MarkDirty, foodSlotsHotBarScale);
		SlotSession.Watch(EquipmentPanel.MarkDirty, equipmentSlotLabelAlignment, quickSlotLabelAlignment, ammoSlotLabelAlignment);
		SlotSession.Watch(EquipmentPanel.MarkDirty, equipmentSlotLabelWrappingMode, quickSlotLabelWrappingMode, ammoSlotLabelWrappingMode);
		SlotSession.Watch(EquipmentPanel.MarkDirty, equipmentSlotLabelMargin, quickSlotLabelMargin, ammoSlotLabelMargin);
		SlotSession.Watch(EquipmentPanel.MarkDirty, equipmentSlotLabelFontColor, quickSlotLabelFontColor, ammoSlotLabelFontColor);
		SlotSession.Watch(API.UpdateSlotActivation, quickSlotGlobalKey1, quickSlotGlobalKey2, quickSlotGlobalKey3, quickSlotGlobalKey4,
			quickSlotGlobalKey5, quickSlotGlobalKey6, ammoSlotsGlobalKey, foodSlotsGlobalKey,
			miscSlotsGlobalKey, utilitySlotGlobalKey1, utilitySlotGlobalKey2, utilitySlotGlobalKey3,
			utilitySlotGlobalKey4, utilitySlotItemDiscovered1, utilitySlotItemDiscovered2, utilitySlotItemDiscovered3,
			utilitySlotItemDiscovered4, quickSlotItemDiscovered1, quickSlotItemDiscovered2, quickSlotItemDiscovered3,
			quickSlotItemDiscovered4, quickSlotItemDiscovered5, quickSlotItemDiscovered6);
		SlotSession.Watch(API.UpdateSlots, extraRowPlayerKey1, extraRowPlayerKey2, extraRowPlayerKey3, extraRowPlayerKey4,
			extraRowPlayerKey5, extraRowPlayerKeyMinus2, extraRowPlayerKeyMinus1, extraRowPlayerKeyVanilla,
			extraRowItemDiscovered1, extraRowItemDiscovered2, extraRowItemDiscovered3, extraRowItemDiscovered4,
			extraRowItemDiscovered5, extraRowItemDiscoveredMinus2, extraRowItemDiscoveredMinus1, extraRowItemDiscoveredVanilla);
		SlotSession.Watch(EquipmentPanel.UpdateSidePanels, reducedInventoryPanel1, reducedInventoryPanel2, reducedInventoryPanel3, reducedInventoryPanelVisibility1,
			reducedInventoryPanelVisibility2, reducedInventoryPanelVisibility3);
		SlotSession.Watch(BBHCompat.CheckForCompatibility, bbhArrowsFindingAndCounting);

		if (ammoSlotsHotBarOffset.Value == new Vector2(230f, 850f) && ammoSlotsHotBarAnchor.Value == RectTransformExtensions.ElementAnchor.BottomLeft)
		{
			ammoSlotsHotBarOffset.Value = (Vector2)ammoSlotsHotBarOffset.DefaultValue;
		}
		if (foodSlotsHotBarOffset.Value == new Vector2(230f, 996f) && foodSlotsHotBarAnchor.Value == RectTransformExtensions.ElementAnchor.BottomLeft)
		{
			foodSlotsHotBarOffset.Value = (Vector2)foodSlotsHotBarOffset.DefaultValue;
		}
		if (quickSlotsHotBarOffset.Value == new Vector2(230f, 923f) && quickSlotsHotBarAnchor.Value == RectTransformExtensions.ElementAnchor.BottomLeft)
		{
			quickSlotsHotBarOffset.Value = (Vector2)quickSlotsHotBarOffset.DefaultValue;
		}
		GetHotkeysConfigs().Do(delegate(ConfigEntry<KeyboardShortcut> cfg)
		{
			cfg.SettingChanged += delegate
			{
				PreventSimilarHotkeys.FillSimilarHotkey();
			};
		});
	}

	private static void UpdateCustomSlots()
	{
		Slots.UpdateCustomItemLists();
		API.UpdateSlotActivation();
	}

	internal static IEnumerable<ConfigEntry<KeyboardShortcut>> GetHotkeysConfigs()
	{
		return from kvp in AllInOne.Settings.File
			where kvp.Key.Section.StartsWith("ExtraSlots - ", System.StringComparison.Ordinal) && kvp.Value.SettingType == typeof(KeyboardShortcut)
			select kvp.Value as ConfigEntry<KeyboardShortcut>;
	}

	public static void LogDebug(object data)
	{
		if (loggingDebugEnabled.Value) AllInOnePlugin.Log?.LogInfo(data);
	}

	public static void LogInfo(object data)
	{
		if (loggingEnabled.Value) AllInOnePlugin.Log?.LogInfo(data);
	}

	public static void LogMessage(object data) => AllInOnePlugin.Log?.LogMessage(data);
	public static void LogWarning(object data) => AllInOnePlugin.Log?.LogWarning(data);

	public static void LogCurrentLogLevel()
	{
		LogInfo($"Logging: Info {loggingEnabled.Value}, Debug {loggingDebugEnabled.Value}");
	}

	private void LoadIcons()
	{
		LoadIcon("ammoslot.png", ref EquipmentPanel.ammoSlot);
		LoadIcon("miscslot.png", ref EquipmentPanel.miscSlot);
		LoadIcon("quickslot.png", ref EquipmentPanel.quickSlot);
		LoadIcon("lightenedslot.png", ref EquipmentPanel.lightenedSlot);
		LoadIcon("background.png", ref EquipmentPanel.background);
	}

	internal static void LoadIcon(string filename, ref Sprite icon)
	{
		Texture2D tex = new Texture2D(2, 2);
		if (LoadTexture(filename, ref tex))
		{
			icon = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), Vector2.zero);
		}
		else
		{
			Object.Destroy(tex);
		}
	}

	internal static bool LoadTextureFromConfigDirectory(string filename, ref Texture2D tex)
	{
		string path = Path.Combine(configDirectory, filename);
		if (!File.Exists(path))
		{
			return false;
		}
		LogInfo("Loaded image from config folder: " + filename);
		return UiImages.LoadImage(tex, File.ReadAllBytes(path));
	}

	internal static bool LoadTexture(string filename, ref Texture2D tex)
	{
		if (LoadTextureFromConfigDirectory(filename, ref tex))
		{
			return true;
		}
		tex.name = Path.GetFileNameWithoutExtension(filename);
		var data = GetEmbeddedFileData(filename);
		return data != null && UiImages.LoadImage(tex, data);
	}

	internal static byte[] GetEmbeddedFileData(string filename)
	{
		using var stream = typeof(ExtraSlots).Assembly.GetManifestResourceStream("ExtraSlots.assets." + filename);
		if (stream == null) return null;
		using var reader = new BinaryReader(stream);
		return reader.ReadBytes((int)stream.Length);
	}

	internal static bool IsAwaitingForSlotsUpdate()
	{
		return instance.slotsUpdater != null;
	}

	internal void StartSlotsUpdateNextFrame()
	{
		if (API.IsReady() && !IsAwaitingForSlotsUpdate())
		{
			slotsUpdater = UpdateSlotsNextFrame();
			host.StartCoroutine(slotsUpdater);
		}
	}

	private IEnumerator UpdateSlotsNextFrame()
	{
		yield return waitForFrame;
		slotsUpdater = null;
		if (API.IsReady()) API.UpdateSlots();
	}

	internal static void CancelPendingUpdate()
	{
		if (instance?.slotsUpdater == null) return;
		instance.host.StopCoroutine(instance.slotsUpdater);
		instance.slotsUpdater = null;
	}
}
