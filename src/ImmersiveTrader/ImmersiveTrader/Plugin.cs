using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using HypnoCode;
using HypnoCode.Dummy;
using ImmersiveTrader.AfkTraining;
using ImmersiveTrader.Armor;
using ImmersiveTrader.Chains;
using ImmersiveTrader.Commands;
using ImmersiveTrader.Components;
using ImmersiveTrader.Depots;
using ImmersiveTrader.Dungeons;
using ImmersiveTrader.Mounts;
using ImmersiveTrader.Quests;
using ImmersiveTrader.Roots;
using ImmersiveTrader.Weapons;
using Jotunn.Managers;
using Jotunn.Utils;

namespace ImmersiveTrader;

[BepInPlugin(ModGuid, ModName, ModVersion)]
[BepInDependency("com.jotunn.jotunn", BepInDependency.DependencyFlags.HardDependency)]
[BepInDependency("seneaL.valheim.api", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency(ValheimCommon.CommonPlugin.Guid, ValheimCommon.CommonPlugin.Version)]
[NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Patch)]
public sealed class Plugin : BaseUnityPlugin
{
	private Harmony? _harmony;

	private bool _rewardValidationPending;

	internal static ItLog Log;

	public const string ModGuid = "p0kahontazz.immersivetrader";

	public const string ModName = "ImmersiveTrader";

	public const string ModVersion = "1.6.11";

	internal static ConfigEntry<bool> ProgressionLock;

	internal static ConfigEntry<bool> ManualAccess;

	internal static ConfigEntry<int> MietegActiveWorldDays;

	internal static ConfigEntry<float> MietegRevealDistance;

	internal static ConfigEntry<float> ContractLevelPercent;

	internal static ConfigEntry<float> LegendaryContractLevelPercent;

	internal static ConfigEntry<float> CargoPercentPerPoint;

	internal static ConfigEntry<float> SeaContractLevelPercent;

	internal static ConfigEntry<EnhancementStockMode> EnhancementOffers;

	internal static ConfigEntry<bool> BlockProfession;

	internal static ConfigEntry<bool> SeneaLQuestLogTab;

	internal static ConfigEntry<bool> FirefliesEnabled;

	internal static ConfigEntry<bool> ScrollEffectsEnabled;

	internal static ConfigEntry<bool> CampDomesEnabled;

	internal static ConfigFile? SettingsFile;

