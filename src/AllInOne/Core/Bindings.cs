// Based on Unbound v41 by leka2002. See Modules.md for integrated modules.
using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne;

// ConfigurationManager displays categories in binding order. Keep related groups together.
public partial class AllInOnePlugin
{
	private void BindProductionSettings()
	{
		ResourceRules.Bind();
		StationToggleKey = Settings.Bind("36. Production", "StationToggleKey", new KeyboardShortcut(KeyCode.U),
			Loc.T("production.toggle.name"), Loc.T("production.toggle.help"));
		StationRecipeKey = Settings.Bind("36. Production", "StationRecipeKey", new KeyboardShortcut(KeyCode.U, KeyCode.LeftShift),
			Loc.T("production.recipe.name"), Loc.T("production.recipe.help"));
		LineSettings.Bind();
		Production.BindDevices();
		BeehiveVolume = Settings.Bind("Automation - 03- Beehive", "BeehiveVolume", 0.35f,
			Loc.T("production.beehive.volume.name"), Loc.T("production.beehive.volume.help"), new AcceptableValueRange<float>(0f, 1f));
		ProductionSpeed = Settings.Bind("36. Production", "ProductionSpeed", 1f, Loc.T("Bindings.Production_Speed"), Loc.T("config.Bindings.ProductionSpeed.help"), new AcceptableValueRange<float>(1f, 10f));
		ProductionCapacity = Settings.Bind("36. Production", "ProductionCapacity", 1f, Loc.T("Bindings.Production_Capacity"), Loc.T("config.Bindings.ProductionCapacity.help"), new AcceptableValueRange<float>(1f, 10f));
		AutoDeposit = Settings.Bind("36. Production", "AutoDeposit", false, Loc.T("Bindings.Put_products_into_chests"), Loc.T("config.Bindings.AutoDeposit.help"));
		AutoFuel = Settings.Bind("36. Production", "AutoFuel", false, Loc.T("Bindings.Refuel_fires_from_chests"), Loc.T("config.Bindings.AutoFuel.help"));
		AutoLoadInputs = Settings.Bind("36. Production", "AutoLoadInputs", false, Loc.T("Bindings.Load_materials_from_chests"), Loc.T("config.Bindings.AutoLoadInputs.help"));
		InputReserve = Settings.Bind("36. Production", "InputReserve", 1, Loc.T("Bindings.Input_Reserve"), Loc.T("config.Bindings.InputReserve.help"), new AcceptableValueRange<int>(0, 1000));
		FuelReserve = Settings.Bind("36. Production", "FuelReserve", 1, Loc.T("Bindings.Keep_fuel_in_chests_per_item"), Loc.T("config.Bindings.FuelReserve.help"), new AcceptableValueRange<int>(0, 1000));
		AutoCooking = Settings.Bind("36. Production", "AutoCooking", true, Loc.T("Bindings.Include_cooking_stations"), Loc.T("config.Bindings.AutoCooking.help"));
		CookingReserve = Settings.Bind("36. Production", "CookingReserve", 1, Loc.T("Bindings.Keep_raw_food_in_chests_per_item"), Loc.T("config.Bindings.CookingReserve.help"), new AcceptableValueRange<int>(0, 1000));
		AutoFuelSmelters = Settings.Bind("36. Production", "AutoFuelSmelters", false, Loc.T("Bindings.Refuel_smelters_from_chests"), Loc.T("config.Bindings.AutoFuelSmelters.help"));
		ProductionChestRange = Settings.Bind("36. Production", "ProductionChestRange", 10f, Loc.T("Bindings.Production_Chest_Range"), Loc.T("config.Bindings.ProductionChestRange.help"), new AcceptableValueRange<float>(0f, 200f));
		InfiniteFireFuel = Settings.Bind("36. Production", "InfiniteFireFuel", false, Loc.T("Bindings.Fires_never_run_out_of_fuel"), Loc.T("config.Bindings.InfiniteFireFuel.help"));
		ShowProductionTime = Settings.Bind("36. Production", "ShowProductionTime", false, Loc.T("Bindings.Show_time_left"), Loc.T("config.Bindings.ShowProductionTime.help"));
		ShowAutomationRanges = Settings.Bind("36. Production", "ShowAutomationRanges", true, Loc.T("production.ranges.name"), Loc.T("production.ranges.help"));
		AutomationNoInput = Settings.Bind("36. Production", "AutomationNoInput", "", Loc.T("Bindings.Automation_No_Input"), Loc.T("config.Bindings.AutomationNoInput.help"));
		AutomationNoFuel = Settings.Bind("36. Production", "AutomationNoFuel", "", Loc.T("Bindings.Automation_No_Fuel"), Loc.T("config.Bindings.AutomationNoFuel.help"));
		AutomationNoOutput = Settings.Bind("36. Production", "AutomationNoOutput", "", Loc.T("Bindings.Automation_No_Output"), Loc.T("config.Bindings.AutomationNoOutput.help"));

		FeedFromContainers = Settings.Bind("21. Feed Stations", "FeedFromContainers", false, Loc.T("Bindings.Feed_from_nearby_chests"), Loc.T("config.Bindings.FeedFromContainers.help"));
		FeedCookingStations = Settings.Bind("21. Feed Stations", "FeedCookingStations", true, Loc.T("Bindings.Cooking_stations_take_from_chests_too"), Loc.T("config.Bindings.FeedCookingStations.help"));
		HoldFillRate = Settings.Bind("21. Feed Stations", "HoldFillRate", 5f, Loc.T("Bindings.Hold_Fill_Rate"), Loc.T("config.Bindings.HoldFillRate.help"), new AcceptableValueRange<float>(5f, 20f));
		ProtectRareWood = Settings.Bind("21. Feed Stations", "ProtectRareWood", true, Loc.T("Bindings.Keep_rare_wood_out"), Loc.T("config.Bindings.ProtectRareWood.help"));

		CraftFromContainers = Settings.Bind("4. Craft from Containers", "CraftFromContainers", true, Loc.T("Bindings.Use_nearby_containers"), Loc.T("config.Bindings.CraftFromContainers.help"));
		CraftRange = Settings.Bind("4. Craft from Containers", "CraftRange", 0f, Loc.T("Bindings.Craft_Range"), Loc.T("config.Bindings.CraftRange.help"), new AcceptableValueRange<float>(0f, 200f));
		ShowHaveCount = Settings.Bind("4. Craft from Containers", "ShowHaveCount", false, Loc.T("Bindings.Show_required_owned"), Loc.T("config.Bindings.ShowHaveCount.help"));
		AllInOne.CraftFromContainers.Initialize(this);
	}

