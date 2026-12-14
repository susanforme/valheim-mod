// Adapted from PlantEasily 2.3.1, Copyright © Advize 2022. See Modules.md.
using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne.Planting;

internal enum GridSnappingStyle
{
	Intelligent,
	Legacy
}
internal enum HarvestStyle
{
	LikeResources,
	AllResources
}
internal enum ReplantStyle
{
	HarvestedCrop,
	SelectedCrop
}
internal enum CostDisplayStyle
{
	TotalCount,
	FullCost
}
internal enum CostDisplayLocation
{
	LeftSide,
	RightSide
}
internal static class ConfigEventHandlers
{
	internal static void GridSizeChanged(object sender, EventArgs e)
	{
		if (!Settings.Dedicated) GhostGrid.ResizeGrid();
	}

	internal static void KeybindsChanged(object sender, EventArgs e)
	{
		KeyHintPatches.UpdateKeyHintText();
	}

	internal static void GridSpacingChanged(object sender, EventArgs e)
	{
		if (!Settings.Dedicated) GhostGrid.ResizeGrid();
	}

	internal static void GridColorChanged(object sender, EventArgs e)
	{
		if ((bool)GhostGrid.DirectionRenderer)
		{
			GhostGrid.LineRenderers[0].startColor = ModContext.config.RowStartColor;
			GhostGrid.LineRenderers[0].endColor = ModContext.config.RowEndColor;
			GhostGrid.LineRenderers[1].startColor = ModContext.config.ColumnStartColor;
			GhostGrid.LineRenderers[1].endColor = ModContext.config.ColumnEndColor;
			GhostGrid.LineRenderers[2].startColor = ModContext.config.SnapStartColor;
			GhostGrid.LineRenderers[2].endColor = ModContext.config.SnapEndColor;
		}
	}
}
internal sealed class ModConfig
{
	// Input only selects a grid within the server cap or opts out of an allowed feature.
	private bool suspended, skipSnap, skipReplant;
	private int selectedRows, selectedColumns;

	internal void ResetInput()
	{
		suspended = skipSnap = skipReplant = false;
		selectedRows = selectedColumns = 0;
	}
	private readonly ConfigEntry<KeyboardShortcut> enableModKey;
	private readonly ConfigEntry<KeyboardShortcut> enableSnappingKey;
	private readonly ConfigEntry<KeyboardShortcut> toggleAutoReplantKey;
	private readonly ConfigEntry<KeyboardShortcut> increaseXKey;
	private readonly ConfigEntry<KeyboardShortcut> increaseYKey;
	private readonly ConfigEntry<KeyboardShortcut> decreaseXKey;
	private readonly ConfigEntry<KeyboardShortcut> decreaseYKey;
	private readonly ConfigEntry<KeyboardShortcut> keyboardModifierKey;
	private readonly ConfigEntry<KeyboardShortcut> gamepadModifierKey;
	private readonly ConfigEntry<KeyboardShortcut> keyboardHarvestModifierKey;
	private readonly ConfigEntry<bool> preventPartialPlanting;
	private readonly ConfigEntry<bool> preventInvalidPlanting;
	private readonly ConfigEntry<bool> useStamina;
	private readonly ConfigEntry<bool> useDurability;
	private readonly ConfigEntry<bool> modActive;
	private readonly ConfigEntry<bool> snapActive;
	private readonly ConfigEntry<int> rows;
	private readonly ConfigEntry<int> columns;
	private readonly ConfigEntry<bool> randomizeRotation;
	private readonly ConfigEntry<bool> enableScatter;
	private readonly ConfigEntry<float> positionScatterRadius;
	private readonly ConfigEntry<float> rotationScatterAngle;
	private readonly ConfigEntry<bool> enableDebugMessages;
	private readonly ConfigEntry<bool> globallyAlignGridDirections;
	private readonly ConfigEntry<bool> minimizeGridSpacing;
	private readonly ConfigEntry<GridSnappingStyle> gridSnappingStyle;
	private readonly ConfigEntry<bool> forceAltPlacement;
	private readonly ConfigEntry<bool> preferCardinalSnapping;
	private readonly ConfigEntry<float> extraCropSpacing;
	private readonly ConfigEntry<float> extraSaplingSpacing;
	private readonly ConfigEntry<bool> enableBulkHarvest;
	private readonly ConfigEntry<HarvestStyle> harvestStyle;
	private readonly ConfigEntry<float> harvestRadius;
	private readonly ConfigEntry<bool> replantOnHarvest;
	private readonly ConfigEntry<ReplantStyle> replantStyle;
	private readonly ConfigEntry<int> maxConcurrentPlacements;
	private readonly ConfigEntry<int> ghostUpdateBatchSize;
	private readonly ConfigEntry<int> bulkPlantingBatchSize;
	private readonly ConfigEntry<bool> preventOverlappingPlacements;
	private readonly ConfigEntry<float> defaultGridSpacing;
	private readonly ConfigEntry<bool> showCost;
	private readonly ConfigEntry<CostDisplayStyle> costDisplayStyle;
	private readonly ConfigEntry<CostDisplayLocation> costDisplayLocation;
	private readonly ConfigEntry<bool> showHUDKeyHints;
	private readonly ConfigEntry<bool> showHoverKeyHints;
	private readonly ConfigEntry<bool> showHoverReplantHint;
	private readonly ConfigEntry<bool> showGhostsDuringPlacement;
	private readonly ConfigEntry<bool> showGridDirections;
	private readonly ConfigEntry<bool> showSnapDirection;
	private readonly ConfigEntry<bool> highlightRootPlacementGhost;
	private readonly ConfigEntry<Color> rootGhostHighlightColor;
	private readonly ConfigEntry<Color> rowStartColor;
	private readonly ConfigEntry<Color> rowEndColor;
	private readonly ConfigEntry<Color> columnStartColor;
	private readonly ConfigEntry<Color> columnEndColor;
	private readonly ConfigEntry<Color> snapStartColor;
	private readonly ConfigEntry<Color> snapEndColor;

