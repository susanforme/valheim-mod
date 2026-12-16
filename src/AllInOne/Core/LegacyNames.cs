using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;

namespace AllInOne;

internal static class LegacyNames
{
	internal static IEnumerable<(ConfigDefinition Id, string Raw)> Resolve(string module, ConfigDefinition from,
		IDictionary<ConfigDefinition, string> entries)
	{
		string raw = entries[from];
		switch (module, from.Section, from.Key)
		{
			// AllInOne controls the lock for the entire session. Never import a standalone unlock.
			case ("HearthBelow", "1 - General", "Lock Configuration"):
				yield break;
			case ("DeathTweaks", "General", "Enabled") when bool.TryParse(raw, out var enabled) && !enabled:
				foreach (var key in new[] { "KeepInventory", "KeepFood", "KeepSkills" })
					yield return (new("1. Death", key), "false");
				yield break;
			case ("SmartCraftStorage", "Radii", "QuickStackRadius"):
				yield return (new("Stack - 2.1 - Quick Stacking", "QuickStackToNearbyRange"), raw);
				yield return (new("Stack - 2.2 - Quick Restocking", "RestockFromNearbyRange"), raw);
				yield break;
			case ("SmartCraftStorage", "Stations", "SmelterKilnRadius"):
				yield return (new("Automation - 10- Kiln", "Radius"), raw);
				yield return (new("Automation - 12- Smelter", "Radius"), raw);
				yield break;
			case ("SmartCraftStorage", "Stations", "CookingStationRadius"):
				yield return (new("Automation - 05- Cooking Station", "Radius"), raw);
				yield return (new("Automation - 09- Iron Cooking Station", "Radius"), raw);
				yield return (new("Automation - 14- Stone Oven", "Radius"), raw);
				yield break;
			case ("SmartCraftStorage", "Stations", "SmelterAutoRefuel" or "SmelterAutoCollect" or
				"KilnAutoRefuel" or "KilnAutoCollect" or "CookingStationAutoRefuel" or "CookingStationAutoCollect"):
				// Both switches defaulted to true. Process a pair once regardless of file order.
				string device = from.Key.Substring(0, from.Key.IndexOf("Auto", StringComparison.Ordinal));
				bool hasFuel = entries.TryGetValue(new("Stations", device + "AutoRefuel"), out var fuelText);
				if (hasFuel && from.Key.EndsWith("AutoCollect", StringComparison.Ordinal)) yield break;
				entries.TryGetValue(new("Stations", device + "AutoCollect"), out var collectText);
				if (!bool.TryParse(fuelText ?? "true", out bool fuel) || !bool.TryParse(collectText ?? "true", out bool collect))
				{
					yield return (null, raw);
					yield break;
				}
				string[] stations = device switch
				{
					"Smelter" => new[] { "12- Smelter" },
					"Kiln" => new[] { "10- Kiln" },
					_ => new[] { "05- Cooking Station", "09- Iron Cooking Station", "14- Stone Oven" }
				};
				foreach (string station in stations)
				{
					yield return (new("Automation - " + station, "Enable"), fuel || collect ? "On" : "Off");
					if (fuel || collect)
						yield return (new("Automation - " + station, "Automation"), fuel && collect ? "Both" : fuel ? "Fuel" : "Deposit");
				}
				yield break;
		}
		var id = Single(module, from, entries, ref raw);
		yield return (id, raw);
	}