	private void Awake()
	{
		Log = new ItLog(BepInEx.Logging.Logger.CreateLogSource("IT"));
		StateFile.Info = (string text) =>
		{
			WorldCheck.StateNote(text);
		};
		StateFile.Warn = (string text) =>
		{
			Log.LogWarning(text);
		};
		ReportErrors.Start();
		ModReport.RegisterCommand();
		ModReport.Extra.Add(TraderSpotGuard.Report);
		ModReport.Extra.Add(ContentCheck.Report);
		ModReport.Extra.Add(ReportWorld.Report);
		ModReport.Extra.Add(ReportErrors.Report);
		SettingsFile = Config;
		ConfigMigration.Run(Config);
		PlayerLikeNpcVisual.InitializeOutfitFiles();
		ProgressionLock = Config.Bind("Progression", "Enabled", defaultValue: true, new ConfigDescription("Prevent rewards from biomes not unlocked by boss progression.", null, ConfigLayout.Attr(100, admin: true)));
		ManualAccess = FixedSettings.Of("Progression", "ManualAccessOverride", value: false);
		bool saveOnConfigSet = Config.SaveOnConfigSet;
		Config.SaveOnConfigSet = false;
		try
		{
			ActivitySettings.Bind(Config);
		}
		finally
		{
			Config.SaveOnConfigSet = saveOnConfigSet;
		}
		MietegActiveWorldDays = Config.Bind("General Settings", "LegendaryTrader days", 2, new ConfigDescription("World days the Legendary Trader (Mieteg) stays.", null, ConfigLayout.Attr(70, admin: true)));
		MietegRevealDistance = Config.Bind("General Settings", "LegendaryTrader RevealDistance", 600f, new ConfigDescription("Distance in metres at which the Legendary Trader (Mieteg) can be discovered.", null, ConfigLayout.Attr(60, admin: true)));
		ContractLevelPercent = Config.Bind("Settings - PathOfValheim EXP", "Tasks", 10f, new ConfigDescription("Experience for a finished hunting task, in percent of your current level. 0 = none.", new AcceptableValueRange<float>(0f, 100f), ConfigLayout.Attr(100, admin: true)));
		LegendaryContractLevelPercent = Config.Bind("Settings - PathOfValheim EXP", "Legendary Tasks", 25f, new ConfigDescription("Experience for a finished task of the Legendary Trader, in percent of your current level. 0 = none.", new AcceptableValueRange<float>(0f, 100f), ConfigLayout.Attr(90, admin: true)));
		CargoPercentPerPoint = Config.Bind("Settings - PathOfValheim EXP", "Cargo per reputation point", 1f, new ConfigDescription("Experience for a delivered cargo: percent of your level for each reputation point of the route, times the coin distance multiplier (1.0 to 2.5). 0 = none.", new AcceptableValueRange<float>(0f, 100f), ConfigLayout.Attr(80, admin: true)));
		SeaContractLevelPercent = Config.Bind("Settings - PathOfValheim EXP", "Contracts", 10f, new ConfigDescription("Experience for a finished sea contract, in percent of your current level. 0 = none.", new AcceptableValueRange<float>(0f, 100f), ConfigLayout.Attr(70, admin: true)));
		EnhancementOffers = Config.Bind("General Settings", "Shop Scrolls Stock", EnhancementStockMode.ScrollsAndWards, new ConfigDescription("Which scrolls and wards the traders sell: ScrollsAndWards, ScrollsOnly, WardsOnly or None.", null, ConfigLayout.Attr(90, admin: true)));
		CustomStock.EnsureFile();
		BlockProfession = FixedSettings.Of("Compatibility", "BlockPlayersWithProfession", value: false);
		SeneaLQuestLogTab = FixedSettings.Of("Compatibility", "SeneaLQuestLogTab", value: true);
		FirefliesEnabled = Config.Bind("Visual", "TraderFirefliesEffects", defaultValue: true, new ConfigDescription("At night, fireflies fly round the houses of the Meadows and Black Forest traders (only to look at, only on your own screen; none in rain, storm or frost).", null, ConfigLayout.Attr(40)));
		ScrollEffectsEnabled = Config.Bind("Visual", "ScrollEffects", defaultValue: true, new ConfigDescription("While a scroll or a ward is on you: its effect on your character (flames on the hands, a glow round the chest, and so on). Only to look at, only on your own screen. Off: no effects.", null, ConfigLayout.Attr(30)));
		CampDomesEnabled = Config.Bind("Visual", "CampDomesEffects", defaultValue: true, new ConfigDescription("The protective dome round every trader's camp. Only to look at, only on your own screen. Off: no dome. Takes effect after a restart.", null, ConfigLayout.Attr(20)));
		DummyConfig.Bind(Config);
		RelicItems.Bind(Config);
		RootsModule.Bind(Config);
		Config.Save();
		HubPart.Register();
		TraderTable.Define();
		MultiplayerNetwork.Register();
		_harmony = new Harmony(ModGuid);
		Type[] typesFromAssembly = AccessTools.GetTypesFromAssembly(typeof(Plugin).Assembly);
		foreach (Type type in typesFromAssembly)
		{
			if (type.GetCustomAttributes(typeof(HarmonyPatch), inherit: true).Length != 0 && !(type.Namespace == "HypnoCode.Sea") && !(type.Namespace == "HypnoCode.ItIsle"))
			{
				try
				{
					_harmony.CreateClassProcessor(type).Patch();
				}
				catch (Exception ex)
				{
					Log.LogError("Patch " + type.Name + " failed and was skipped: " + ex.Message);
				}
			}
		}
		CommandManager.Instance.AddConsoleCommand(new ImmersiveTraderCommand());
		try
		{
			RootsModule.Init(this);
		}
		catch (Exception arg)
		{
			Log.LogError($"Foods and garden failed to start and are disabled: {arg}");
		}
		ArmorSets.Start();
		TrophyChains.Start();
		Depot.Start();
		try
		{
			MountsPart.Start(this);
		}
		catch (Exception arg2)
		{
			Log.LogError($"The pack animals failed to start and are disabled: {arg2}");
		}
		WeaponSets.Start(gameObject);
		PrefabManager.OnVanillaPrefabsAvailable += OnVanillaPrefabsAvailable;
		ZoneManager.OnVanillaLocationsAvailable += OnVanillaLocationsAvailable;
		try
		{
			QuestModule.Init(this);
		}
		catch (Exception arg3)
		{
			Log.LogError($"Trader quests failed to start and are disabled: {arg3}");
		}
		try
		{
			Module.Init(this);
		}
		catch (Exception arg4)
		{
			Log.LogError($"Trader dungeons failed to start and are disabled: {arg4}");
		}
		try
		{
			Carvings.Start(this);
		}
		catch (Exception arg5)
		{
			Log.LogError($"Stone carvings failed to start and are disabled: {arg5}");
		}
		try
		{
			Banners.Start(this);
		}
		catch (Exception arg6)
		{
			Log.LogError($"Banners failed to start and are disabled: {arg6}");
		}
		try
		{
			ShipUpgrades.Start(this);
		}
		catch (Exception arg7)
		{
			Log.LogError($"Ship upgrades failed to start and are disabled: {arg7}");
		}
		try
		{
			ScrollEffects.Start(this);
		}
		catch (Exception arg8)
		{
			Log.LogError($"Scroll effects failed to start and are disabled: {arg8}");
		}
		try
		{
			SeaPart.Start(this, _harmony);
		}
		catch (Exception arg9)
		{
			Log.LogError($"The sea failed to start and is disabled: {arg9}");
		}
		Log.LogInfo("ImmersiveTrader " + Plugin.ModVersion + " loaded.");
	}