	internal KeyboardShortcut EnableModKey => enableModKey.Value;

	internal KeyboardShortcut EnableSnappingKey => enableSnappingKey.Value;

	internal KeyboardShortcut ToggleAutoReplantKey => toggleAutoReplantKey.Value;

	internal KeyCode IncreaseXKey => increaseXKey.Value.MainKey;

	internal KeyCode IncreaseYKey => increaseYKey.Value.MainKey;

	internal KeyCode DecreaseXKey => decreaseXKey.Value.MainKey;

	internal KeyCode DecreaseYKey => decreaseYKey.Value.MainKey;

	internal KeyCode KeyboardModifierKey => keyboardModifierKey.Value.MainKey;

	internal KeyCode GamepadModifierKey => gamepadModifierKey.Value.MainKey;

	internal KeyCode KeyboardHarvestModifierKey => keyboardHarvestModifierKey.Value.MainKey;

	internal bool PreventPartialPlanting => preventPartialPlanting.Value;

	internal bool PreventInvalidPlanting => preventInvalidPlanting.Value;

	internal bool UseStamina => useStamina.Value;

	internal bool UseDurability => useDurability.Value;

	internal bool ModActive
	{
		get => Settings.Ready && modActive.Value && !suspended;
		set
		{
			if (Settings.Remote) suspended = !value;
			else modActive.Value = value;
		}
	}

	internal bool SnapActive
	{
		get => snapActive.Value && !skipSnap;
		set
		{
			if (Settings.Remote) skipSnap = !value;
			else snapActive.Value = value;
		}
	}

	internal int Rows
	{
		get => Mathf.Clamp(selectedRows > 0 ? selectedRows : rows.Value, 1, MaxConcurrentPlacements);
		set
		{
			int count = Mathf.Clamp(value, 1, MaxConcurrentPlacements);
			if (Settings.Remote)
			{
				selectedRows = count;
				GhostGrid.ResizeGrid();
			}
			else rows.Value = count;
		}
	}

	internal int Columns
	{
		get => Mathf.Clamp(selectedColumns > 0 ? selectedColumns : columns.Value, 1, MaxConcurrentPlacements);
		set
		{
			int count = Mathf.Clamp(value, 1, MaxConcurrentPlacements);
			if (Settings.Remote)
			{
				selectedColumns = count;
				GhostGrid.ResizeGrid();
			}
			else columns.Value = count;
		}
	}

	internal bool RandomizeRotation => randomizeRotation.Value;

