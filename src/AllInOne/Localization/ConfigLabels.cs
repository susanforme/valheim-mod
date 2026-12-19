namespace AllInOne;

// ConfigurationManager groups by the visible category, while ConfigSchema supplies invariant IDs for files and RPCs.
internal static class ConfigLabels
{
	// Resolve the startup language only after Loc.Init has read the game preference.
	static ConfigLabels() { }

	// The manager supports one collapsible category per entry. The local selector filters
	// those categories and is never part of a server snapshot.
	internal static readonly string All = Loc.T("common.all");
	private static readonly string Production = Loc.T("ConfigLabels.01_Production_automation");
	private static readonly string Containers = Loc.T("ConfigLabels.02_Container_resources");
	private static readonly string Inventory = Loc.T("ConfigLabels.03_Inventory_and_crafting");
	private static readonly string Building = Loc.T("ConfigLabels.04_Building_and_blueprints");
	private static readonly string Character = Loc.T("ConfigLabels.05_Character_and_skills");
	private static readonly string Combat = Loc.T("ConfigLabels.06_Equipment_and_combat");
	private static readonly string Movement = Loc.T("ConfigLabels.07_Movement_and_terrain");
	private static readonly string Travel = Loc.T("ConfigLabels.08_Map_and_travel");
	private static readonly string World = Loc.T("ConfigLabels.09_World_and_gathering");
	private static readonly string Display = Loc.T("ConfigLabels.10_Interface_and_convenience");
	private static readonly string Progress = Loc.T("ConfigLabels.11_Achievements");

	internal static readonly string[] Topics =
	{
		All, Production, Containers, Inventory, Building, Character, Combat, Movement, Travel, World, Display, Progress
	};

	internal static string ModuleTopic(string section) => section.Split(' ')[0] switch
	{
		"BetterArchery" => Combat,
		"ImpactfulSkills" or "BalrondExtraSkills" => Character,
		"AdventureBackpacks" => Inventory,
		"Network" or "CommunityPatch" or "Hooked" or "SpawnThat" or "DryPits" or "HearthBelow" => World,
		"LongshipUpgrades" or "Sailing" => Travel,
		"LittleUI" => Display,
		"Planning" or "DirtyHoe" or "MorePrefabs" => Building,
		"Encyclopedia" or "MultiUserChest" or "ExtraSlots" => Inventory,
		"Stack" or "BatchCraft" or "Reclaim" or "Signs" or "UseItem" => Inventory,
		"Logistics" => Containers,
		"BuildMenu" or "Terrain" or "Redecorate" => Building,
		"Tame" => World,
		"Pantry" => Production,
		"Compass" => Travel,
		"Flora" or "Planting" => World,
		"PortalList" or "Transport" or "Transit" => Travel,
		"Diving" => Movement,
		_ => throw new System.ArgumentException("Unknown AllInOne module: " + section)
	};

