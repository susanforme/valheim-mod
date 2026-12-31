namespace AllInOne;

// These names are persisted in player or world saves. Keep them independent of the UI name.
internal static class SaveKeys
{
	internal const string EarlyLoot = "AllInOne.Loot.Dropped";
	internal const string RescueLedger = "AllInOne.Rescue.v1.";
	internal const string TorchUntil = "AllInOne.Torch.Until";
	internal const string TorchFlame = "AllInOne.Torch.Flame";
	internal const string TorchPending = "AllInOne.Torch.Pending.";
	internal const string HarvestRecipient = "AllInOne.Planting.Recipient";
	internal const string StationName = "AllInOne.Production.Name";
	internal const string ProductionLines = "AllInOne.Production.Lines.v1";
	internal const string StationTarget = "AllInOne.Production.Target";
	internal const string StationOutput = "AllInOne.Production.Outbox.v1";
	internal const string StationLease = "AllInOne.Production.Lease";
	internal const string StationInput = "AllInOne.Production.Input";
	internal const string StationAutomation = "AllInOne.Production.AutomationRevision";
	internal const string DryPitsRecord = "DryPits_WaterState";
	internal const string DryPitsState = "drypits_state_v1";
	internal const string PlanetPrototype = "planetprototype_v1";
	internal const string ExactRotation = "AllInOne.Community.ExactRotation";
	internal const string LegacyRotation = "VCP_ExactRotation";
	internal const string AspectKills = "AllInOne.Community.AspectKills";
	internal const string LegacyAspectKills = "VCP_KallAspectKills";
	internal const string Attraction = "AllInOne.Community.Attraction";
	internal const string LegacyAttraction = "VCP_Pheromone";
	internal const string Repellent = "AllInOne.Community.Repellent.";
	internal const string LegacyRepellent = "VCP_PheromoneFlee_";
	internal const string FirstCatch = "AllInOne.Fishing.FirstCatch";
	internal const string SkillCookLevel = "AllInOne.Skills.CookLevel";
	internal const string SkillKitchen = "AllInOne.Skills.Kitchen.";
	internal const string Locations = "AllInOne.Skills.KnownLocations";
	internal const string LegacyFirstCatch = "Hooked.FirstCatch";
	internal const string LegacyLocations = "BalrondExtraSkills.Exploration.KnownLocationHashes";
	internal const string LegacyMasterwork = "MidnightsFX.ImpactfulSkills.Masterwork";
	internal const string LegacyLightweight = "MidnightsFX.ImpactfulSkills.Lightweight";
	internal const string SkillPlant = "AllInOne.Skills.Plant";
	internal const string SkillHive = "AllInOne.Skills.Hive";
	internal const string HandFed = "AllInOne.Skills.HandFed";
	internal const string Handling = "AllInOne.Skills.Handling";
	internal const string Masterwork = "AllInOne.Forging.Masterwork";
	internal const string Lightweight = "AllInOne.Forging.Lightweight";
	internal const string BagPrefix = "AllInOne.Bag";
	internal const string Bag = BagPrefix + "#AdventureBackpacks.Components.BackpackComponent";
	internal const string AssemblyBag = "AdventureBackpacks#AdventureBackpacks.Components.BackpackComponent";
	internal const string LegacyBag = "vapok.mods.adventurebackpacks#AdventureBackpacks.Components.BackpackComponent";
	internal const string JotunnBag = "JotunnBackpacks#JotunnBackpacks.BackpackComponent";
	internal const string SkillState = "AllInOne.Skills.State.";
	internal const string SkillFloor = "AllInOne.Skills.Floor.";
	internal const string SkillPeak = "AllInOne.Skills.Peak.";
	internal const string LegacySkillState = "BES_SKILL_STATE_V1_";
	internal const string LegacySkillFloor = "BES_FLOOR_";
	internal const string LegacySkillPeak = "BES_CATCHUP_PEAK_V1_";
	internal const string SkillsImported = "AllInOne.Skills.Imported";
	internal const string SkillsPending = "AllInOne.Skills.Pending";
	internal const string ShipPrefix = "AllInOne.Longship.";
	internal const string ShipWindOn = "AllInOne.Sailing.WindOn";
	internal const string StorageSkipped = "AllInOne.Logistics.Skipped.";
	internal const string LegacyStorageSkipped = "InventoryTools.Excluded";
	internal const string ShipAnchor = "AllInOne.Sailing.Anchor";
	internal const string ShipAnchorPosition = "AllInOne.Sailing.AnchorPosition";
	internal const string LegacyShipAnchor = "BoatAnchored";
	internal const string LogisticsLease = "AllInOne.Logistics.Lease";
	internal const string PlayerDrop = "AllInOne.Logistics.PlayerDrop";
	internal const string Wardrobe = "AllInOne.Wardrobe";
	internal const string LegacyWardrobe = "CDEV_EquipmentSlots_look";
	internal const string LegacyQuiver = "BetterArchery.QuiverPrefab";
	internal const string Quiver = "AllInOne.Quiver";
	internal const string BuildUsage = "AllInOne.BuildMenu.Usage";
	internal const string MovedFurniture = "AllInOne.Building.MovedFurniture";
	internal const string RecipePins = "AllInOne.RecipePins";
	internal const string PortalPreviousId = "AllInOne.PortalList.PreviousId";
	internal const string PortalTargetId = "AllInOne.PortalList.TargetId";
	internal const string KeptItems = "AllInOne.Inventory.KeptItems";
	internal const string StackPreferences = "AllInOne.Inventory.StackPreferences";
	internal const string CraftFavorites = "AllInOne.Crafting.Favorites";
	internal const string CraftTutorial = "AllInOne.Crafting.Tutorial";
	internal const string FloraPlaceAnywhere = "AllInOne.Flora.PlaceAnywhere";
	internal const string GuardianPowers = "AllInOne.GuardianPowers";
	internal const string LockedSlots = "AllInOne.Inventory.LockedSlots";
	internal const string LegacyStorageLocks = "InventoryTools.Locks";
	internal const string LegacyStorageLabel = "InventoryTools.Label";
	internal const string HomeCooldown = "AllInOne.Teleport.Cooldown.Home";
	internal const string PlayerCooldown = "AllInOne.Teleport.Cooldown.Player";
	internal const string MapCooldown = "AllInOne.Teleport.Cooldown.Map";
	internal const string UnboundImported = "AllInOne.Unbound41.Imported";
	internal const string LegacyLockedSlots = "vt_locked_slots";
	internal const string LegacyGuardianPowers = "vt_powers";
	internal const string LegacyHomeCooldown = "vt_cd_home";
	internal const string LegacyPlayerCooldown = "vt_cd_player";
	internal const string LegacyMapCooldown = "vt_cd_map";