	internal bool EnableDebugMessages => enableDebugMessages.Value;

	internal bool GloballyAlignGridDirections => globallyAlignGridDirections.Value;

	internal bool MinimizeGridSpacing => minimizeGridSpacing.Value;

	internal GridSnappingStyle GridSnappingStyle => gridSnappingStyle.Value;

	internal bool ForceAltPlacement => forceAltPlacement.Value;

	internal bool PreferCardinalSnapping => preferCardinalSnapping.Value;

	internal float ExtraCropSpacing => extraCropSpacing.Value;

	internal float ExtraSaplingSpacing => extraSaplingSpacing.Value;

	internal bool EnableBulkHarvest => enableBulkHarvest.Value;

	internal HarvestStyle HarvestStyle => harvestStyle.Value;

	internal float HarvestRadius => harvestRadius.Value;

	internal bool AllowReplant => Settings.Ready && modActive.Value && replantOnHarvest.Value;

	internal bool ReplantOnHarvest
	{
		get => replantOnHarvest.Value && !skipReplant;
		set
		{
			if (Settings.Remote) skipReplant = !value;
			else replantOnHarvest.Value = value;
		}
	}

	internal ReplantStyle ReplantStyle => replantStyle.Value;

	internal int MaxConcurrentPlacements => maxConcurrentPlacements.Value;

	internal int GhostUpdateBatchSize => ghostUpdateBatchSize.Value;

	internal int BulkPlantingBatchSize => bulkPlantingBatchSize.Value;

	internal bool PreventOverlappingPlacements => preventOverlappingPlacements.Value;

	internal float DefaultGridSpacing => defaultGridSpacing.Value;

	internal bool ShowCost => showCost.Value;

	internal CostDisplayStyle CostDisplayStyle => costDisplayStyle.Value;

	internal CostDisplayLocation CostDisplayLocation => costDisplayLocation.Value;

	internal bool ShowHUDKeyHints => showHUDKeyHints.Value;

	internal bool ShowHoverKeyHints => showHoverKeyHints.Value;

	internal bool ShowHoverReplantHint => showHoverReplantHint.Value;

	internal bool ShowGhostsDuringPlacement => showGhostsDuringPlacement.Value;

	internal bool ShowGridDirections => showGridDirections.Value;

	internal bool ShowSnapDirection => showSnapDirection.Value;

	internal bool HighlightRootPlacementGhost => highlightRootPlacementGhost.Value;

	internal Color RootGhostHighlightColor => rootGhostHighlightColor.Value;

	internal Color RowStartColor => rowStartColor.Value;

	internal Color RowEndColor => rowEndColor.Value;

	internal Color ColumnStartColor => columnStartColor.Value;

	internal Color ColumnEndColor => columnEndColor.Value;

	internal Color SnapStartColor => snapStartColor.Value;