	// Most ports kept their key and prefixed the section. Only registered destinations
	// are consumed. Do not infer a global setting from an unrelated plugin's key.
	private static ConfigDefinition Single(string module, ConfigDefinition from,
		IDictionary<ConfigDefinition, string> entries, ref string raw)
	{
		string key = from.Key;
		string section = from.Section;
		bool Disabled(string group, string name) => entries.TryGetValue(new ConfigDefinition(group, name), out var flag)
			&& (flag.Equals("Off", StringComparison.OrdinalIgnoreCase) || flag.Equals("false", StringComparison.OrdinalIgnoreCase));
		switch (module)
		{
			case "Unbound":
				return Unbound41(section, key) ? from : null;
			case "CommunityPatch" when section == "Fixes - Correctness" && key == "Fix Pathfinding Link Limit":
				return new("CommunityPatch - Fixes", "Base game: free unused path-finding tiles sooner near the link limit");
			case "Encyclopedia":
				// VNEI had no global switch, so never turn on the optional module from a sub-option.
				return key != "Enabled" && section is "General" or "Hotkeys" or "UI" or "Visual" or "Cheating"
					? new(module, key) : null;
			case "ItemStacks":
				string target = (section, key) switch
				{
					("ItemStacks.ItemStackSize", "enabled") => "BigStacks",
					("ItemStacks.ItemMultipliers", "stack_size_multiplier") => "StackSizeMultiplier",
					("ItemStacks.ItemWeight", "enabled") => "ItemWeightRules",
					("ItemStacks.ItemMultipliers", "weight_multiplier") => "ItemWeightMultiplier",
					_ => null
				};
				// The legacy zero multiplier caps a stack at one, while our zero means fixed size.
				if (target == "StackSizeMultiplier" && float.TryParse(raw, NumberStyles.Float,
					CultureInfo.InvariantCulture, out var multiplier) && multiplier == 0f) raw = "0.00001";
				return target == null ? null : new("9. Inventory", target);
			case "Containers" when section == "General" && key is "ContainerRange" or "Enabled":
				return new("4. Craft from Containers", key == "Enabled" ? "CraftFromContainers" : "CraftRange");
			case "DeathTweaks":
				string rule = (section, key) switch
				{
					("Toggles", "KeepAllItems") => "KeepInventory",
					("Toggles", "KeepFoodLevels") => "KeepFood",
					("Skills", "ReduceSkills") => "KeepSkills",
					_ => null
				};
				if (rule == null) return null;
				if (Disabled("General", "Enabled")) raw = "false";
				else if (rule == "KeepSkills")
				{
					if (!bool.TryParse(raw, out var reduce)) return null;
					raw = reduce ? "false" : "true";
				}
				return new("1. Death", rule);
			case "FortifySkillsReborn":
				// The retired skill floor is not equivalent to disabling every skill loss.
				return null;
			case "AreaRepair":
				if (section != "1 - General") return null;
				if (Disabled(section, "Area Repair"))
				{
					if (key != "Area Repair") return null;
					raw = "0";
				}
				else if (key != "Area Repair Radius") return null;
				return new("19. Building", "AreaRepairRadius");
			case "BuildMenu":
				return new("BuildMenu - Display", key);
			case "Stack" when section == "9 - Localization" && key is "SortLabelCharacter" or "RestockLabelCharacter" or "QuickStackLabelCharacter":
				// 1.0.23 pinned these three translations. An empty override follows the player's language.
				if (Loc.MatchesLegacyLabel("token.quickstackstore_" + key.ToLowerInvariant(), raw)) raw = "";
				break;
			case "Tame":
				return section switch
				{
					"1:General" when key != "Creature Overrides" => new("Tame - General", key),
					"2: Recipes" => new("Tame - Recipes", key),
					_ => null
				};
			case "Diving" when section.Length > 3 && section.Substring(1, 2) == "- ":
				section = section.Substring(3);
				break;
			case "Snaps":
				section = section switch
				{
					"Global" => "1 - Global",
					"Manual Snapping" => "2 - Manual Snapping",
					"Extra Snap Points" => "3 - Extra Snap Points",
					_ => section
				};
				break;
			case "Terrain" when section.Length > 4 && section.Substring(1, 3) == " - ":
				section = section.Substring(4);
				break;
			case "HammerTime" when section == "1 - General" && key == "Disable Hammer Recipes":
				return new("BuildMenu - HammerTime", key);
			case "PetPantry" when section is "1 - General" or "2 - Feeding":
				return new("Pantry - Feeding", key);
			case "TeleportCreatures" when section is "General" or "Allies Display" or "Enemies Display" or "Controls":
				return key == "Force Server Config" ? null : new("Transport - General", key);
			case "HUDCompass":
				return Compass(section, key);
			case "MorePrefabs":
				if (section.Length > 4 && section.Substring(1, 3) == " - ") section = section.Substring(4);
				if (section is not ("Global" or "Admin" or "Customization" or "Textures" or "Unsafe Patches")) return null;
				return new("MorePrefabs - General", key.Replace(" (Requires Restart)", "").Replace(" (Requires Restart, Unsafe)", ""));
			case "EquipmentSlots" when section == "QuickSlots" && key is "Key1" or "Key2" or "Key3" or "Key4" or "Key5" or "Key6":
				return new("ExtraSlots - Hotkeys", "Quickslot " + key[3]);
			case "StorageMaster":
				return (section, key) switch
				{
					("Storage", "Range") => new("Logistics", "Pause range"),
					("Hotkeys", "Storage") => new("Logistics - Nearby Storage", "Open key"),
					("QuickStack", "Range") => new("Stack - 2.1 - Quick Stacking", "QuickStackToNearbyRange"),
					_ => null
				};
			case "AutoStore":
				return (section, key) switch
				{
					("1 - General", "Chests Pickup From Ground") => new("Logistics", "Ground collection"),
					("1 - General", "Must Have Existing Item To Pull") => new("Logistics", "Ground collection requires a match"),
					("1 - General", "Fallback Range") => new("Logistics", "Ground collection range"),
					("1 - General", "IntervalSeconds") => new("Logistics", "Collection interval"),
					("1 - General", "Seconds To Wait Before Storing") => new("Logistics", "Pause seconds"),
					("1.5 - Fish", "Fish Suction") => new("Logistics", "Fish suction"),
					("2 - Shortcuts", "Pause Shortcut") => new("Logistics", "Pause key"),
					_ => null
				};
			case "Distributor":
				return (section, key) switch
				{
					("General", "Max Distribution Range") => new("Logistics", "Cargo range"),
					("General", "Higlight Duration") => new("Logistics", "Unload highlight duration"),
					("Cart", "Snap To Player") => new("Logistics", "Cart easy attachment"),
					("Cart", "Attach Distance") => new("Logistics", "Cart attachment distance"),
					("Cart", "Ignore Upside Down") => new("Logistics", "Cart allow upside down"),
					("Cart", "Mass Ceiling") => new("Logistics", "Cart mass ceiling"),
					("Cart", "Assist Buffs") => new("Logistics", "Cart assist effects"),
					_ => null
				};
			case "SmartCraftStorage":
				if (section == "Animals" && key == "AnimalAutoFeed" && bool.TryParse(raw, out var feed))
				{
					raw = feed ? "false" : "true";
					return new("Pantry - Feeding", "Disable Feeding");
				}
				if (section == "Charcoal Kiln" && key == "KilnRegularWoodOnly" && bool.TryParse(raw, out var woodOnly))
				{
					raw = woodOnly ? "Off" : "On";
					return new("Automation - 10- Kiln", "Process All Woods");
				}
				if (section == "Stations" && bool.TryParse(raw, out var active)) raw = active ? "On" : "Off";
				return (section, key) switch
				{
					("Radii", "CraftingChestRadius") => new("4. Craft from Containers", "CraftRange"),
					("Animals", "AnimalFeederRadius") => new("Pantry - Feeding", "ContainerRange"),
					("Stations", "BeehiveRadius") => new("Automation - 03- Beehive", "Radius"),
					("Stations", "BeehiveAutoCollect") => new("Automation - 03- Beehive", "Enable"),
					("Stations", "BlastFurnaceAutomation") => new("Automation - 04- Blast Furnace", "Enable"),
					("Stations", "EitrRefineryAutomation") => new("Automation - 06- Eitr Refinery", "Enable"),
					("Stations", "FermenterRadius") => new("Automation - 07- Fermenter", "Radius"),
					("Stations", "FermenterAutoProcess") => new("Automation - 07- Fermenter", "Enable"),
					("Charcoal Kiln", "KilnMaxCoalInChest") => new("Automation - 10- Kiln", "Product Threshold"),
					("Stations", "SpinningWheelAutomation") => new("Automation - 13- Spinning Wheel", "Enable"),
					("Stations", "WindmillAutomation") => new("Automation - 15- Windmill", "Enable"),
					("Stations", "FireplaceRadius") => new("Automation - 16- Fireplace", "Radius"),
					("Stations", "FireplaceAutoRefuel") => new("Automation - 16- Fireplace", "Enable"),
					_ => null
				};
			case "BoatAnchor" when section == "Boat Dismantling" && key == "Enable":
				return new("Sailing - Ships", "Boat dismantling");
			case "ShipSense":
				return (section, key) switch
				{
					("1 - General", "Enabled") => new("Sailing - Ships", "ShipHud"),
					("1 - General", "ShowWhenPassenger") => new("Sailing - Ships", "PassengerHud"),
					("1 - General", "ShowHoverHealth") => new("Sailing - Ships", "RudderHealth"),
					("1 - General", "ShowCompassForPassengers") or
					("2 - Speedometer", "ShowSpeed" or "SpeedUnit" or "ShowTrendIndicator") or
					("3 - Health", "ShowHealth" or "HealthFormat" or "ShowHealthBar" or "LowHealthWarning" or "LowHealthThreshold") or
					("4 - Tailwind", "BoostWindForce" or "MinWindIntensity" or "TailwindHotkey") => new("Sailing - Ships", key),
					("4 - Tailwind", "AlwaysTailwind") => new("Sailing - Ships", "AllowTailwind"),
					("4 - Tailwind", "RequireRudder") => new("Sailing - Ships", "TailwindRequiresRudder"),
					("5 - UI", "Anchor") => new("Sailing - Ships", "HudPosition"),
					("5 - UI", "OffsetX") => new("Sailing - Ships", "HudOffsetX"),
					("5 - UI", "OffsetY") => new("Sailing - Ships", "HudOffsetY"),
					("5 - UI", "UiScale") => new("Sailing - Ships", "HudScale"),
					_ => null
				};
			case "Rowing" when section is "Physics" or "Gameplay" or "Visual" or "Audio":
				return new("Sailing - Ships", key switch
				{
					"StaminaDrainAmount" => "StaminaPerStroke",
					_ => key
				});
		}
		return new(module + " - " + section, key);
	}

