using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Auga;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using Common;
using EpicLoot.Adventure;
using EpicLoot.Biomes;
using EpicLoot.Compatibility;
using EpicLoot.Config;
using EpicLoot.Crafting;
using EpicLoot.CraftingV2;
using EpicLoot.GatedItemType;
using EpicLoot.LegendarySystem;
using EpicLoot.Magic;
using EpicLoot.Magic.MagicItemEffects;
using EpicLoot.Magic.MagicItemEffects.Helpers;
using EpicLoot.MagicItemEffects;
using EpicLoot.MagicItemEffects.Shards;
using EpicLoot.QuickConfig;
using EpicLoot.ShardStones;
using EpicLoot_UnityLib;
using HarmonyLib;
using JetBrains.Annotations;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using Jotunn.Utils;
using UnityEngine;

namespace EpicLoot;

[BepInPlugin("randyknapp.mods.epicloot", "Epic Loot", "0.16.101")]
[BepInDependency(ValheimCommon.CommonPlugin.Guid, ValheimCommon.CommonPlugin.Version)]
[BepInDependency("com.jotunn.jotunn", BepInDependency.DependencyFlags.HardDependency)]
[BepInDependency("com.ValheimModding.NewtonsoftJsonDetector", BepInDependency.DependencyFlags.HardDependency)]
[NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Patch)]
[BepInDependency("htd.armory", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("randyknapp.mods.auga", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("vapok.mods.adventurebackpacks", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("kg.ValheimEnchantmentSystem", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("org.bepinex.plugins.steadyregeneration", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("MidnightsFX.ItemFavoriteFramework", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("Azumatt.BowsBeforeHoes", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("org.bepinex.plugins.dualwield", BepInDependency.DependencyFlags.SoftDependency)]
public sealed class EpicLoot : BaseUnityPlugin
{
	public const string PluginId = "randyknapp.mods.epicloot";

	public const string DisplayName = "Epic Loot";

	public const string Version = "0.16.101";

	private static string ConfigFileName = "randyknapp.mods.epicloot.cfg";

	private static string ConfigFileFullPath;

	public static readonly Dictionary<string, string> MagicItemColors;

	public static string[] MagicMaterials;

	public static string[] ItemNames;

	public static bool AlwaysDropCheat;

	public static bool HasAuga;

	private static EpicLoot _instance;

	private Harmony _harmony;

	private float _worldLuckFactor;

	internal ELConfig cfg;

	private static ManualLogSource _fallbackLogSink;

	private FileSystemWatcher _configWatcher;

	public static Minimap.PinType BountyPinType { get; internal set; }

	public static Minimap.PinType TreasureMapPinType { get; internal set; }

	private static ManualLogSource LogSink
	{
		get
		{
			ManualLogSource manualLogSource;
			if (!(_instance != null))
			{
				manualLogSource = _fallbackLogSink;
				if (manualLogSource == null)
				{
					return _fallbackLogSink = BepInEx.Logging.Logger.CreateLogSource("Epic Loot");
				}
			}
			else
			{
				manualLogSource = _instance.Logger;
			}
			return manualLogSource;
		}
	}

	public static event Action LootTableLoaded;

	[UsedImplicitly]
	private void Awake()
	{
		Auga.API.AutoRestyle_Exclude("randyknapp.mods.epicloot");
		_instance = this;
		ModContext.Initialize(this, Logger, "EpicLoot");
		InitializeAuga();
		PackEquipment.UpdateHugoRecipes(Logger);
		cfg = new ELConfig(Config);
		BiomeDataManager.OnBiomeDataInitialized += AdventureDataManager.OnBiomeDataChanged;
		BiomeDataManager.OnBiomeDataInitialized += GatedItemTypeHelper.OnBiomeDataChanged;
		PrefabCreator.Logger = Logger;
		InitializeAbilities();
		AddLocalizations();
		LoadAssets();
		_harmony = new Harmony("randyknapp.mods.epicloot");
		PatchAllClasses(_harmony);
		QuickConfigureTool.Init();
		ConfigUpdatePrompt.Init();
		LootTableLoaded?.Invoke();
		RegisterMagicEffectEvents();
		ItemFavorites.RegisterLootIntegration();
		BowsBeforeHoesCompat.Initialize(_harmony);
		DualWieldCompat.Initialize(_harmony);
		PoisonAdrenalinePulse.Create();
		StormFuryPulse.Create();
		AdventureSpawnWatchdog.Create();
		Game.m_playerInitialSpawn += EnchantingTableUI.PrepareForWorld;
		EpicText.Register(Config);
		SetupWatcher();
	}

	private static void RegisterMagicEffectEvents()
	{
		BulkupEffect.RegisterDisplayValues();
		EitrWeaving.RegisterDisplayValues();
		GiantsBlood.RegisterDisplayValues();
		DartingThoughts.RegisterDisplayValues();
		HealthGainPerXDamageDone.RegisterDisplayValues();
		HealthOnEitrUse.RegisterDisplayValues();
		Mercenary.RegisterDisplayValues();
		Coinplated.RegisterDisplayValues();
		Wager.RegisterDisplayValues();
		ChanceToCritOnHit.RegisterDisplayValues();
		BloodDrinker.RegisterDisplayValues();
		TravelLight.RegisterDisplayValues();
		PerfectDodge.RegisterDisplayValues();
		AdrenalineFrostWave.RegisterDisplayValues();
		AdrenalineIncreasesHealthRegen.RegisterDisplayValues();
		GainAdrenalineWhenApplyingPoison.RegisterDisplayValues();
		StormFury.RegisterDisplayValues();
		LuckWhileFishing.RegisterDisplayValues();
		Kindling.RegisterDisplayValues();
		Conduit.RegisterDisplayValues();
		Inspiration.RegisterDisplayValues();
		LuckyLoot.RegisterDisplayValues();
		Bloodrage.RegisterDisplayValues();
		MeteorSummoner.RegisterDisplayValues();
		EikthyrShockingCharge.RegisterDisplayValues();
		ElderForestsAid.RegisterDisplayValues();
		BonemassCorpseRot.RegisterDisplayValues();
		ModerIcyRetribution.RegisterDisplayValues();
		QueenEverflow.RegisterDisplayValues();
		NecroticFire.RegisterDisplayValues();
		BlockAsDodgeAsBlock.RegisterDisplayValues();
		BlockAsWoodCuttingAndPickaxes.RegisterDisplayValues();
		OverwhelmingLaunch.RegisterDisplayValues();
		Artillery.RegisterDisplayValues();
		Assassin.RegisterDisplayValues();
		NineSteps.RegisterDisplayValues();
		Hexen.RegisterDisplayValues();
		Sniper.RegisterDisplayValues();
		Frostwalker.RegisterDisplayValues();
		SpiritAnimal.RegisterDisplayValues();
		Earthshaker.RegisterDisplayValues();
		ConjuredArrows.RegisterDisplayValues();
		DeepWell.RegisterDisplayValues();
		EitrBarrier.RegisterDisplayValues();
		EitrInfusion.RegisterDisplayValues();
		QuarryMark.RegisterDisplayValues();
		HelsHarvest.RegisterDisplayValues();
		Vanish.RegisterDisplayValues();
		Firebrand.RegisterDisplayValues();
		LifeSiphon.RegisterDisplayValues();
		KineticQuake.RegisterDisplayValues();
		ShieldThrow.RegisterDisplayValues();
		CoinHoarder.RegisterDisplayValues();
		MagicItemEffectDefinitions.OnSetupMagicItemEffectDefinitions += Riches_CharacterDrop_GenerateDropList_Patch.UpdateRichesOnEffectSetup;
		MagicItemEffectDefinitions.OnSetupMagicItemEffectDefinitions += ShardEffectDefinitions.RegisterShardEffectDefinitions;
		if (MagicItemEffectDefinitions.AllDefinitions.Count > 0)
		{
			ShardEffectDefinitions.RegisterShardEffectDefinitions();
		}
		MaterialConversions.OnSetupMaterialConversions += ShardStoneConversions.Merge;
		if (MaterialConversions.Config != null)
		{
			ShardStoneConversions.Merge();
		}
	}

	private void InitializeAuga()
	{
		HasAuga = Auga.API.IsLoaded();
		if (!HasAuga)
		{
			if (Chainloader.PluginInfos.ContainsKey("randyknapp.mods.auga"))
			{
				LogWarningForce("Project Auga is installed but its API did not attach to Epic Loot; Epic Loot's Auga integration is off. Check the log for an error from Auga as it loaded.");
			}
		}
		else
		{
			Auga.API.ComplexTooltip_AddItemTooltipCreatedListener(AugaTooltip.OnItemTooltipCreated);
			Auga.API.ComplexTooltip_AddItemStatPreprocessor(AugaTooltip.PreprocessTooltipStat);
		}
	}

	private void AddLocalizations()
	{
		CustomLocalization localization = Jotunn.Managers.LocalizationManager.Instance.GetLocalization();
		Log("Loading Localizations.");
		localization.AddJsonFile("English", ReadEmbeddedResourceFile("EpicLoot.localizations.English.json"));
		string chinese = ReadEmbeddedResourceFile("EpicLoot.localizations.Chinese.json");
		localization.AddJsonFile("Chinese", chinese);
		localization.AddJsonFile("Chinese_Trad", chinese);
		ELConfig.StartupProcessModifiedLocalizations();
	}

	private static void PatchAllClasses(Harmony harmony)
	{
		Type[] typesFromAssembly = AccessTools.GetTypesFromAssembly(Assembly.GetExecutingAssembly());
		foreach (Type type in typesFromAssembly)
		{
			try
			{
				harmony.CreateClassProcessor(type).Patch();
			}
			catch (Exception ex)
			{
				LogErrorForce("Could not apply the patches in " + type.FullName + ", so that feature will not work: " + ex.GetBaseException().Message);
			}
		}
	}

	private static void InitializeAbilities()
	{
		MagicEffectType.Initialize();
	}

	private static bool ShouldLog(LogLevel level)
	{
		ConfigEntry<bool> loggingEnabled = ELConfig._loggingEnabled;
		ConfigEntry<LogLevel> logLevel = ELConfig._logLevel;
		if (loggingEnabled != null && logLevel != null)
		{
			if (loggingEnabled.Value)
			{
				return logLevel.Value <= level;
			}
			return false;
		}
		return true;
	}

	public static bool IsLogEnabled(LogLevel level)
	{
		return ShouldLog(level);
	}

	public static void Log(string message)
	{
		if (ShouldLog(LogLevel.Info))
		{
			LogSink.LogInfo(message);
		}
	}

	public static void LogWarning(string message)
	{
		if (ShouldLog(LogLevel.Warning))
		{
			LogSink.LogWarning(message);
		}
	}

	public static void LogError(string message)
	{
		if (ShouldLog(LogLevel.Error))
		{
			LogSink.LogError(message);
		}
	}

	public static void LogForce(string message)
	{
		LogSink.LogInfo(message);
	}

	public static void LogWarningForce(string message)
	{
		LogSink.LogWarning(message);
	}

	public static void LogErrorForce(string message)
	{
		LogSink.LogError(message);
	}

	private static void LoadAssets()
	{
		AssetBundle assetBundle = LoadAssetBundle("epicloot");
		if (assetBundle == null)
		{
			LogErrorForce("Unable to load asset bundle! This mod will not behave as expected!");
			return;
		}
		EpicAssets.AssetBundle = assetBundle;
		ModContext.AssetBundle = assetBundle;
		EpicAssets.EquippedSprite = assetBundle.LoadAsset<Sprite>("Equipped");
		EpicAssets.AugaEquippedSprite = assetBundle.LoadAsset<Sprite>("AugaEquipped");
		EpicAssets.GenericSetItemSprite = assetBundle.LoadAsset<Sprite>("GenericSetItemMarker");
		EpicAssets.AugaSetItemSprite = assetBundle.LoadAsset<Sprite>("AugaSetItem");
		EpicAssets.GenericItemBgSprite = assetBundle.LoadAsset<Sprite>("GenericItemBg");
		EpicAssets.AugaItemBgSprite = assetBundle.LoadAsset<Sprite>("AugaItemBG");
		EpicAssets.SmallButtonEnchantOverlay = assetBundle.LoadAsset<Sprite>("SmallButtonEnchantOverlay");
		EpicAssets.DodgeBuffSprite = assetBundle.LoadAsset<Sprite>("DodgeBuff");
		ItemRarity[] all = Rarities.All;
		foreach (ItemRarity itemRarity in all)
		{
			EpicAssets.MagicItemLootBeamPrefabs[(int)itemRarity] = LoadRarityAssetOrPrevious(assetBundle, $"{itemRarity}LootBeam", itemRarity, EpicAssets.MagicItemLootBeamPrefabs);
			EpicAssets.MagicItemDropSFX[(int)itemRarity] = LoadRarityAssetOrPrevious(assetBundle, $"{itemRarity}ItemDrop", itemRarity, EpicAssets.MagicItemDropSFX);
		}
		EpicAssets.ItemLoopSFX = assetBundle.LoadAsset<AudioClip>("ItemLoop");
		EpicAssets.AugmentItemSFX = assetBundle.LoadAsset<AudioClip>("AugmentItem");
		EpicAssets.MerchantPanel = assetBundle.LoadAsset<GameObject>("MerchantPanel");
		EpicAssets.TemperPanel = assetBundle.LoadAsset<GameObject>("TemperPanel");
		EpicAssets.MapIconTreasureMap = assetBundle.LoadAsset<Sprite>("TreasureMapIcon");
		EpicAssets.MapIconBounty = assetBundle.LoadAsset<Sprite>("MapIconBounty");
		EpicAssets.AbandonBountySFX = assetBundle.LoadAsset<AudioClip>("AbandonBounty");
		EpicAssets.DoubleJumpSFX = assetBundle.LoadAsset<AudioClip>("DoubleJump");
		EpicAssets.OffSetSFX = assetBundle.LoadAsset<GameObject>("sfx_offset");
		EpicAssets.AbilityBar = assetBundle.LoadAsset<GameObject>("AbilityBar");
		EpicAssets.ConfigMessagePrefab = assetBundle.LoadAsset<GameObject>("ConfigMessage");
		EpicAssets.SocketMessagePrefab = assetBundle.LoadAsset<GameObject>("SocketMessage");
		EpicAssets.IceSpikesVFX = assetBundle.LoadAsset<GameObject>("IceSpikes");
		PrefabManager.Instance.AddPrefab(new CustomPrefab(EpicAssets.IceSpikesVFX, fixReference: false));
		EpicAssets.BulwarkStatusEffect = assetBundle.LoadAsset<SE_Stats>("BulwarkStatusEffect");
		EpicAssets.BulwarkMagicShieldVFX = assetBundle.LoadAsset<GameObject>("MagicShield");
		EpicAssets.BulwarkMagicShieldSFX = assetBundle.LoadAsset<GameObject>("sfx_bulwark");
		EpicAssets.UndyingStatusEffect = assetBundle.LoadAsset<SE_Stats>("UndyingStatusEffect");
		EpicAssets.UndyingVFX = assetBundle.LoadAsset<GameObject>("Undying");
		EpicAssets.UndyingSFX = assetBundle.LoadAsset<GameObject>("sfx_undying");
		EpicAssets.BerserkerStatusEffect = assetBundle.LoadAsset<SE_Stats>("BerserkerStatusEffect");
		EpicAssets.BerserkerVFX = assetBundle.LoadAsset<GameObject>("Berserker");
		EpicAssets.BerserkerSFX = assetBundle.LoadAsset<GameObject>("sfx_berserker");
		EpicAssets.DodgeBuffStatusEffect = assetBundle.LoadAsset<SE_Stats>("DodgeBuffStatusEffect");
		EpicAssets.DodgeBuffSFX = assetBundle.LoadAsset<GameObject>("sfx_dodgebuff");
		GameObject prefab = assetBundle.LoadAsset<GameObject>("EL_ExplosiveArrow");
		PrefabManager.Instance.AddPrefab(new CustomPrefab(prefab, fixReference: true));
		LoadCraftingMaterialAssets();
		LoadPieces();
		LoadItems();
		LoadBountySpawner();
		RegisterStatusEffects();
		PrefabManager.OnPrefabsRegistered += SetupAndvaranaut;
		PrefabManager.OnPrefabsRegistered += SetupSkuldsThread;
		PrefabManager.OnPrefabsRegistered += ResolveAudioMixerMocks;
		PrefabManager.OnPrefabsRegistered += SummonBatWhenActivatingAdrenaline.RegisterTamedBatPrefab;
		PrefabManager.OnPrefabsRegistered += StrikeCausesLightning.RegisterVisualPrefab;
		PrefabManager.OnPrefabsRegistered += Trailblazer.RegisterVfxPrefab;
		PrefabManager.OnPrefabsRegistered += AdrenalineFrostWave.RegisterNovaPrefab;
		PrefabManager.OnPrefabsRegistered += ModerIcyRetribution.RegisterNovaPrefab;
		PrefabManager.OnPrefabsRegistered += ConjuredArrows.RegisterPrefabs;
		PrefabManager.OnPrefabsRegistered += EitrBarrier.RegisterPrefabs;
		PrefabManager.OnPrefabsRegistered += HelsHarvest.RegisterPrefabs;
		PrefabManager.OnPrefabsRegistered += Firebrand.RegisterPrefabs;
		PrefabManager.OnPrefabsRegistered += SetEffectWarmup.OnPrefabsRegistered;
		ItemManager.OnItemsRegistered += UniqueLegendaryHelper.EnableValidation;
		LoadUnidentifiedItems();
		Shards.CreateAndLoadShardItems();
		LoadShardSlotChisels();
		MinimapManager.OnVanillaMapDataLoaded += AutoAddEnchantableItems.OnMapDataLoadedHandler;
		EpicAssets.AssertAssetIntegrety();
	}

	public static T LoadAsset<T>(string assetName) where T : UnityEngine.Object
	{
		try
		{
			if (EpicAssets.AssetCache.ContainsKey(assetName))
			{
				return (T)EpicAssets.AssetCache[assetName];
			}
			T val = EpicAssets.AssetBundle.LoadAsset<T>(assetName);
			EpicAssets.AssetCache.Add(assetName, val);
			return val;
		}
		catch (Exception ex)
		{
			LogErrorForce("Error loading asset (" + assetName + "): " + ex.Message);
			return null;
		}
	}

	private static void LoadPieces()
	{
		PieceLoader.Register(new PieceLoader.BuildPiece
		{
			Name = "Enchanter",
			Prefab = "piece_enchanter",
			Category = PieceCategories.Misc,
			RequiresWorkbench = false,
			AllowedInDungeons = false,
			Enabled = false,
			PieceCost = new List<PieceLoader.PieceCost>
			{
				new PieceLoader.PieceCost
				{
					Prefab = "Stone",
					Amount = 10,
					Refundable = true
				},
				new PieceLoader.PieceCost
				{
					Prefab = "SurtlingCore",
					Amount = 3,
					Refundable = true
				},
				new PieceLoader.PieceCost
				{
					Prefab = "Copper",
					Amount = 3,
					Refundable = true
				},
				new PieceLoader.PieceCost
				{
					Prefab = "SwordCheat",
					Amount = 1,
					Refundable = false
				}
			}
		});
		PieceLoader.Register(new PieceLoader.BuildPiece
		{
			Name = "Augmenter",
			Prefab = "piece_augmenter",
			Category = PieceCategories.Misc,
			RequiresWorkbench = false,
			AllowedInDungeons = false,
			Enabled = false,
			PieceCost = new List<PieceLoader.PieceCost>
			{
				new PieceLoader.PieceCost
				{
					Prefab = "Obsidian",
					Amount = 10,
					Refundable = true
				},
				new PieceLoader.PieceCost
				{
					Prefab = "Crystal",
					Amount = 3,
					Refundable = true
				},
				new PieceLoader.PieceCost
				{
					Prefab = "Bronze",
					Amount = 3,
					Refundable = true
				},
				new PieceLoader.PieceCost
				{
					Prefab = "SwordCheat",
					Amount = 1,
					Refundable = false
				}
			}
		});
		PieceLoader.Register(new PieceLoader.BuildPiece
		{
			Name = "Enchanting Table",
			Prefab = "piece_enchantingtable",
			Category = PieceCategories.Crafting,
			RequiresWorkbench = false,
			AllowedInDungeons = false,
			PieceCost = new List<PieceLoader.PieceCost>
			{
				new PieceLoader.PieceCost
				{
					Prefab = "Wood",
					Amount = 10,
					Refundable = true
				},
				new PieceLoader.PieceCost
				{
					Prefab = "GreydwarfEye",
					Amount = 2,
					Refundable = true
				}
			}
		});
	}

	private static void LoadItems()
	{
		string[] itemNames = ItemNames;
		foreach (string text in itemNames)
		{
			CustomItem customItem = new CustomItem(EpicAssets.AssetBundle.LoadAsset<GameObject>(text), fixReference: false);
			ItemManager.Instance.AddItem(customItem);
		}
		GameObject gameObject = PrefabManager.Instance.CreateEmptyPrefab("EL_DummyPrefab");
		ItemDrop itemDrop = gameObject.AddComponent<ItemDrop>();
		itemDrop.m_itemData.m_shared = new ItemDrop.ItemData.SharedData();
		itemDrop.m_itemData.m_shared.m_name = "";
		CustomItem customItem2 = new CustomItem(gameObject, fixReference: false);
		ItemManager.Instance.AddItem(customItem2);
		LoadCraftableItems();
	}

	private static void LoadCraftableItems()
	{
		ItemBatchLoader.PrefabPathFormat = null;
		ItemBatchLoader.IconPathFormat = null;
		ItemBatchLoader.FixReferences = false;
		ItemBatchLoader itemBatchLoader = new ItemBatchLoader();
		itemBatchLoader.AddDefinition(new ItemDefinition
		{
			Name = "Leather Belt",
			Prefab = "LeatherBelt",
			Category = ItemCategory.Misc,
			CraftedAt = "forge",
			ReqStationlevel = 1,
			CraftAmount = 1,
			Recipe = new RecipeDefinition
			{
				RecipeItems = new List<RecipeIngredient>
				{
					new RecipeIngredient
					{
						Prefab = "LeatherScraps",
						Amount = 4
					},
					new RecipeIngredient
					{
						Prefab = "Bronze",
						Amount = 1
					}
				}
			}
		});
		itemBatchLoader.AddDefinition(new ItemDefinition
		{
			Name = "Silver Ring",
			Prefab = "SilverRing",
			Category = ItemCategory.Misc,
			CraftedAt = "forge",
			ReqStationlevel = 1,
			CraftAmount = 1,
			Recipe = new RecipeDefinition
			{
				RecipeItems = new List<RecipeIngredient>
				{
					new RecipeIngredient
					{
						Prefab = "Silver",
						Amount = 1
					}
				}
			}
		});
		itemBatchLoader.AddDefinition(new ItemDefinition
		{
			Name = "Gold Ruby Ring",
			Prefab = "GoldRubyRing",
			Category = ItemCategory.Misc,
			CraftedAt = "forge",
			ReqStationlevel = 1,
			CraftAmount = 1,
			Recipe = new RecipeDefinition
			{
				RecipeItems = new List<RecipeIngredient>
				{
					new RecipeIngredient
					{
						Prefab = "Coins",
						Amount = 200
					},
					new RecipeIngredient
					{
						Prefab = "Ruby",
						Amount = 1
					}
				}
			}
		});
		itemBatchLoader.BatchSetup();
	}

	private static void LoadBountySpawner()
	{
		GameObject gameObject = EpicAssets.AssetBundle.LoadAsset<GameObject>("EL_SpawnController");
		if (gameObject == null)
		{
			LogErrorForce("Unable to find bounty spawner asset! This mod will not behave as expected!");
			return;
		}
		gameObject.AddComponent<AdventureSpawnController>();
		CustomPrefab customPrefab = new CustomPrefab(gameObject, fixReference: false);
		PrefabManager.Instance.AddPrefab(customPrefab);
	}

	private static T LoadRarityAssetOrPrevious<T>(AssetBundle assetBundle, string assetName, ItemRarity rarity, T[] loaded) where T : UnityEngine.Object
	{
		T val = assetBundle.LoadAsset<T>(assetName);
		if (val != null)
		{
			return val;
		}
		if (rarity > ItemRarity.Magic)
		{
			ItemRarity itemRarity = rarity - 1;
			LogWarning($"Asset {assetName} is not in the asset bundle; {rarity} uses the {itemRarity} one until the bundle is rebuilt.");
			return loaded[(int)itemRarity];
		}
		LogErrorForce("Tried to load asset " + assetName + " but it does not exist in the asset bundle!");
		return null;
	}

	private static GameObject CloneItemForRarity(GameObject source, string prefabName, ItemRarity rarity)
	{
		if (source == null || !source.TryGetComponent<ItemDrop>(out var component))
		{
			return null;
		}
		ItemRarity craftingMaterialRarity = component.m_itemData.GetCraftingMaterialRarity();
		GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab(prefabName, source);
		if (gameObject == null)
		{
			return null;
		}
		ItemDrop component2 = gameObject.GetComponent<ItemDrop>();
		ItemDrop.ItemData.SharedData shared = component2.m_itemData.m_shared;
		shared.m_name = shared.m_name.Replace($"$mod_epicloot_{craftingMaterialRarity}", $"$mod_epicloot_{rarity}").Replace("$mod_epicloot_" + craftingMaterialRarity.ToString().ToLowerInvariant() + "_", "$mod_epicloot_" + rarity.ToString().ToLowerInvariant() + "_");
		shared.m_ammoType = shared.m_ammoType.Replace($"{craftingMaterialRarity}|", $"{rarity}|");
		component2.m_itemData.m_dropPrefab = gameObject;
		LogWarning("Asset " + prefabName + " is not in the asset bundle; cloned it from " + source.name + " until the bundle is rebuilt.");
		return gameObject;
	}

	private static void LoadCraftingMaterialAssets()
	{
		string[] magicMaterials = MagicMaterials;
		foreach (string arg in magicMaterials)
		{
			GameObject source = null;
			ItemRarity[] all = Rarities.All;
			foreach (ItemRarity itemRarity in all)
			{
				string text = $"{arg}{itemRarity}";
				GameObject gameObject = EpicAssets.AssetBundle.LoadAsset<GameObject>(text);
				if (!gameObject)
				{
					gameObject = CloneItemForRarity(source, text, itemRarity);
				}
				if (!gameObject)
				{
					LogErrorForce("Tried to load asset " + text + " but it does not exist in the asset bundle!");
					continue;
				}
				if (gameObject.TryGetComponent<ItemDrop>(out var component) && component.m_itemData.IsMagicCraftingMaterial())
				{
					component.m_itemData.m_variant = GetRarityIconIndex(itemRarity);
				}
				CustomItem customItem = new CustomItem(gameObject, fixReference: false);
				ItemManager.Instance.AddItem(customItem);
				source = gameObject;
			}
		}
	}

	private static void LoadShardSlotChisels()
	{
		(string, ItemRarity)[] array = new (string, ItemRarity)[3]
		{
			("ShardSlotChiselLegendary", ItemRarity.Legendary),
			("ShardSlotChiselMythic", ItemRarity.Mythic),
			("ShardSlotChiselAncient", ItemRarity.Ancient)
		};
		GameObject source = null;
		(string, ItemRarity)[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			(string, ItemRarity) tuple = array2[i];
			string item = tuple.Item1;
			ItemRarity item2 = tuple.Item2;
			GameObject gameObject = EpicAssets.AssetBundle.LoadAsset<GameObject>(item);
			if (gameObject == null)
			{
				gameObject = CloneItemForRarity(source, item, item2);
			}
			if (gameObject == null)
			{
				LogErrorForce("Tried to load asset " + item + " but it does not exist in the asset bundle!");
				continue;
			}
			if (gameObject.TryGetComponent<ItemDrop>(out var component))
			{
				component.m_itemData.m_dropPrefab = gameObject;
				component.m_itemData.SaveMagicItem(new MagicItem
				{
					Rarity = item2
				});
			}
			ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false));
			source = gameObject;
		}
	}

	private static void LoadUnidentifiedItems()
	{
		GameObject gameObject = EpicAssets.AssetBundle.LoadAsset<GameObject>("_Unidentified");
		CustomItem customItem = new CustomItem(gameObject, fixReference: false);
		ItemManager.Instance.AddItem(customItem);
		gameObject.SetActive(value: false);
		List<string> unidentifiedPrefabNames = new List<string>();
		string[] names = Enum.GetNames(typeof(Heightmap.Biome));
		foreach (string text in names)
		{
			if (!(text == "None") && !(text == "All"))
			{
				CreateUnidentifiedItems(gameObject, text, "$mod_epicloot_unidentified_" + text, unidentifiedPrefabNames);
			}
		}
		foreach (BiomeDefinition customBiome in BiomeDataManager.CustomBiomes)
		{
			string biomeDisplayName = "$mod_epicloot_unidentified_prefix " + BiomeDataManager.GetLocalizationToken(customBiome.Biome) + " $mod_epicloot_unidentified_suffix";
			CreateUnidentifiedItems(gameObject, customBiome.Name, biomeDisplayName, unidentifiedPrefabNames);
		}
		ItemManager.OnItemsRegistered += EnableUnidentifiedItems;
		void EnableUnidentifiedItems()
		{
			foreach (string item in unidentifiedPrefabNames)
			{
				GameObject prefab = PrefabManager.Instance.GetPrefab(item);
				if (prefab == null)
				{
					LogError("Could not find unidentified prefab '" + item + "' to activate.");
				}
				else
				{
					prefab.SetActive(value: true);
					prefab.GetComponent<ItemDrop>().m_itemData.m_dropPrefab = prefab;
				}
			}
		}
	}

	private static void CreateUnidentifiedItems(GameObject genericPrefab, string biomeName, string biomeDisplayName, List<string> unidentifiedPrefabNames)
	{
		foreach (ItemRarity value in Enum.GetValues(typeof(ItemRarity)))
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(genericPrefab);
			string item = (gameObject.name = $"{biomeName}_{value}_Unidentified");
			ItemDrop component = gameObject.GetComponent<ItemDrop>();
			component.m_itemData.m_dropPrefab = gameObject;
			component.m_itemData.SaveMagicItem(new MagicItem
			{
				Rarity = value,
				IsUnidentified = true
			});
			component.Save();
			ItemConfig itemConfig = new ItemConfig
			{
				Name = $"$mod_epicloot_{value} {biomeDisplayName}",
				Description = "$mod_epicloot_unidentified_introduce"
			};
			CustomItem customItem = new CustomItem(gameObject, fixReference: false, itemConfig);
			ItemManager.Instance.AddItem(customItem);
			unidentifiedPrefabNames.Add(item);
		}
	}

	private static void RegisterStatusEffects()
	{
		RegisterBulwark();
		RegisterUndying();
		RegisterBerserker();
		RegisterAdrenalineRush();
	}

	private static void RegisterBulwark()
	{
		PrefabManager.Instance.AddPrefab(EpicAssets.BulwarkMagicShieldVFX);
		PrefabManager.Instance.AddPrefab(EpicAssets.BulwarkMagicShieldSFX);
		ItemManager.OnItemsRegistered += () =>
		{
			ObjectDB.instance.m_StatusEffects.Add(EpicAssets.BulwarkStatusEffect);
		};
	}

	private static void RegisterBerserker()
	{
		PrefabManager.Instance.AddPrefab(EpicAssets.BerserkerVFX);
		PrefabManager.Instance.AddPrefab(EpicAssets.BerserkerSFX);
		ItemManager.OnItemsRegistered += () =>
		{
			ObjectDB.instance.m_StatusEffects.Add(EpicAssets.BerserkerStatusEffect);
		};
	}

	private static void RegisterUndying()
	{
		PrefabManager.Instance.AddPrefab(EpicAssets.UndyingVFX);
		PrefabManager.Instance.AddPrefab(EpicAssets.UndyingSFX);
		ItemManager.OnItemsRegistered += () =>
		{
			ObjectDB.instance.m_StatusEffects.Add(EpicAssets.UndyingStatusEffect);
		};
	}

	private static void RegisterAdrenalineRush()
	{
		PrefabManager.Instance.AddPrefab(EpicAssets.DodgeBuffSFX);
		ItemManager.OnItemsRegistered += () =>
		{
			ObjectDB.instance.m_StatusEffects.Add(EpicAssets.DodgeBuffStatusEffect);
		};
	}

	private static void ResolveAudioMixerMocks()
	{
		AudioMixerMocks.Resolve(EpicAssets.IceSpikesVFX, "SFX");
		AudioMixerMocks.Resolve(EpicAssets.BulwarkMagicShieldSFX, "SFX");
		AudioMixerMocks.Resolve(EpicAssets.UndyingSFX, "SFX");
		AudioMixerMocks.Resolve(EpicAssets.BerserkerSFX, "SFX");
		AudioMixerMocks.Resolve(EpicAssets.DodgeBuffSFX, "SFX");
		AudioMixerMocks.Resolve(EpicAssets.OffSetSFX, "SFX");
		GameObject[] magicItemLootBeamPrefabs = EpicAssets.MagicItemLootBeamPrefabs;
		for (int i = 0; i < magicItemLootBeamPrefabs.Length; i++)
		{
			AudioMixerMocks.Resolve(magicItemLootBeamPrefabs[i], "Ambient");
		}
	}

	internal static void ScheduleEquipmentRefresh()
	{
		if (!_instance) return;
		_instance.CancelInvoke(nameof(RefreshEquipment));
		_instance.Invoke(nameof(RefreshEquipment), 0.25f);
	}

	private void RefreshEquipment()
	{
		if (CreatureSorterRunner.OwnsLootConfig() && ZoneSystem.instance && ZoneSystem.instance.LocationsGenerated)
			AutoAddEnchantableItems.CheckAndAddAllEnchantableItems(deregister: false);
	}

	[UsedImplicitly]
	private void OnDestroy()
	{
		_configWatcher?.Dispose();
		ELConfig.DisposeWatchers();
		EpicText.Unregister();
		Config.Save();
		_instance = null;
	}

	public static bool IsObjectDBReady()
	{
		if (ObjectDB.instance != null && ObjectDB.instance.m_items.Count != 0)
		{
			return ObjectDB.instance.GetItemPrefab("Amber") != null;
		}
		return false;
	}

	private static void SetupAndvaranaut()
	{
		GameObject gameObject = EpicAssets.AssetBundle.LoadAsset<GameObject>("Andvaranaut");
		ItemDrop component = gameObject.GetComponent<ItemDrop>();
		ItemDrop.ItemData itemData = component.m_itemData;
		ItemDrop.ItemData itemData2 = ObjectDB.instance.GetItemPrefab("Wishbone").GetComponent<ItemDrop>().m_itemData;
		StatusEffect equipStatusEffect = itemData2.m_shared.m_equipStatusEffect;
		SE_CustomFinder sE_CustomFinder = ScriptableObject.CreateInstance<SE_CustomFinder>();
		Common.Utils.CopyFields(equipStatusEffect, sE_CustomFinder, typeof(SE_Finder));
		sE_CustomFinder.name = "CustomWishboneFinder";
		SE_CustomFinder sE_CustomFinder2 = ScriptableObject.CreateInstance<SE_CustomFinder>();
		Common.Utils.CopyFields(sE_CustomFinder, sE_CustomFinder2, typeof(SE_CustomFinder));
		sE_CustomFinder2.name = "Andvaranaut";
		sE_CustomFinder2.m_name = "$mod_epicloot_item_andvaranaut";
		sE_CustomFinder2.m_icon = itemData.GetIcon();
		sE_CustomFinder2.m_tooltip = "$mod_epicloot_item_andvaranaut_tooltip";
		sE_CustomFinder2.m_startMessage = "$mod_epicloot_item_andvaranaut_startmsg";
		sE_CustomFinder2.RequiredComponentTypes = new List<Type> { typeof(TreasureMapChest) };
		sE_CustomFinder.DisallowedComponentTypes = new List<Type> { typeof(TreasureMapChest) };
		ObjectDB.instance.m_StatusEffects.Remove(equipStatusEffect);
		ObjectDB.instance.m_StatusEffects.Add(sE_CustomFinder2);
		ObjectDB.instance.m_StatusEffects.Add(sE_CustomFinder);
		itemData.m_shared.m_equipStatusEffect = sE_CustomFinder2;
		itemData2.m_shared.m_equipStatusEffect = sE_CustomFinder;
		MagicItem magicItem = new MagicItem
		{
			Rarity = ItemRarity.Epic,
			TypeNameOverride = "$mod_epicloot_item_andvaranaut_type"
		};
		magicItem.Effects.Add(new MagicItemEffect(MagicEffectType.Andvaranaut));
		component.m_itemData.SaveMagicItem(magicItem);
		CustomItem customItem = new CustomItem(gameObject, fixReference: false);
		ItemManager.Instance.AddItem(customItem);
		PrefabManager.OnPrefabsRegistered -= SetupAndvaranaut;
	}

	private static void SetupSkuldsThread()
	{
		PrefabManager.OnPrefabsRegistered -= SetupSkuldsThread;
		GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab("SkuldsThread", "LinenThread");
		if (gameObject == null)
		{
			LogErrorForce("Could not clone LinenThread to create SkuldsThread.");
			return;
		}
		ItemDrop.ItemData itemData = gameObject.GetComponent<ItemDrop>().m_itemData;
		itemData.m_dropPrefab = gameObject;
		itemData.m_shared.m_icons = new Sprite[1] { CreateBlackenedIcon(itemData.GetIcon()) };
		SE_BountyTracker sE_BountyTracker = ScriptableObject.CreateInstance<SE_BountyTracker>();
		sE_BountyTracker.name = "SkuldsThread";
		sE_BountyTracker.m_name = "$mod_epicloot_item_skuldsthread";
		sE_BountyTracker.m_icon = itemData.GetIcon();
		sE_BountyTracker.m_tooltip = "$mod_epicloot_item_skuldsthread_tooltip";
		sE_BountyTracker.m_startMessage = "$mod_epicloot_item_skuldsthread_startmsg";
		ObjectDB.instance.m_StatusEffects.Add(sE_BountyTracker);
		itemData.m_shared.m_name = "$mod_epicloot_item_skuldsthread";
		itemData.m_shared.m_description = "$mod_epicloot_item_skuldsthread_desc";
		itemData.m_shared.m_itemType = ItemDrop.ItemData.ItemType.Utility;
		itemData.m_shared.m_maxStackSize = 1;
		itemData.m_shared.m_weight = 0.1f;
		itemData.m_shared.m_equipStatusEffect = sE_BountyTracker;
		ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false));
	}

	private static Sprite CreateBlackenedIcon(Sprite source)
	{
		Texture2D texture = source.texture;
		Rect textureRect = source.textureRect;
		RenderTexture temporary = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
		Graphics.Blit(texture, temporary);
		RenderTexture active = RenderTexture.active;
		RenderTexture.active = temporary;
		Texture2D texture2D = new Texture2D((int)textureRect.width, (int)textureRect.height, TextureFormat.RGBA32, mipChain: false);
		texture2D.ReadPixels(textureRect, 0, 0);
		RenderTexture.active = active;
		RenderTexture.ReleaseTemporary(temporary);
		Color[] pixels = texture2D.GetPixels();
		for (int i = 0; i < pixels.Length; i++)
		{
			float num = pixels[i].grayscale * 0.25f;
			pixels[i] = new Color(num, num, num, pixels[i].a);
		}
		texture2D.SetPixels(pixels);
		texture2D.Apply();
		return Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), source.pixelsPerUnit);
	}

	public static AssetBundle LoadAssetBundle(string filename)
	{
		return AssetBundleLoader.LoadFromResourcesInMemory(filename, typeof(EpicLoot).Assembly);
	}

	internal static string ReadEmbeddedResourceFile(string filename)
	{
		using Stream stream = typeof(EpicLoot).Assembly.GetManifestResourceStream(filename);
		using StreamReader streamReader = new StreamReader(stream);
		return streamReader.ReadToEnd();
	}

	public static bool CanBeMagicItem(ItemDrop.ItemData item)
	{
		if (item != null && IsPlayerItem(item) && Nonstackable(item) && IsNotRestrictedItem(item))
		{
			return IsAllowedMagicItemType(item);
		}
		return false;
	}

	public static bool IsAllowedMagicItemType(ItemDrop.ItemData item)
	{
		ItemDrop.ItemData.ItemType itemType = item.m_shared.m_itemType;
		if (itemType == ItemDrop.ItemData.ItemType.Ammo || itemType == ItemDrop.ItemData.ItemType.AmmoNonEquipable)
		{
			return false;
		}
		if (!item.IsEquipable())
		{
			if (item.m_dropPrefab != null && GatedItemTypeHelper.AllItemsWithDetails.TryGetValue(item.m_dropPrefab.name, out var value))
			{
				return value.Enchantable;
			}
			return false;
		}
		return true;
	}

	public static Sprite GetMagicItemBgSprite()
	{
		if (!HasAuga)
		{
			return EpicAssets.GenericItemBgSprite;
		}
		return EpicAssets.AugaItemBgSprite;
	}

	public static Sprite GetEquippedSprite()
	{
		if (!HasAuga)
		{
			return EpicAssets.EquippedSprite;
		}
		return EpicAssets.AugaEquippedSprite;
	}

	public static Sprite GetSetItemSprite()
	{
		if (!HasAuga)
		{
			return EpicAssets.GenericSetItemSprite;
		}
		return EpicAssets.AugaSetItemSprite;
	}

	public static string GetMagicEffectPip(bool hasBeenAugmented)
	{
		if (!HasAuga)
		{
			if (!hasBeenAugmented)
			{
				return "◆";
			}
			return "▼";
		}
		if (!hasBeenAugmented)
		{
			return "♦";
		}
		return "▾";
	}

	private static bool IsNotRestrictedItem(ItemDrop.ItemData item)
	{
		if (item.m_dropPrefab != null && LootRoller.Config.RestrictedItems.Contains(item.m_dropPrefab.name))
		{
			return false;
		}
		return !LootRoller.Config.RestrictedItems.Contains(item.m_shared.m_name);
	}

	private static bool Nonstackable(ItemDrop.ItemData item)
	{
		return item.m_shared.m_maxStackSize == 1;
	}

	private static bool IsPlayerItem(ItemDrop.ItemData item)
	{
		return item.m_shared.m_icons.Length != 0;
	}

	public static string GetCharacterCleanName(Character character)
	{
		return Utils.GetPrefabName(character.gameObject);
	}

	public static string GetSetItemColor()
	{
		return ELConfig._setItemColor.Value;
	}

	public static string GetUniqueItemColor()
	{
		return ELConfig._uniqueItemColor.Value;
	}

	public static string GetRarityDisplayName(ItemRarity rarity)
	{
		return rarity switch
		{
			ItemRarity.Magic => "$mod_epicloot_Magic",
			ItemRarity.Rare => "$mod_epicloot_Rare",
			ItemRarity.Epic => "$mod_epicloot_Epic",
			ItemRarity.Legendary => "$mod_epicloot_Legendary",
			ItemRarity.Mythic => "$mod_epicloot_Mythic",
			ItemRarity.Ancient => "$mod_epicloot_Ancient",
			_ => "<non magic>",
		};
	}

	public static string GetRarityColor(ItemRarity rarity)
	{
		return rarity switch
		{
			ItemRarity.Magic => GetColor(ELConfig._magicRarityColor.Value),
			ItemRarity.Rare => GetColor(ELConfig._rareRarityColor.Value),
			ItemRarity.Epic => GetColor(ELConfig._epicRarityColor.Value),
			ItemRarity.Legendary => GetColor(ELConfig._legendaryRarityColor.Value),
			ItemRarity.Mythic => GetColor(ELConfig._mythicRarityColor.Value),
			ItemRarity.Ancient => GetColor(ELConfig._ancientRarityColor.Value),
			_ => "#FFFFFF",
		};
	}

	public static Color GetRarityColorARGB(ItemRarity rarity)
	{
		if (!ColorUtility.TryParseHtmlString(GetRarityColor(rarity), out var color))
		{
			return Color.white;
		}
		return color;
	}

	private static string GetColor(string configValue)
	{
		if (configValue.StartsWith("#"))
		{
			return configValue;
		}
		if (MagicItemColors.TryGetValue(configValue, out var value))
		{
			return value;
		}
		return "#000000";
	}

	public static int GetRarityIconIndex(ItemRarity rarity)
	{
		return rarity switch
		{
			ItemRarity.Magic => Mathf.Clamp(ELConfig._magicMaterialIconColor.Value, 0, 9),
			ItemRarity.Rare => Mathf.Clamp(ELConfig._rareMaterialIconColor.Value, 0, 9),
			ItemRarity.Epic => Mathf.Clamp(ELConfig._epicMaterialIconColor.Value, 0, 9),
			ItemRarity.Legendary => Mathf.Clamp(ELConfig._legendaryMaterialIconColor.Value, 0, 9),
			ItemRarity.Mythic => Mathf.Clamp(ELConfig._mythicMaterialIconColor.Value, 0, 9),
			ItemRarity.Ancient => Mathf.Clamp(ELConfig._ancientMaterialIconColor.Value, 0, 9),
			_ => throw new ArgumentOutOfRangeException("rarity", rarity, null),
		};
	}

	public static AudioClip GetMagicItemDropSFX(ItemRarity rarity)
	{
		return EpicAssets.MagicItemDropSFX[(int)rarity];
	}

	public static GatedItemTypeMode GetGatedItemTypeMode()
	{
		return ELConfig._gatedItemTypeModeConfig.Value;
	}

	public static BossDropMode GetBossTrophyDropMode()
	{
		return ELConfig._bossTrophyDropMode.Value;
	}

	public static float GetBossTrophyDropPlayerRange()
	{
		return ELConfig._bossTrophyDropPlayerRange.Value;
	}

	public static float GetBossCryptKeyPlayerRange()
	{
		return ELConfig._bossCryptKeyDropPlayerRange.Value;
	}

	public static BossDropMode GetBossCryptKeyDropMode()
	{
		return ELConfig._bossCryptKeyDropMode.Value;
	}

	public static BossDropMode GetBossWishboneDropMode()
	{
		return ELConfig._bossWishboneDropMode.Value;
	}

	public static float GetBossWishboneDropPlayerRange()
	{
		return ELConfig._bossWishboneDropPlayerRange.Value;
	}

	public static int GetAndvaranautRange()
	{
		return ELConfig._andvaranautRange.Value;
	}

	public static int GetBountyTrackerRange()
	{
		return ELConfig._bountyTrackerRange.Value;
	}

	public static bool IsAdventureModeEnabled()
	{
		return ELConfig._adventureModeEnabled.Value;
	}

	public static float GetWorldLuckFactor()
	{
		return _instance._worldLuckFactor;
	}

	public static void SetWorldLuckFactor(float luckFactor)
	{
		_instance._worldLuckFactor = luckFactor;
	}

	private void SetupWatcher()
	{
		ConfigFileReloader.Begin(Config, ConfigFileFullPath);
		FileSystemWatcher fileSystemWatcher = new FileSystemWatcher(BepInEx.Paths.ConfigPath, ConfigFileName);
		fileSystemWatcher.Changed += OnConfigFileEvent;
		fileSystemWatcher.Created += OnConfigFileEvent;
		fileSystemWatcher.Renamed += OnConfigFileEvent;
		fileSystemWatcher.NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size;
		fileSystemWatcher.SynchronizingObject = ThreadingHelper.SynchronizingObject;
		fileSystemWatcher.EnableRaisingEvents = true;
		_configWatcher = fileSystemWatcher;
	}

	private void OnConfigFileEvent(object sender, FileSystemEventArgs e)
	{
		ConfigFileReloader.CheckSoon();
	}

	static EpicLoot()
	{
		string configPath = BepInEx.Paths.ConfigPath;
		char directorySeparatorChar = Path.DirectorySeparatorChar;
		ConfigFileFullPath = configPath + directorySeparatorChar + ConfigFileName;
		MagicItemColors = new Dictionary<string, string>
		{
			{ "Red", "#ff4545" },
			{ "Orange", "#ffac59" },
			{ "Yellow", "#ffff75" },
			{ "Green", "#80fa70" },
			{ "Teal", "#18e7a9" },
			{ "Blue", "#00abff" },
			{ "Indigo", "#709bba" },
			{ "Purple", "#d078ff" },
			{ "Pink", "#ff63d6" },
			{ "Gray", "#dbcadb" }
		};
		MagicMaterials = new string[6] { "Runestone", "EtchedRunestone", "Shard", "Dust", "Reagent", "Essence" };
		ItemNames = new string[3] { "ForestToken", "IronBountyToken", "GoldBountyToken" };
		AlwaysDropCheat = false;
		BountyPinType = (Minimap.PinType)(-1);
		TreasureMapPinType = (Minimap.PinType)(-1);
	}
}