	internal static (string Topic, string Group) Category(string section, string key)
	{
		return section switch
		{
			"0. Menu" when key is "TopicFilter" or "LogLevel" => (All, Loc.T("ConfigLabels.00_Categories")),

			"Resources" => (Containers, Loc.T("ConfigLabels.Shared_rules")),
			"Production.Foundry" => (Production, Loc.T("works.group")),
			"Production.MeadKettle" => (Production, Loc.T("works.kettle")),
			"Production.DoughKneader" => (Production, Loc.T("works.kneader")),
			"Production.FoodPrep" => (Production, Loc.T("works.prep")),
			"Production.FishTable" => (Production, Loc.T("works.fish")),
			"36. Production" => key switch
			{
				"StationNaming" or "StationFlows" or "StationFlowRange" or "StationSplit" or "StationNameLength" or
				"StationEditKey" or "StationLinesKey" or "ShowStationFlows" or "PerStationAutomation" or "StationToggleKey" or "StationRecipeKey" => (Production, Loc.T("ConfigLabels.Mode_and_general_rules")),
				"ProductionSpeed" or "ProductionCapacity" or "InfiniteFireFuel" or "ShowProductionTime" or "ShowAutomationRanges" => (Production, Loc.T("ConfigLabels.Rates_and_display")),
				_ => (Production, Loc.T("ConfigLabels.Shared_rules"))
			},
			"Automation - 02- General" => (Production, Loc.T("ConfigLabels.Mode_and_general_rules")),
			"Automation - 03- Beehive" => (Production, Loc.T("ConfigLabels.Beehive")),
			"Automation - 04- Blast Furnace" => (Production, Loc.T("ConfigLabels.Blast_furnace")),
			"Automation - 05- Cooking Station" => (Production, Loc.T("ConfigLabels.Cooking_station")),
			"Automation - 06- Eitr Refinery" => (Production, Loc.T("ConfigLabels.Eitr_refinery")),
			"Automation - 07- Fermenter" => (Production, Loc.T("ConfigLabels.Fermenter")),
			"Automation - 08- Hot Tub" => (Production, Loc.T("ConfigLabels.Hot_tub")),
			"Automation - 09- Iron Cooking Station" => (Production, Loc.T("ConfigLabels.Iron_cooking_station")),
			"Automation - 10- Kiln" => (Production, Loc.T("ConfigLabels.Charcoal_kiln")),
			"Automation - 11- SapCollector" => (Production, Loc.T("ConfigLabels.Sap_extractor")),
			"Automation - 12- Smelter" => (Production, Loc.T("ConfigLabels.Smelter")),
			"Automation - 13- Spinning Wheel" => (Production, Loc.T("ConfigLabels.Spinning_wheel")),
			"Automation - 14- Stone Oven" => (Production, Loc.T("ConfigLabels.Stone_oven")),
			"Automation - 15- Windmill" => (Production, Loc.T("ConfigLabels.Windmill")),
			"Automation - 16- Fireplace" => (Production, Loc.T("ConfigLabels.Fires")),
			"Automation - 17- Steel Kiln" => (Production, Loc.T("ConfigLabels.Steel_kiln")),
			"Automation - 18- Steel Slack Tub" => (Production, Loc.T("ConfigLabels.Quenching_tub")),

			"21. Feed Stations" => (Containers, Loc.T("ConfigLabels.Manual_input")),
			"4. Craft from Containers" => (Containers, Loc.T("ConfigLabels.Range_and_quantity")),
			"Containers - General" when key is "FuelDisallowTypes" or "OreDisallowTypes" or "LeaveOne" or "PullByDistance"
				=> (Containers, Loc.T("ConfigLabels.Range_and_quantity")),
			"Containers - General" or "Containers - Station Connections" => (Containers, Loc.T("ConfigLabels.Hints_and_connections")),
			"Containers - Hot Keys" => (Containers, Loc.T("VehicleSettings.Hotkeys")),
			"Containers - Container Types" => (Containers, Loc.T("ConfigLabels.Containers_and_materials")),

			"9. Inventory" => (Inventory, Loc.T("ConfigLabels.Inventory_and_chests")),
			"5. Quick Stack" => (Inventory, Loc.T("ConfigLabels.Quick_stack_and_sort")),
			"12. Quick Slots" when key.StartsWith("QuickSlotBar") || key == "ShowQuickSlotBar" => (Inventory, Loc.T("ConfigLabels.Hotbar_appearance")),
			"12. Quick Slots" => (Inventory, Loc.T("ConfigLabels.Quick_slots_and_keys")),
			"13. Equipment Area" or "16. Slot Colors" => (Inventory, Loc.T("ConfigLabels.Equipment_slots_and_colors")),
			"6. Durability" or "24. Reforging" => (Inventory, Loc.T("ConfigLabels.Durability_repair_and_reforging")),
			"26. Recycle" or "43. Crafting" => (Inventory, Loc.T("ConfigLabels.Crafting_and_dismantling")),

			"19. Building" or "Building.Materials" => (Building, Loc.T("ConfigLabels.Building_and_area_repair")),
			"Snaps - 1 - Global" or "Snaps - 2 - Manual Snapping" => (Building, Loc.T("ConfigLabels.Manual_and_grid_snapping")),
			"Snaps - 3 - Extra Snap Points" => (Building, Loc.T("ConfigLabels.Extra_snap_points")),
			"Camera - General" or "Camera - Hotkeys" => (Building, Loc.T("ConfigLabels.Build_camera")),
			"Camera - Controls" or "Camera - HUD" => (Building, Loc.T("ConfigLabels.Camera_controls_and_hints")),
			"Camera - Helmet Light" or "Camera - Mist" => (Building, Loc.T("ConfigLabels.Camera_lighting_and_mist")),
			"18. Blueprint" => (Building, Loc.T("ConfigLabels.Blueprint")),
			"20. Station Range" or "25. Shelter" => (Building, Loc.T("ConfigLabels.Station_range_and_shelter")),

			"1. Death" or "3. Weight" => (Character, Loc.T("ConfigLabels.Death_and_weight")),
			"14. Skills" when key.StartsWith("Rate") => (Character, Loc.T("ConfigLabels.Individual_skill_rates")),
			"14. Skills" or "17. Forsaken Power" => (Character, Loc.T("ConfigLabels.Skill_growth_and_forsaken_powers")),
			"29. Stamina" => (Character, Loc.T("ConfigLabels.Stamina_and_eitr")),
			"33. Food" => (Character, Loc.T("ConfigLabels.Food_and_mead")),

			"31. Weapon Swap" => (Combat, Loc.T("ConfigLabels.Equipment_and_reloading")),
			"FastSwap - General" or "FastSwap - Balance" or "FastSwap - Features" => (Combat, Loc.T("ConfigLabels.Fast_switching")),
			"22. Melee" or "8. Archery" => (Combat, Loc.T("ConfigLabels.Melee_aim_and_projectile_trajectory")),

			"44. Movement" or "30. Always Run" => (Movement, Loc.T("ConfigLabels.Movement_and_stamina")),
			"Swimming - 2- General" => (Movement, Loc.T("ConfigLabels.Swimming_equipment")),
			"Paths - General" or "Paths - Performance" => (Movement, Loc.T("ConfigLabels.Surface_detection")),
			"Paths - Hud" => (Movement, Loc.T("ConfigLabels.Status_icons")),
			"Paths - SpeedModifiers" => (Movement, Loc.T("ConfigLabels.Surface_speed")),
			"Paths - StaminaModifiers" => (Movement, Loc.T("ConfigLabels.Surface_stamina")),
			"Paths - SpeedModifiers_Biomes" => (Movement, Loc.T("ConfigLabels.Biome_speed")),
			"Paths - StaminaModifiers_Biomes" => (Movement, Loc.T("ConfigLabels.Biome_stamina")),

			"23. Map" when key.StartsWith("AutoPin") => (Travel, Loc.T("ConfigLabels.Automatic_pins")),
			"23. Map" or "38. Map Sharing" => (Travel, Loc.T("ConfigLabels.Exploration_landmarks_and_sharing")),
			"2. Portals" => (Travel, Loc.T("BoatsModule.Portals")),
			"28. Map Teleport" => (Travel, Loc.T("ConfigLabels.Map_teleport")),
			"10. Teleport Home" => (Travel, Loc.T("ConfigLabels.Home_teleport")),
			"11. Teleport to Player" => (Travel, Loc.T("ConfigLabels.Player_teleport")),

			"34. Sailing" or "35. Weather" => (World, Loc.T("ConfigLabels.Sailing_weather_and_time")),
			"27. Loot" => (World, Loc.T("ConfigLabels.Drops_and_pickup")),
			"37. Planting" => (World, Loc.T("ConfigLabels.Planting_and_harvesting")),
			"42. Mining" or "40. Fishing" => (World, Loc.T("ConfigLabels.Mining_logging_and_fishing")),
			"32. Pets" => (World, Loc.T("ConfigLabels.Taming_and_pets")),

			"39. Display" or "15. Nameplates" => (Display, Loc.T("ConfigLabels.Clock_camera_and_player_names")),
			"0. Menu" => (Display, Loc.T("ConfigLabels.Windows_and_translations")),
			"45. Comfort" => (Display, Loc.T("ConfigLabels.Convenience")),

			"Achievements - General" or "Achievements - Achievements" => (Progress, Loc.T("ConfigLabels.Activation_and_progress")),
			"Achievements - CheatFlags" => (Progress, Loc.T("ConfigLabels.CheatFlags")),
			"Achievements - AchievementsPanel" => (Progress, Loc.T("ConfigLabels.AchievementsPanel")),
			_ => (All, section)
		};
	}

