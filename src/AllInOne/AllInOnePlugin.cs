// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInDependency("Anonymous.ValheimWorks", BepInDependency.DependencyFlags.SoftDependency)]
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
[BepInDependency(Sailing.ShipyardHull.PluginGuid, BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("mkz.itemdrawers", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("WackyMole.WackysDatabase", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("advize.StumpsRegrow", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("redseiko.valheim.chatter", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("ZenDragon.ZenUI", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("Azumatt.AzuAntiArthriticCrafting", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("shudnal.Seasons", BepInDependency.DependencyFlags.SoftDependency)]
[BepInIncompatibility("Azumatt.HearthBelow")]
[BepInIncompatibility("local.valheim.drypits")]
[BepInDependency("org.bepinex.plugins.creaturelevelcontrol", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("server_devcommands", BepInDependency.DependencyFlags.SoftDependency)]
[BepInIncompatibility("leka2.unbound")]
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

	public const string ReleaseVersion = "48";

	public const string PluginVersion = "48.3.10";

	internal static ModLog Log;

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

	internal static ConfigEntry<float> BeehiveVolume;

	internal static ConfigEntry<KeyboardShortcut> StationToggleKey, StationRecipeKey;

	internal static ConfigEntry<bool> ShowAutomationRanges;

	internal static ConfigEntry<bool> CustomCarryWeightEnabled;

	internal static ConfigEntry<bool> UnlimitedCarryWeight;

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
	internal static ConfigEntry<bool> ProductionGroundOnly;
	internal static ConfigEntry<string> ProductionGroundPrefabs;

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
		Log = new ModLog(base.Logger);
		Settings.Begin(Config);
		ExtensionSettings.Begin(this);
		_harmony = new Harmony(PluginGuid);
		CommunityPatch.Rules.Initialize();
		Networking.NetworkSettings.Initialize();
		if (!Settings.Dedicated) CommunityPatch.Client.TerrainEdges.Configure();
		CommunityPatch.BundleCache.Attach(_harmony);
		BindProductionSettings();
		WorksAutomation.Bind();
		BindInventorySettings();
		BindBuildingSettings();
		BindCharacterSettings();
		BindWorldSettings();
		BindDisplayAndComfortSettings();
		TamingDomain.Initialize();
		StorageDomain.Initialize();
		Sailing.SailingModule.Initialize();
		InventoryModule.Initialize(this, _harmony);
		Display.DisplayModule.Initialize(this);
		BuildingDomain.Initialize(this);
		MapDomain.Initialize();
		CommunityPatch.WorldBudget.Reset();
		WorldSpawns.Initialize();
		Combat.ArcheryModule.Initialize();
		Angling.FishingModule.Initialize();
		SkillFeatures.SkillModule.Initialize(this, _harmony);
		TerrainDomain.Initialize();
		Settings.FinishRegistration();
		FarmingModule.Initialize();
		Diving.DiveSettings.Initialize();
		if (!Settings.Dedicated)
		{
			ConfigActions.FindManager();
			StorageDomain.InitializeClient();
		}
		PatchEach();
		SkillFeatures.PatchDiagnostics.Report(Log);
		CommunityPatch.ModHooks.Attach(_harmony);
		CommunityPatch.StreamingDiagnostics.Sync(Log.DebugEnabled);
		Log.LogInfo(string.Format("{0} v{1} loaded ({2}).", PluginName, PluginVersion, (Settings.Dedicated ? "server" : "player")));
	}

	private void Start()
	{
		// SetupLanguage may have run before our patches. Install tokens before UI built in Start.
		if (!Settings.Dedicated) Loc.Poll();
		WorksAutomation.Attach();
		CraftingModule.Start(gameObject);
		if (Settings.Dedicated) return;
		QuickTeleport.QuickTeleportPlugin.CheckConflicts();
	}

	// Only world and network handlers run on a headless server. Keep all UI and input hooks client-side.
	private static bool ServerPatch(Type type) =>
		type == typeof(PlayerProgress.CheatFlagPatches.ItemLoad) ||
		type == typeof(RescueEnemies) || type == typeof(CarryWeight) || SkillFeatures.SkillModule.ServerPatch(type) || Production.IsServerPatch(type)
		|| TamingDomain.IsServerPatch(type) || StorageDomain.IsServerPatch(type) || InventoryModule.ServerPatch(type)
		|| BuildingDomain.IsServerPatch(type) || FarmingModule.ServerPatch(type) || Combat.ArcheryModule.ServerPatch(type)
		|| type.Namespace is "AllInOne.Portals" or "AllInOne.Display.Network" or "AllInOne.Angling"
			or "AllInOne.CommunityPatch" or "AllInOne.Networking" or "LongshipUpgrades"
		|| TerrainDomain.IsServerPatch(type)
		|| type == typeof(WorldSpawns) || type == typeof(ClearWorldSpawns) || type == typeof(InstantLoot)
		|| type == typeof(Sailing.BoatDismantle) || type == typeof(Sailing.ShipSenseWind)
		|| type == typeof(Sailing.ShipPhysics) || type == typeof(Patch_Ship_CustomFixedUpdate_Speed)
		|| type == typeof(Sailing.Oars) || type == typeof(Sailing.OarNoAttack)
		|| type == typeof(Diving.Patches.ObjectDBPatch) || type == typeof(Diving.Patches.ZNetScenePatch);

	private void PatchEach()
	{
		int num = 0;
		Type[] typesFromAssembly = AccessTools.GetTypesFromAssembly(typeof(AllInOnePlugin).Assembly);
		foreach (Type type in PatchOrder.ForRegistration(typesFromAssembly))
		{
			// These modules manage their own Harmony instances and registration order.
			if (CommunityPatch.StreamingDiagnostics.Owns(type) || InventoryModule.OwnPatches(type) || BuildingDomain.OwnPatches(type)
				|| type.Namespace is "ServerSync" or "AllInOne.Angling.Framework"
				|| (Settings.Dedicated && !ServerPatch(type))) continue;
			try
			{
				_harmony.CreateClassProcessor(type).Patch();
			}
			catch (Exception ex)
			{
				num++;
				Log.LogWarning("Patch failed: " + type.Name + " - " + ex);
			}
		}
		if (num > 0)
		{
			Log.LogWarning(num + " patches failed. Only those features are off, the rest works.");
		}
	}

	private void Update()
	{
		using var frameTrace = FrameTrace.Measure(Phase.AllInOneUpdate);
		CommunityPatch.StreamingDiagnostics.Poll();
		Settings.PollServerConfig();
		bool playing = CommunityPatch.WorldBudget.BeginFrame();
		PerformanceMetrics.Poll(playing);
		if (PerformanceMetrics.Enabled && !Settings.Dedicated)
		{
			RenderTimings.Poll(playing);
			if (playing && Application.isFocused)
			{
				var zone = ZoneSystem.GetZone(ZNet.instance.GetReferencePosition());
				CrossingTrace.Observe(Time.frameCount, zone.x, zone.y);
			}
			else CrossingTrace.Reset();
		}
		CommunityPatch.ZdoWrites.Poll();
		CommunityPatch.ZdoReads.Poll();
		CommunityPatch.TerrainJobs.Poll();
		PeerSession.Tick();
		TeamRevival.Tick();
		Display.PlayerLatency.Tick();
		LineNetwork.Tick();
		StationToggle.Tick();
		CraftingModule.Tick();
		InventoryModule.Tick();
		StorageDomain.Tick();
		Sailing.SailingModule.Tick();
		BuildingDomain.Tick();
		TamingDomain.Tick();
		MapDomain.Tick();
		PortalDomain.Tick();
		Vehicles.VehicleModule.Tick();
		FarmingModule.Tick();
		Networking.Session.Tick();
		TerrainDomain.Tick();
		if (Settings.Dedicated)
		{
			CommunityPatch.WorldBudget.Poll();
			return;
		}
		using var clientTrace = FrameTrace.Measure(Phase.ClientTick);
		Loc.Poll();
		Display.DisplayModule.Tick();
		AutomationPreview.Tick();
		if (!Settings.Ready) return;
		Combat.ArcheryModule.Tick();
		BuildingDomain.TickClient();
		StorageDomain.TickClient();
		GameplayWindows.UpdateCursor();
		ConfigActions.Poll();
		if (!ZNet.instance || ZNet.instance.HaveStopped) return;
		InventoryModule.UpdatePlayer();
		AllInOne.AutoRepair.Poll();
		LootTweaksPickup.Apply();
		VeinMine.Poll();
		TreeFell.Poll();
		PlayerDomain.Tick();
		TeleportHome.HandleInput();
		PlayerListWindow.HandleInput();
		Recycle.HandleInput();
		TeleportMap.HandleInput();
		Durability.Enforce();
		UpgradeSafety.Enforce();
		Durability.TopUp();
	}

	private void LateUpdate()
	{
		using var frameTrace = FrameTrace.Measure(Phase.AllInOneLateUpdate);
		var net = ZNet.instance;
		if (net && !net.HaveStopped && Settings.Ready)
		{
			try
			{
				StorageDomain.LateTick();
				TamingDomain.LateTick();
				LineDispatch.Tick();
			}
			finally { ResourceTurn.Flush(); }
		}
		else ResourceTurn.Reset();
		if (Settings.Dedicated) return;
		TeamRevival.LateTick();
		WildHighlight.Tick();
		AreaRepairPreview.Tick();
		Production.BeeSound.Tick();
		if (!Settings.Ready) return;
		CommunityPatch.Client.DisplayWork.Tick();
		InventoryModule.LateTick();
		AllInOne.CraftFromContainers.LateUpdate();
	}

	private void StopConnectionEffects() => AllInOne.CraftFromContainers.StopConnectionEffects();

	private void OnGUI()
	{
		if (Settings.Dedicated || !Settings.Ready) return;
		using var skin = GameSkin.Use();
		InventoryModule.DrawBar();
		UiScale.Begin();
		try
		{
			MapDomain.Draw();
			Sailing.SailingModule.Draw();
			InventoryModule.DrawWindow();
			BuildingDomain.Draw();
			PlayerListWindow.Draw();
			Recycle.Draw();
			TeleportMap.Draw();
			PortalDomain.Draw();
			DisplayTweaks.DrawClock();
		}
		finally
		{
			UiScale.End();
		}
	}

	private void OnDestroy()
	{
		CommunityPatch.StreamingDiagnostics.Sync(false);
		WorksAutomation.Detach();
		Networking.Session.Reset();
		InventoryModule.Shutdown();
		Sailing.SailingModule.Reset();
		StorageDomain.Shutdown();
		BuildingDomain.Shutdown();
		CraftingModule.Shutdown();
		Display.DisplayModule.Shutdown();
		TamingDomain.Shutdown();
		FarmingModule.Shutdown();
		Vehicles.VehicleModule.Shutdown();
		SkillFeatures.SkillModule.Shutdown();
		Angling.FishingModule.Shutdown();
		Combat.ArcheryModule.Shutdown();
		ExtensionSettings.Shutdown();
		if (!Settings.Dedicated)
		{
			GameSkin.Reset();
			AllInOne.CraftFromContainers.Shutdown();
			Diving.DiveVisuals.Restore();
		}
		_harmony?.UnpatchSelf();
	}
}