	private void BindInventorySettings()
	{
		InventoryRows = Settings.Bind("9. Inventory", "InventoryRows", false, Loc.T("Bindings.More_inventory_rows"), Loc.T("config.Bindings.InventoryRows.help"));
		InventoryRowCount = Settings.Bind("9. Inventory", "InventoryRowCount", 8, Loc.T("Bindings.Rows_vanilla_4"), Loc.T("config.Bindings.InventoryRowCount.help"), new AcceptableValueRange<int>(4, 9));
		ShowUsedIn = Settings.Bind("9. Inventory", "ShowUsedIn", false, Loc.T("Bindings.Show_what_a_material_is_used_in"), Loc.T("config.Bindings.ShowUsedIn.help"));
		SlotLockEnabled = Settings.Bind("9. Inventory", "SlotLockEnabled", false, Loc.T("Bindings.Slot_locks"), Loc.T("config.Bindings.SlotLockEnabled.help"));
		SlotLockKey = Settings.Bind("9. Inventory", "SlotLockKey", new KeyboardShortcut(KeyCode.Mouse2), Loc.T("Bindings.Slot_Lock_Key"), Loc.T("config.Bindings.SlotLockKey.help"));
		ShowChestSlots = Settings.Bind("9. Inventory", "ShowChestSlots", false, Loc.T("Bindings.Show_chest_slots"), Loc.T("config.Bindings.ShowChestSlots.help"));
		BigStacks = Settings.Bind("9. Inventory", "BigStacks", false, Loc.T("Bindings.Bigger_stacks"), Loc.T("config.Bindings.BigStacks.help"));
		MaxStackSize = Settings.Bind("9. Inventory", "MaxStackSize", 999, Loc.T("Bindings.Max_Stack_Size"), Loc.T("config.Bindings.MaxStackSize.help"), new AcceptableValueRange<int>(50, 9999));
		InventorySize.Bind();
		ChestSizeEnabled = Settings.Bind("9. Inventory", "ChestSizeEnabled", false, Loc.T("Bindings.Chest_Size_Enabled"), Loc.T("config.Bindings.ChestSizeEnabled.help"));
		ChestRows = Settings.Bind("9. Inventory", "ChestRows", "", Loc.T("Bindings.Chest_Rows"), Loc.T("config.Bindings.ChestRows.help"));

		StorageDomain.BindInventory();

		QuickSlotsEnabled = Settings.Bind("12. Quick Slots", "QuickSlotsEnabled", false, Loc.T("Bindings.Quick_slots"), Loc.T("config.Bindings.QuickSlotsEnabled.help"));
		QuickSlotRowFromBottom = Settings.Bind("12. Quick Slots", "QuickSlotRowFromBottom", 1, Loc.T("Bindings.Quick_Slot_Row_From_Bottom"), Loc.T("config.Bindings.QuickSlotRowFromBottom.help"), new AcceptableValueRange<int>(1, 5));
		QuickSlotModifier = Settings.Bind("12. Quick Slots", "QuickSlotModifier", new KeyboardShortcut(KeyCode.LeftAlt), Loc.T("Bindings.Modifier_key"), Loc.T("config.Bindings.QuickSlotModifier.help"));
		QuickSlotKeys[0] = Settings.Bind("12. Quick Slots", "QuickSlotKey1", KeyboardShortcut.Empty, Loc.T("Bindings.Quick_Slot_Key1"), Loc.T("config.Bindings.QuickSlotKey1.help"));
		QuickSlotKeys[1] = Settings.Bind("12. Quick Slots", "QuickSlotKey2", KeyboardShortcut.Empty, Loc.T("Bindings.Quick_Slot_Key2"), Loc.T("config.Bindings.QuickSlotKey2.help"));
		QuickSlotKeys[2] = Settings.Bind("12. Quick Slots", "QuickSlotKey3", KeyboardShortcut.Empty, Loc.T("Bindings.Quick_Slot_Key3"), Loc.T("config.Bindings.QuickSlotKey3.help"));
		QuickSlotKeys[3] = Settings.Bind("12. Quick Slots", "QuickSlotKey4", KeyboardShortcut.Empty, Loc.T("Bindings.Quick_Slot_Key4"), Loc.T("config.Bindings.QuickSlotKey4.help"));
		QuickSlotKeys[4] = Settings.Bind("12. Quick Slots", "QuickSlotKey5", KeyboardShortcut.Empty, Loc.T("Bindings.Quick_Slot_Key5"), Loc.T("config.Bindings.QuickSlotKey5.help"));
		QuickSlotKeys[5] = Settings.Bind("12. Quick Slots", "QuickSlotKey6", KeyboardShortcut.Empty, Loc.T("Bindings.Quick_Slot_Key6"), Loc.T("config.Bindings.QuickSlotKey6.help"));
		QuickSlotKeys[6] = Settings.Bind("12. Quick Slots", "QuickSlotKey7", KeyboardShortcut.Empty, Loc.T("Bindings.Quick_Slot_Key7"), Loc.T("config.Bindings.QuickSlotKey7.help"));
		QuickSlotKeys[7] = Settings.Bind("12. Quick Slots", "QuickSlotKey8", KeyboardShortcut.Empty, Loc.T("Bindings.Quick_Slot_Key8"), Loc.T("config.Bindings.QuickSlotKey8.help"));
		ShowQuickSlotBar = Settings.Bind("12. Quick Slots", "ShowQuickSlotBar", true, Loc.T("Bindings.Show_Quick_Slot_Bar"), Loc.T("config.Bindings.ShowQuickSlotBar.help"));
		QuickSlotBarX = Settings.Bind("12. Quick Slots", "QuickSlotBarX", 0.5f, Loc.T("Bindings.Quick_Slot_Bar_X"), Loc.T("config.Bindings.QuickSlotBarX.help"), new AcceptableValueRange<float>(0f, 1f));
		QuickSlotBarY = Settings.Bind("12. Quick Slots", "QuickSlotBarY", 0.88f, Loc.T("Bindings.Quick_Slot_Bar_Y"), Loc.T("config.Bindings.QuickSlotBarY.help"), new AcceptableValueRange<float>(0f, 1f));
		QuickSlotBarSize = Settings.Bind("12. Quick Slots", "QuickSlotBarSize", 48f, Loc.T("Bindings.Slot_size_px"), Loc.T("config.Bindings.QuickSlotBarSize.help"), new AcceptableValueRange<float>(28f, 80f));
		QuickSlotBarOpacity = Settings.Bind("12. Quick Slots", "QuickSlotBarOpacity", 0.55f, Loc.T("Bindings.Background_Opacity"), Loc.T("config.Bindings.QuickSlotBarOpacity.help"), new AcceptableValueRange<float>(0f, 1f));
		QuickSlotBarHideInInventory = Settings.Bind("12. Quick Slots", "QuickSlotBarHideInInventory", false, Loc.T("Bindings.Quick_Slot_Bar_Hide_In_Inventory"), Loc.T("config.Bindings.QuickSlotBarHideInInventory.help"));

		EquipmentRowEnabled = Settings.Bind("13. Equipment Area", "EquipmentRowEnabled", false, Loc.T("Bindings.Reserve_rows_for_equipment"), Loc.T("config.Bindings.EquipmentRowEnabled.help"));
		EquipmentRowFromBottom = Settings.Bind("13. Equipment Area", "EquipmentRowFromBottom", 2, Loc.T("Bindings.Equipment_Row_From_Bottom"), Loc.T("config.Bindings.EquipmentRowFromBottom.help"), new AcceptableValueRange<int>(1, 8));
		EquipmentRowCount = Settings.Bind("13. Equipment Area", "EquipmentRowCount", 1, Loc.T("Bindings.Equipment_Row_Count"), Loc.T("config.Bindings.EquipmentRowCount.help"), new AcceptableValueRange<int>(1, 3));

		HighlightRows = Settings.Bind("16. Slot Colors", "HighlightRows", false, Loc.T("Bindings.Highlight_reserved_rows"), Loc.T("config.Bindings.HighlightRows.help"));
		QuickSlotTint = Settings.Bind("16. Slot Colors", "QuickSlotTint", "#4AA3FF40", Loc.T("Bindings.Quick_Slot_Tint"), Loc.T("config.Bindings.QuickSlotTint.help"));
		EquipmentTint = Settings.Bind("16. Slot Colors", "EquipmentTint", "#FFD24A40", Loc.T("Bindings.Equipment_Tint"), Loc.T("config.Bindings.QuickSlotTint.help"));
		QualityColors = Settings.Bind("16. Slot Colors", "QualityColors", false, Loc.T("Bindings.Color_quality_levels"), Loc.T("config.Bindings.QualityColors.help"));
		DurabilityColors = Settings.Bind("16. Slot Colors", "DurabilityColors", false, Loc.T("Bindings.Color_durability_bars"), Loc.T("config.Bindings.DurabilityColors.help"));
		HotbarAmmoCount = Settings.Bind("16. Slot Colors", "HotbarAmmoCount", false, Loc.T("Bindings.Arrow_count_on_the_hotbar"), Loc.T("config.Bindings.HotbarAmmoCount.help"));

		InfiniteDurability = Settings.Bind("6. Durability", "InfiniteDurability", false, Loc.T("Bindings.Infinite_durability"), Loc.T("config.Bindings.InfiniteDurability.help"));
		DurabilityLossRate = Settings.Bind("6. Durability", "DurabilityLossRate", 0f, Loc.T("Bindings.Durability_Loss_Rate"), Loc.T("config.Bindings.DurabilityLossRate.help"), new AcceptableValueRange<float>(0f, 100f));
		AutoRepair = Settings.Bind("6. Durability", "AutoRepair", false, Loc.T("Bindings.Auto_repair_at_stations"), Loc.T("config.Bindings.AutoRepair.help"));

		CraftingModule.Bind();
		RecycleEnabled = Settings.Bind("26. Recycle", "RecycleEnabled", false, Loc.T("Bindings.Break_items_back_into_materials"), Loc.T("config.Bindings.RecycleEnabled.help"));
		RecycleKey = Settings.Bind("26. Recycle", "RecycleKey", new KeyboardShortcut(KeyCode.R), Loc.T("Bindings.Recycle_Key"), Loc.T("config.Bindings.RecycleKey.help"));
		RecycleRate = Settings.Bind("26. Recycle", "RecycleRate", 100f, Loc.T("Bindings.Recovery_rate"), Loc.T("config.Bindings.RecycleRate.help"), new AcceptableValueRange<float>(10f, 300f));
		RecycleHoldSeconds = Settings.Bind("26. Recycle", "RecycleHoldSeconds", 0.5f, Loc.T("Bindings.Recycle_Hold_Seconds"), Loc.T("config.Bindings.RecycleHoldSeconds.help"), new AcceptableValueRange<float>(0.1f, 3f));


		UpgradeNeverBreak = Settings.Bind("24. Reforging", "UpgradeNeverBreak", false, Loc.T("Bindings.Never_destroy_the_item"), Loc.T("config.Bindings.UpgradeNeverBreak.help"));
		UpgradeAlwaysSucceed = Settings.Bind("24. Reforging", "UpgradeAlwaysSucceed", false, Loc.T("Bindings.Always_succeed"), Loc.T("config.Bindings.UpgradeAlwaysSucceed.help"));
	}