	// Unbound 41.0.0, ValheimTweaksPlugin.Awake and SkillRates.Types. Only exact
	// pairs retained by the original port, never translated labels or new settings.
	private static bool Unbound41(string section, string key) => section switch
	{
		"0. Menu" => key is "WindowOpacity" or "UiAutoScale" or "UiScalePercent",
		"1. Death" => key is "KeepInventory" or "KeepSkills" or "KeepFood" or "KeepGearOnDeath",
		"2. Portals" => key is "UnrestrictedPortals",
		"3. Weight" => key is "NoWeightLimit" or "MaxCarryWeight",
		"4. Craft from Containers" => key is "CraftFromContainers" or "CraftRange" or "ShowHaveCount",
		"6. Durability" => key is "InfiniteDurability" or "DurabilityLossRate" or "AutoRepair",
		"8. Archery" => key is "ArcheryTweaks" or "ProjectileGravity" or "ProjectileVelocity" or "ConvergeAim" or
			"NoProjectileSpread",
		"9. Inventory" => key is "InventoryRows" or "InventoryRowCount" or "ShowUsedIn" or "SlotLockEnabled" or
			"SlotLockKey" or "ShowChestSlots" or "BigStacks" or "MaxStackSize" or "ChestSizeEnabled" or "ChestRows",
		"10. Teleport Home" => key is "TeleportHomeEnabled" or "TeleportHomeKey" or "TeleportChannelSeconds" or
			"TeleportBlockInCombat" or "TeleportCooldown",
		"11. Teleport to Player" => key is "TeleportPlayerEnabled" or "TeleportPlayerKey" or "TeleportPlayerCooldown",
		"12. Quick Slots" => key is "QuickSlotsEnabled" or "QuickSlotRowFromBottom" or "QuickSlotModifier" or
			"QuickSlotKey1" or "QuickSlotKey2" or "QuickSlotKey3" or "QuickSlotKey4" or "QuickSlotKey5" or "QuickSlotKey6" or
			"QuickSlotKey7" or "QuickSlotKey8" or "ShowQuickSlotBar" or "QuickSlotBarX" or "QuickSlotBarY" or
			"QuickSlotBarSize" or "QuickSlotBarOpacity" or "QuickSlotBarHideInInventory",
		"13. Equipment Area" => key is "EquipmentRowEnabled" or "EquipmentRowFromBottom" or "EquipmentRowCount",
		"14. Skills" => key is "SkillGainRate" or "RateSwords" or "RateKnives" or "RateClubs" or "RatePolearms" or
			"RateSpears" or "RateBlocking" or "RateAxes" or "RateBows" or "RateCrossbows" or "RateElementalMagic" or
			"RateBloodMagic" or "RateUnarmed" or "RatePickaxes" or "RateWoodCutting" or "RateJump" or "RateSneak" or
			"RateRun" or "RateSwim" or "RateFishing" or "RateCooking" or "RateFarming" or "RateCrafting" or "RateDodge" or
			"RateRide",
		"15. Nameplates" => key is "PlayerNameplateDistance",
		"16. Slot Colors" => key is "HighlightRows" or "QuickSlotTint" or "EquipmentTint" or "QualityColors" or
			"DurabilityColors" or "HotbarAmmoCount",
		"17. Forsaken Power" => key is "PassiveGuardianPower" or "GuardianPowerCooldown",
		"18. Blueprint" => key is "BlueprintEnabled" or "BlueprintCopyKey" or "BlueprintPasteKey" or "BlueprintRadius" or
			"BlueprintUp" or "BlueprintDown" or "BlueprintPiecesPerFrame" or "BlueprintNoCollapse" or "BlueprintCopyTerrain",
		"19. Building" => key is "NoRainDamage" or "IgnoreStructuralIntegrity" or "BuildInNoBuildZones" or "NoBuildCost" or
			"NoCraftCost" or "AreaRepairRadius" or "TerrainToolRadius" or "BuildTilt" or "TiltKeyX" or "TiltKeyZ" or
			"TiltResetKey" or "ReturnAllBuildMaterials",
		"20. Station Range" => key is "StationRangeEnabled" or "StationBuildRange",
		"21. Feed Stations" => key is "FeedFromContainers" or "FeedCookingStations" or "HoldFillRate" or "ProtectRareWood",
		"22. Melee" => key is "MeleeAimAngle",
		"23. Map" => key is "DungeonPinRange" or "DungeonPinRarity" or "DungeonPinMax" or "ExploreRadius" or "AutoPinOres" or
			"AutoPinPickables" or "AutoPinRadius" or "AutoPinSkip" or "AutoPinDungeons" or "AutoPinPortals" or
			"AutoPinMistlands",
		"24. Reforging" => key is "UpgradeNeverBreak" or "UpgradeAlwaysSucceed",
		"25. Shelter" => key is "NoRoofNeeded",
		"26. Recycle" => key is "RecycleEnabled" or "RecycleKey" or "RecycleRate" or "RecycleHoldSeconds",
		"27. Loot" => key is "LootMultiplierEnabled" or "LootMultiplier" or "InstantLootDrop" or "ResourceMultiplier" or
			"AutoPickupRange" or "FloatingItems",
		"28. Map Teleport" => key is "PortalMapEnabled" or "PortalMapRestrictItems" or "TeleportMapEnabled" or
			"TeleportMapKey" or "TeleportMapHoldSeconds" or "TeleportMapCooldown" or "TeleportMapBlockInCombat",
		"29. Stamina" => key is "StaminaCost" or "EitrCost" or "StaminaRegenPercent" or "StaminaRegenDelayPercent" or
			"BuildStaminaRate",
		"30. Always Run" => key is "AlwaysRunEnabled" or "AlwaysRunKey",
		"31. Weapon Swap" => key is "EquipWhileRunning" or "ReloadWhileRunning" or "AutoEquipShield",
		"32. Pets" => key is "CommandAllTamed" or "TamingTime" or "TamedBuildDamage" or "ShowTameInfo",
		"33. Food" => key is "NoFoodDecay" or "FoodTimerSpeed" or "MeadCooldown" or "MeadDuration" or "AutoEat" or
			"AutoEatPercent" or "AutoEatKey" or "FoodMinStrength",
		"34. Sailing" => key is "BoatSpeed",
		"35. Weather" => key is "WeatherEnabled" or "WeatherIntensity" or "FogDensity" or "DaylightPercent" or
			"FreezeTime" or "FreezeTimeHour" or "KeepSailWind",
		"36. Production" => key is "ProductionSpeed" or "ProductionCapacity" or "AutoDeposit" or "AutoFuel" or
			"AutoLoadInputs" or "InputReserve" or "FuelReserve" or "AutoCooking" or "CookingReserve" or "AutoFuelSmelters" or
			"ProductionChestRange" or "InfiniteFireFuel" or "ShowProductionTime" or "AutomationNoInput" or "AutomationNoFuel" or
			"AutomationNoOutput",
		"37. Planting" => key is "CropsAnyBiome" or "PickableRegrowPercent" or "ShowRegrowTime",
		"38. Map Sharing" => key is "MapShare",
		"39. Display" => key is "ShowClock" or "ClockX" or "ClockY" or "ClockSize" or "CameraFov" or "CameraMaxDistance" or
			"WispRange" or "NoDamageFlash" or "CameraShakePercent",
		"40. Fishing" => key is "FishingReelSpeed" or "FishingInstant",
		"42. Mining" => key is "VeinMineOre" or "VeinMineStone" or "TreeFellLogs",
		"44. Movement" => key is "SwimSpeedPercent" or "SwimStaminaPercent" or "WalkSpeedPercent" or "RunSpeedPercent" or
			"SneakSpeedPercent" or "JumpHeightPercent" or "RunStaminaPercent" or "SneakStaminaPercent" or
			"JumpStaminaPercent",
		"45. Comfort" => key is "SleepAnyBed" or "SkipIntro" or "AutoDoors" or "RestedDelay" or "PassThroughTamed",
		_ => false
	};

