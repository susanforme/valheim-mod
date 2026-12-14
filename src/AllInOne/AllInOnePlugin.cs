// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInDependency(ConfigActions.ManagerGuid, BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("randyknapp.mods.epicloot", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("com.jotunn.jotunn", "2.30.3")]
[BepInDependency("blaxxun.TargetPortal", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("org.bepinex.plugins.jewelcrafting", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("com.rolopogo.Basement", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("com.claude.creaturecarry", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("org.bepinex.plugins.targetportal", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("Azumatt.AzuCraftyBoxes", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("bruce.valheim.comfymods.gizmo", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("BepIn.Sarcen.ValheimRAFT", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("mkz.itemdrawers", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("WackyMole.WackysDatabase", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("advize.StumpsRegrow", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("redseiko.valheim.chatter", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("ZenDragon.ZenUI", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("Azumatt.AzuAntiArthriticCrafting", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("shudnal.Seasons", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("Azumatt.HearthBelow", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("org.bepinex.plugins.creaturelevelcontrol", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("server_devcommands", BepInDependency.DependencyFlags.SoftDependency)]
[BepInIncompatibility("org.bepinex.plugins.network")]
[BepInIncompatibility("valheimmods.ValPerfPatcher")]
[BepInIncompatibility("MidnightsFX.ValheimCommunityPatch")]
[BepInIncompatibility("ishid4.mods.betterarchery")]
[BepInIncompatibility("Azumatt.Hooked")]
[BepInIncompatibility("MidnightsFX.ImpactfulSkills")]
[BepInIncompatibility("balrond.astafaraios.BalrondExtraSkills")]
[BepInIncompatibility("shudnal.LongshipUpgrades")]
[BepInIncompatibility("vapok.mods.adventurebackpacks")]
[BepInIncompatibility("asharppen.valheim.spawn_that")]
[BepInIncompatibility("JotunnBackpacks")]
[BepInDependency("org.bepinex.plugins.valheim_plus", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("Revel.BetterProgression", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("Azumatt.BowsBeforeHoes", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("neobotics.valheim_mod.requipme", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("treextr.pathofvalheiman", BepInDependency.DependencyFlags.SoftDependency)]
// Preserve mutual exclusions for plugins writing the same inventory and shared container state.
[BepInIncompatibility("aedenthorn.ExtendedPlayerInventory")]
[BepInIncompatibility("Azumatt.AzuExtendedPlayerInventory")]
[BepInIncompatibility("com.bruce.valheim.comfyquickslots")]
[BepInIncompatibility("randyknapp.mods.equipmentandquickslots")]
[BepInIncompatibility("moreslots")]
[BepInIncompatibility("randyknapp.mods.auga")]
[BepInIncompatibility("toombe.EquipMultipleUtilityItemsUpdate")]
[BepInIncompatibility("aedenthorn.EquipMultipleUtilityItems")]
[BepInIncompatibility("aedenthorn.QuickStore")]
[BepInIncompatibility("aedenthorn.SimpleSort")]
[BepInIncompatibility("org.bepinex.plugins.valheim.quick_stack")]
[BepInIncompatibility("com.maxsch.valheim.MultiUserChest")]
[BepInIncompatibility("shudnal.ExtraSlots")]
[BepInIncompatibility("shudnal.MyLittleUI")]
[BepInIncompatibility("com.maxsch.valheim.vnei")]
[BepInIncompatibility("Searica.Valheim.MoreVanillaBuildPrefabs")]
[BepInIncompatibility("MagicMike.MyDirtyHoe")]
[BepInIncompatibility("marcopogo.PlanBuild")]
[BepInIncompatibility("com.dfg.shipsense")]
[BepInIncompatibility("com.fabenejr.vikingoarsmen")]
[BepInIncompatibility("com.kalellmodding.BoatAnchor")]
[BepInIncompatibility("cdev.equipmentslots")]
[BepInIncompatibility("net.mtnewton.itemstacks")]
[BepInIncompatibility("charmingbeaver.valheim.storagemaster")]
[BepInIncompatibility("com.zellds.smartcraftstorage")]
[BepInIncompatibility("Azumatt.AzuAutoStore")]
[BepInIncompatibility("ZenDragon.ZenDistributor")]
[BepInProcess("valheim.exe")]
[BepInProcess("valheim_server.exe")]
public partial class AllInOnePlugin : BaseUnityPlugin
{
	public const string PluginGuid = "Anonymous.AllInOne";

	public const string PluginName = "AllInOne";

	public const string ReleaseVersion = "46";

	public const string PluginVersion = "47.4.0";

	internal static ManualLogSource Log;

	internal static ConfigEntry<bool> AutoPinDungeons;

	internal static ConfigEntry<bool> AutoPinPortals;

	internal static ConfigEntry<bool> AutoPinMistlands;

	internal static ConfigEntry<bool> ChestSizeEnabled;

	internal static ConfigEntry<bool> ReturnAllBuildMaterials;

	internal static ConfigEntry<string> ChestRows;

	internal static ConfigEntry<string> AutomationNoInput;

	internal static ConfigEntry<string> AutomationNoFuel;

	internal static ConfigEntry<string> AutomationNoOutput;

	internal static ConfigEntry<bool> KeepInventory;

	internal static ConfigEntry<bool> KeepSkills;

	internal static ConfigEntry<bool> KeepFood;

	internal static ConfigEntry<bool> KeepGearOnDeath;

	internal static ConfigEntry<bool> UnrestrictedPortals;

	internal static ConfigEntry<bool> ShowProductionTime;

	internal static ConfigEntry<bool> NoWeightLimit;

	internal static ConfigEntry<float> MaxCarryWeight;

	internal static ConfigEntry<bool> CraftFromContainers;

	internal static ConfigEntry<float> CraftRange;

	internal static ConfigEntry<bool> ShowHaveCount;

	internal static ConfigEntry<bool> InfiniteDurability;

	internal static ConfigEntry<bool> AutoRepair;

	internal static ConfigEntry<float> ProductionSpeed;

	internal static ConfigEntry<float> ProductionCapacity;

	internal static ConfigEntry<bool> AutoDeposit;

	internal static ConfigEntry<bool> AutoFuel;

	internal static ConfigEntry<bool> AutoFuelSmelters;

	internal static ConfigEntry<bool> AutoLoadInputs;

	internal static ConfigEntry<int> InputReserve;

	internal static ConfigEntry<int> FuelReserve;

	internal static ConfigEntry<float> ProductionChestRange;

	internal static ConfigEntry<bool> CropsAnyBiome;

	internal static ConfigEntry<float> MeleeAimAngle;

	internal static ConfigEntry<float> PickableRegrowPercent;

	internal static ConfigEntry<bool> ShowRegrowTime;

	internal static ConfigEntry<bool> MapShare;

	internal static ConfigEntry<bool> ShowClock;

	internal static ConfigEntry<float> ClockX;

	internal static ConfigEntry<float> ClockY;

	internal static ConfigEntry<float> ClockSize;

	internal static ConfigEntry<float> RestedDelay;

	internal static ConfigEntry<float> CameraFov;

	internal static ConfigEntry<float> CameraMaxDistance;

	internal static ConfigEntry<float> WispRange;

	internal static ConfigEntry<bool> BuildTilt;

	internal static ConfigEntry<KeyboardShortcut> TiltKeyX;

	internal static ConfigEntry<KeyboardShortcut> TiltKeyZ;

	internal static ConfigEntry<KeyboardShortcut> TiltResetKey;

	internal static ConfigEntry<float> DurabilityLossRate;







	internal static ConfigEntry<bool> ArcheryTweaks;

	internal static ConfigEntry<float> ProjectileGravity;

	internal static ConfigEntry<float> ProjectileVelocity;

	internal static ConfigEntry<bool> ConvergeAim;

	internal static ConfigEntry<bool> NoProjectileSpread;

	internal static ConfigEntry<bool> InventoryRows;

	internal static ConfigEntry<int> InventoryRowCount;

	internal static ConfigEntry<bool> BigStacks;

	internal static ConfigEntry<int> MaxStackSize;

	internal static ConfigEntry<bool> TeleportHomeEnabled;

	internal static ConfigEntry<KeyboardShortcut> TeleportHomeKey;

	internal static ConfigEntry<float> TeleportChannelSeconds;

	internal static ConfigEntry<bool> TeleportBlockInCombat;

	internal static ConfigEntry<float> TeleportCooldown;

	internal static ConfigEntry<bool> TeleportPlayerEnabled;

	internal static ConfigEntry<KeyboardShortcut> TeleportPlayerKey;

	internal static ConfigEntry<float> TeleportPlayerCooldown;

	internal static ConfigEntry<bool> QuickSlotsEnabled;

	internal static ConfigEntry<int> QuickSlotRowFromBottom;

	internal static ConfigEntry<KeyboardShortcut> QuickSlotModifier;

	internal static ConfigEntry<KeyboardShortcut>[] QuickSlotKeys = new ConfigEntry<KeyboardShortcut>[8];

	internal static ConfigEntry<bool> ShowQuickSlotBar;

	internal static ConfigEntry<float> QuickSlotBarX;

	internal static ConfigEntry<float> QuickSlotBarY;

	internal static ConfigEntry<float> QuickSlotBarSize;

	internal static ConfigEntry<float> QuickSlotBarOpacity;

	internal static ConfigEntry<bool> QuickSlotBarHideInInventory;

	internal static ConfigEntry<bool> EquipmentRowEnabled;

	internal static ConfigEntry<int> EquipmentRowFromBottom;

	internal static ConfigEntry<int> EquipmentRowCount;

	internal static ConfigEntry<float> SkillGainRate;

	internal static ConfigEntry<float> WalkSpeedPercent;

	internal static ConfigEntry<float> RunSpeedPercent;

	internal static ConfigEntry<float> SneakSpeedPercent;

	internal static ConfigEntry<float> JumpHeightPercent;

	internal static ConfigEntry<float> RunStaminaPercent;

	internal static ConfigEntry<float> SneakStaminaPercent;

	internal static ConfigEntry<float> JumpStaminaPercent;

	internal static ConfigEntry<float> PlayerNameplateDistance;

	internal static ConfigEntry<bool> HighlightRows;

	internal static ConfigEntry<string> QuickSlotTint;

	internal static ConfigEntry<string> EquipmentTint;

	internal static ConfigEntry<bool> PassiveGuardianPower;

	internal static ConfigEntry<bool> BlueprintEnabled;

	internal static ConfigEntry<KeyboardShortcut> BlueprintCopyKey;

	internal static ConfigEntry<KeyboardShortcut> BlueprintPasteKey;

	internal static ConfigEntry<float> BlueprintRadius;

	internal static ConfigEntry<float> BlueprintUp;

	internal static ConfigEntry<float> BlueprintDown;

	internal static ConfigEntry<int> BlueprintPiecesPerFrame;

	internal static ConfigEntry<bool> BlueprintNoCollapse;

	internal static ConfigEntry<bool> BlueprintCopyTerrain;

	internal static ConfigEntry<bool> IgnoreStructuralIntegrity;

	internal static ConfigEntry<bool> BuildInNoBuildZones;

	internal static ConfigEntry<bool> NoBuildCost;

	internal static ConfigEntry<bool> NoCraftCost;




	internal static ConfigEntry<bool> StationRangeEnabled;

	internal static ConfigEntry<float> StationBuildRange;

	internal static ConfigEntry<bool> FeedFromContainers;

	internal static ConfigEntry<bool> FeedCookingStations;

	internal static ConfigEntry<float> HoldFillRate;

	internal static ConfigEntry<bool> ProtectRareWood;

	internal static ConfigEntry<bool> UpgradeNeverBreak;

	internal static ConfigEntry<bool> UpgradeAlwaysSucceed;

	internal static ConfigEntry<bool> NoRoofNeeded;

	internal static ConfigEntry<bool> NoFoodDecay;

	internal static ConfigEntry<float> FoodMinStrength;

	internal static ConfigEntry<float> FoodTimerSpeed;

	internal static ConfigEntry<float> MeadCooldown;

	internal static ConfigEntry<float> MeadDuration;


	internal static ConfigEntry<bool> AutoEquipShield;

	internal static ConfigEntry<float> GuardianPowerCooldown;

	internal static ConfigEntry<bool> NoRainDamage;

	internal static ConfigEntry<float> FishingReelSpeed;

	internal static ConfigEntry<bool> FishingInstant;

	internal static ConfigEntry<int> CookingReserve;

	internal static ConfigEntry<bool> AutoCooking;

	internal static ConfigEntry<float> TamingTime;

	internal static ConfigEntry<float> TamedBuildDamage;

	internal static ConfigEntry<bool> CommandAllTamed;

	internal static ConfigEntry<bool> EquipWhileRunning;

	internal static ConfigEntry<bool> ReloadWhileRunning;

	internal static ConfigEntry<bool> AlwaysRunEnabled;

	internal static ConfigEntry<KeyboardShortcut> AlwaysRunKey;

	internal static ConfigEntry<float> StaminaCost;

	internal static ConfigEntry<float> EitrCost;

	internal static ConfigEntry<float> BuildStaminaRate;

	internal static ConfigEntry<bool> TeleportMapEnabled;

	internal static ConfigEntry<bool> PortalMapEnabled;

	internal static ConfigEntry<bool> PortalMapRestrictItems;

	internal static ConfigEntry<KeyboardShortcut> TeleportMapKey;

	internal static ConfigEntry<float> TeleportMapHoldSeconds;

	internal static ConfigEntry<float> TeleportMapCooldown;

	internal static ConfigEntry<bool> TeleportMapBlockInCombat;

	internal static ConfigEntry<bool> LootMultiplierEnabled;

	internal static ConfigEntry<float> LootMultiplier;

	internal static ConfigEntry<bool> InstantLootDrop;

	internal static ConfigEntry<bool> ResourceMultiplier;

	internal static ConfigEntry<float> AutoPickupRange;

	internal static ConfigEntry<bool> FloatingItems;

	internal static ConfigEntry<float> DaylightPercent;

	internal static ConfigEntry<bool> FreezeTime;

	internal static ConfigEntry<float> FreezeTimeHour;

	internal static ConfigEntry<bool> ShowUsedIn;

	internal static ConfigEntry<float> FogDensity;


	internal static ConfigEntry<bool> VeinMineOre;

	internal static ConfigEntry<bool> AutoEat;

	internal static ConfigEntry<float> AutoEatPercent;

	internal static ConfigEntry<KeyboardShortcut> AutoEatKey;

	internal static ConfigEntry<float> AreaRepairRadius;

	internal static ConfigEntry<bool> ShowTameInfo;

	internal static ConfigEntry<bool> ShowChestSlots;

	internal static ConfigEntry<bool> SlotLockEnabled;

	internal static ConfigEntry<KeyboardShortcut> SlotLockKey;

	internal static ConfigEntry<bool> QualityColors;

	internal static ConfigEntry<bool> DurabilityColors;

	internal static ConfigEntry<bool> HotbarAmmoCount;

	internal static ConfigEntry<float> StaminaRegenPercent;

	internal static ConfigEntry<float> StaminaRegenDelayPercent;

	internal static ConfigEntry<bool> InfiniteFireFuel;

	internal static ConfigEntry<bool> NoDamageFlash;

	internal static ConfigEntry<float> CameraShakePercent;

	internal static ConfigEntry<bool> SleepAnyBed;

	internal static ConfigEntry<bool> SkipIntro;

	internal static ConfigEntry<bool> AutoDoors;

	internal static ConfigEntry<bool> PassThroughTamed;

	internal static ConfigEntry<float> TerrainToolRadius;


	internal static ConfigEntry<float> SwimSpeedPercent;

	internal static ConfigEntry<float> SwimStaminaPercent;

	internal static ConfigEntry<bool> AutoPinOres;

	internal static ConfigEntry<bool> AutoPinPickables;

	internal static ConfigEntry<float> AutoPinRadius;

	internal static ConfigEntry<string> AutoPinSkip;

	internal static ConfigEntry<bool> VeinMineStone;

	internal static ConfigEntry<bool> TreeFellLogs;

	internal static ConfigEntry<bool> RecycleEnabled;

	internal static ConfigEntry<KeyboardShortcut> RecycleKey;

	internal static ConfigEntry<float> RecycleRate;

	internal static ConfigEntry<float> RecycleHoldSeconds;

	internal static ConfigEntry<bool> WeatherEnabled;

	internal static ConfigEntry<float> WeatherIntensity;

	internal static ConfigEntry<bool> KeepSailWind;

	internal static ConfigEntry<float> BoatSpeed;

	internal static ConfigEntry<float> DungeonPinRange;

	internal static ConfigEntry<int> DungeonPinMax;

	internal static ConfigEntry<float> ExploreRadius;

	internal static ConfigEntry<int> DungeonPinRarity;

	internal static ConfigEntry<float> WindowOpacity;

	internal static ConfigEntry<bool> UiAutoScale;

	internal static ConfigEntry<float> UiScalePercent;

	private Harmony _harmony;

	private void Awake()
	{
		Log = base.Logger;
		Settings.Begin(Config);
		_harmony = new Harmony(PluginGuid);
		CommunityPatch.Rules.Initialize();
		Networking.NetworkSettings.Initialize();
		if (!Settings.Dedicated) CommunityPatch.Client.TerrainEdges.Configure();
		CommunityPatch.BundleCache.Attach(_harmony);
		BindProductionSettings();
		BindInventorySettings();
		BindBuildingSettings();
		BindCharacterSettings();
		BindWorldSettings();
		BindDisplayAndComfortSettings();
		Domestication.TameModule.Initialize();
		Pantry.PantryModule.Initialize();
		MultiUser.ChestModule.Initialize();
		Sailing.SailingModule.Initialize();
		Sailing.BoatDismantle.Initialize();
		Logistics.LogisticsModule.Bind();
		Logistics.GroundStorage.Bind();
		Logistics.CargoExtras.Bind();
		Logistics.NearbyStorageWindow.Initialize();
		Wardrobe.Bind();
		global::ExtraSlots.ExtraSlots.Initialize(this);
		global::MyLittleUI.MyLittleUI.Initialize(this);
		Encyclopedia.EncyclopediaModule.Initialize();
		global::PlanBuild.PlanningModule.Initialize(this);
		DirtyHoe.MyDirtyHoeMod.Initialize(this);
		global::MVBP.MorePrefabs.Initialize();
		RecipePins.PinModule.Initialize();
		BuildMenu.MenuModule.Initialize();
		TerrainTools.TerrainModule.Initialize();
		Signs.SignModule.Initialize();
		Redecorate.MoveModule.Initialize();
		Compass.Initialize();
		MigrateSections();
		MigrateStamina();
		ExtensionSettings.Initialize(this);
		Settings.FinishRegistration();
		FloraModule.Initialize();
		Diving.DiveSettings.Initialize();
		if (!Settings.Dedicated)
		{
			ConfigActions.FindManager();
			StackModule.Initialize();
		}
		PatchEach();
		CommunityPatch.ModHooks.Attach(_harmony);
		Log.LogInfo(Loc.T("AllInOnePlugin.v_loaded", PluginName, PluginVersion, (Settings.Dedicated ? Loc.T("AllInOnePlugin.server") : Loc.T("AllInOnePlugin.player"))));
	}

	private void Start()
	{
		ReclaimModule.Start(gameObject);
		if (Settings.Dedicated) return;
		BatchCraftModule.Start();
		QuickTeleport.QuickTeleportPlugin.CheckConflicts();
	}

	// Only world and network handlers run on a headless server. Keep all UI and input hooks client-side.
	private static bool ServerPatch(Type type) =>
		ExtensionSettings.ServerPatch(type) || Production.IsServerPatch(type)
		|| Logistics.LogisticsModule.IsServerPatch(type) || InventorySize.IsServerPatch(type)
		|| type.Namespace is "AllInOne.Flora" or "AllInOne.PortalList" or "AllInOne.BuildMenu.Hammers"
			or "AllInOne.Pantry" or "AllInOne.Domestication" or "AllInOne.TerrainTools"
			or "AllInOne.MultiUser" or "AllInOne.DirtyHoe" or "MyLittleUI.Network" or "MVBP"
		|| type.Namespace?.StartsWith("MVBP.", StringComparison.Ordinal) == true
		|| type == typeof(Patch_Container_Awake_Register)
		|| type == typeof(Sailing.BoatDismantle) || type == typeof(Sailing.ShipSenseWind)
		|| type == typeof(Logistics.CargoExtras)
		|| type == typeof(Sailing.ShipPhysics) || type == typeof(Sailing.OarNoAttack)
		|| type == typeof(Redecorate.SyncMovedPiece)
		|| type == typeof(Patch_Pickable_ShouldRespawn) || type == typeof(Patch_Plant_UpdateHealth_AnyBiome)
		|| type == typeof(QuickStackStore.ContainerPatch) || type == typeof(Planting.HarvestOwner)
		|| type == typeof(Diving.Patches.ObjectDBPatch) || type == typeof(Diving.Patches.ZNetScenePatch);

	private void PatchEach()
	{
		int num = 0;
		Type[] typesFromAssembly = AccessTools.GetTypesFromAssembly(typeof(AllInOnePlugin).Assembly);
		foreach (Type type in PatchOrder.ForRegistration(typesFromAssembly))
		{
			// These modules manage their own Harmony instances and registration order.
			if (ExtensionSettings.OwnPatches(type) || type.Namespace is "ServerSync" or "ExtraSlots" or "PlanBuild"
				|| type.Namespace?.StartsWith("ExtraSlots.", StringComparison.Ordinal) == true
				|| type.Namespace?.StartsWith("PlanBuild.", StringComparison.Ordinal) == true
				|| (Settings.Dedicated && !ServerPatch(type))) continue;
			try
			{
				_harmony.CreateClassProcessor(type).Patch();
			}
			catch (Exception ex)
			{
				num++;
				Log.LogWarning(Loc.T("AllInOnePlugin.Patch_failed") + type.Name + " - " + (ex.InnerException ?? ex).Message);
			}
		}
		if (num > 0)
		{
			Log.LogWarning(num + Loc.T("AllInOnePlugin.patches_failed_Only_those_features_are_off"));
		}
	}

	private void Update()
	{
		LongshipUpgrades.ShipAuthority.Tick();
		MultiUser.ChestModule.Tick();
		Sailing.SailingModule.Tick();
		Logistics.GroundStorage.Tick();
		Logistics.LogisticsModule.Tick();
		Wardrobe.Tick();
		Encyclopedia.EncyclopediaModule.Tick();
		DirtyHoe.MyDirtyHoeMod.Tick();
		Domestication.TameModule.Tick();
		Pantry.PantryModule.Tick();
		RecipePins.PinModule.Tick();
		BuildMenu.MenuModule.Tick();
		TerrainTools.TerrainModule.Tick();
		Signs.SignModule.Tick();
		Redecorate.MoveModule.Tick();
		Compass.Tick();
		PortalListModule.Tick();
		TransportModule.Tick();
		Vehicles.VehicleModule.Tick();
		BatchCraftModule.Poll();
		ReclaimModule.Tick();
		FloraModule.Tick();
		Networking.Session.Tick();
		Settings.PollServerConfig();
		InventorySize.EnsurePrefabs();
		if (Settings.Dedicated)
		{
			CommunityPatch.WorldBudget.Poll();
			return;
		}
		Loc.Poll();
		Logistics.NearbyStorageWindow.Tick();
		if (!Settings.Ready) return;
		ExtensionSettings.Tick();
		global::PlanBuild.PlanningModule.Tick();
		Modules.Tick();
		GameplayWindows.UpdateCursor();
		ConfigActions.Poll();
		AllInOne.BuildTilt.HandleInput();
		AllInOne.MapShare.Poll();
		AllInOne.AutoRepair.Poll();
		LootTweaksPickup.Apply();
		VeinMine.Poll();
		TreeFell.Poll();
		Diving.DiveSettings.Tick();
		Movement.ApplySwim();
		Movement.ApplyLand();
		Movement.ApplyRegen();
		SlotLock.HandleInput();
		AllInOne.AutoDoors.Poll();
		AllInOne.PassThroughTamed.Poll();
		MapPins.Poll();
		AutoPins.Poll();
		DungeonPins.Poll();
		PortalMap.Poll();
		PortalPins.Poll();
		MistlandsPins.Poll();
		ChestSizes.Poll();
		TeleportHome.HandleInput();
		PlayerListWindow.HandleInput();
		QuickSlots.HandleInput();
		BlueprintTool.HandleInput();
		BlueprintTool.UpdatePaste();
		BlueprintTool.UpdatePreview();
		Recycle.HandleInput();
		TeleportMap.HandleInput();
		AlwaysRun.HandleInput();
		AllInOne.AutoEat.HandleInput();
		AllInOne.AutoEat.Poll();
		Durability.Enforce();
		SkillGain.Enforce();
		GuardianPower.Enforce();
		InventorySize.EnforceRows();
		InventorySize.EnforceStackSize();
		UpgradeSafety.Enforce();
		Durability.TopUp();
	}

	private void MigrateSections()
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>
		{
			{ "4. Craft From Containers", "4. Craft from Containers" },
			{ "11. Teleport To Player", "11. Teleport to Player" },
			{ "13. Equipment Rows", "13. Equipment Area" },
			{ "17. Forsaken Powers", "17. Forsaken Power" },
			{ "18. Blueprints", "18. Blueprint" },
			{ "22. Reforging", "24. Reforging" },
			{ "23. Shelter", "25. Shelter" },
			{ "24. Recycle", "26. Recycle" },
			{ "26. Map Teleport", "28. Map Teleport" },
			{ "27. Stamina", "29. Stamina" },
			{ "28. Always Run", "30. Always Run" },
			{ "29. Weapon Swap", "31. Weapon Swap" },
			{ "30. Pets", "32. Pets" },
			{ "25. Loot", "27. Loot" },
			{ "32. Map Markers", "23. Map" },
			{ "33. Weather", "35. Weather" },
			{ "31. Food", "33. Food" },
			{ "34. Production", "36. Production" },
			{ "35. Planting", "37. Planting" },
			{ "36. Map Sharing", "38. Map Sharing" },
			{ "37. Display", "39. Display" },
			{ "38. Fishing", "40. Fishing" },
			{ "39. Achievements", "41. Achievements" },
			{ "40. Sailing", "34. Sailing" },
			{ "41. Melee", "22. Melee" }
		};
		try
		{
			PropertyInfo propertyInfo = AccessTools.Property(typeof(ConfigFile), "OrphanedEntries");
			Dictionary<ConfigDefinition, string> dictionary2 = ((propertyInfo == null) ? null : (propertyInfo.GetValue(base.Config, null) as Dictionary<ConfigDefinition, string>));
			if (dictionary2 == null || dictionary2.Count == 0)
			{
				return;
			}
			int num = 0;
			foreach (ConfigDefinition item in new List<ConfigDefinition>(dictionary2.Keys))
			{
				if (dictionary.TryGetValue(item.Section, out var value))
				{
					ConfigDefinition key = new ConfigDefinition(value, item.Key);
					string text = dictionary2[item];
					dictionary2.Remove(item);
					if (base.Config.ContainsKey(key))
					{
						base.Config[key].SetSerializedValue(text);
					}
					else
					{
						dictionary2[key] = text;
					}
					num++;
				}
			}
			if (num != 0)
			{
				base.Config.Save();
				Log.LogInfo(Loc.T("AllInOnePlugin.Config_sections_renamed_moved") + num + Loc.T("AllInOnePlugin.settings"));
			}
		}
		catch (Exception ex)
		{
			Log.LogWarning(Loc.T("AllInOnePlugin.Config_section_migration_skipped") + ex.Message);
		}
	}

	private void MigrateStamina()
	{
		try
		{
			PropertyInfo propertyInfo = AccessTools.Property(typeof(ConfigFile), "OrphanedEntries");
			Dictionary<ConfigDefinition, string> dictionary = ((propertyInfo == null) ? null : (propertyInfo.GetValue(base.Config, null) as Dictionary<ConfigDefinition, string>));
			if (dictionary == null)
			{
				return;
			}
			ConfigDefinition key = new ConfigDefinition("29. Stamina", "InfiniteStamina");
			ConfigDefinition key2 = new ConfigDefinition("29. Stamina", "StaminaCostRate");
			if (dictionary.TryGetValue(key, out var value))
			{
				float result = 0f;
				if (dictionary.TryGetValue(key2, out var value2))
				{
					float.TryParse(value2, NumberStyles.Float, CultureInfo.InvariantCulture, out result);
				}
				bool flag = value != null && value.Trim().ToLowerInvariant() == "true";
				StaminaCost.Value = (flag ? Mathf.Clamp(result, 0f, 100f) : 100f);
				dictionary.Remove(key);
				dictionary.Remove(key2);
				base.Config.Save();
				Log.LogInfo(Loc.T("AllInOnePlugin.Stamina_cost_migrated") + StaminaCost.Value);
			}
		}
		catch (Exception ex)
		{
			Log.LogWarning(Loc.T("AllInOnePlugin.Stamina_migration_skipped") + ex.Message);
		}
	}

	private void LateUpdate()
	{
		if (Settings.Dedicated || !Settings.Ready) return;
		CommunityPatch.Client.TerrainEdges.Tick();
		CommunityPatch.Client.BuildingBatch.Tick();
		global::ExtraSlots.ExtraSlots.Tick();
		AllInOne.CraftFromContainers.LateUpdate();
	}

	private void StopConnectionEffects() => AllInOne.CraftFromContainers.StopConnectionEffects();

	private void OnGUI()
	{
		if (Settings.Dedicated || !Settings.Ready) return;
		QuickSlots.Draw();
		UiScale.Begin();
		try
		{
			Compass.Draw();
			Sailing.SailingModule.Draw();
			Logistics.NearbyStorageWindow.Draw();
			Wardrobe.Draw();
			TerrainTools.TerrainModule.Draw();
			BlueprintTool.Draw();
			PlayerListWindow.Draw();
			Recycle.Draw();
			TeleportMap.Draw();
			PortalMap.Draw();
			PortalListModule.Draw();
			DisplayTweaks.DrawClock();
		}
		finally
		{
			UiScale.End();
		}
	}

	private void OnDestroy()
	{
		Networking.Session.Reset();
		InventorySize.ResetStackRules();
		Sailing.SailingModule.Reset();
		Logistics.GroundStorage.Reset();
		Logistics.LogisticsModule.Reset();
		Logistics.NearbyStorageWindow.Close();
		Wardrobe.Reset();
		ExtensionSettings.Shutdown();
		Compass.Shutdown();
		Redecorate.MoveModule.Shutdown();
		Signs.SignModule.Shutdown();
		TerrainTools.TerrainModule.Shutdown();
		BuildMenu.MenuModule.Shutdown();
		RecipePins.PinModule.Shutdown();
		DirtyHoe.MyDirtyHoeMod.Shutdown();
		global::PlanBuild.PlanningModule.Shutdown();
		Encyclopedia.EncyclopediaModule.Shutdown();
		global::MyLittleUI.MyLittleUI.Shutdown();
		global::ExtraSlots.ExtraSlots.Shutdown();
		Pantry.PantryModule.Shutdown();
		Domestication.TameModule.Shutdown();
		FloraModule.Shutdown();
		PortalListModule.Shutdown();
		Vehicles.VehicleModule.Shutdown();
		TransportModule.Shutdown();
		if (!Settings.Dedicated)
		{
			AllInOne.CraftFromContainers.Shutdown();
			Diving.DiveVisuals.Restore();
			Modules.Shutdown();
			PortalMap.Cancel(closeMap: true);
		}
		_harmony?.UnpatchSelf();
	}
}