	private void BindBuildingSettings()
	{
		NoRainDamage = Settings.Bind("19. Building", "NoRainDamage", false, Loc.T("Bindings.No_rain_damage_on_buildings"), Loc.T("config.Bindings.NoRainDamage.help"));
		IgnoreStructuralIntegrity = Settings.Bind("19. Building", "IgnoreStructuralIntegrity", false, Loc.T("Bindings.Ignore_structural_integrity"), Loc.T("config.Bindings.IgnoreStructuralIntegrity.help"));
		ProductionGroundOnly = Settings.Bind("19. Building", "ProductionGroundOnly", false, Loc.T("building.ground.name"), Loc.T("building.ground.help"));
		ProductionGroundPrefabs = Settings.Bind("19. Building", "ProductionGroundPrefabs", "", Loc.T("building.ground.extra"), Loc.T("building.ground.extra.help"));
		ProductionGroundOnly.SettingChanged += (_, _) =>
		{
			StationGround.Reset();
			BaseDetection.RangeChanged();
		};
		ProductionGroundPrefabs.SettingChanged += (_, _) => StationGround.Reset();
		BuildInNoBuildZones = Settings.Bind("19. Building", "BuildInNoBuildZones", false, Loc.T("Bindings.Build_in_no_build_zones"), Loc.T("config.Bindings.BuildInNoBuildZones.help"));
		NoBuildCost = Settings.Bind("19. Building", "NoBuildCost", false, Loc.T("Bindings.No_build_cost"), Loc.T("config.Bindings.NoBuildCost.help"));
		NoCraftCost = Settings.Bind("19. Building", "NoCraftCost", false, Loc.T("Bindings.No_crafting_cost"), Loc.T("config.Bindings.NoCraftCost.help"));
		AreaRepairRadius = Settings.Bind("19. Building", "AreaRepairRadius", 15f, Loc.T("Bindings.Area_repair_radius_m_0_vanilla"), Loc.T("config.Bindings.AreaRepairRadius.help"), new AcceptableValueRange<float>(0f, 30f));
		TerrainToolRadius = Settings.Bind("19. Building", "TerrainToolRadius", 100f, Loc.T("Bindings.Terrain_Tool_Radius"), Loc.T("config.Bindings.TerrainToolRadius.help"), new AcceptableValueRange<float>(50f, 300f));
		BuildTilt = Settings.Bind("19. Building", "BuildTilt", false, Loc.T("Bindings.Tilt_pieces"), Loc.T("config.Bindings.BuildTilt.help"));
		TiltKeyX = Settings.Bind("19. Building", "TiltKeyX", new KeyboardShortcut(KeyCode.LeftControl), Loc.T("Bindings.Tilt_Key_X"), Loc.T("config.Bindings.TiltKeyX.help"));
		TiltKeyZ = Settings.Bind("19. Building", "TiltKeyZ", new KeyboardShortcut(KeyCode.LeftAlt), Loc.T("Bindings.Tilt_Key_Z"), Loc.T("config.Bindings.TiltKeyZ.help"));
		TiltResetKey = Settings.Bind("19. Building", "TiltResetKey", new KeyboardShortcut(KeyCode.K), Loc.T("Bindings.Tilt_Reset_Key"), Loc.T("config.Bindings.TiltResetKey.help"));
		ReturnAllBuildMaterials = Settings.Bind("19. Building", "ReturnAllBuildMaterials", false, Loc.T("Bindings.Return_all_building_ingredients"), Loc.T("config.Bindings.ReturnAllBuildMaterials.help"));
		TerrainToolRadius.SettingChanged += (_, _) => TerrainRadius.Apply();

		BlueprintEnabled = Settings.Bind("18. Blueprint", "BlueprintEnabled", false, Loc.T("Bindings.Blueprint_tool"), Loc.T("config.Bindings.BlueprintEnabled.help"));
		BlueprintCopyKey = Settings.Bind("18. Blueprint", "BlueprintCopyKey", new KeyboardShortcut(KeyCode.F7), Loc.T("Bindings.Blueprint_Copy_Key"), Loc.T("config.Bindings.BlueprintCopyKey.help"));
		BlueprintPasteKey = Settings.Bind("18. Blueprint", "BlueprintPasteKey", new KeyboardShortcut(KeyCode.F8), Loc.T("Bindings.Blueprint_Paste_Key"), Loc.T("config.Bindings.BlueprintPasteKey.help"));
		BlueprintRadius = Settings.Bind("18. Blueprint", "BlueprintRadius", 30f, Loc.T("Bindings.Blueprint_Radius"), Loc.T("config.Bindings.BlueprintRadius.help"), new AcceptableValueRange<float>(5f, 100f));
		BlueprintUp = Settings.Bind("18. Blueprint", "BlueprintUp", 30f, Loc.T("Bindings.Height_above_m"), Loc.T("config.Bindings.BlueprintUp.help"), new AcceptableValueRange<float>(5f, 100f));
		BlueprintDown = Settings.Bind("18. Blueprint", "BlueprintDown", 15f, Loc.T("Bindings.Depth_below_m"), Loc.T("config.Bindings.BlueprintDown.help"), new AcceptableValueRange<float>(5f, 100f));
		BlueprintPiecesPerFrame = Settings.Bind("18. Blueprint", "BlueprintPiecesPerFrame", 20, Loc.T("Bindings.Pieces_per_frame"), Loc.T("config.Bindings.BlueprintPiecesPerFrame.help"), new AcceptableValueRange<int>(1, 200));
		BlueprintNoCollapse = Settings.Bind("18. Blueprint", "BlueprintNoCollapse", true, Loc.T("Bindings.Pasted_buildings_never_collapse"), Loc.T("config.Bindings.BlueprintNoCollapse.help"));
		BlueprintCopyTerrain = Settings.Bind("18. Blueprint", "BlueprintCopyTerrain", true, Loc.T("Bindings.Copy_terrain_too"), Loc.T("config.Bindings.BlueprintCopyTerrain.help"));

		StationRangeEnabled = Settings.Bind("20. Station Range", "StationRangeEnabled", false, Loc.T("Bindings.Custom_station_range"), Loc.T("config.Bindings.StationRangeEnabled.help"));
		StationBuildRange = Settings.Bind("20. Station Range", "StationBuildRange", 50f, Loc.T("Bindings.Station_Build_Range"), Loc.T("config.Bindings.StationBuildRange.help"), new AcceptableValueRange<float>(10f, 100f));
		StationRangeEnabled.SettingChanged += (_, _) => BaseDetection.RangeChanged();
		StationBuildRange.SettingChanged += (_, _) => BaseDetection.RangeChanged();

		NoRoofNeeded = Settings.Bind("25. Shelter", "NoRoofNeeded", false, Loc.T("Bindings.Stations_work_without_a_roof"), Loc.T("config.Bindings.NoRoofNeeded.help"));
	}

