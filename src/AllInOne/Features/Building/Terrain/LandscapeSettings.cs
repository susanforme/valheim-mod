using System;
using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static partial class LandscapeSettings
{
	internal enum Shape
	{
		[AllInOne.LocalizedDescription("MainConfig.Circle")] Circle,
		[AllInOne.LocalizedDescription("MainConfig.Square")] Square
	}

	internal enum RampPaint
	{
		[AllInOne.LocalizedDescription("MainConfig.value_None")] None,
		[AllInOne.LocalizedDescription("MainConfig.Dirt")] Dirt,
		[AllInOne.LocalizedDescription("MainConfig.Cultivated")] Cultivated,
		[AllInOne.LocalizedDescription("MainConfig.Stone_slab")] Paved,
		[AllInOne.LocalizedDescription("MainConfig.value_Grass")] Grass,
		[AllInOne.LocalizedDescription("MainConfig.Snow")] Snow
	}

	internal const string GeneralSection = "General Settings";

	internal static ConfigEntry<bool> modEnabled;

	internal static ConfigEntry<bool> enableSE;

	internal static ConfigEntry<bool> enableClearForestry;

	internal static ConfigEntry<bool> enablePlanting;

	internal static ConfigEntry<bool> enableScaling;

	internal static ConfigEntry<bool> showHotkeysInPieces;

	internal const string RadiusSection = "Hoe Radius Settings";

	internal static ConfigEntry<bool> useScrollWheel;

	internal static ConfigEntry<float> scrollWheelScale;

	internal static ConfigEntry<KeyCode> scrollModKey;

	internal static ConfigEntry<KeyCode> increaseHotKey;

	internal static ConfigEntry<KeyCode> decreaseHotKey;

	internal static ConfigEntry<float> hotkeyScale;

	internal const string ResetSection = "Terrain Reset Settings";

	internal static ConfigEntry<float> hotKeyRadius;

	internal static ConfigEntry<float> toolRadius;

	internal static ConfigEntry<KeyboardShortcut> hotKey;

	internal static ConfigEntry<KeyCode> modKey;

	internal const string RampSection = "Ramp Settings";

	internal static ConfigEntry<bool> enableRamp;

	internal static ConfigEntry<float> rampMaxSlope;

	internal static ConfigEntry<float> rampMinWidth;

	internal static ConfigEntry<float> rampMaxWidth;

	internal static ConfigEntry<float> rampShoulderWidth;

	internal static ConfigEntry<int> rampMaxVertices;

	internal static BrushChoice<RampPaint> rampPaint;

	internal static ConfigEntry<KeyCode> rampCancelKey;

	internal const string RoadSection = "Road Settings";

	internal static ConfigEntry<bool> enableRoad;

	internal static BrushChoice<float> roadWidth;

	internal static BrushChoice<RampPaint> roadPaint;

	internal static ConfigEntry<KeyCode> roadPaintModKey;

	internal static ConfigEntry<float> dirtRoadBonus;

	internal static ConfigEntry<float> pavedRoadBonus;

	internal const string RiverSection = "River Settings";

	internal static ConfigEntry<bool> enableRiver;

	internal static BrushChoice<float> riverWidth;

	internal static BrushChoice<float> riverDepth;

	internal static ConfigEntry<float> riverMaxSlope;

	internal static ConfigEntry<RampPaint> riverPaint;

	internal static ConfigEntry<KeyCode> riverDepthModKey;

	internal static ConfigEntry<KeyCode> riverRemoveKey;

	internal static ConfigEntry<float> riverCurrent;

	internal static ConfigEntry<float> riverMaxFallHeight;

	internal static ConfigEntry<float> riverFallPoolFoam;

	internal static ConfigEntry<float> riverSoundVolume;

	internal const string ScaleSection = "Landscaping Scale Settings";

	internal static ConfigEntry<KeyCode> scaleUpKey;

	internal static ConfigEntry<KeyCode> scaleDownKey;

	internal static ConfigEntry<KeyCode> scaleResetKey;

	internal static ConfigEntry<KeyCode> scaleXModifier;

	internal static ConfigEntry<KeyCode> scaleYModifier;

	internal static ConfigEntry<float> scaleStep;

	internal static ConfigEntry<float> minScale;

	internal static ConfigEntry<float> maxScale;

	internal static ConfigEntry<int> scaleCostPerStep;

	internal const string FarmGridSection = "Farm Grid Settings";

	internal static ConfigEntry<bool> farmGridEnabled;

	internal static ConfigEntry<int> farmGridSnapAngles;

	internal static ConfigEntry<float> farmGridPlantSpacing;

	internal static ConfigEntry<int> farmGridSections;

	internal static ConfigEntry<float> farmGridYOffset;

	internal static ConfigEntry<string> farmGridCustomPlants;

	internal const string HeightmapSection = "Heightmap Settings";

	internal static ConfigEntry<bool> enableHeightmap;

	internal static ConfigEntry<float> MaxHeight;

	internal static ConfigEntry<float> MinHeight;

	internal const string CommandsSection = "Command Settings";

	internal static ConfigEntry<bool> enableCommands;

	internal static ConfigEntry<float> forestRadius;

	internal static ConfigEntry<float> pieceRadius;

	internal const string MiscSection = "Misc Settings";

	internal static ConfigEntry<bool> durabilityDrain;

	internal static ConfigEntry<bool> staminaUsage;

	internal static ConfigEntry<bool> resourceCosts;

	internal static ConfigEntry<float> frogVolume;

	internal static ConfigEntry<bool> needWorkbench;

	internal static BrushChoice<Shape> toolShape;

	internal static BrushChoice<Shape> raiseShape;

	internal static BrushChoice<Shape> resetShape;

	internal static ConfigEntry<KeyboardShortcut> shapeHotKey;

	internal static ConfigEntry<float> clutterDensity;

	internal static ConfigEntry<bool> hdTextures;

	internal static ConfigEntry<KeyboardShortcut> hdHotKey;

	internal static ConfigEntry<KeyboardShortcut> undoHotKey;

	internal static ConfigEntry<int> undoSteps;

	internal static ConfigEntry<float> snowDepth;

	internal static ConfigEntry<bool> snowRegrowth;

	internal const string WallSection = "Wall Settings";

	internal static ConfigEntry<bool> enableWall;

	internal static BrushChoice<float> wallHeight;

	internal static BrushChoice<float> wallCrestWidth;

	internal static ConfigEntry<float> wallFaceSlope;

	internal static ConfigEntry<bool> wallLevelCrest;

	internal static ConfigEntry<RampPaint> wallPaint;

	internal static ConfigEntry<KeyCode> wallHeightModKey;

	internal const string MoatSection = "Moat Settings";

	internal static ConfigEntry<bool> enableMoat;

	internal static BrushChoice<float> moatWidth;

	internal static BrushChoice<float> moatDepth;

	internal static ConfigEntry<bool> enableTerrace;

	internal static BrushChoice<float> terraceStepHeight;

	internal static ConfigEntry<KeyCode> heightLockKey;

	internal const string WaterLifeSection = "Water Life Settings";

	internal static ConfigEntry<bool> riverFish;

	internal static ConfigEntry<bool> bankPlants;

	public static void InitConfigs()
	{
		ReadLegacy();
		modEnabled = Bind("General Settings", "Enable Plugin", true,
			Loc.T("MainConfig.Dirty_Hoe_General"), Loc.T("MainConfig.Enable_Dirty_Hoe"), Loc.T("MainConfig.Enable_this_plugin"));
		enableSE = Bind("General Settings", "Enable Status Effect", false,
			Loc.T("MainConfig.Dirty_Hoe_General"), Loc.T("MainConfig.Enable_Status_Effect"), Loc.T("MainConfig.Enable_status_effects_when_using_the_hoe"));
		enableClearForestry = Bind("General Settings", "Enable Clear Forestry Tool", false,
			Loc.T("MainConfig.Dirty_Hoe_General"), Loc.T("MainConfig.Enable_Clear_Forestry_Tool"), Loc.T("MainConfig.Add_Remove_forestry_after_Clear_debris_in"));
		enablePlanting = Bind("General Settings", "Enable Planting Category", true,
			Loc.T("MainConfig.Dirty_Hoe_General"), Loc.T("MainConfig.Enable_Planting_Category"), Loc.T("MainConfig.Add_a_planting_category_for_cultivator_seeds"));
		enableScaling = Bind("General Settings", "Enable Scaling", false,
			Loc.T("MainConfig.Dirty_Hoe_General"), Loc.T("MainConfig.Enable_landscaping_scale"), Loc.T("MainConfig.Scale_landscaping_pieces_during_placement_Existing_pieces"));
		showHotkeysInPieces = Bind("General Settings", "Show Hotkeys In Tool Descriptions", true,
			Loc.T("MainConfig.Dirty_Hoe_General"), Loc.T("MainConfig.Show_Hotkeys_In_Tool_Descriptions"), Loc.T("MainConfig.Show_configured_tool_shortcuts_beside_the_selected"), local: true);
		useScrollWheel = Bind("Hoe Radius Settings", "Use Scroll Wheel", true,
			Loc.T("MainConfig.Dirty_Hoe_Radius"), Loc.T("MainConfig.Use_Scroll_Wheel"), Loc.T("MainConfig.Use_scroll_wheel_to_modify_radius"), local: true);
		scrollWheelScale = Bind("Hoe Radius Settings", "Scroll Wheel Scale", 0.3f,
			Loc.T("MainConfig.Dirty_Hoe_Radius"), Loc.T("MainConfig.Scroll_Wheel_Scale"), Loc.T("MainConfig.Radius_change_per_scroll_step_in_meters"), local: true, range: new AcceptableValueRange<float>(0.1f, 1f));
		scrollModKey = Bind("Hoe Radius Settings", "Scroll ModKey", KeyCode.LeftAlt,
			Loc.T("MainConfig.Dirty_Hoe_Radius"), Loc.T("MainConfig.Scroll_ModKey"), Loc.T("MainConfig.Modifer_key_to_allow_scroll_wheel_change"), local: true);
		increaseHotKey = Bind("Hoe Radius Settings", "Increase HotKey", KeyCode.Equals,
			Loc.T("MainConfig.Dirty_Hoe_Radius"), Loc.T("MainConfig.Increase_HotKey"), Loc.T("MainConfig.Hotkey_to_increase_radius"), local: true);
		decreaseHotKey = Bind("Hoe Radius Settings", "Decrease HotKey", KeyCode.Minus,
			Loc.T("MainConfig.Dirty_Hoe_Radius"), Loc.T("MainConfig.Decrease_HotKey"), Loc.T("MainConfig.Hotkey_to_decrease_radius"), local: true);
		hotkeyScale = Bind("Hoe Radius Settings", "Hotkey Scale", 0.3f,
			Loc.T("MainConfig.Dirty_Hoe_Radius"), Loc.T("MainConfig.Hotkey_Scale"), Loc.T("MainConfig.Radius_change_per_key_press_in_meters"), local: true, range: new AcceptableValueRange<float>(0.1f, 1f));
		hotKeyRadius = Bind("Terrain Reset Settings", "Reset Radius", 10f,
			Loc.T("MainConfig.Dirty_Hoe_Terrain_reset"), Loc.T("MainConfig.Reset_Radius"), Loc.T("MainConfig.Reset_radius_for_the_shortcut_in_meters"), range: new AcceptableValueRange<float>(0f, 256f));
		toolRadius = Bind("Terrain Reset Settings", "Tool Reset Radius", 0f,
			Loc.T("MainConfig.Dirty_Hoe_Terrain_reset"), Loc.T("MainConfig.Tool_Reset_Radius"), Loc.T("MainConfig.Tool_reset_radius_in_meters_Zero_uses"), range: new AcceptableValueRange<float>(0f, 256f));
		hotKey = Bind("Terrain Reset Settings", "Reset Hotkey", new KeyboardShortcut(KeyCode.None),
			Loc.T("MainConfig.Dirty_Hoe_Terrain_reset"), Loc.T("MainConfig.Reset_Hotkey"), Loc.T("MainConfig.Hotkey_to_reset_terrain_Use_one_key"), local: true);
		modKey = Bind("Terrain Reset Settings", "Reset ModKey", KeyCode.LeftControl,
			Loc.T("MainConfig.Dirty_Hoe_Terrain_reset"), Loc.T("MainConfig.Reset_ModKey"), Loc.T("MainConfig.Modifier_key_to_reset_terrain_when_using"), local: true);
		enableRamp = Bind("Ramp Settings", "Enable Ramp Tool", true,
			Loc.T("MainConfig.Dirty_Hoe_Ramps"), Loc.T("MainConfig.Enable_Ramp_Tool"), Loc.T("MainConfig.Enable_the_terrain_ramp_tool"));
		rampMaxSlope = Bind("Ramp Settings", "Max Slope", 40f,
			Loc.T("MainConfig.Dirty_Hoe_Ramps"), Loc.T("MainConfig.Max_Slope"), Loc.T("MainConfig.Steepest_ramp_or_road_in_degrees_the"), range: new AcceptableValueRange<float>(5f, 75f));
		rampMinWidth = Bind("Ramp Settings", "Min Width", 2f,
			Loc.T("MainConfig.Dirty_Hoe_Ramps"), Loc.T("MainConfig.Min_Width"), Loc.T("MainConfig.Narrowest_ramp_or_road_in_metres_the"), range: new AcceptableValueRange<float>(1f, 10f));
		rampMaxWidth = Bind("Ramp Settings", "Max Width", 16f,
			Loc.T("MainConfig.Dirty_Hoe_Ramps"), Loc.T("MainConfig.Max_Width"), Loc.T("MainConfig.Widest_ramp_or_road_in_metres_the"), range: new AcceptableValueRange<float>(2f, 40f));
		rampShoulderWidth = Bind("Ramp Settings", "Shoulder Width", 3f,
			Loc.T("MainConfig.Dirty_Hoe_Ramps"), Loc.T("MainConfig.Shoulder_Width"), Loc.T("MainConfig.Distance_in_metres_around_a_ramp_or"), range: new AcceptableValueRange<float>(0f, 10f));
		rampMaxVertices = Bind("Ramp Settings", "Max Vertices", 4096,
			Loc.T("MainConfig.Dirty_Hoe_Ramps"), Loc.T("MainConfig.Max_Vertices"), Loc.T("MainConfig.Largest_number_of_terrain_points_a_single"), range: new AcceptableValueRange<int>(64, 16384));
		rampPaint = Bind("Ramp Settings", "Ramp Paint", RampPaint.None,
			Loc.T("MainConfig.Dirty_Hoe_Ramps"), Loc.T("MainConfig.Ramp_Paint"), Loc.T("MainConfig.Paint_applied_to_the_ramp_surface_Takes"));
		rampCancelKey = Bind("Ramp Settings", "Step Back Key", KeyCode.Z,
			Loc.T("MainConfig.Dirty_Hoe_Ramps"), Loc.T("MainConfig.Step_Back_Key"), Loc.T("MainConfig.Key_to_step_back_one_point_while"), local: true);
		enableRoad = Bind("Road Settings", "Enable Road Tool", true,
			Loc.T("MainConfig.Dirty_Hoe_Roads"), Loc.T("MainConfig.Enable_Road_Tool"), Loc.T("MainConfig.Click_successive_points_along_a_road_and"));
		roadWidth = Bind("Road Settings", "Road Width", 4f,
			Loc.T("MainConfig.Dirty_Hoe_Roads"), Loc.T("MainConfig.Road_Width"), Loc.T("MainConfig.Width_of_the_road_in_metres_Kept"), range: new AcceptableValueRange<float>(1f, 40f));
		roadPaint = Bind("Road Settings", "Road Paint", RampPaint.Paved,
			Loc.T("MainConfig.Dirty_Hoe_Roads"), Loc.T("MainConfig.Road_Paint"), Loc.T("MainConfig.Paint_applied_to_the_road_surface_Hold"));
		roadPaintModKey = Bind("Road Settings", "Road Paint Modifier", KeyCode.LeftShift,
			Loc.T("MainConfig.Dirty_Hoe_Roads"), Loc.T("MainConfig.Road_Paint_Modifier"), Loc.T("MainConfig.Hold_this_key_and_scroll_the_mouse"), local: true);
		enableRiver = Bind("River Settings", "Enable River Tool", true,
			Loc.T("MainConfig.Dirty_Hoe_Rivers"), Loc.T("MainConfig.Enable_River_Tool"), Loc.T("MainConfig.Click_from_source_to_mouth_and_repeat"));
		riverWidth = Bind("River Settings", "River Width", 6f,
			Loc.T("MainConfig.Dirty_Hoe_Rivers"), Loc.T("MainConfig.River_Width"), Loc.T("MainConfig.Width_of_the_river_bed_in_metres"), range: new AcceptableValueRange<float>(2f, 30f));
		riverDepth = Bind("River Settings", "River Depth", 2.5f,
			Loc.T("MainConfig.Dirty_Hoe_Rivers"), Loc.T("MainConfig.River_Depth"), Loc.T("MainConfig.Depth_of_the_water_in_metres_Players"), range: new AcceptableValueRange<float>(0.5f, 6f));
		riverMaxSlope = Bind("River Settings", "Max Slope", 15f,
			Loc.T("MainConfig.Dirty_Hoe_Rivers"), Loc.T("MainConfig.Max_Slope_2"), Loc.T("MainConfig.Steepest_stretch_in_degrees_between_two_of"), range: new AcceptableValueRange<float>(1f, 30f));
		riverMaxFallHeight = Bind("River Settings", "Max Waterfall Height", 30f,
			Loc.T("MainConfig.Dirty_Hoe_Rivers"), Loc.T("MainConfig.Max_Waterfall_Height"), Loc.T("MainConfig.Highest_waterfall_in_metres_the_river_tool"), range: new AcceptableValueRange<float>(1f, 100f));
		riverFallPoolFoam = Bind("River Settings", "Waterfall Pool Foam", 0.5f,
			Loc.T("MainConfig.Dirty_Hoe_Rivers"), Loc.T("MainConfig.Waterfall_Pool_Foam"), Loc.T("MainConfig.How_solid_the_foam_on_the_pool"), local: true, range: new AcceptableValueRange<float>(0f, 1f));
		riverPaint = Bind("River Settings", "River Paint", RampPaint.Dirt,
			Loc.T("MainConfig.Dirty_Hoe_Rivers"), Loc.T("MainConfig.River_Paint"), Loc.T("MainConfig.Paint_applied_to_the_river_bed_and"));
		riverDepthModKey = Bind("River Settings", "River Depth Modifier", KeyCode.LeftShift,
			Loc.T("MainConfig.Dirty_Hoe_Rivers"), Loc.T("MainConfig.River_Depth_Modifier"), Loc.T("MainConfig.Hold_this_key_and_scroll_the_mouse_2"), local: true);
		riverRemoveKey = Bind("River Settings", "Remove River Key", KeyCode.Delete,
			Loc.T("MainConfig.Dirty_Hoe_Rivers"), Loc.T("MainConfig.Remove_River_Key"), Loc.T("MainConfig.With_the_river_tool_selected_aim_at"), local: true);
		riverCurrent = Bind("River Settings", "River Current", 1f,
			Loc.T("MainConfig.Dirty_Hoe_Rivers"), Loc.T("MainConfig.River_Current"), Loc.T("MainConfig.Speed_in_metres_a_second_at_which"), range: new AcceptableValueRange<float>(0f, 5f));
		riverSoundVolume = Bind("River Settings", "River Sound Volume", 0.6f,
			Loc.T("MainConfig.Dirty_Hoe_Rivers"), Loc.T("MainConfig.River_Sound_Volume"), Loc.T("MainConfig.How_loud_the_sound_of_running_water"), local: true, range: new AcceptableValueRange<float>(0f, 1f));
		dirtRoadBonus = Bind("Road Settings", "Dirt Road Bonus", 10f,
			Loc.T("MainConfig.Dirty_Hoe_Roads"), Loc.T("MainConfig.Dirt_Road_Bonus"), Loc.T("MainConfig.Percent_faster_sprinting_and_percent_less_sprint"), range: new AcceptableValueRange<float>(0f, 100f));
		pavedRoadBonus = Bind("Road Settings", "Paved Road Bonus", 20f,
			Loc.T("MainConfig.Dirty_Hoe_Roads"), Loc.T("MainConfig.Paved_Road_Bonus"), Loc.T("MainConfig.Percent_faster_sprinting_and_percent_less_sprint_2"), range: new AcceptableValueRange<float>(0f, 100f));
		scaleUpKey = Bind("Landscaping Scale Settings", "Scale Up Key", KeyCode.RightBracket,
			Loc.T("MainConfig.Dirty_Hoe_Landscaping_scale"), Loc.T("MainConfig.Scale_Up_Key"), Loc.T("MainConfig.Make_the_Landscaping_piece_being_placed_bigger"), local: true);
		scaleDownKey = Bind("Landscaping Scale Settings", "Scale Down Key", KeyCode.LeftBracket,
			Loc.T("MainConfig.Dirty_Hoe_Landscaping_scale"), Loc.T("MainConfig.Scale_Down_Key"), Loc.T("MainConfig.Make_the_Landscaping_piece_being_placed_smaller"), local: true);
		scaleResetKey = Bind("Landscaping Scale Settings", "Scale Reset Key", KeyCode.End,
			Loc.T("MainConfig.Dirty_Hoe_Landscaping_scale"), Loc.T("MainConfig.Scale_Reset_Key"), Loc.T("MainConfig.Reset_the_Landscaping_piece_being_placed_to"), local: true);
		scaleXModifier = Bind("Landscaping Scale Settings", "X Axis Modifier", KeyCode.LeftAlt,
			Loc.T("MainConfig.Dirty_Hoe_Landscaping_scale"), Loc.T("MainConfig.X_Axis_Modifier"), Loc.T("MainConfig.Hold_with_the_scale_keys_to_change"), local: true);
		scaleYModifier = Bind("Landscaping Scale Settings", "Y Axis Modifier", KeyCode.LeftShift,
			Loc.T("MainConfig.Dirty_Hoe_Landscaping_scale"), Loc.T("MainConfig.Y_Axis_Modifier"), Loc.T("MainConfig.Hold_with_the_scale_keys_to_change_2"), local: true);
		scaleStep = Bind("Landscaping Scale Settings", "Scale Step", 0.1f,
			Loc.T("MainConfig.Dirty_Hoe_Landscaping_scale"), Loc.T("MainConfig.Scale_Step"), Loc.T("MainConfig.How_much_each_step_changes_the_size"), range: new AcceptableValueRange<float>(0.01f, 1f));
		minScale = Bind("Landscaping Scale Settings", "Min Scale", 0.1f,
			Loc.T("MainConfig.Dirty_Hoe_Landscaping_scale"), Loc.T("MainConfig.Min_Scale"), Loc.T("MainConfig.Smallest_size_allowed_on_any_axis_as"), range: new AcceptableValueRange<float>(0.01f, 1f));
		maxScale = Bind("Landscaping Scale Settings", "Max Scale", 5f,
			Loc.T("MainConfig.Dirty_Hoe_Landscaping_scale"), Loc.T("MainConfig.Max_Scale"), Loc.T("MainConfig.Largest_size_allowed_on_any_axis_as"), range: new AcceptableValueRange<float>(1f, 20f));
		scaleCostPerStep = Bind("Landscaping Scale Settings", "Cost Per Size Step", 1,
			Loc.T("MainConfig.Dirty_Hoe_Landscaping_scale"), Loc.T("MainConfig.Cost_Per_Size_Step"), Loc.T("MainConfig.How_many_more_items_a_Landscaping_piece"), range: new AcceptableValueRange<int>(0, 10));
		farmGridEnabled = Bind("Farm Grid Settings", "Enable Farm Grid", true,
			Loc.T("MainConfig.Dirty_Hoe_Farm_grid"), Loc.T("MainConfig.Enable_Farm_Grid"), Loc.T("MainConfig.Snap_plants_to_a_grid_around_nearby"));
		farmGridSnapAngles = Bind("Farm Grid Settings", "Snap Angles", 16,
			Loc.T("MainConfig.Dirty_Hoe_Farm_grid"), Loc.T("MainConfig.Snap_Angles"), Loc.T("MainConfig.How_many_directions_a_new_grid_can"), range: new AcceptableValueRange<int>(0, 360));
		farmGridPlantSpacing = Bind("Farm Grid Settings", "Extra Plant Spacing", 0.01f,
			Loc.T("MainConfig.Dirty_Hoe_Farm_grid"), Loc.T("MainConfig.Extra_Plant_Spacing"), Loc.T("MainConfig.Extra_space_in_metres_added_between_plants"), range: new AcceptableValueRange<float>(0f, 5f));
		farmGridSections = Bind("Farm Grid Settings", "Grid Size", 2,
			Loc.T("MainConfig.Dirty_Hoe_Farm_grid"), Loc.T("MainConfig.Grid_Size"), Loc.T("MainConfig.How_many_grid_squares_to_draw_out"), local: true, range: new AcceptableValueRange<int>(0, 10));
		farmGridYOffset = Bind("Farm Grid Settings", "Grid Height", 0.1f,
			Loc.T("MainConfig.Dirty_Hoe_Farm_grid"), Loc.T("MainConfig.Grid_Height"), Loc.T("MainConfig.How_far_above_the_ground_in_metres"), local: true, range: new AcceptableValueRange<float>(0f, 2f));
		farmGridCustomPlants = Bind("Farm Grid Settings", "Custom Plants", "",
			Loc.T("MainConfig.Dirty_Hoe_Farm_grid"), Loc.T("MainConfig.Custom_Plants"), Loc.T("MainConfig.Spacing_for_prefabs_that_aren_t_plants"));
		EventHandler value = delegate
		{
			if (!Settings.Dedicated) FarmGrid.SetupConfigurations();
		};
		farmGridEnabled.SettingChanged += value;
		farmGridSnapAngles.SettingChanged += value;
		farmGridPlantSpacing.SettingChanged += value;
		farmGridSections.SettingChanged += value;
		farmGridYOffset.SettingChanged += value;
		farmGridCustomPlants.SettingChanged += value;
		enableHeightmap = Bind("Heightmap Settings", "Enable Heightmap Settings", false,
			Loc.T("MainConfig.Dirty_Hoe_Heightmap"), Loc.T("MainConfig.Enable_Heightmap_Settings"), Loc.T("MainConfig.Enable_the_heightmap_settings_Please_be_very"));
		MaxHeight = Bind("Heightmap Settings", "Max Height", 200f,
			Loc.T("MainConfig.Dirty_Hoe_Heightmap"), Loc.T("MainConfig.Max_Height"), Loc.T("MainConfig.How_high_you_can_stack_up_relative"));
		MinHeight = Bind("Heightmap Settings", "Min Height", -200f,
			Loc.T("MainConfig.Dirty_Hoe_Heightmap"), Loc.T("MainConfig.Min_Height"), Loc.T("MainConfig.How_far_you_can_dig_down_relative"));
		enableCommands = Bind("Command Settings", "Enable Console Commands", false,
			Loc.T("MainConfig.Dirty_Hoe_Commands"), Loc.T("MainConfig.Enable_Console_Commands"), Loc.T("MainConfig.Enable_commands_including_remove_forestry_and_remove"));
		forestRadius = Bind("Command Settings", "Forest Remove Radius", 20f,
			Loc.T("MainConfig.Dirty_Hoe_Commands"), Loc.T("MainConfig.Forest_Remove_Radius"), Loc.T("MainConfig.Radius_to_set_when_using_the_remove"), range: new AcceptableValueRange<float>(1f, 50f));
		pieceRadius = Bind("Command Settings", "Piece Remove Radius", 20f,
			Loc.T("MainConfig.Dirty_Hoe_Commands"), Loc.T("MainConfig.Piece_Remove_Radius"), Loc.T("MainConfig.Radius_to_set_when_using_the_remove_2"), range: new AcceptableValueRange<float>(1f, 50f));
		durabilityDrain = Bind("Misc Settings", "Enable Durability Drain", true,
			Loc.T("MainConfig.Dirty_Hoe_Miscellaneous"), Loc.T("MainConfig.Enable_Durability_Drain"), Loc.T("MainConfig.Enable_durability_drain_for_the_hoe"));
		staminaUsage = Bind("Misc Settings", "Enable Stamina Usage", false,
			Loc.T("MainConfig.Dirty_Hoe_Miscellaneous"), Loc.T("MainConfig.Enable_Stamina_Usage"), Loc.T("MainConfig.Enable_stamina_usage_for_the_hoe"));
		resourceCosts = Bind("Misc Settings", "Enable Resource Costs", true,
			Loc.T("MainConfig.Dirty_Hoe_Miscellaneous"), Loc.T("MainConfig.Enable_Resource_Costs"), Loc.T("MainConfig.Require_materials_for_raising_paving_placing_rocks"));
		needWorkbench = Bind("Misc Settings", "Workbench Requirement", true,
			Loc.T("MainConfig.Dirty_Hoe_Miscellaneous"), Loc.T("MainConfig.Workbench_Requirement"), Loc.T("MainConfig.Enable_requirement_of_stone_cutter_workbench_for"));
		toolShape = Bind("Misc Settings", "Flatten Tool Shape", Shape.Square,
			Loc.T("MainConfig.Dirty_Hoe_Miscellaneous"), Loc.T("MainConfig.Flatten_Tool_Shape"), Loc.T("MainConfig.Use_the_Circle_or_Square_shape_when"));
		raiseShape = Bind("Misc Settings", "Raise Tool Shape", Shape.Square,
			Loc.T("MainConfig.Dirty_Hoe_Miscellaneous"), Loc.T("MainConfig.Raise_Tool_Shape"), Loc.T("MainConfig.Use_the_Circle_or_Square_shape_when_2"));
		resetShape = Bind("Misc Settings", "Reset Tool Shape", Shape.Square,
			Loc.T("MainConfig.Dirty_Hoe_Miscellaneous"), Loc.T("MainConfig.Reset_Tool_Shape"), Loc.T("MainConfig.Use_the_Circle_or_Square_shape_for"));
		shapeHotKey = Bind("Misc Settings", "Shape Toggle Hotkey", new KeyboardShortcut(KeyCode.S, KeyCode.LeftAlt),
			Loc.T("MainConfig.Dirty_Hoe_Miscellaneous"), Loc.T("MainConfig.Shape_Toggle_Hotkey"), Loc.T("MainConfig.Hotkey_to_switch_the_Flatten_Raise_and"), local: true);
		clutterDensity = Bind("Misc Settings", "Clutter Brush Density", 1f,
			Loc.T("MainConfig.Dirty_Hoe_Miscellaneous"), Loc.T("MainConfig.Clutter_Brush_Density"), Loc.T("MainConfig.How_thickly_the_clutter_brushes_in_the"), range: new AcceptableValueRange<float>(0.25f, 8f));
		hdTextures = Bind("Misc Settings", "HD Textures", true,
			Loc.T("MainConfig.Dirty_Hoe_Miscellaneous"), Loc.T("MainConfig.HD_Textures"), Loc.T("MainConfig.Use_the_mod_s_high_resolution_textures"), local: true);
		hdTextures.SettingChanged += delegate
		{
			if (Settings.Dedicated) return;
			ClutterCatalog.Invalidate();
			ClutterPatch.RegenerateAll();
			RockBootstrap.ApplyHd();
		};
		hdHotKey = Bind("Misc Settings", "HD Textures Hotkey", new KeyboardShortcut(KeyCode.H, KeyCode.LeftAlt),
			Loc.T("MainConfig.Dirty_Hoe_Miscellaneous"), Loc.T("MainConfig.HD_Textures_Hotkey"), Loc.T("MainConfig.Hotkey_to_turn_HD_Textures_on_or"), local: true);
		undoHotKey = Bind("Misc Settings", "Undo Hotkey", new KeyboardShortcut(KeyCode.C, KeyCode.LeftAlt),
			Loc.T("MainConfig.Dirty_Hoe_Miscellaneous"), Loc.T("MainConfig.Undo_Hotkey"), Loc.T("MainConfig.Undo_the_last_terrain_operation_while_holding"), local: true);
		undoSteps = Bind("Misc Settings", "Undo Steps", 5,
			Loc.T("MainConfig.Dirty_Hoe_Miscellaneous"), Loc.T("MainConfig.Undo_Steps"), Loc.T("MainConfig.How_many_terrain_changes_are_remembered_for"), range: new AcceptableValueRange<int>(1, 20));
		frogVolume = Bind("Misc Settings", "Frog Volume", 0.3f,
			Loc.T("MainConfig.Dirty_Hoe_Miscellaneous"), Loc.T("MainConfig.Frog_Volume"), Loc.T("MainConfig.How_loud_the_Frog_in_the_Landscaping"), local: true, range: new AcceptableValueRange<float>(0f, 1f));
		frogVolume.SettingChanged += delegate
		{
			PondFrog.ApplyVolume();
		};
		enableWall = Bind("Wall Settings", "Enable Wall Tool", true,
			Loc.T("MainConfig.Dirty_Hoe_Earth_walls"), Loc.T("MainConfig.Enable_Wall_Tool"), Loc.T("MainConfig.Click_along_the_wall_Repeat_the_last"));
		wallHeight = Bind("Wall Settings", "Wall Height", 3f,
			Loc.T("MainConfig.Dirty_Hoe_Earth_walls"), Loc.T("MainConfig.Wall_Height"), Loc.T("MainConfig.Height_of_the_wall_s_crest_above"), range: new AcceptableValueRange<float>(0.5f, 30f));
		wallCrestWidth = Bind("Wall Settings", "Crest Width", 2f,
			Loc.T("MainConfig.Dirty_Hoe_Earth_walls"), Loc.T("MainConfig.Crest_Width"), Loc.T("MainConfig.Width_of_the_flat_top_of_the"), range: new AcceptableValueRange<float>(1f, 10f));
		wallFaceSlope = Bind("Wall Settings", "Face Slope", 60f,
			Loc.T("MainConfig.Dirty_Hoe_Earth_walls"), Loc.T("MainConfig.Face_Slope"), Loc.T("MainConfig.How_steep_the_wall_s_sides_are"), range: new AcceptableValueRange<float>(20f, 80f));
		wallLevelCrest = Bind("Wall Settings", "Level Crest", false,
			Loc.T("MainConfig.Dirty_Hoe_Earth_walls"), Loc.T("MainConfig.Level_Crest"), Loc.T("MainConfig.Off_the_crest_follows_the_ground_evened"));
		wallPaint = Bind("Wall Settings", "Wall Paint", RampPaint.Dirt,
			Loc.T("MainConfig.Dirty_Hoe_Earth_walls"), Loc.T("MainConfig.Wall_Paint"), Loc.T("MainConfig.Paint_applied_to_the_wall"));
		wallHeightModKey = Bind("Wall Settings", "Wall Height Modifier", KeyCode.LeftShift,
			Loc.T("MainConfig.Dirty_Hoe_Earth_walls"), Loc.T("MainConfig.Wall_Height_Modifier"), Loc.T("MainConfig.Hold_this_key_and_scroll_the_mouse_3"), local: true);
		enableMoat = Bind("Moat Settings", "Enable Moat Tool", true,
			Loc.T("MainConfig.Dirty_Hoe_Trenches"), Loc.T("MainConfig.Enable_Moat_Tool"), Loc.T("MainConfig.Mark_a_trench_with_still_water_Repeat"));
		moatWidth = Bind("Moat Settings", "Moat Width", 6f,
			Loc.T("MainConfig.Dirty_Hoe_Trenches"), Loc.T("MainConfig.Moat_Width"), Loc.T("MainConfig.Width_of_the_moat_s_bed_in"), range: new AcceptableValueRange<float>(2f, 30f));
		enableTerrace = Bind("Ramp Settings", "Enable Terrace Tool", true,
			Loc.T("MainConfig.Dirty_Hoe_Ramps"), Loc.T("MainConfig.Enable_Terrace_Tool"), Loc.T("MainConfig.Choose_two_points_and_a_width_to"));
		terraceStepHeight = Bind("Ramp Settings", "Terrace Step Height", 2f,
			Loc.T("MainConfig.Dirty_Hoe_Ramps"), Loc.T("MainConfig.Terrace_Step_Height"), Loc.T("MainConfig.Height_of_each_terrace_step_in_metres"), range: new AcceptableValueRange<float>(0.5f, 4f));
		heightLockKey = Bind("Misc Settings", "Height Lock Key", KeyCode.L,
			Loc.T("MainConfig.Dirty_Hoe_Miscellaneous"), Loc.T("MainConfig.Height_Lock_Key"), Loc.T("MainConfig.With_a_level_tool_selected_Flatten_Cultivate"), local: true);
		riverFish = Bind("Water Life Settings", "River Fish", true,
			Loc.T("MainConfig.Dirty_Hoe_Aquatic_life"), Loc.T("MainConfig.River_Fish"), Loc.T("MainConfig.Fish_live_in_rivers_and_moats_1"));
		bankPlants = Bind("Water Life Settings", "Bank Plants", true,
			Loc.T("MainConfig.Dirty_Hoe_Aquatic_life"), Loc.T("MainConfig.Bank_Plants"), Loc.T("MainConfig.Plant_reeds_at_the_water_s_edge"));
		moatDepth = Bind("Moat Settings", "Moat Depth", 2.5f,
			Loc.T("MainConfig.Dirty_Hoe_Trenches"), Loc.T("MainConfig.Moat_Depth"), Loc.T("MainConfig.Depth_of_the_water_in_metres_Players_2"), range: new AcceptableValueRange<float>(0.5f, 6f));
		snowDepth = Bind("Misc Settings", "Deep North Snow Depth", 1f,
			Loc.T("MainConfig.Dirty_Hoe_Miscellaneous"), Loc.T("MainConfig.Deep_North_Snow_Depth"), Loc.T("MainConfig.How_deep_the_snow_is_that_Paint"), range: new AcceptableValueRange<float>(0f, 1f));
		snowRegrowth = Bind("Misc Settings", "Deep North Snow Regrowth", false,
			Loc.T("MainConfig.Dirty_Hoe_Miscellaneous"), Loc.T("MainConfig.Deep_North_Snow_Regrowth"), Loc.T("MainConfig.On_as_in_the_game_snow_out"));
		legacy.Clear();
		current = null;
	}
}