	internal Color SnapEndColor => snapEndColor.Value;
	internal ModConfig()
	{
		enableModKey = Settings.Module("Planting - Controls", "EnableModKey", new KeyboardShortcut(KeyCode.F8), Loc.T("Planting.Planting_shortcuts"), Loc.T("Planting.Enable_Mod_Key"),
			Loc.T("config.Planting.EnableModKey.help"), local: true);
		enableSnappingKey = Settings.Module("Planting - Controls", "EnableSnappingKey", new KeyboardShortcut(KeyCode.F10), Loc.T("Planting.Planting_shortcuts"), Loc.T("SnapModule.Toggle_Grid_Snap_Mode"),
			Loc.T("config.Planting.EnableSnappingKey.help"), local: true);
		toggleAutoReplantKey = Settings.Module("Planting - Controls", "ToggleAutoReplantKey", new KeyboardShortcut(KeyCode.F6), Loc.T("Planting.Planting_shortcuts"), Loc.T("Planting.Toggle_Auto_Replant_Key"),
			Loc.T("config.Planting.ToggleAutoReplantKey.help"), local: true);
		increaseXKey = Settings.Module("Planting - Controls", "IncreaseXKey", new KeyboardShortcut(KeyCode.RightArrow), Loc.T("Planting.Planting_shortcuts"), Loc.T("Planting.Increase_XKey"),
			Loc.T("config.Planting.IncreaseXKey.help"), local: true);
		increaseYKey = Settings.Module("Planting - Controls", "IncreaseYKey", new KeyboardShortcut(KeyCode.UpArrow), Loc.T("Planting.Planting_shortcuts"), Loc.T("Planting.Increase_YKey"),
			Loc.T("config.Planting.IncreaseYKey.help"), local: true);
		decreaseXKey = Settings.Module("Planting - Controls", "DecreaseXKey", new KeyboardShortcut(KeyCode.LeftArrow), Loc.T("Planting.Planting_shortcuts"), Loc.T("Planting.Decrease_XKey"),
			Loc.T("config.Planting.DecreaseXKey.help"), local: true);
		decreaseYKey = Settings.Module("Planting - Controls", "DecreaseYKey", new KeyboardShortcut(KeyCode.DownArrow), Loc.T("Planting.Planting_shortcuts"), Loc.T("Planting.Decrease_YKey"),
			Loc.T("config.Planting.DecreaseYKey.help"), local: true);
		keyboardModifierKey = Settings.Module("Planting - Controls", "KeyboardModifierKey", new KeyboardShortcut(KeyCode.RightControl), Loc.T("Planting.Planting_shortcuts"), Loc.T("Planting.Keyboard_Modifier_Key"),
			Loc.T("config.Planting.KeyboardModifierKey.help"), local: true);
		gamepadModifierKey = Settings.Module("Planting - Controls", "GamepadModifierKey", new KeyboardShortcut(KeyCode.JoystickButton4), Loc.T("Planting.Planting_shortcuts"), Loc.T("Planting.Gamepad_Modifier_Key"),
			Loc.T("config.Planting.KeyboardModifierKey.help"), local: true);
		keyboardHarvestModifierKey = Settings.Module("Planting - Controls", "KeyboardHarvestModifierKey", new KeyboardShortcut(KeyCode.LeftShift), Loc.T("Planting.Planting_shortcuts"), Loc.T("Planting.Keyboard_Harvest_Modifier_Key"),
			Loc.T("config.Planting.KeyboardHarvestModifierKey.help"), local: true);
		preventPartialPlanting = Settings.Module("Planting - Difficulty", "PreventPartialPlanting", false, Loc.T("Planting.Planting_restrictions_and_costs"), Loc.T("Planting.Prevent_Partial_Planting"),
			Loc.T("config.Planting.PreventPartialPlanting.help"));
		preventInvalidPlanting = Settings.Module("Planting - Difficulty", "PreventInvalidPlanting", true, Loc.T("Planting.Planting_restrictions_and_costs"), Loc.T("Planting.Prevent_Invalid_Planting"),
			Loc.T("config.Planting.PreventInvalidPlanting.help"));
		useStamina = Settings.Module("Planting - Difficulty", "UseStamina", true, Loc.T("Planting.Planting_restrictions_and_costs"), Loc.T("Planting.Use_Stamina"),
			Loc.T("config.Planting.UseStamina.help"));
		useDurability = Settings.Module("Planting - Difficulty", "UseDurability", true, Loc.T("Planting.Planting_restrictions_and_costs"), Loc.T("Planting.Use_Durability"),
			Loc.T("config.Planting.UseDurability.help"));
		modActive = Settings.Module("Planting - General", "ModActive", true, Loc.T("InputPatches.Grid_planting"), Loc.T("Planting.Mod_Active"),
			Loc.T("config.Planting.ModActive.help"));
		snapActive = Settings.Module("Planting - General", "SnapActive", true, Loc.T("InputPatches.Grid_planting"), Loc.T("Planting.Snap_Active"),
			Loc.T("config.Planting.SnapActive.help"));
		rows = Settings.Module("Planting - General", "Rows", 2, Loc.T("InputPatches.Grid_planting"), Loc.T("Planting.Rows"),
			Loc.T("config.Planting.Rows.help"), range: new AcceptableValueRange<int>(1, 10000));
		columns = Settings.Module("Planting - General", "Columns", 2, Loc.T("InputPatches.Grid_planting"), Loc.T("Planting.Columns"),
			Loc.T("config.Planting.Columns.help"), range: new AcceptableValueRange<int>(1, 10000));
		randomizeRotation = Settings.Module("Planting - General", "RandomizeRotation", true, Loc.T("InputPatches.Grid_planting"), Loc.T("Planting.Randomize_Rotation"),
			Loc.T("config.Planting.RandomizeRotation.help"));
		enableScatter = Settings.Module("Planting - General", "EnableScatter", true, Loc.T("InputPatches.Grid_planting"), Loc.T("Planting.Enable_Scatter"),
			Loc.T("config.Planting.EnableScatter.help"));
		positionScatterRadius = Settings.Module("Planting - General", "PositionScatterRadius", 0f, Loc.T("InputPatches.Grid_planting"), Loc.T("Planting.Position_Scatter_Radius"),
			Loc.T("config.Planting.PositionScatterRadius.help"));
		rotationScatterAngle = Settings.Module("Planting - General", "RotationScatterAngle", 0f, Loc.T("InputPatches.Grid_planting"), Loc.T("Planting.Rotation_Scatter_Angle"),
			Loc.T("config.Planting.RotationScatterAngle.help"));
		enableDebugMessages = Settings.Module("Planting - General", "EnableDebugMessages", false, Loc.T("InputPatches.Grid_planting"), Loc.T("Planting.Enable_Debug_Messages"),
			Loc.T("config.Planting.EnableDebugMessages.help"), local: true);
		globallyAlignGridDirections = Settings.Module("Planting - Grid", "GloballyAlignGridDirections", true, Loc.T("Planting.Spacing_and_snapping"), Loc.T("Planting.Globally_Align_Grid_Directions"),
			Loc.T("config.Planting.GloballyAlignGridDirections.help"));
		minimizeGridSpacing = Settings.Module("Planting - Grid", "MinimizeGridSpacing", false, Loc.T("Planting.Spacing_and_snapping"), Loc.T("Planting.Minimize_Grid_Spacing"),
			Loc.T("config.Planting.MinimizeGridSpacing.help"));
		gridSnappingStyle = Settings.Module("Planting - Grid", "GridSnappingStyle", GridSnappingStyle.Intelligent, Loc.T("Planting.Spacing_and_snapping"), Loc.T("Planting.Grid_Snapping_Style"),
			Loc.T("config.Planting.GridSnappingStyle.help"));
		forceAltPlacement = Settings.Module("Planting - Grid", "ForceAltPlacement", false, Loc.T("Planting.Spacing_and_snapping"), Loc.T("Planting.Force_Alt_Placement"),
			Loc.T("config.Planting.ForceAltPlacement.help"));
		preferCardinalSnapping = Settings.Module("Planting - Grid", "PreferCardinalSnapping", false, Loc.T("Planting.Spacing_and_snapping"), Loc.T("Planting.Prefer_Cardinal_Snapping"),
			Loc.T("config.Planting.PreferCardinalSnapping.help"));
		extraCropSpacing = Settings.Module("Planting - Grid", "ExtraCropSpacing", 0f, Loc.T("Planting.Spacing_and_snapping"), Loc.T("Planting.Extra_Crop_Spacing"),
			Loc.T("config.Planting.ExtraCropSpacing.help"));
		extraSaplingSpacing = Settings.Module("Planting - Grid", "ExtraSaplingSpacing", 0f, Loc.T("Planting.Spacing_and_snapping"), Loc.T("Planting.Extra_Sapling_Spacing"),
			Loc.T("config.Planting.ExtraSaplingSpacing.help"));
		enableBulkHarvest = Settings.Module("Planting - Harvesting", "EnableBulkHarvest", true, Loc.T("Planting.Area_harvesting_and_replanting"), Loc.T("Planting.Enable_Bulk_Harvest"),
			Loc.T("config.Planting.EnableBulkHarvest.help"));
		harvestStyle = Settings.Module("Planting - Harvesting", "HarvestStyle", HarvestStyle.AllResources, Loc.T("Planting.Area_harvesting_and_replanting"), Loc.T("Planting.Harvest_Style"),
			Loc.T("config.Planting.HarvestStyle.help"));
		harvestRadius = Settings.Module("Planting - Harvesting", "HarvestRadius", 3f, Loc.T("Planting.Area_harvesting_and_replanting"), Loc.T("Planting.Harvest_Radius"),
			Loc.T("config.Planting.HarvestRadius.help"), range: new AcceptableValueRange<float>(0f, 100f));
		replantOnHarvest = Settings.Module("Planting - Harvesting", "ReplantOnHarvest", false, Loc.T("Planting.Area_harvesting_and_replanting"), Loc.T("Planting.Replant_On_Harvest"),
			Loc.T("config.Planting.ReplantOnHarvest.help"));
		replantStyle = Settings.Module("Planting - Harvesting", "ReplantStyle", ReplantStyle.HarvestedCrop, Loc.T("Planting.Area_harvesting_and_replanting"), Loc.T("Planting.Replant_Style"),
			Loc.T("config.Planting.ReplantStyle.help"));
		maxConcurrentPlacements = Settings.Module("Planting - Performance", "MaxConcurrentPlacements", 500, Loc.T("Planting.Grid_size_and_performance"), Loc.T("Planting.Max_Concurrent_Placements"),
			Loc.T("config.Planting.MaxConcurrentPlacements.help"), range: new AcceptableValueRange<int>(2, 10000));
		ghostUpdateBatchSize = Settings.Module("Planting - Performance", "GhostUpdateBatchSize", 20, Loc.T("Planting.Grid_size_and_performance"), Loc.T("Planting.Ghost_Update_Batch_Size"),
			Loc.T("config.Planting.GhostUpdateBatchSize.help"), local: true, range: new AcceptableValueRange<int>(1, 10000));
		bulkPlantingBatchSize = Settings.Module("Planting - Performance", "BulkPlantingBatchSize", 2, Loc.T("Planting.Grid_size_and_performance"), Loc.T("Planting.Bulk_Planting_Batch_Size"),
			Loc.T("config.Planting.BulkPlantingBatchSize.help"), range: new AcceptableValueRange<int>(2, 10000));
		preventOverlappingPlacements = Settings.Module("Planting - Pickables", "PreventOverlappingPlacements", true, Loc.T("Planting.Pickable_spacing"), Loc.T("Planting.Prevent_Overlapping_Placements"),
			Loc.T("config.Planting.PreventOverlappingPlacements.help"));
		defaultGridSpacing = Settings.Module("Planting - Pickables", "DefaultGridSpacing", 1f, Loc.T("Planting.Pickable_spacing"), Loc.T("Planting.Default_Grid_Spacing"),
			Loc.T("config.Planting.DefaultGridSpacing.help"), range: new AcceptableValueRange<float>(0.01f, 100f));
		showCost = Settings.Module("Planting - UI", "ShowCost", true, Loc.T("Planting.Planting_interface"), Loc.T("Planting.Show_Cost"),
			Loc.T("config.Planting.ShowCost.help"), local: true);
		costDisplayStyle = Settings.Module("Planting - UI", "CostDisplayStyle", CostDisplayStyle.TotalCount, Loc.T("Planting.Planting_interface"), Loc.T("Planting.Cost_Display_Style"),
			Loc.T("config.Planting.CostDisplayStyle.help"), local: true);
		costDisplayLocation = Settings.Module("Planting - UI", "CostDisplayLocation", CostDisplayLocation.RightSide, Loc.T("Planting.Planting_interface"), Loc.T("Planting.Cost_Display_Location"),
			Loc.T("config.Planting.CostDisplayLocation.help"), local: true);
		showHUDKeyHints = Settings.Module("Planting - UI", "ShowHUDKeyHints", true, Loc.T("Planting.Planting_interface"), Loc.T("Planting.Show_HUDKey_Hints"),
			Loc.T("config.Planting.ShowHUDKeyHints.help"), local: true);
		showHoverKeyHints = Settings.Module("Planting - UI", "ShowHoverKeyHints", true, Loc.T("Planting.Planting_interface"), Loc.T("Planting.Show_Hover_Key_Hints"),
			Loc.T("config.Planting.ShowHoverKeyHints.help"), local: true);
		showHoverReplantHint = Settings.Module("Planting - UI", "ShowHoverReplantHint", true, Loc.T("Planting.Planting_interface"), Loc.T("Planting.Show_Hover_Replant_Hint"),
			Loc.T("config.Planting.ShowHoverReplantHint.help"), local: true);
		showGhostsDuringPlacement = Settings.Module("Planting - UI", "ShowGhostsDuringPlacement", true, Loc.T("Planting.Planting_interface"), Loc.T("Planting.Show_Ghosts_During_Placement"),
			Loc.T("config.Planting.ShowGhostsDuringPlacement.help"), local: true);
		showGridDirections = Settings.Module("Planting - UI", "ShowGridDirections", true, Loc.T("Planting.Planting_interface"), Loc.T("Planting.Show_Grid_Directions"),
			Loc.T("config.Planting.ShowGridDirections.help"), local: true);
		showSnapDirection = Settings.Module("Planting - UI", "ShowSnapDirection", true, Loc.T("Planting.Planting_interface"), Loc.T("Planting.Show_Snap_Direction"),
			Loc.T("config.Planting.ShowSnapDirection.help"), local: true);
		highlightRootPlacementGhost = Settings.Module("Planting - UI", "HighlightRootGhost", true, Loc.T("Planting.Planting_interface"), Loc.T("Planting.Highlight_Root_Ghost"),
			Loc.T("config.Planting.HighlightRootGhost.help"), local: true);
		rootGhostHighlightColor = Settings.Module("Planting - UI", "RootGhostHighlightColor", Color.green, Loc.T("Planting.Grid_colors"), Loc.T("Planting.Root_Ghost_Highlight_Color"),
			Loc.T("config.Planting.RootGhostHighlightColor.help"), local: true);
		rowStartColor = Settings.Module("Planting - UI", "RowStartColor", Color.blue, Loc.T("Planting.Grid_colors"), Loc.T("Planting.Row_Start_Color"),
			Loc.T("config.Planting.RowStartColor.help"), local: true);
		rowEndColor = Settings.Module("Planting - UI", "RowEndColor", Color.cyan, Loc.T("Planting.Grid_colors"), Loc.T("Planting.Row_End_Color"),
			Loc.T("config.Planting.RowEndColor.help"), local: true);
		columnStartColor = Settings.Module("Planting - UI", "ColumnStartColor", Color.green, Loc.T("Planting.Grid_colors"), Loc.T("Planting.Column_Start_Color"),
			Loc.T("config.Planting.ColumnStartColor.help"), local: true);
		columnEndColor = Settings.Module("Planting - UI", "ColumnEndColor", Color.yellow, Loc.T("Planting.Grid_colors"), Loc.T("Planting.Column_End_Color"),
			Loc.T("config.Planting.ColumnEndColor.help"), local: true);
		snapStartColor = Settings.Module("Planting - UI", "SnapStartColor", Color.red, Loc.T("Planting.Grid_colors"), Loc.T("Planting.Snap_Start_Color"),
			Loc.T("config.Planting.SnapStartColor.help"), local: true);
		snapEndColor = Settings.Module("Planting - UI", "SnapEndColor", Color.magenta, Loc.T("Planting.Grid_colors"), Loc.T("Planting.Snap_End_Color"),
			Loc.T("config.Planting.SnapEndColor.help"), local: true);
		RegisterSpacing();
		if (Settings.Dedicated) return;
		modActive.SettingChanged += (_, _) => {
			if (Player.m_localPlayer && ModUtils.HoldingCultivator)
				Player.m_localPlayer.SetupPlacementGhost();
		};
		extraCropSpacing.SettingChanged += ConfigEventHandlers.GridSpacingChanged;
		extraSaplingSpacing.SettingChanged += ConfigEventHandlers.GridSpacingChanged;
		defaultGridSpacing.SettingChanged += ConfigEventHandlers.GridSpacingChanged;
		minimizeGridSpacing.SettingChanged += ConfigEventHandlers.GridSpacingChanged;
		rows.SettingChanged += (_, _) => { selectedRows = 0; GhostGrid.ResizeGrid(); };
		columns.SettingChanged += (_, _) => { selectedColumns = 0; GhostGrid.ResizeGrid(); };
		maxConcurrentPlacements.SettingChanged += ConfigEventHandlers.GridSizeChanged;
		increaseXKey.SettingChanged += ConfigEventHandlers.KeybindsChanged;
		increaseYKey.SettingChanged += ConfigEventHandlers.KeybindsChanged;
		decreaseXKey.SettingChanged += ConfigEventHandlers.KeybindsChanged;
		decreaseYKey.SettingChanged += ConfigEventHandlers.KeybindsChanged;
		keyboardModifierKey.SettingChanged += ConfigEventHandlers.KeybindsChanged;
		gamepadModifierKey.SettingChanged += ConfigEventHandlers.KeybindsChanged;
		keyboardHarvestModifierKey.SettingChanged += ConfigEventHandlers.KeybindsChanged;
		showGridDirections.SettingChanged += delegate
		{
			GhostGrid.DirectionRenderer?.SetActive(value: false);
		};
		rowStartColor.SettingChanged += ConfigEventHandlers.GridColorChanged;
		rowEndColor.SettingChanged += ConfigEventHandlers.GridColorChanged;
		columnStartColor.SettingChanged += ConfigEventHandlers.GridColorChanged;
		columnEndColor.SettingChanged += ConfigEventHandlers.GridColorChanged;
		snapStartColor.SettingChanged += ConfigEventHandlers.GridColorChanged;
		snapEndColor.SettingChanged += ConfigEventHandlers.GridColorChanged;
	}