	internal const string SmelterPrefab = "AllInOne.Smelter.HeldPrefab";
	internal const string SmelterCount = "AllInOne.Smelter.HeldCount";
	internal const string KilnRetryUntil = "AllInOne.Smelter.KilnRetryUntil";
	internal const string SmelterCheated = "AllInOne.Smelter.HeldCheated";
	internal const string LegacySmelterPrefab = "vt_hold_prefab";
	internal const string LegacySmelterCount = "vt_hold_count";
	internal const string SmelterImported = "AllInOne.Smelter.Imported";
	internal const string BlueprintNoSupport = "AllInOne.Blueprint.NoSupport";
	internal const string LegacyBlueprintNoSupport = "vt_bp_nosupport";

	// DirtyHoe
	internal const string HoeClCount = "mdh_cl_count";
	internal const string HoeClErase = "mdh_cl_erase";
	internal const string HoeClRadius = "mdh_cl_radius";
	internal const string HoeClRiver = "mdh_cl_river";
	internal const string HoeClSeed = "mdh_cl_seed";
	internal const string HoeClutter = "mdh_clutter";
	internal const string HoeClutterId = "mdh_clutter_id";
	internal const string HoeCostAdjust = "mdh_cost_adjust";
	internal const string HoeLastPiece = "mdh_last_piece";
	internal const string HoePebbleRadius = "mdh_pebble_radius";
	internal const string HoePondFishStart = "mdh_pond_fish_start";
	internal const string HoePondLevel = "mdh_pond_level";
	internal const string HoePondState = "mdh_pond_state";
	internal const string HoePondUndo = "mdh_pond_undo";
	internal const string HoeRadii = "mdh_radii";
	internal const string HoeRadius = "mdh_radius";
	internal const string HoeRiverData = "mdh_river_data";
	internal const string HoeRiverFish = "mdh_river_fish";
	internal const string HoeRiverId = "mdh_river_id";
	internal const string HoeRiverRemoved = "mdh_river_removed";
	internal const string HoeRiverUndo = "mdh_river_undo";