	internal static string Skill(Skills.SkillType skill) => skill switch
	{
		Skills.SkillType.Swords => Loc.T("ConfigLabels.Swords"),
		Skills.SkillType.Knives => Loc.T("ConfigLabels.Knives"),
		Skills.SkillType.Clubs => Loc.T("ConfigLabels.Clubs"),
		Skills.SkillType.Polearms => Loc.T("ConfigLabels.Polearms"),
		Skills.SkillType.Spears => Loc.T("ConfigLabels.Spears"),
		Skills.SkillType.Blocking => Loc.T("ConfigLabels.Block"),
		Skills.SkillType.Axes => Loc.T("ConfigLabels.Axes"),
		Skills.SkillType.Bows => Loc.T("ConfigLabels.Bows"),
		Skills.SkillType.Crossbows => Loc.T("ConfigLabels.Crossbows"),
		Skills.SkillType.ElementalMagic => Loc.T("ConfigLabels.Elemental_magic"),
		Skills.SkillType.BloodMagic => Loc.T("ConfigLabels.Blood_magic"),
		Skills.SkillType.Unarmed => Loc.T("ConfigLabels.Unarmed"),
		Skills.SkillType.Pickaxes => Loc.T("ConfigLabels.Pickaxes"),
		Skills.SkillType.WoodCutting => Loc.T("ConfigLabels.Wood_cutting"),
		Skills.SkillType.Jump => Loc.T("ConfigLabels.Jump"),
		Skills.SkillType.Sneak => Loc.T("ConfigLabels.Sneak"),
		Skills.SkillType.Run => Loc.T("ConfigLabels.Run"),
		Skills.SkillType.Swim => Loc.T("ConfigLabels.Swim"),
		Skills.SkillType.Fishing => Loc.T("ConfigLabels.Fishing"),
		Skills.SkillType.Cooking => Loc.T("ConfigLabels.Cooking"),
		Skills.SkillType.Farming => Loc.T("ConfigLabels.Farming"),
		Skills.SkillType.Crafting => Loc.T("HammerTables.Crafting"),
		Skills.SkillType.Dodge => Loc.T("ConfigLabels.Dodge"),
		Skills.SkillType.Ride => Loc.T("ConfigLabels.Ride"),
		_ => skill.ToString()
	};

	internal static string Biome(Heightmap.Biome biome) => biome switch
	{
		Heightmap.Biome.None => Loc.T("ConfigLabels.Unknown"),
		Heightmap.Biome.Meadows => Loc.T("ConfigLabels.Meadows"),
		Heightmap.Biome.Swamp => Loc.T("ConfigLabels.Swamp"),
		Heightmap.Biome.Mountain => Loc.T("ConfigLabels.Mountain"),
		Heightmap.Biome.BlackForest => Loc.T("ConfigLabels.Black_Forest"),
		Heightmap.Biome.Plains => Loc.T("ConfigLabels.Plains"),
		Heightmap.Biome.AshLands => Loc.T("ConfigLabels.Ashlands"),
		Heightmap.Biome.DeepNorth => Loc.T("ConfigLabels.Deep_North"),
		Heightmap.Biome.Ocean => Loc.T("ConfigLabels.Ocean"),
		Heightmap.Biome.Mistlands => Loc.T("ConfigLabels.Mistlands"),
		Heightmap.Biome.Land => Loc.T("ConfigLabels.Land"),
		Heightmap.Biome.All => Loc.T("ConfigLabels.All_biomes"),
		_ => biome.ToString()
	};
}
