using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using BepInEx.Configuration;
using Jotunn.Configs;
using Jotunn.Managers;
using PlanBuild.Blueprints;
using PlanBuild.Plans;
using PlanBuild.Utils;
using UnityEngine;

namespace PlanBuild;

internal static class Config
{
	public enum DefaultBuildMode
	{
		[AllInOne.LocalizedDescription("Config.value_Planned")] Planned,
		[AllInOne.LocalizedDescription("Config.value_Direct")] Direct
	}

	public static ConfigEntry<bool> AllowDirectBuildConfig;

	public static ConfigEntry<bool> AllowTerrainmodConfig;

	public static ConfigEntry<bool> AllowServerBlueprints;

	public static ConfigEntry<bool> AllowBlueprintRune;

	public static ConfigEntry<bool> AllowMarketHotkey;

	public static ConfigEntry<string> PlanBlacklistConfig;

	public static ConfigEntry<DefaultBuildMode> DefaultBuildModeConfig;

	public static ConfigEntry<bool> UnlimitedHealthConfig;

	public static ConfigEntry<float> RayDistanceConfig;

	public static ConfigEntry<float> TerrainSmoothConfig;

	public static ConfigEntry<float> CameraOffsetIncrementConfig;

	public static ConfigEntry<bool> InvertCameraOffsetScrollConfig;

	public static ConfigEntry<float> PlacementOffsetIncrementConfig;

	public static ConfigEntry<bool> InvertPlacementOffsetScrollConfig;

	public static ConfigEntry<float> SelectionIncrementConfig;

	public static ConfigEntry<bool> InvertSelectionScrollConfig;

	public static ConfigEntry<int> RotationIncrementConfig;

	public static ConfigEntry<bool> InvertRotationScrollConfig;

	public static ConfigEntry<float> SelectionConnectedMarginConfig;

	public static ConfigEntry<bool> ShowGridConfig;

	public static ConfigEntry<bool> TooltipEnabledConfig;

	public static ConfigEntry<Color> TooltipBackgroundConfig;

	public static ConfigEntry<bool> ShowMaterialCostConfig;

	public static ConfigEntry<string> BlueprintUndoQueueNameConfig;

	public static ConfigEntry<bool> AddPlayerNameConfig;

	public static ConfigEntry<string> MirrorOverridesConfig;

	public static ConfigEntry<string> BlueprintSearchDirectoryConfig;

	public static ConfigEntry<string> BlueprintSaveDirectoryConfig;

	public static ConfigEntry<KeyCode> MarketHotkeyConfig;

	public static ButtonConfig MarketHotkeyButton;

	public static ConfigEntry<KeyCode> ShiftModifierConfig;

	public static ButtonConfig ShiftModifierButton;

	public static ConfigEntry<KeyCode> CtrlModifierConfig;

	public static ButtonConfig CtrlModifierButton;

	public static ConfigEntry<KeyCode> ToggleConfig;

	public static ButtonConfig ToggleButton;

	public static ConfigEntry<KeyCode> AltModifierConfig;

	public static ButtonConfig AltModifierButton;

	public static ConfigEntry<KeyCode> MirrorConfig;

	public static ButtonConfig MirrorButton;

	public static ConfigEntry<bool> ShowAllPieces;

	public static ConfigEntry<float> RadiusConfig;

	public static ConfigEntry<bool> ShowParticleEffects;

	public static ConfigEntry<bool> ConfigTransparentGhostPlacement;

	public static ConfigEntry<Color> UnsupportedColorConfig;

	public static ConfigEntry<Color> SupportedPlanColorConfig;

	public static ConfigEntry<float> TransparencyConfig;

	public static ConfigEntry<Color> GlowColorConfig;

	public static bool DirectBuildDefault => DefaultBuildModeConfig.Value == DefaultBuildMode.Direct;