	// MorePrefabs
	internal const string PrefabRefunded = "AllInOne.Prefab.Refunded";

	// Planning
	// World keys from PlanBuild 0.20.0. Keep these names for existing ZDOs.
	internal const string PlanResource = "PlanResource";
	internal const string PlanText = "AdditionalText";
	internal const string PlanEnabled = "enabled";
	internal const string MarkerShape = "shape";
	internal const string MarkerRadius = "radius";
	internal const string MarkerRotation = "rotation";
	internal const string MarkerSmooth = "smooth";
	internal const string MarkerPaint = "paint";

	// ExtraSlots
	internal const string ExtraSlotsDeferredInventory = "ExtraSlotsDeferredInventory";
	internal const string ExtraSlotsDeferredTombstone = "ExtraSlotsDeferredTombstone";
	internal const string ExtraSlotsEquippedBy = "ExtraSlotsEquippedBy";
	internal const string ExtraSlotsEquippedSlot = "ExtraSlotsEquippedSlot";
	internal const string ExtraSlotsEquippedWeaponShield = "ExtraSlotsEquippedWeaponShield";
	internal const string ExtraSlotsInventoryBackup = "ExtraSlotsInventoryBackup";
	internal const string ExtraSlotsMigrationEaQSBackup = "ExtraSlotsMigrationEaQSBackup";
	internal const string ExtraSlotsMigrationInventorySlotsBackup = "ExtraSlotsMigrationInventorySlotsBackup";
	internal const string ExtraSlots_ExtraUtility_1 = "ExtraSlots_ExtraUtility_1";
	internal const string ExtraSlots_ExtraUtility_2 = "ExtraSlots_ExtraUtility_2";
	internal const string ExtraSlots_ExtraUtility_3 = "ExtraSlots_ExtraUtility_3";
	internal const string ExtraSlots_ExtraUtility_4 = "ExtraSlots_ExtraUtility_4";

	// Previous inventory mods. Imported only when the character owns the snapshot.
	internal const string LegacyComfyQuickSlotsInventory = "ComfyQuickSlotsInventory";
	internal const string LegacyEaQsPlayer = "eaqs_player";
	internal const string LegacyEaQsSlot = "eaqs_slot";
	internal const string LegacyEaQsBackup = "eaqs_backup";
	internal const string LegacyInventorySlotsBackup = "InventorySlotsBackup";
	internal const string LegacyInventorySlotsSlotId = "InventorySlotsSlotId";
	internal const string LegacyInventorySlotsEquippedBy = "InventorySlotsEquippedBy";
	internal const string LegacyEquipmentSlotInventory = "EquipmentSlotInventory";
	internal const string LegacyQuickSlotInventory = "QuickSlotInventory";

	// MultiUser
	internal const string ChestIgnore = "MUC_Ignore"; // Existing opt-out used by third-party containers.
	internal const string ChestPending = "AllInOne.Chest.Pending.";
	internal const string ChestSettled = "AllInOne.Chest.Settled.";
	internal const string ChestReceipts = "AllInOne.Chest.Receipts";

	internal const string CaveOperations = "HearthBelow_VoxelOps";
}