	private void BindCharacterSettings()
	{
		KeepInventory = Settings.Bind("1. Death", "KeepInventory", true, Loc.T("Bindings.Keep_items"), Loc.T("config.Bindings.KeepInventory.help"));
		KeepSkills = Settings.Bind("1. Death", "KeepSkills", true, Loc.T("Bindings.Keep_skills"), Loc.T("config.Bindings.KeepSkills.help"));
		KeepFood = Settings.Bind("1. Death", "KeepFood", false, Loc.T("Bindings.Keep_food_buffs"), Loc.T("config.Bindings.KeepFood.help"));
		KeepGearOnDeath = Settings.Bind("1. Death", "KeepGearOnDeath", false, Loc.T("Bindings.Keep_gear_and_hotbar_only"), Loc.T("config.Bindings.KeepGearOnDeath.help"));
		RescueSettings.Bind();

		CustomCarryWeightEnabled = Settings.Bind("3. Weight", "CustomCarryWeightEnabled", true, Loc.T("Bindings.CustomCarryWeightEnabled"), Loc.T("config.Bindings.CustomCarryWeightEnabled.help"));
		MaxCarryWeight = Settings.Bind("3. Weight", "MaxCarryWeight", 600f, Loc.T("Bindings.Max_Carry_Weight"), Loc.T("config.Bindings.MaxCarryWeight.help"), new AcceptableValueRange<float>(300f, 100000f));
		UnlimitedCarryWeight = Settings.Bind("3. Weight", "UnlimitedCarryWeight", false, Loc.T("Bindings.UnlimitedCarryWeight"), Loc.T("config.Bindings.UnlimitedCarryWeight.help"));

		SkillGainRate = Settings.Bind("14. Skills", "SkillGainRate", 1f, Loc.T("Bindings.Skill_gain_rate_1_vanilla"), Loc.T("config.Bindings.SkillGainRate.help"), new AcceptableValueRange<float>(0.1f, 20f));
		Skills.SkillType[] types = SkillRates.Types;
		for (int i = 0; i < types.Length; i++)
		{
			Skills.SkillType key = types[i];
			SkillRates.Rates[key] = Settings.Bind("14. Skills", "Rate" + key, 1f, Loc.T("skill.rate", ConfigLabels.Skill(key)), Loc.T("config.Bindings.Rate.help"), new AcceptableValueRange<float>(0f, 10f));
		}

		PassiveGuardianPower = Settings.Bind("17. Forsaken Power", "PassiveGuardianPower", false, Loc.T("Bindings.Always_active"), Loc.T("config.Bindings.PassiveGuardianPower.help"));
		GuardianPowerCooldown = Settings.Bind("17. Forsaken Power", "GuardianPowerCooldown", 100f, Loc.T("Bindings.Guardian_Power_Cooldown"), Loc.T("config.Bindings.GuardianPowerCooldown.help"), new AcceptableValueRange<float>(0f, 100f));

		StaminaCost = Settings.Bind("29. Stamina", "StaminaCost", 100f, Loc.T("Bindings.Stamina_Cost"), Loc.T("config.Bindings.StaminaCost.help"), new AcceptableValueRange<float>(0f, 100f));
		EitrCost = Settings.Bind("29. Stamina", "EitrCost", 100f, Loc.T("Bindings.Eitr_Cost"), Loc.T("config.Bindings.EitrCost.help"), new AcceptableValueRange<float>(0f, 100f));
		StaminaRegenPercent = Settings.Bind("29. Stamina", "StaminaRegenPercent", 100f, Loc.T("Bindings.Stamina_Regen_Percent"), Loc.T("config.Bindings.StaminaRegenPercent.help"), new AcceptableValueRange<float>(100f, 500f));
		StaminaRegenDelayPercent = Settings.Bind("29. Stamina", "StaminaRegenDelayPercent", 100f, Loc.T("Bindings.Stamina_Regen_Delay_Percent"), Loc.T("config.Bindings.StaminaRegenDelayPercent.help"), new AcceptableValueRange<float>(0f, 100f));
		BuildStaminaRate = Settings.Bind("29. Stamina", "BuildStaminaRate", 100f, Loc.T("Bindings.Build_Stamina_Rate"), Loc.T("config.Bindings.BuildStaminaRate.help"), new AcceptableValueRange<float>(0f, 100f));

		NoFoodDecay = Settings.Bind("33. Food", "NoFoodDecay", false, Loc.T("Bindings.No_food_decay"), Loc.T("config.Bindings.NoFoodDecay.help"));
		FoodTimerSpeed = Settings.Bind("33. Food", "FoodTimerSpeed", 100f, Loc.T("Bindings.Food_Timer_Speed"), Loc.T("config.Bindings.FoodTimerSpeed.help"), new AcceptableValueRange<float>(0f, 100f));
		MeadCooldown = Settings.Bind("33. Food", "MeadCooldown", 100f, Loc.T("Bindings.Mead_Cooldown"), Loc.T("config.Bindings.MeadCooldown.help"), new AcceptableValueRange<float>(0f, 100f));
		MeadDuration = Settings.Bind("33. Food", "MeadDuration", 100f, Loc.T("Bindings.Mead_Duration"), Loc.T("config.Bindings.MeadDuration.help"), new AcceptableValueRange<float>(100f, 1000f));
		AutoEat = Settings.Bind("33. Food", "AutoEat", false, Loc.T("Bindings.Auto_eat"), Loc.T("config.Bindings.AutoEat.help"));
		AutoEatPercent = Settings.Bind("33. Food", "AutoEatPercent", 50f, Loc.T("Bindings.Eat_again_below"), Loc.T("config.Bindings.AutoEatPercent.help"), new AcceptableValueRange<float>(1f, 50f));
		AutoEatKey = Settings.Bind("33. Food", "AutoEatKey", KeyboardShortcut.Empty, Loc.T("Bindings.Auto_Eat_Key"), Loc.T("config.Bindings.AutoEatKey.help"));
		FoodMinStrength = Settings.Bind("33. Food", "FoodMinStrength", 100f, Loc.T("Bindings.Food_Min_Strength"), Loc.T("config.Bindings.FoodMinStrength.help"), new AcceptableValueRange<float>(0f, 100f));

		EquipWhileRunning = Settings.Bind("31. Weapon Swap", "EquipWhileRunning", false, Loc.T("Bindings.Swap_weapons_while_running"), Loc.T("config.Bindings.EquipWhileRunning.help"));
		ReloadWhileRunning = Settings.Bind("31. Weapon Swap", "ReloadWhileRunning", false, Loc.T("Bindings.Reload_while_running"), Loc.T("config.Bindings.ReloadWhileRunning.help"));
		AutoEquipShield = Settings.Bind("31. Weapon Swap", "AutoEquipShield", false, Loc.T("Bindings.Equip_a_shield_with_one_handed_weapons"), Loc.T("config.Bindings.AutoEquipShield.help"));
		Equipment.EquipmentModule.Bind();

		MeleeAimAngle = Settings.Bind("22. Melee", "MeleeAimAngle", 0f, Loc.T("Bindings.Up_down_aim_angle_0_vanilla"), Loc.T("config.Bindings.MeleeAimAngle.help"), new AcceptableValueRange<float>(0f, 90f));

		ArcheryTweaks = Settings.Bind("8. Archery", "ArcheryTweaks", false, Loc.T("Bindings.Arrow_trajectory_tweaks"), Loc.T("config.Bindings.ArcheryTweaks.help"));
		ProjectileGravity = Settings.Bind("8. Archery", "ProjectileGravity", 0.5f, Loc.T("Bindings.Projectile_Gravity"), Loc.T("config.Bindings.ProjectileGravity.help"), new AcceptableValueRange<float>(0f, 1f));
		ProjectileVelocity = Settings.Bind("8. Archery", "ProjectileVelocity", 1.5f, Loc.T("Bindings.Projectile_Velocity"), Loc.T("config.Bindings.ProjectileVelocity.help"), new AcceptableValueRange<float>(1f, 4f));
		ConvergeAim = Settings.Bind("8. Archery", "ConvergeAim", false, Loc.T("Bindings.Arrows_hit_the_crosshair"), Loc.T("config.Bindings.ConvergeAim.help"));
		NoProjectileSpread = Settings.Bind("8. Archery", "NoProjectileSpread", false, Loc.T("Bindings.No_spread"), Loc.T("config.Bindings.NoProjectileSpread.help"));

		Diving.DiveSettings.Bind();
		SwimSpeedPercent = Settings.Bind("44. Movement", "SwimSpeedPercent", 100f, Loc.T("Bindings.Swim_Speed_Percent"), Loc.T("config.Bindings.SwimSpeedPercent.help"), new AcceptableValueRange<float>(100f, 300f));
		SwimStaminaPercent = Settings.Bind("44. Movement", "SwimStaminaPercent", 100f, Loc.T("Bindings.Swim_Stamina_Percent"), Loc.T("config.Bindings.SwimStaminaPercent.help"), new AcceptableValueRange<float>(0f, 100f));
		WalkSpeedPercent = Settings.Bind("44. Movement", "WalkSpeedPercent", 100f, Loc.T("Bindings.Walk_Speed_Percent"), Loc.T("config.Bindings.WalkSpeedPercent.help"), new AcceptableValueRange<float>(50f, 200f));
		RunSpeedPercent = Settings.Bind("44. Movement", "RunSpeedPercent", 100f, Loc.T("Bindings.Run_Speed_Percent"), Loc.T("config.Bindings.RunSpeedPercent.help"), new AcceptableValueRange<float>(50f, 200f));
		SneakSpeedPercent = Settings.Bind("44. Movement", "SneakSpeedPercent", 100f, Loc.T("Bindings.Sneak_Speed_Percent"), Loc.T("config.Bindings.SneakSpeedPercent.help"), new AcceptableValueRange<float>(50f, 200f));
		JumpHeightPercent = Settings.Bind("44. Movement", "JumpHeightPercent", 100f, Loc.T("Bindings.Jump_Height_Percent"), Loc.T("config.Bindings.JumpHeightPercent.help"), new AcceptableValueRange<float>(25f, 200f));
		RunStaminaPercent = Settings.Bind("44. Movement", "RunStaminaPercent", 100f, Loc.T("Bindings.Run_Stamina_Percent"), Loc.T("config.Bindings.RunStaminaPercent.help"), new AcceptableValueRange<float>(0f, 200f));
		SneakStaminaPercent = Settings.Bind("44. Movement", "SneakStaminaPercent", 100f, Loc.T("Bindings.Sneak_Stamina_Percent"), Loc.T("config.Bindings.SneakStaminaPercent.help"), new AcceptableValueRange<float>(0f, 200f));
		JumpStaminaPercent = Settings.Bind("44. Movement", "JumpStaminaPercent", 100f, Loc.T("Bindings.Jump_Stamina_Percent"), Loc.T("config.Bindings.JumpStaminaPercent.help"), new AcceptableValueRange<float>(0f, 200f));
		SurfaceMovement.Bind();

		AlwaysRunEnabled = Settings.Bind("30. Always Run", "AlwaysRunEnabled", false, Loc.T("Bindings.Always_run"), Loc.T("config.Bindings.AlwaysRunEnabled.help"));
		AlwaysRunKey = Settings.Bind("30. Always Run", "AlwaysRunKey", new KeyboardShortcut(KeyCode.J), Loc.T("Bindings.Always_Run_Key"), Loc.T("config.Bindings.AlwaysRunKey.help"));
	}