	private readonly Dictionary<string, ConfigEntry<float>> spacing = new Dictionary<string, ConfigEntry<float>>();
	private readonly Dictionary<string, float> customSpacing = new Dictionary<string, float>();

	internal float Spacing(string prefab) => spacing.TryGetValue(prefab, out var entry)
		? entry.Value : customSpacing.TryGetValue(prefab, out var distance) ? distance : DefaultGridSpacing;

	// All peers register exactly the same settings before ZNetScene or ServerSync starts.
	private void RegisterSpacing()
	{
		void Add(string prefab, string name, float distance)
		{
			var entry = Settings.Module("Planting - Pickables", prefab + " GridSpacing", distance, Loc.T("Planting.Pickable_spacing"),
				Loc.T("planting.spacing", name), Loc.T("planting.distance", name), range: new AcceptableValueRange<float>(0.01f, 100f));
			entry.SettingChanged += ConfigEventHandlers.GridSpacingChanged;
			spacing.Add(prefab, entry);
		}
		Add("Pickable_Dandelion", Loc.T("Planting.Dandelion"), 0.75f);
		Add("Pickable_Fiddlehead", Loc.T("Planting.Pickable_Fiddlehead"), 1f);
		Add("Pickable_Mushroom", Loc.T("Planting.Pickable_Mushroom"), 0.5f);
		Add("Pickable_Mushroom_blue", Loc.T("Planting.Pickable_Mushroom_blue"), 0.5f);
		Add("Pickable_Mushroom_yellow", Loc.T("Planting.Pickable_Mushroom_yellow"), 0.5f);
		Add("Pickable_SmokePuff", Loc.T("Planting.Pickable_Smoke_Puff"), 1f);
		Add("Pickable_Thistle", Loc.T("Planting.Pickable_Thistle"), 0.75f);
		Add("BlueberryBush", Loc.T("shared.Blueberry_Bush"), 1.5f);
		Add("RaspberryBush", Loc.T("Planting.Raspberry_Bush"), 1.5f);
		Add("CloudberryBush", Loc.T("shared.Cloudberry_Bush"), 1f);
		Add("LingonberryBush", Loc.T("shared.Lingonberry_Bush"), 1.5f);
		var extra = Settings.Module("Planting - Pickables", "AdditionalSpacing", "", Loc.T("Planting.Pickable_spacing"),
			Loc.T("Planting.Other_pickable_spacing"), Loc.T("Planting.Set_spacing_in_meters_for_modded_pickables"));
		void Parse()
		{
			customSpacing.Clear();
			foreach (var spec in extra.Value.Split(','))
			{
				var pair = spec.Split('=');
				if (pair.Length == 2 && float.TryParse(pair[1], NumberStyles.Float, CultureInfo.InvariantCulture,
					out var distance) && distance >= 0.01f && distance <= 100f)
					customSpacing[pair[0].Trim()] = distance;
			}
		}
		Parse();
		extra.SettingChanged += (_, _) => Parse();
		extra.SettingChanged += ConfigEventHandlers.GridSpacingChanged;
	}
	internal bool TryGetScatterRadius(out float radius)
	{
		radius = positionScatterRadius.Value;
		if (enableScatter.Value)
		{
			return radius != 0f;
		}
		return false;
	}

	internal bool TryGetScatterAngle(out float angle)
	{
		angle = rotationScatterAngle.Value;
		if (enableScatter.Value)
		{
			return angle != 0f;
		}
		return false;
	}
}