	private void Start()
	{
		ModReport.RegisterCommand();
		Compat.Report(Log, "ImmersiveTrader");
		if (UnityEngine.Application.isBatchMode) return;
		ConfigSections.Start(Config);
		HubConsole.PrintStart();
		RuneheimQuestLog.Setup();
	}

	private void OnDestroy()
	{
		MultiplayerNetwork.EnsureSession(null);
		PrefabManager.OnVanillaPrefabsAvailable -= OnVanillaPrefabsAvailable;
		ZoneManager.OnVanillaLocationsAvailable -= OnVanillaLocationsAvailable;
		_harmony?.UnpatchSelf();
	}

	private void OnVanillaPrefabsAvailable()
	{
		try
		{
			RootsModule.Register();
		}
		catch (Exception ex)
		{
			Log.LogError("Foods and garden registration failed: " + ex);
		}
		TreasureRegistry.Register();
		ContractRegistry.Register();
		EnhancementStatusRegistry.Register();
		EnhancementScrollItems.Register();
		ShellItems.Register();
		RelicItems.Register();
		try
		{
			TraderWorkbench.Register();
		}
		catch (Exception ex2)
		{
			Log.LogError("Trader workbench registration failed: " + ex2);
		}
		TraderRegistry.Initialize();
		TraderActivityRegistry.Validate();
		RewardRegistry.Initialize();
		_rewardValidationPending = true;
		NpcPrefabRegistry.Register();
		LegendaryMietegRegistry.RegisterPrefab();
		PrefabManager.OnVanillaPrefabsAvailable -= OnVanillaPrefabsAvailable;
	}

	private void LateUpdate()
	{
		if (UnityEngine.Application.isBatchMode) return;
		try
		{
			Training.Hold();
		}
		catch (Exception ex)
		{
			LogLimit.Warn(Log, "dummy.hold", "Trader dummy: " + ex);
		}
	}

	private static void UpdateClient()
	{
		ConfigSections.Update();
		HubConsole.Tick();
		try
		{
			Training.Tick();
			TrainingWindow.Tick();
		}
		catch (Exception ex)
		{
			LogLimit.Warn(Log, "dummy.tick", "Trader dummy: " + ex);
		}
	}

	private void Update()
	{
		MultiplayerNetwork.TickStock();
		if (!UnityEngine.Application.isBatchMode) UpdateClient();
		bool flag = CustomStock.Tick();
		bool flag2 = CustomPrices.Tick();
		if (flag | flag2)
		{
			MultiplayerNetwork.BroadcastCustomStock();
		}
		LegendaryMietegSchedule.Tick();
		if (_rewardValidationPending && !(ObjectDB.instance == null) && !(ObjectDB.instance.GetItemPrefab("Coins") == null))
		{
			RewardRegistry.Validate();
			TraderShopRegistry.Validate();
			_rewardValidationPending = false;
		}
	}

	private void OnVanillaLocationsAvailable()
	{
		TraderLocationRegistry.Register();
		LegendaryMietegRegistry.RegisterLocations();
		ZoneManager.OnVanillaLocationsAvailable -= OnVanillaLocationsAvailable;
	}
}