	private void BindWorldSettings()
	{
		ConfigActions.BindMapKeys();
		DungeonPinRange = Settings.Bind("23. Map", "DungeonPinRange", 2000f, Loc.T("Bindings.Dungeon_Pin_Range"), Loc.T("config.Bindings.DungeonPinRange.help"), new AcceptableValueRange<float>(0f, 10000f));
		DungeonPinRarity = Settings.Bind("23. Map", "DungeonPinRarity", 30, Loc.T("Bindings.Dungeon_Pin_Rarity"), Loc.T("config.Bindings.DungeonPinRarity.help"), new AcceptableValueRange<int>(0, 500));
		DungeonPinMax = Settings.Bind("23. Map", "DungeonPinMax", 200, Loc.T("Bindings.Dungeon_Pin_Max"), Loc.T("config.Bindings.DungeonPinMax.help"), new AcceptableValueRange<int>(10, 1000));
		ExploreRadius = Settings.Bind("23. Map", "ExploreRadius", 100f, Loc.T("Bindings.Explore_Radius"), Loc.T("config.Bindings.ExploreRadius.help"), new AcceptableValueRange<float>(100f, 1000f));
		AutoPinOres = Settings.Bind("23. Map", "AutoPinOres", false, Loc.T("Bindings.Pin_ore_deposits_automatically"), Loc.T("config.Bindings.AutoPinOres.help"));
		AutoPinPickables = Settings.Bind("23. Map", "AutoPinPickables", false, Loc.T("Bindings.Pin_berries_mushrooms_and_herbs_automatically"), Loc.T("config.Bindings.AutoPinPickables.help"));
		AutoPinRadius = Settings.Bind("23. Map", "AutoPinRadius", 30f, Loc.T("Bindings.Auto_Pin_Radius"), Loc.T("config.Bindings.AutoPinRadius.help"), new AcceptableValueRange<float>(10f, 40f));
		AutoPinSkip = Settings.Bind("23. Map", "AutoPinSkip", "", Loc.T("Bindings.Auto_Pin_Skip"), Loc.T("config.Bindings.AutoPinSkip.help"));
		AutoPinDungeons = Settings.Bind("23. Map", "AutoPinDungeons", false, Loc.T("Bindings.Pin_nearby_caves_and_dungeons_automatically"), Loc.T("config.Bindings.AutoPinDungeons.help"));
		AutoPinPortals = Settings.Bind("23. Map", "AutoPinPortals", false, Loc.T("Bindings.Show_portals"), Loc.T("config.Bindings.AutoPinPortals.help"));
		AutoPinMistlands = Settings.Bind("23. Map", "AutoPinMistlands", false, Loc.T("Bindings.Show_nearby_Mistlands_resources"), Loc.T("config.Bindings.AutoPinMistlands.help"));

		MapShare = Settings.Bind("38. Map Sharing", "MapShare", false, Loc.T("Bindings.Share_explored_map"), Loc.T("config.Bindings.MapShare.help"));

		UnrestrictedPortals = Settings.Bind("2. Portals", "UnrestrictedPortals", false, Loc.T("Bindings.Unrestricted_portals"), Loc.T("config.Bindings.UnrestrictedPortals.help"));
		QuickTeleport.QuickTeleportPlugin.Bind();

		PortalDomain.Bind();
		PortalMapEnabled = Settings.Bind("28. Map Teleport", "PortalMapEnabled", false, Loc.T("Bindings.Portal_From_Map"), Loc.T("config.Bindings.PortalMapEnabled.help"));
		PortalMapRestrictItems = Settings.Bind("28. Map Teleport", "PortalMapRestrictItems", true, Loc.T("Bindings.Apply_portal_item_restrictions"), Loc.T("config.Bindings.PortalMapRestrictItems.help"));
		TeleportMapEnabled = Settings.Bind("28. Map Teleport", "TeleportMapEnabled", false, Loc.T("Bindings.Teleport_to_explored_places"), Loc.T("config.Bindings.TeleportMapEnabled.help"));
		TeleportMapKey = Settings.Bind("28. Map Teleport", "TeleportMapKey", new KeyboardShortcut(KeyCode.T), Loc.T("Bindings.Teleport_Map_Key"), Loc.T("config.Bindings.TeleportMapKey.help"));
		TeleportMapHoldSeconds = Settings.Bind("28. Map Teleport", "TeleportMapHoldSeconds", 0.8f, Loc.T("Bindings.Teleport_Map_Hold_Seconds"), Loc.T("config.Bindings.TeleportMapHoldSeconds.help"), new AcceptableValueRange<float>(0.1f, 3f));
		TeleportMapCooldown = Settings.Bind("28. Map Teleport", "TeleportMapCooldown", 0f, Loc.T("Bindings.Teleport_Map_Cooldown"), Loc.T("config.Bindings.TeleportMapCooldown.help"), new AcceptableValueRange<float>(0f, 7200f));
		TeleportMapBlockInCombat = Settings.Bind("28. Map Teleport", "TeleportMapBlockInCombat", false, Loc.T("Bindings.Block_while_in_combat"), Loc.T("config.Bindings.TeleportMapBlockInCombat.help"));

		TeleportHomeEnabled = Settings.Bind("10. Teleport Home", "TeleportHomeEnabled", false, Loc.T("Bindings.Teleport_home"), Loc.T("config.Bindings.TeleportHomeEnabled.help"));
		TeleportHomeKey = Settings.Bind("10. Teleport Home", "TeleportHomeKey", new KeyboardShortcut(KeyCode.H), Loc.T("Bindings.Teleport_Home_Key"), Loc.T("config.Bindings.TeleportHomeKey.help"));
		TeleportChannelSeconds = Settings.Bind("10. Teleport Home", "TeleportChannelSeconds", 0f, Loc.T("Bindings.Teleport_Channel_Seconds"), Loc.T("config.Bindings.TeleportChannelSeconds.help"), new AcceptableValueRange<float>(0f, 10f));
		TeleportBlockInCombat = Settings.Bind("10. Teleport Home", "TeleportBlockInCombat", false, Loc.T("Bindings.Block_while_in_combat"), Loc.T("config.Bindings.TeleportMapBlockInCombat.help"));
		TeleportCooldown = Settings.Bind("10. Teleport Home", "TeleportCooldown", 0f, Loc.T("Bindings.Teleport_Cooldown"), Loc.T("config.Bindings.TeleportCooldown.help"), new AcceptableValueRange<float>(0f, 7200f));

		TeleportPlayerEnabled = Settings.Bind("11. Teleport to Player", "TeleportPlayerEnabled", false, Loc.T("Bindings.Teleport_to_player"), Loc.T("config.Bindings.TeleportPlayerEnabled.help"));
		TeleportPlayerKey = Settings.Bind("11. Teleport to Player", "TeleportPlayerKey", new KeyboardShortcut(KeyCode.G), Loc.T("Bindings.Teleport_Player_Key"), Loc.T("config.Bindings.TeleportPlayerKey.help"));
		TeleportPlayerCooldown = Settings.Bind("11. Teleport to Player", "TeleportPlayerCooldown", 0f, Loc.T("Bindings.Teleport_Player_Cooldown"), Loc.T("config.Bindings.TeleportPlayerCooldown.help"), new AcceptableValueRange<float>(0f, 7200f));

		BoatSpeed = Settings.Bind("34. Sailing", "BoatSpeed", 100f, Loc.T("Bindings.Boat_Speed"), Loc.T("config.Bindings.BoatSpeed.help"), new AcceptableValueRange<float>(100f, 300f));

		WeatherEnabled = Settings.Bind("35. Weather", "WeatherEnabled", false, Loc.T("Bindings.Adjust_weather"), Loc.T("config.Bindings.WeatherEnabled.help"));
		WeatherIntensity = Settings.Bind("35. Weather", "WeatherIntensity", 50f, Loc.T("Bindings.Weather_Intensity"), Loc.T("config.Bindings.WeatherIntensity.help"), new AcceptableValueRange<float>(0f, 100f));
		FogDensity = Settings.Bind("35. Weather", "FogDensity", 100f, Loc.T("Bindings.Fog_Density"), Loc.T("config.Bindings.FogDensity.help"), new AcceptableValueRange<float>(0f, 200f));
		DaylightPercent = Settings.Bind("35. Weather", "DaylightPercent", 70f, Loc.T("Bindings.Daylight_share_70_vanilla"), Loc.T("config.Bindings.DaylightPercent.help"), new AcceptableValueRange<float>(30f, 90f));
		FreezeTime = Settings.Bind("35. Weather", "FreezeTime", false, Loc.T("Bindings.Freeze_time_of_day"), Loc.T("config.Bindings.FreezeTime.help"));
		FreezeTimeHour = Settings.Bind("35. Weather", "FreezeTimeHour", 12f, Loc.T("Bindings.Freeze_Time_Hour"), Loc.T("config.Bindings.FreezeTimeHour.help"), new AcceptableValueRange<float>(0f, 24f));
		KeepSailWind = Settings.Bind("35. Weather", "KeepSailWind", true, Loc.T("Bindings.Keep_vanilla_wind_for_sailing"), Loc.T("config.Bindings.KeepSailWind.help"));

		LootMultiplierEnabled = Settings.Bind("27. Loot", "LootMultiplierEnabled", false, Loc.T("Bindings.Loot_multiplier"), Loc.T("config.Bindings.LootMultiplierEnabled.help"));
		LootMultiplier = Settings.Bind("27. Loot", "LootMultiplier", 2f, Loc.T("Bindings.Loot_Multiplier"), Loc.T("config.Bindings.LootMultiplier.help"), new AcceptableValueRange<float>(1f, 10f));
		InstantLootDrop = Settings.Bind("27. Loot", "InstantLootDrop", true, Loc.T("Bindings.Drop_loot_immediately"), Loc.T("config.Bindings.InstantLootDrop.help"));
		ResourceMultiplier = Settings.Bind("27. Loot", "ResourceMultiplier", false, Loc.T("Bindings.Apply_to_mining_and_logging_too"), Loc.T("config.Bindings.ResourceMultiplier.help"));
		AutoPickupRange = Settings.Bind("27. Loot", "AutoPickupRange", 2f, Loc.T("Bindings.Auto_Pickup_Range"), Loc.T("config.Bindings.AutoPickupRange.help"), new AcceptableValueRange<float>(1f, 20f));
		WildHighlight.Bind();
		FloatingItems = Settings.Bind("27. Loot", "FloatingItems", false, Loc.T("Bindings.Items_float_on_water"), Loc.T("config.Bindings.FloatingItems.help"));

		FarmingModule.Bind();
		CropsAnyBiome = Settings.Bind("37. Planting", "CropsAnyBiome", false, Loc.T("Bindings.Crops_grow_in_any_biome"), Loc.T("config.Bindings.CropsAnyBiome.help"));
		PickableRegrowPercent = Settings.Bind("37. Planting", "PickableRegrowPercent", 100f, Loc.T("Bindings.Pickable_Regrow_Percent"), Loc.T("config.Bindings.PickableRegrowPercent.help"), new AcceptableValueRange<float>(10f, 300f));
		ShowRegrowTime = Settings.Bind("37. Planting", "ShowRegrowTime", false, Loc.T("Bindings.Show_time_until_regrow"), Loc.T("config.Bindings.ShowRegrowTime.help"));

		VeinMineOre = Settings.Bind("42. Mining", "VeinMineOre", false, Loc.T("Bindings.Vein_mine_ores"), Loc.T("config.Bindings.VeinMineOre.help"));
		VeinMineStone = Settings.Bind("42. Mining", "VeinMineStone", false, Loc.T("Bindings.Vein_mine_rocks_and_others"), Loc.T("config.Bindings.VeinMineStone.help"));
		TreeFellLogs = Settings.Bind("42. Mining", "TreeFellLogs", false, Loc.T("Bindings.Felled_trees_split_into_wood"), Loc.T("config.Bindings.TreeFellLogs.help"));

		FishingReelSpeed = Settings.Bind("40. Fishing", "FishingReelSpeed", 100f, Loc.T("Bindings.Fishing_Reel_Speed"), Loc.T("config.Bindings.FishingReelSpeed.help"), new AcceptableValueRange<float>(100f, 500f));
		FishingInstant = Settings.Bind("40. Fishing", "FishingInstant", false, Loc.T("Bindings.Instant_catch"), Loc.T("config.Bindings.FishingInstant.help"));

		TransportModule.Bind();
		Vehicles.VehicleModule.Bind();
		CommandAllTamed = Settings.Bind("32. Pets", "CommandAllTamed", false, Loc.T("Bindings.Every_tamed_animal_can_follow"), Loc.T("config.Bindings.CommandAllTamed.help"));
		TamingTime = Settings.Bind("32. Pets", "TamingTime", 100f, Loc.T("Bindings.Taming_Time"), Loc.T("config.Bindings.TamingTime.help"), new AcceptableValueRange<float>(5f, 100f));
		TamedBuildDamage = Settings.Bind("32. Pets", "TamedBuildDamage", 100f, Loc.T("Bindings.Tamed_Build_Damage"), Loc.T("config.Bindings.TamedBuildDamage.help"), new AcceptableValueRange<float>(0f, 100f));
		ShowTameInfo = Settings.Bind("32. Pets", "ShowTameInfo", false, Loc.T("Bindings.Show_animal_and_egg_timers"), Loc.T("config.Bindings.ShowTameInfo.help"));
	}