	private static ConfigDefinition Compass(string section, string key)
	{
		const string general = "Compass - General", dynamicPins = "Compass - Dynamic";
		return (section, key) switch
		{
			("A - HUD Compass", "Enable Compass") => new(general, "Enabled"),
			("A - HUD Compass", "Show Compass") => new(general, "Visible"),
			("A - HUD Compass", "Toggle Compass Key") => new(general, "Toggle"),
			("B - Compass Display", "Use Player Direction") => new(general, "PlayerDirection"),
			("B - Compass Display", "Compass Scale") => new(general, "Scale"),
			("B - Compass Display", "Offset (Y)") => new(general, "OffsetY"),
			("B - Compass Display", "Distance (Minimum)") => new(general, "MinimumDistance"),
			("B - Compass Display", "Distance (Maximum)") => new(general, "MaximumDistance"),
			("B - Compass Display", "Pins Scale") => new(general, "PinScale"),
			("B - Compass Display", "Minimum Pin Size") => new(general, "MinimumPinSize"),
			("B - Compass Display", "Show Center Mark") => new(general, "Center"),
			("B - Compass Display", "Hide HUD While Map Open") => new(general, "HideOnMap"),
			("C - Ignore", "Pin Names") => new("Compass - Filters", "IgnoreNames"),
			("C - Ignore", "Pin Types") => new("Compass - Filters", "IgnoreTypes"),
			("E - Compass Colors", "Compass Color") => new(general, "Color"),
			("E - Compass Colors", "Pin Color") => new(general, "PinColor"),
			("E - Compass Colors", "Center Mark Color") => new(general, "Needle"),
			("F - Dynamic Pins", "Show dynamic pins on compass") => new(general, "Dynamic"),
			("F - Dynamic Pins", "Show dynamic pins on map") => new(dynamicPins, "OnMap"),
			("G - Dynamic Types", "Show Ships") => new(dynamicPins, "Ships"),
			("G - Dynamic Types", "Show Carts") => new(dynamicPins, "Carts"),
			("H - Dynamic Names", "Show dynamic names on map") => new(dynamicPins, "Names"),
			("I - Dynamic Map Colors", "Active portal color on map") => new(dynamicPins, "ConnectedColor"),
			("I - Dynamic Map Colors", "Portal color") => new(dynamicPins, "PortalColor"),
			("I - Dynamic Map Colors", "Ship color") => new(dynamicPins, "ShipColor"),
			("I - Dynamic Map Colors", "Cart color") => new(dynamicPins, "CartColor"),
			("J - Visibility", "Always Visible") => new("Compass - Filters", "FullSize"),
			("K - Immersion", "Hide Compass in Mist") => new(general, "HideInMist"),
			("K - Immersion", "Hide Compass in Combat") => new(general, "HideCombat"),
			("K - Immersion", "Hide Compass in Combat delay") => new(general, "CombatDelay"),
			("K - Immersion", "Hide Compass in Fog") => new(general, "HideInFog"),
			("K - Immersion", "Hide Compass Indoors") => new(general, "HideIndoors"),
			("K - Immersion", "Hide Compass While Running") => new(general, "HideRunning"),
			("L - Death Pin Management", "Auto Remove Death Pin") => new(general, "RemoveDeath"),
			("M - Naming", "Allow Naming") => new("Compass - Naming", "AllowNaming"),
			("M - Naming", "Max Name Length") => new("Compass - Naming", "Limit"),
			("M - Naming", "Use Key Modifier") => new("Compass - Naming", "Modifier"),
			_ => null
		};
	}
}