	// BepInEx keeps unbound entries until Bind. Seed only missing values, preserving
	// the original file and the local baseline used when disconnecting from a server.
	private static void ImportSettings()
	{
		string path = Path.Combine(Path.GetDirectoryName(AllInOne.Settings.File.ConfigFilePath), "marcopogo.PlanBuild.cfg");
		if (!File.Exists(path)) return;
		try
		{
			var old = new ConfigFile(path, false) { SaveOnConfigSet = false };
			var property = typeof(ConfigFile).GetProperty("OrphanedEntries", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
			if (property?.GetValue(old) is not IDictionary<ConfigDefinition, string> source ||
				property.GetValue(AllInOne.Settings.File) is not IDictionary<ConfigDefinition, string> target)
				throw new InvalidOperationException(Loc.T("Config.Could_not_read_legacy_setting"));
			foreach (var entry in source)
			{
				if (entry.Key.Section is not ("Server Settings" or "Blueprints" or "Directories" or "Keybindings" or "Plans" or "Visual")) continue;
				var key = AllInOne.Settings.Definition("Planning - " + entry.Key.Section, entry.Key.Key);
				if (!target.ContainsKey(key)) target.Add(key, entry.Value);
			}
		}
		catch (Exception e) { AllInOne.AllInOnePlugin.Log.LogWarning(Loc.T("Config.PlanBuild_settings_import_failed", e.Message)); }
	}

	internal static void Init()
	{
		ImportSettings();
		AllowBlueprintRune = AllInOne.Settings.Module("Planning - Server Settings", "Allow blueprint rune", true,
			Loc.T("Config.PlanBuild_Server_settings"), Loc.T("Config.Allow_usage_of_blueprint_rune_for_clients"), Loc.T("Config.Allow_the_blueprint_rune_Administrators_always_have"));
		AllowDirectBuildConfig = AllInOne.Settings.Module("Planning - Server Settings", "Allow direct build", false,
			Loc.T("Config.PlanBuild_Server_settings"), Loc.T("Config.Allow_direct_build"), Loc.T("Config.Allow_instant_building_without_resources_Administrators_always"));
		AllowTerrainmodConfig = AllInOne.Settings.Module("Planning - Server Settings", "Allow terrain tools", false,
			Loc.T("Config.PlanBuild_Server_settings"), Loc.T("Config.Allow_terrain_tools"), Loc.T("Config.Allow_terrain_tools_and_blueprint_terrain_data"));
		AllowServerBlueprints = AllInOne.Settings.Module("Planning - Server Settings", "Allow serverside blueprints", false,
			Loc.T("Config.PlanBuild_Server_settings"), Loc.T("Config.Allow_serverside_blueprints"), Loc.T("Config.Allow_sharing_of_blueprints_on_this_server"));
		AllowMarketHotkey = AllInOne.Settings.Module("Planning - Server Settings", "Allow clients to use the GUI toggle key", true,
			Loc.T("Config.PlanBuild_Server_settings"), Loc.T("Config.Allow_clients_to_use_the_GUI_toggle"), Loc.T("Config.Allow_opening_the_marketplace_via_shortcut_Administrators"));
		PlanBlacklistConfig = AllInOne.Settings.Module("Planning - Server Settings", "Excluded plan prefabs", "AltarPrefab,FloatingIslandMO",
			Loc.T("Config.PlanBuild_Server_settings"), Loc.T("Config.Excluded_plan_prefabs"), Loc.T("Config.Comma_separated_prefabs_excluded_from_planning_Administrators"));
		DefaultBuildModeConfig = AllInOne.Settings.Module("Planning - Blueprints", "Default build mode", DefaultBuildMode.Planned,
			Loc.T("Config.PlanBuild_Blueprints"), Loc.T("Config.Default_build_mode"), Loc.T("Config.Planned_places_plans_and_Direct_builds_immediately"), local: true);
		DefaultBuildModeConfig.SettingChanged += delegate
		{
			RecreateKeyHints();
		};
		UnlimitedHealthConfig = AllInOne.Settings.Module("Planning - Blueprints", "Unlimited health", false,
			Loc.T("Config.PlanBuild_Blueprints"), Loc.T("Config.Maximize_durability_when_building_directly"), Loc.T("Config.Set_Piece_health_to_its_maximum_value"));
		RayDistanceConfig = AllInOne.Settings.Module("Planning - Blueprints", "Place distance", 50f,
			Loc.T("Config.PlanBuild_Blueprints"), Loc.T("Config.Place_distance"), Loc.T("Config.Place_distance_while_using_the_Blueprint_Rune"), range: new AcceptableValueRange<float>(8f, 80f));
		TerrainSmoothConfig = AllInOne.Settings.Module("Planning - Blueprints", "Terrain smoothing", 0.5f,
			Loc.T("Config.PlanBuild_Blueprints"), Loc.T("Config.Terrain_smoothing"), Loc.T("Config.Smoothing_value_of_the_terrain_tool_when"), range: new AcceptableValueRange<float>(0f, 1f));
		CameraOffsetIncrementConfig = AllInOne.Settings.Module("Planning - Blueprints", "Camera offset increment", 2f,
			Loc.T("Config.PlanBuild_Blueprints"), Loc.T("Config.Camera_offset_increment"), Loc.T("Config.Camera_height_change_when_holding_the_camera"), local: true);
		InvertCameraOffsetScrollConfig = AllInOne.Settings.Module("Planning - Blueprints", "Invert camera offset scroll", false,
			Loc.T("Config.PlanBuild_Blueprints"), Loc.T("Config.Invert_camera_offset_scroll"), Loc.T("Config.Invert_the_direction_of_camera_offset_scrolling"), local: true);
		PlacementOffsetIncrementConfig = AllInOne.Settings.Module("Planning - Blueprints", "Placement offset increment", 0.1f,
			Loc.T("Config.PlanBuild_Blueprints"), Loc.T("Config.Placement_offset_increment"), Loc.T("Config.Placement_height_change_when_holding_the_modifier"), local: true);
		InvertPlacementOffsetScrollConfig = AllInOne.Settings.Module("Planning - Blueprints", "Invert placement height change scroll", false,
			Loc.T("Config.PlanBuild_Blueprints"), Loc.T("Config.Invert_placement_height_change_scroll"), Loc.T("Config.Invert_the_direction_of_placement_offset_scrolling"), local: true);
		SelectionIncrementConfig = AllInOne.Settings.Module("Planning - Blueprints", "Selection increment", 1f,
			Loc.T("Config.PlanBuild_Blueprints"), Loc.T("Config.Selection_increment"), Loc.T("Config.Selection_radius_increment_when_scrolling"), local: true);
		InvertSelectionScrollConfig = AllInOne.Settings.Module("Planning - Blueprints", "Invert selection scroll", false,
			Loc.T("Config.PlanBuild_Blueprints"), Loc.T("Config.Invert_selection_scroll"), Loc.T("Config.Invert_the_direction_of_selection_scrolling"), local: true);
		RotationIncrementConfig = AllInOne.Settings.Module("Planning - Blueprints", "Rotation increment", 5,
			Loc.T("Config.PlanBuild_Blueprints"), Loc.T("Config.Rotation_increment"), Loc.T("Config.Selection_rotation_increment_when_scrolling"), local: true);
		InvertRotationScrollConfig = AllInOne.Settings.Module("Planning - Blueprints", "Invert rotation scroll", false,
			Loc.T("Config.PlanBuild_Blueprints"), Loc.T("Config.Invert_rotation_scroll"), Loc.T("Config.Invert_the_direction_of_rotation_scrolling"), local: true);
		SelectionConnectedMarginConfig = AllInOne.Settings.Module("Planning - Blueprints", "Selection connected check margin", 0.01f,
			Loc.T("Config.PlanBuild_Blueprints"), Loc.T("Config.Selection_connected_check_margin"), Loc.T("Config.Distance_of_the_shell_used_to_check"));
		ShowGridConfig = AllInOne.Settings.Module("Planning - Blueprints", "Show the transform bound grid", false,
			Loc.T("Config.PlanBuild_Blueprints"), Loc.T("Config.Show_the_transform_bound_grid"), Loc.T("Config.Shows_a_grid_around_the_blueprints_bounds"), local: true);
		TooltipEnabledConfig = AllInOne.Settings.Module("Planning - Blueprints", "Tooltip enabled", true,
			Loc.T("Config.PlanBuild_Blueprints"), Loc.T("Config.Tooltip_enabled"), Loc.T("Config.Show_a_tooltip_with_a_bigger_thumbnail"), local: true);
		TooltipBackgroundConfig = AllInOne.Settings.Module("Planning - Blueprints", "Tooltip Color", new Color(0.13f, 0.13f, 0.13f, 0.65f),
			Loc.T("Config.PlanBuild_Blueprints"), Loc.T("Config.Tooltip_Color"), Loc.T("Config.Set_the_background_color_for_the_tooltip"), local: true);
		ShowMaterialCostConfig = AllInOne.Settings.Module("Planning - Blueprints", "Show material cost", true,
			Loc.T("Config.PlanBuild_Blueprints"), Loc.T("Config.Show_material_cost"), Loc.T("Config.Show_the_materials_needed_to_build_a"), local: true);
		BlueprintUndoQueueNameConfig = AllInOne.Settings.Module("Planning - Blueprints", "Undo queue name", "blueprintqueue",
			Loc.T("Config.PlanBuild_Blueprints"), Loc.T("Config.Undo_queue_name"), Loc.T("Config.Undo_queue_used_by_bp_undo_and"), local: true);
		AddPlayerNameConfig = AllInOne.Settings.Module("Planning - Blueprints", "Add player prefix to file name", true,
			Loc.T("Config.PlanBuild_Blueprints"), Loc.T("Config.Add_player_prefix_to_file_name"), Loc.T("Config.Add_your_current_player_profile_name_to"), local: true);
		MirrorOverridesConfig = AllInOne.Settings.Module("Planning - Blueprints", "Mirror rotation overrides", "",
			Loc.T("Config.PlanBuild_Blueprints"), Loc.T("Config.Mirror_rotation_overrides"), Loc.T("Config.Set_mirror_rotation_by_prefab_and_angle"));
		MirrorOverridesConfig.SettingChanged += delegate
		{
			BlueprintManager.OnMirrorOverridesChanged();
		};
		BlueprintSearchDirectoryConfig = AllInOne.Settings.Module("Planning - Directories", "Search directory", ".",
			Loc.T("Config.PlanBuild_Directories"), Loc.T("Config.Search_directory"), Loc.T("Config.Root_folder_for_recursive_blueprint_and_vbuild"), local: true);
		BlueprintSaveDirectoryConfig = AllInOne.Settings.Module("Planning - Directories", "Save directory", "BepInEx/config/PlanBuild/blueprints",
			Loc.T("Config.PlanBuild_Directories"), Loc.T("Config.Save_directory"), Loc.T("Config.Blueprint_save_folder_Relative_paths_start_at"), local: true);
		MarketHotkeyConfig = AllInOne.Settings.Module("Planning - Keybindings", "Blueprint Marketplace GUI toggle key", KeyCode.End,
			Loc.T("Config.PlanBuild_Key_bindings"), Loc.T("Config.Blueprint_Marketplace_GUI_toggle_key"), Loc.T("Config.Hotkey_to_show_the_blueprint_marketplace_GUI"), local: true);
		ShiftModifierConfig = AllInOne.Settings.Module("Planning - Keybindings", "ShiftModifier", KeyCode.LeftShift,
			Loc.T("Config.PlanBuild_Key_bindings"), Loc.T("Config.Shift_Modifier"), Loc.T("Config.First_modifier_key_to_change_behaviours_on"), local: true);
		CtrlModifierConfig = AllInOne.Settings.Module("Planning - Keybindings", "CtrlModifier", KeyCode.LeftControl,
			Loc.T("Config.PlanBuild_Key_bindings"), Loc.T("Config.Ctrl_Modifier"), Loc.T("Config.Second_modifier_key_to_change_behaviours_on"), local: true);
		AltModifierConfig = AllInOne.Settings.Module("Planning - Keybindings", "AltModifier", KeyCode.LeftAlt,
			Loc.T("Config.PlanBuild_Key_bindings"), Loc.T("Config.Alt_modifier"), Loc.T("Config.Third_modifier_key_to_change_behaviours_on"), local: true);
		ToggleConfig = AllInOne.Settings.Module("Planning - Keybindings", "Toggle", KeyCode.Q,
			Loc.T("Config.PlanBuild_Key_bindings"), Loc.T("Config.Toggle"), Loc.T("Config.Key_to_switch_between_modes_on_various"), local: true);
		MirrorConfig = AllInOne.Settings.Module("Planning - Keybindings", "Mirror", KeyCode.H,
			Loc.T("Config.PlanBuild_Key_bindings"), Loc.T("Config.Mirror"), Loc.T("Config.Press_to_mirror_the_preview_or_hold"), local: true);
		ShowAllPieces = AllInOne.Settings.Module("Planning - Plans", "Plan unknown pieces", false,
			Loc.T("Config.PlanBuild_Plans"), Loc.T("Config.Plan_unknown_pieces"), Loc.T("Config.Show_all_plans_even_for_pieces_you"));
		RadiusConfig = AllInOne.Settings.Module("Planning - Plans", "Plan totem build radius", 30f,
			Loc.T("Config.PlanBuild_Plans"), Loc.T("Config.Plan_totem_build_radius"), Loc.T("Config.Plan_totem_build_range"));
		ShowParticleEffects = AllInOne.Settings.Module("Planning - Plans", "Plan totem particle effects", true,
			Loc.T("Config.PlanBuild_Plans"), Loc.T("Config.Plan_totem_particle_effects"), Loc.T("Config.Show_particles_when_building_with_a_plan"), local: true);
		ShowAllPieces.SettingChanged += delegate
		{
			PlanManager.UpdateKnownRecipes();
		};
		ConfigTransparentGhostPlacement = AllInOne.Settings.Module("Planning - Visual", "Transparent Ghost Placement", true,
			Loc.T("Config.PlanBuild_Visuals"), Loc.T("Config.Transparent_Ghost_Placement"), Loc.T("Config.Apply_plan_shader_to_ghost_placement_currently"), local: true);
		UnsupportedColorConfig = AllInOne.Settings.Module("Planning - Visual", "Unsupported color", new Color(1f, 1f, 1f, 0.1f),
			Loc.T("Config.PlanBuild_Visuals"), Loc.T("Config.Unsupported_color"), Loc.T("Config.Color_of_unsupported_plan_pieces"), local: true);
		SupportedPlanColorConfig = AllInOne.Settings.Module("Planning - Visual", "Supported color", new Color(1f, 1f, 1f, 0.5f),
			Loc.T("Config.PlanBuild_Visuals"), Loc.T("Config.Supported_color"), Loc.T("Config.Color_of_supported_plan_pieces"), local: true);
		TransparencyConfig = AllInOne.Settings.Module("Planning - Visual", "Transparency", 0.3f,
			Loc.T("Config.PlanBuild_Visuals"), Loc.T("Config.Transparency"), Loc.T("Config.Additional_transparency_for_finer_control"), local: true, range: new AcceptableValueRange<float>(0f, 1f));
		GlowColorConfig = AllInOne.Settings.Module("Planning - Visual", "Plan totem glow color", Color.cyan,
			Loc.T("Config.PlanBuild_Visuals"), Loc.T("Config.Plan_totem_glow_color"), Loc.T("Config.Color_of_glowing_lines_on_the_plan"), local: true);
		RadiusConfig.SettingChanged += (_, _) => PlanTotem.UpdateRadii();
		RayDistanceConfig.SettingChanged += (_, _) => BlueprintManager.RefreshDistance();
		AllowServerBlueprints.SettingChanged += (_, _) => BlueprintSync.ClearServerCache();
		ConfigTransparentGhostPlacement.SettingChanged += UpdateGhostPlanPieceTextures;
		UnsupportedColorConfig.SettingChanged += UpdateAllPlanPieceTextures;
		SupportedPlanColorConfig.SettingChanged += UpdateAllPlanPieceTextures;
		TransparencyConfig.SettingChanged += UpdateAllPlanPieceTextures;
		GlowColorConfig.SettingChanged += UpdateAllPlanTotems;
		if (!AllInOne.Settings.Dedicated) CreateCustomButtons();
		CtrlModifierConfig.SettingChanged += delegate
		{
			RecreateKeyHints();
		};
		AltModifierConfig.SettingChanged += delegate
		{
			RecreateKeyHints();
		};
		ShiftModifierConfig.SettingChanged += delegate
		{
			RecreateKeyHints();
		};
	}

	private static void RecreateKeyHints()
	{
		if (AllInOne.Settings.Dedicated || BlueprintManager.LocalBlueprints == null) return;
		foreach (Blueprint item in BlueprintManager.LocalBlueprints.Values.Concat(BlueprintManager.TemporaryBlueprints.Values))
		{
			item.CreateKeyHint();
		}
		BlueprintAssets.CreateTerrainKeyHints();
	}

	private static void CreateCustomButtons()
	{
		MarketHotkeyButton = new ButtonConfig
		{
			Name = "GUIToggle",
			Config = MarketHotkeyConfig,
			ActiveInCustomGUI = true
		};
		InputManager.Instance.AddButton("marcopogo.PlanBuild", MarketHotkeyButton);
		ShiftModifierButton = new ButtonConfig
		{
			Name = "ShiftModifierButton",
			Config = ShiftModifierConfig
		};
		InputManager.Instance.AddButton("marcopogo.PlanBuild", ShiftModifierButton);
		CtrlModifierButton = new ButtonConfig
		{
			Name = "CtrlModifierButton",
			Config = CtrlModifierConfig
		};
		InputManager.Instance.AddButton("marcopogo.PlanBuild", CtrlModifierButton);
		AltModifierButton = new ButtonConfig
		{
			Name = "AltModifierButton",
			Config = AltModifierConfig
		};
		InputManager.Instance.AddButton("marcopogo.PlanBuild", AltModifierButton);
		ToggleButton = new ButtonConfig
		{
			Name = "ToggleButton",
			Config = ToggleConfig
		};
		InputManager.Instance.AddButton("marcopogo.PlanBuild", ToggleButton);
		MirrorButton = new ButtonConfig
		{
			Name = "MirrorButton",
			Config = MirrorConfig
		};
		InputManager.Instance.AddButton("marcopogo.PlanBuild", MirrorButton);
	}

	private static void UpdateGhostPlanPieceTextures(object sender, EventArgs e)
	{
		PlanManager.UpdateAllPlanPieceTextures();
	}

	private static void UpdateAllPlanPieceTextures(object sender, EventArgs e)
	{
		ShaderHelper.ClearCache();
		PlanManager.UpdateAllPlanPieceTextures();
	}

	private static void UpdateAllPlanTotems(object sender, EventArgs e)
	{
		PlanManager.UpdateAllPlanTotems();
	}
}