	private void BindDisplayAndComfortSettings()
	{
		ShowClock = Settings.Bind("39. Display", "ShowClock", false, Loc.T("Bindings.Show_clock"), Loc.T("config.Bindings.ShowClock.help"));
		ClockX = Settings.Bind("39. Display", "ClockX", 0.5f, Loc.T("Bindings.Clock_X"), Loc.T("config.Bindings.ClockX.help"), new AcceptableValueRange<float>(0f, 1f));
		ClockY = Settings.Bind("39. Display", "ClockY", 0f, Loc.T("Bindings.Clock_Y"), Loc.T("config.Bindings.ClockY.help"), new AcceptableValueRange<float>(0f, 1f));
		ClockSize = Settings.Bind("39. Display", "ClockSize", 100f, Loc.T("Bindings.Clock_size"), Loc.T("config.Bindings.ClockSize.help"), new AcceptableValueRange<float>(50f, 200f));
		CameraFov = Settings.Bind("39. Display", "CameraFov", 65f, Loc.T("Bindings.Camera_Fov"), Loc.T("config.Bindings.CameraFov.help"), new AcceptableValueRange<float>(40f, 120f));
		CameraMaxDistance = Settings.Bind("39. Display", "CameraMaxDistance", 6f, Loc.T("Bindings.Camera_Max_Distance"), Loc.T("config.Bindings.CameraMaxDistance.help"), new AcceptableValueRange<float>(2f, 30f));
		WispRange = Settings.Bind("39. Display", "WispRange", 100f, Loc.T("Bindings.Wisp_Range"), Loc.T("config.Bindings.WispRange.help"), new AcceptableValueRange<float>(50f, 500f));
		NoDamageFlash = Settings.Bind("39. Display", "NoDamageFlash", false, Loc.T("Bindings.No_red_flash_when_hit"), Loc.T("config.Bindings.NoDamageFlash.help"));
		CameraShakePercent = Settings.Bind("39. Display", "CameraShakePercent", 100f, Loc.T("Bindings.Camera_Shake_Percent"), Loc.T("config.Bindings.CameraShakePercent.help"), new AcceptableValueRange<float>(0f, 100f));
		WispRange.SettingChanged += (_, _) => WispLight.ApplyAll();

		PlayerNameplateDistance = Settings.Bind("15. Nameplates", "PlayerNameplateDistance", 10f, Loc.T("Bindings.Player_Nameplate_Distance"), Loc.T("config.Bindings.PlayerNameplateDistance.help"), new AcceptableValueRange<float>(10f, 500f));

		ConfigActions.BindTranslationKey();
		WindowOpacity = Settings.Bind("0. Menu", "WindowOpacity", 0.8f, Loc.T("Bindings.Window_Opacity"), Loc.T("config.Bindings.WindowOpacity.help"), new AcceptableValueRange<float>(0.3f, 1f));
		UiAutoScale = Settings.Bind("0. Menu", "UiAutoScale", true, Loc.T("Bindings.Scale_up_on_large_screens"), Loc.T("config.Bindings.UiAutoScale.help"));
		UiScalePercent = Settings.Bind("0. Menu", "UiScalePercent", 100f, Loc.T("Bindings.Ui_Scale_Percent"), Loc.T("config.Bindings.UiScalePercent.help"), new AcceptableValueRange<float>(50f, 300f));

		SleepAnyBed = Settings.Bind("45. Comfort", "SleepAnyBed", false, Loc.T("Bindings.Sleep_in_any_bed"), Loc.T("config.Bindings.SleepAnyBed.help"));
		SkipIntro = Settings.Bind("45. Comfort", "SkipIntro", false, Loc.T("Bindings.Skip_the_intro"), Loc.T("config.Bindings.SkipIntro.help"));
		AutoDoors = Settings.Bind("45. Comfort", "AutoDoors", false, Loc.T("Bindings.Automatic_doors"), Loc.T("config.Bindings.AutoDoors.help"));
		RestedDelay = Settings.Bind("45. Comfort", "RestedDelay", 20f, Loc.T("Bindings.Rested_Delay"), Loc.T("config.Bindings.RestedDelay.help"), new AcceptableValueRange<float>(0f, 20f));
		PassThroughTamed = Settings.Bind("45. Comfort", "PassThroughTamed", false, Loc.T("Bindings.Walk_through_tamed_animals_and_summons"), Loc.T("config.Bindings.PassThroughTamed.help"));
		PlayerProgress.AchievementProgress.Initialize();
	}
}
