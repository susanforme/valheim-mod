using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Configuration;
using Common;
using EpicLoot.Abilities;
using EpicLoot.Adventure;
using EpicLoot.Biomes;
using EpicLoot.Crafting;
using EpicLoot.CraftingV2;
using EpicLoot.GatedItemType;
using EpicLoot.LegendarySystem;
using EpicLoot.Magic;
using EpicLoot.Patching;
using EpicLoot.QuickConfig;
using EpicLoot.ShardStones;
using EpicLoot_UnityLib;
using Jotunn.Entities;
using Jotunn.Managers;
using Newtonsoft.Json;
using UnityEngine;

namespace EpicLoot.Config;

internal class ELConfig
{
	public static ConfigFile cfg;

	public static ConfigEntry<string> _setItemColor;

	public static ConfigEntry<string> _uniqueItemColor;

	public static ConfigEntry<string> _magicRarityColor;

	public static ConfigEntry<string> _rareRarityColor;

	public static ConfigEntry<string> _epicRarityColor;

	public static ConfigEntry<string> _legendaryRarityColor;

	public static ConfigEntry<string> _mythicRarityColor;

	public static ConfigEntry<string> _ancientRarityColor;

	public static ConfigEntry<int> _magicMaterialIconColor;

	public static ConfigEntry<int> _rareMaterialIconColor;

	public static ConfigEntry<int> _epicMaterialIconColor;

	public static ConfigEntry<int> _legendaryMaterialIconColor;

	public static ConfigEntry<int> _mythicMaterialIconColor;

	public static ConfigEntry<int> _ancientMaterialIconColor;

	public static ConfigEntry<bool> ShowRarityInRecipeList;

	public static ConfigEntry<bool> ShowEnchantSelectionChance;

	public static ConfigEntry<EffectRarityFlare> EffectRarityFlareMode;

	public static ConfigEntry<bool> UniqueItemEmbers;

	public static ConfigEntry<bool> TransferMagicItemToCrafts;

	public static ConfigEntry<bool> _loggingEnabled;

	public static ConfigEntry<LogLevel> _logLevel;

	public static ConfigEntry<bool> UseGeneratedMagicItemNames;

	public static ConfigEntry<bool> KeepInventoryOpenOverItems;

	public static ConfigEntry<GatedItemTypeMode> _gatedItemTypeModeConfig;

	public static ConfigEntry<GatedBountyMode> BossBountyMode;

	public static ConfigEntry<GatedPieceTypeMode> GatedFreebuildMode;

	public static ConfigEntry<BossDropMode> _bossTrophyDropMode;

	public static ConfigEntry<float> _bossTrophyDropPlayerRange;

	public static ConfigEntry<int> _andvaranautRange;

	public static ConfigEntry<int> _bountyTrackerRange;

	public static ConfigEntry<bool> ShowEquippedAndHotbarItemsInSacrificeTab;

	public static ConfigEntry<bool> ShowStorageCounts;

	public static ConfigEntry<bool> RespectItemFavorites;

	public static ConfigEntry<bool> ShowFavoriteStars;

	public static ConfigEntry<bool> RequestLootRolls;

	public static ConfigEntry<ItemRarity> LootRollMinimumRarity;

	public static ConfigEntry<bool> LootRollBossesOnly;

	public static ConfigEntry<float> LootRollPlayerRange;

	public static ConfigEntry<int> LootRollMinimumPlayers;

	public static ConfigEntry<bool> _adventureModeEnabled;

	public static readonly ConfigEntry<string>[] AbilityKeyCodes = new ConfigEntry<string>[3];

	public static readonly ConfigEntry<KeyCode>[] AbilityGamepadButtons = new ConfigEntry<KeyCode>[3];

	public static ConfigEntry<bool> AbilityGamepadUseAltKey;

	public static ConfigEntry<TextAnchor> AbilityBarAnchor;

	public static ConfigEntry<Vector2> AbilityBarPosition;

	public static ConfigEntry<TextAnchor> AbilityBarLayoutAlignment;

	public static ConfigEntry<float> AbilityBarIconSpacing;

	public static ConfigEntry<KeyCode> OverwhelmingLaunchKey;

	public static ConfigEntry<KeyCode> OverwhelmingLaunchGamepadButton;

	public static ConfigEntry<KeyCode> SpiritAnimalKey;

	public static ConfigEntry<KeyCode> SpiritAnimalGamepadButton;

	public static ConfigEntry<KeyCode> EarthshakerKey;

	public static ConfigEntry<KeyCode> EarthshakerGamepadButton;

	public static ConfigEntry<bool> ShowOwnFalconWings;

	public static ConfigEntry<KeyCode> EitrInfusionKey;

	public static ConfigEntry<KeyCode> EitrInfusionGamepadButton;

	public static ConfigEntry<KeyCode> ShieldThrowKey;

	public static ConfigEntry<KeyCode> ShieldThrowGamepadButton;

	public static ConfigEntry<float> SetItemDropChance;

	public static ConfigEntry<float> UniqueItemDropChance;

	public static ConfigEntry<bool> HealthCriticalEffectsEnabled;

	public static ConfigEntry<bool> AllowRuneSocketing;

	public static ConfigEntry<bool> AllowDuplicateSocketedEffects;

	public static ConfigEntry<bool> AllowShardstoneDuplicateItemEffect;

	public static ConfigEntry<bool> AllowRunestoneDuplicateItemEffect;

	public static ConfigEntry<ShardSocketMode> ShardSocketRemovalMode;

	public static ConfigEntry<RuneSocketMode> RuneSocketRemovalMode;

	public static ConfigEntry<ShardStackMode> ShardStackingMode;

	public static ConfigEntry<float> ShardStackDecayFactor;

	public static ConfigEntry<bool> RuneDiminishingReturns;

	public static ConfigEntry<float> RuneStackDecayFactor;

	public static ConfigEntry<bool> AllowGiftOnItemsWithSlots;

	public static ConfigEntry<int> LegendaryGiftSlotsAdded;

	public static ConfigEntry<int> MythicGiftSlotsAdded;

	public static ConfigEntry<int> AncientGiftSlotsAdded;

	public static ConfigEntry<float> LegendaryGiftSuccessChance;

	public static ConfigEntry<float> MythicGiftSuccessChance;

	public static ConfigEntry<float> AncientGiftSuccessChance;

	public static ConfigEntry<KeyboardShortcut> SocketOverlayShortcut;

	public static ConfigEntry<SocketGamepadButton> SocketOverlayGamepadButton;

	public static ConfigEntry<SocketGamepadModifier> SocketOverlayGamepadModifier;

	public static ConfigEntry<ShardSlotPanelPlacement> ShardSlotPanelPlacement;

	public static ConfigEntry<Vector2> ShardSlotPanelOffset;

	private const string SocketOverlayShortcutKey = "Socket Overlay Shortcut";

	private const string ShardSlotPanelPlacementKey = "Shard Slot Panel Placement";

	private const string ShardSlotPanelOffsetKey = "Shard Slot Panel Offset";

	private static readonly Vector2 ShardSlotPanelOffsetDefault = new Vector2(10f, -40f);

	private const string LegacySocketOverlayKey = "Socket Overlay Key";

	private const KeyCode LegacySocketOverlayKeyDefault = KeyCode.LeftControl;

	private const string LegacyAlwaysRequireSocketOverlayKey = "Always Require Socket Overlay Key";

	private const string LegacySocketOverlayModifierKey = "Socket Overlay Modifier";

	private const KeyCode LegacySocketOverlayModifierDefault = KeyCode.LeftAlt;

	public static ConfigEntry<float> GlobalDropRateModifier;

	public static ConfigEntry<float> StarLootScaling;

	public static ConfigEntry<bool> DeferChestLootRoll;

	public static ConfigEntry<bool> RemovePurchasedGambles;

	public static ConfigEntry<FirstRunMode> WelcomeWizardMode;

	internal const string WelcomeWizardKey = "EpicLoot";

	internal const int WelcomeWizardRevision = 1;

	private const string LegacyWelcomeMessageKey = "Show Welcome Message, automatically set to false once config is viewed.";

	public static ConfigEntry<bool> VerifyPenaltyScalingCache;

	public static ConfigEntry<bool> EnchantingTableUpgradesActive;

	public static ConfigEntry<bool> EnableLimitedBountiesInProgress;

	public static ConfigEntry<int> MaxInProgressBounties;

	public static ConfigEntry<EnchantingTabs> EnchantingTableActivatedTabs;

	public static ConfigEntry<bool> AutoDepositMaterials;

	public static ConfigEntry<BossDropMode> _bossCryptKeyDropMode;

	public static ConfigEntry<float> _bossCryptKeyDropPlayerRange;

	public static ConfigEntry<BossDropMode> _bossWishboneDropMode;

	public static ConfigEntry<float> _bossWishboneDropPlayerRange;

	public static ConfigEntry<BossExtraDropMode> ModerDropMode;

	public static ConfigEntry<float> ModerDropPlayerRange;

	public static ConfigEntry<BossExtraDropMode> YagluthDropMode;

	public static ConfigEntry<float> YagluthDropPlayerRange;

	public static ConfigEntry<BossExtraDropMode> QueenDropMode;

	public static ConfigEntry<float> QueenDropPlayerRange;

	public static ConfigEntry<BossExtraDropMode> FaderDropMode;

	public static ConfigEntry<float> FaderDropPlayerRange;

	public static ConfigEntry<BossExtraDropMode> FrozenKingDropMode;

	public static ConfigEntry<float> FrozenKingDropPlayerRange;

	public static ConfigEntry<bool> EliteRunestoneDrops;

	public static ConfigEntry<float> EliteRunestoneDropChance;

	public static ConfigEntry<string> BalanceConfigurationType;

	public static ConfigEntry<bool> AutoAddEquipment;

	public static ConfigEntry<bool> AutoRemoveEquipmentNotFound;

	public static ConfigEntry<bool> OnlyAddEquipmentWithRecipes;

	public static ConfigEntry<float> ItemDropRatio;

	public static ConfigEntry<float> MaterialsDropRatio;

	public static ConfigEntry<float> ItemsUnidentifiedDropRatio;

	public static ConfigEntry<float> ShardStoneDropRatio;

	public static ConfigEntry<float> UIAudioVolumeAdjustment;

	public static ConfigEntry<bool> AutoAddRemoveEquipmentFromVendor;

	public static ConfigEntry<bool> AutoAddRemoveEquipmentFromLootLists;

	public static ConfigEntry<bool> AutoAddCreaturesToLootTables;

	public static ConfigEntry<bool> EnableHotReloadPatches;

	public static ConfigEntry<bool> AlwaysRefreshCoreConfigs;

	public static ConfigEntry<int> TooltipMaxWidth;

	public static ConfigEntry<int> TooltipMaxHeight;

	public static ConfigEntry<float> TraderPanelPositionX;

	public static ConfigEntry<float> TraderPanelPositionY;

	public static ConfigEntry<float> TemperPanelPositionX;

	public static ConfigEntry<float> TemperPanelPositionY;

	public static ConfigEntry<int> LootBeamLimit;

	public static ConfigEntry<KeyCode> TraderPanelDragKey;

	public static ConfigEntry<bool> ShowQuickConfigButton;

	public static ConfigEntry<bool> ShowAdvancedQuickConfigPages;

	public static ConfigEntry<RuneExtractMode> RuneExtractItemMode;

	public static ConfigEntry<RuneSetExtractMode> RuneSetExtractItemMode;

	public static ConfigEntry<string> SpendOnlyStorageMods;

	public static ConfigEntry<bool> TemperFailDowngrades;

	public static ConfigEntry<bool> TemperDestroysItem;

	public static ConfigEntry<float> TemperChanceToDestroy;

	public static ConfigEntry<float> TemperBaseChance;

	public static ConfigEntry<float> TemperDecrement;

	private static CustomRPC LootTablesRPC;

	private static CustomRPC MagicEffectsRPC;

	private static CustomRPC ItemConfigRPC;

	private static CustomRPC EnchantingCostsRPC;

	private static CustomRPC ItemNamesRPC;

	private static CustomRPC AdventureDataRPC;

	private static CustomRPC LegendariesRPC;

	private static CustomRPC AbilitiesRPC;

	private static CustomRPC MaterialConversionRPC;

	private static CustomRPC EnchantingUpgradesRPC;

	private static CustomRPC AutoSorterConfigurationRPC;

	private static CustomRPC ShardStonesRPC;

	private static CustomRPC ShardStoneConversionsRPC;

	private static CustomRPC BiomeDataRPC;

	private static string LocalizationDir = GetLocalizationDirectoryPath();

	private static readonly List<string> LocalizationLanguages = new() { "English", "Chinese", "Chinese_Trad" };

	private const string SectionGeneral = "General";

	private const string SectionBalance = "Balance";

	private const string SectionSockets = "Shardstones & Runes";

	private const string SectionEnchanting = "Enchanting Table";

	private const string SectionAdventure = "Adventure";

	private const string SectionInterface = "Interface";

	private const string SectionItemColors = "Item Colors";

	private const string SectionAbilities = "Abilities";

	private const string SectionDebug = "Debug";

	private static readonly Dictionary<string, string> RelocatedSettings = new Dictionary<string, string>
	{
		{ "Shardstones & Runes::Rune Extract Mode", "Balance::Rune Extract Mode" },
		{ "Enchanting Table::Temper Base Chance", "Tempering::Base Chance" },
		{ "Enchanting Table::Temper Decrement Amount", "Tempering::Decrement Amount" },
		{ "Enchanting Table::Temper Fail Destroys Item", "Tempering::Fail Destroys Item" },
		{ "Enchanting Table::Temper Destroy Chance", "Tempering::Destroy Chance" },
		{ "Adventure::Adventure Mode Enabled", "Balance::Adventure Mode Enabled" },
		{ "Adventure::Andvaranaut Range", "Balance::Andvaranaut Range" },
		{ "Adventure::Gated Bounty Mode", "Balance::Gated Bounty Mode" },
		{ "Adventure::Enable Bounty Limit", "Bounty Management::Enable Bounty Limit" },
		{ "Adventure::Max Bounties Per Player", "Bounty Management::Max Bounties Per Player" },
		{ "Interface::Show Enchant Selection Chance", "Crafting UI::Show Enchant Selection Chance" },
		{ "Interface::ShowEquippedAndHotbarItemsInSacrificeTab", "Crafting UI::ShowEquippedAndHotbarItemsInSacrificeTab" },
		{ "Interface::AudioVolumeAdjustment", "Crafting UI::AudioVolumeAdjustment" },
		{ "Interface::Tooltip Max Width", "Tooltips::Max Width" },
		{ "Interface::Tooltip Max Height", "Tooltips::Max Height" },
		{ "Interface::Trader Panel X Position", "General::Trader Panel X Position" },
		{ "Interface::Trader Panel Y Position", "General::Trader Panel Y Position" },
		{ "Interface::Temper Panel X Position", "General::Temper Panel X Position" },
		{ "Interface::Temper Panel Y Position", "General::Temper Panel Y Position" },
		{ "Debug::Logging Enabled", "Logging::Logging Enabled" },
		{ "Debug::Log Level", "Logging::Log Level" }
	};

	private static readonly Dictionary<string, string> PreviousConfigValues = new Dictionary<string, string>();

	private static readonly Dictionary<string, List<string>> PreviousRawSections = new Dictionary<string, List<string>>();

	private static readonly List<(ConfigEntryBase Entry, string Location)> BoundEntries = new List<(ConfigEntryBase, string)>();

	private static readonly List<(string FileName, Func<bool> ReloadFromDisk)> BaseConfigReloaders = new List<(string, Func<bool>)>();

	internal static readonly string[] BalanceTemplateFiles = new string[3] { "magiceffects.json", "shardstones.json", "legendaries.json" };

	private static FileSystemWatcher _baseConfigWatcher;

	private static FileSystemWatcher _patchWatcher;

	internal static event Action<string> ServerConfigApplied;

	public ELConfig(ConfigFile Config)
	{
		ConfigVersionManager.BackupBeforePackUpgrade();
		cfg = Config;
		cfg.SaveOnConfigSet = false;
		ReadPreviousConfigValues();
		CreateConfigValues();
		MigrateWelcomeWizard();
		MigrateSocketOverlayShortcut();
		MigrateShardSlotPanelPlacement();
		ApplyPreviousConfigValues();
		RegisterSettingChangedHandlers();
		cfg.SaveOnConfigSet = true;
		cfg.Save();
		SetupConfigRPCs();
		FilePatching.LoadAllPatches();
		ConfigVersionManager.RefreshUnmodifiedConfigs();
		InitializeConfig();
		ConfigVersionManager.StampInitializedConfigs();
		FilePatching.LogAppliedPatchSummary();
	}

	public void SetupConfigRPCs()
	{
		LootTablesRPC = NetworkManager.Instance.AddRPC("epicloot_loottables_RPC", OnServerRecieveConfigs, OnClientRecieveLootConfigs);
		MagicEffectsRPC = NetworkManager.Instance.AddRPC("epicloot_magiceffect_RPC", OnServerRecieveConfigs, OnClientRecieveMagicConfigs);
		ItemConfigRPC = NetworkManager.Instance.AddRPC("epicloot_itemconfig_RPC", OnServerRecieveConfigs, OnClientRecieveItemInfoConfigs);
		EnchantingCostsRPC = NetworkManager.Instance.AddRPC("epicloot_enchantingcosts_RPC", OnServerRecieveConfigs, OnClientRecieveEnchantingCostsConfigs);
		ItemNamesRPC = NetworkManager.Instance.AddRPC("ItemNamesRPC", OnServerRecieveConfigs, OnClientRecieveItemNameConfigs);
		AdventureDataRPC = NetworkManager.Instance.AddRPC("AdventureDataRPC", OnServerRecieveConfigs, OnClientRecieveAdventureDataConfigs);
		LegendariesRPC = NetworkManager.Instance.AddRPC("LegendariesRPC", OnServerRecieveConfigs, OnClientRecieveLegendaryItemConfigs);
		AbilitiesRPC = NetworkManager.Instance.AddRPC("AbilitiesRPC", OnServerRecieveConfigs, OnClientRecieveAbilityConfigs);
		MaterialConversionRPC = NetworkManager.Instance.AddRPC("MaterialConversionRPC", OnServerRecieveConfigs, OnClientRecieveMaterialConversionConfigs);
		EnchantingUpgradesRPC = NetworkManager.Instance.AddRPC("EnchantingUpgradesRPC", OnServerRecieveConfigs, OnClientRecieveEnchantingUpgradesConfigs);
		AutoSorterConfigurationRPC = NetworkManager.Instance.AddRPC("AutoSorterConfigurationRPC", OnServerRecieveConfigs, OnClientRecieveAutoSorterConfigs);
		ShardStonesRPC = NetworkManager.Instance.AddRPC("epicloot_shardstones_RPC", OnServerRecieveConfigs, OnClientRecieveShardStonesConfigs);
		ShardStoneConversionsRPC = NetworkManager.Instance.AddRPC("epicloot_shardstoneconversions_RPC", OnServerRecieveConfigs, OnClientRecieveShardStoneConversionsConfigs);
		BiomeDataRPC = NetworkManager.Instance.AddRPC("epicloot_biomedata_RPC", OnServerRecieveConfigs, OnClientRecieveBiomeDataConfigs);
	}

	private static void CreateConfigValues()
	{
		UseGeneratedMagicItemNames = BindClient("General", "Use Generated Magic Item Names", value: true, "If true, magic items uses special, randomly generated names based on their rarity, type, and magic effects.");
		KeepInventoryOpenOverItems = BindClient("General", "Keep Inventory Open Over Items", value: true, "When true, pressing Use while the cursor is over an inventory item never closes the inventory, so a shard slot shortcut that misses its target does nothing instead of shutting everything. Use over an empty slot, or over an item another mod has turned into a container, still behaves as normal.");
		AutoAddEquipment = BindServer("General", "Auto Add Equipment", value: true, "Automatically adds equipment types that can be enchanted to possible drops and gates thembehind their respective bosses. Disabling this also disables automatic removal of items not found.");
		AutoRemoveEquipmentNotFound = BindServer("General", "Auto Remove Equipment Not Found", value: true, "Automatically removes equipment types that is not found when loading the game.");
		OnlyAddEquipmentWithRecipes = BindServer("General", "Only Add Equipment With Recipes", value: true, "Equipment must be able to be created by a recipe in order to automatically get selected. If this is disabled enemy weapons can be added to drops, they are not always valid.");
		AutoAddRemoveEquipmentFromVendor = BindServer("General", "Auto Add Remove Equipment From Vendor", value: true, "Automatically adds/removes equipment from the vendor when it is added/removed from the game. ");
		AutoAddRemoveEquipmentFromLootLists = BindServer("General", "Auto Add Remove Equipment From Loot Lists", value: true, "Automatically adds/removes equipment from the tier based loot lists, and validates other loot lists only contain valid items.");
		AutoAddCreaturesToLootTables = BindServer("General", "Auto Add Creatures To Loot Tables", value: true, "Gives creatures that have no loot table (most often ones other mods add) a tier loot table, chosen from their biome and how tough they are by the CreatureSorter rules in itemsorter.json. The entries it writes into loottables.json are marked \"Auto\": true and are re-sorted every time a world loads; entries without that mark are never touched. Runs on the server (or in single player) only.");
		RequestLootRolls = BindServer("General", "Request Loot Rolls", value: false, "When Item Favorite Framework runs on the server with its loot rolls turned on, magic items a creature drops go to a need/greed/pass roll among the players nearby instead of to whoever grabs them first.");
		LootRollMinimumRarity = BindServer("General", "Loot Roll Minimum Rarity", ItemRarity.Epic, "Only magic items of this rarity or better are rolled for.");
		LootRollBossesOnly = BindServer("General", "Loot Rolls Bosses Only", value: false, "Only roll for items bosses drop.");
		LootRollPlayerRange = BindServer("General", "Loot Roll Player Range", 50f, "Players this close to the drop, in metres, take part in its roll.", new AcceptableValueRange<float>(5f, 200f));
		LootRollMinimumPlayers = BindServer("General", "Loot Roll Minimum Players", 2, "A roll only happens when at least this many players are in range; otherwise the drop is free as usual.", new AcceptableValueRange<int>(1, 10));
		BalanceConfigurationType = BindServer("Balance", "Balance Template", "Default", "Sets the type of balance configuration to use. When initially set can change the value of other configurations in this file.\nbalanced: the recommended balancing, enchantments are powerful but stronger enemies can be a threat.\nminimal: reduced enchantment power to be used with vanilla difficulty options.\nlegendary: legacy balancing that can make players godlike.", new AcceptableValueList<string>("balanced", "legendary", "minimal"));
		_gatedItemTypeModeConfig = BindServer("Balance", "Item Drop Limits", GatedItemTypeMode.BossKillUnlocksCurrentBiomeItems, "Sets how the drop system limits what item types can drop. Unlimited: no limits, exactly what's in the loot table will drop.\nBossKillUnlocksCurrentBiomeItems: items will drop for the current biome if the that biome's boss has been killed (Leather gear will drop once Eikthyr is killed).\nBossKillUnlocksNextBiomeItems: items will only drop for the current biome if the previous biome's boss is killed (Bronze gear will drop once Eikthyr is killed).\nPlayerMustKnowRecipe: (local world only) the item can drop if the player can craft it.\nPlayerMustHaveCraftedItem: (local world only) the item can drop if the player has already crafted it or otherwise picked it up.\nCurrentBiomeGradualUnlock: as BossKillUnlocksCurrentBiomeItems, but once the boss is dead a biome's gear drops with a chance that grows with the player's kills in that biome, reaching 100% at the biome's UnlockKills in biomedata.json (Meadows 200 up to Deep North 1200). Kills count for every player who hit the creature, only while this mode is set, and are kept per world. A miss drops the same item type from the biome below. Bosses always drop their own biome's gear, and the merchant only sells biomes at 100%. In multiplayer the kills that count are those of the player whose game rolls the drop, usually the one nearest the creature.\nIf an item type cannot drop, it will downgrade to an item of the same type and skill that the player has unlocked (i.e. swords will stay swords) according to iteminfo.json.");
		GatedFreebuildMode = BindServer("Balance", "Gated Freebuild Mode", GatedPieceTypeMode.BossKillUnlocksCurrentBiomePieces, "Sets whether available pieces for the Freebuild effect are ungated or gated by boss kills.");
		GlobalDropRateModifier = BindServer("Balance", "Global Drop Rate Modifier", 1f, "A global percentage that modifies how likely loot is to drop.\n1 = Exactly what is in the loot tables will drop.\n0 = Nothing will drop.\n2 = The number of items in the drop table are twice as likely to drop (note, this doesn't double the number of loot dropped, just doubles the relative chance for it to drop).\nMin = 0, Max = 4", new AcceptableValueRange<float>(0f, 4f));
		StarLootScaling = BindServer("Balance", "Star Loot Scaling", 1f, "How much a creature's stars improve its loot, on top of what loottables.json authors for each level.\nEvery star counts as this many stars when a loot table extrapolates past its authored levels (StarScaling: drop chance, extra drops, item mix and rarity).\n1 = as configured.\n0 = stars never affect loot; every creature drops its level 1 loot.\n2 = each star counts double.\nMin = 0, Max = 3", new AcceptableValueRange<float>(0f, 3f));
		ItemDropRatio = BindServer("Balance", "Item Drop Ratio", 0.7f, "Relative weight for a loot drop being a normal (possibly enchanted) item.\nWeighed against Shard Stone Drop Ratio, Items Unidentified Drop Ratio and Materials Drop Ratio; the four need not add up to 1, only their proportions matter.\n0 = never drop plain items, except where no other category is possible for that drop.\nMin = 0, Max = 1", new AcceptableValueRange<float>(0f, 1f));
		ShardStoneDropRatio = BindServer("Balance", "Shard Stone Drop Ratio", 0.2f, "Relative weight for a loot drop being a shard stone, chosen from the shard set assigned to the biome at the drop point (the ShardStone_{Biome} item sets in loottables.json).\nWeighed against Item Drop Ratio, Items Unidentified Drop Ratio and Materials Drop Ratio.\n0 = no shard stones drop from normal loot. Elite creature and boss shard drops come from the loot tables directly and are not affected by this setting.\nShard stones, runestones and enchanting materials a loot table names always drop as themselves.\nMin = 0, Max = 1", new AcceptableValueRange<float>(0f, 1f));
		ItemsUnidentifiedDropRatio = BindServer("Balance", "Items Unidentified Drop Ratio", 0.1f, "Relative weight for a loot drop being an unidentified item.\nWeighed against Item Drop Ratio, Shard Stone Drop Ratio and Materials Drop Ratio.\nOnly equippable loot can become unidentified, so drops of materials and other non-equipment ignore this weight.\n0 = no unidentified items drop.\nMin = 0, Max = 1", new AcceptableValueRange<float>(0f, 1f));
		MaterialsDropRatio = BindServer("Balance", "Materials Drop Ratio", 0.1f, "Relative weight for a loot drop being magic crafting materials instead of the item itself, as though that item had been sacrificed.\nWeighed against Item Drop Ratio, Shard Stone Drop Ratio and Items Unidentified Drop Ratio.\nShard stones, runestones and enchanting materials a loot table names always drop as themselves.\n0 = no materials drop.\nMin = 0, Max = 1", new AcceptableValueRange<float>(0f, 1f));
		SetItemDropChance = BindServer("Balance", "Set Item Drop Chance", 0.15f, "The percent chance that an item of a rarity with item sets enabled (Legendary, Mythic and Ancient by default, see each set's Rarities in legendaries.json) is dropped, enchanted or identified as a set item. If no set piece fits the item it rolls for a regular unique instead.\nMin = 0, Max = 1", new AcceptableValueRange<float>(0f, 1f));
		UniqueItemDropChance = BindServer("Balance", "Unique Item Drop Chance", 0.1f, "The percent chance that an item of a rarity with uniques enabled (Legendary by default, see each unique's Rarities in legendaries.json) that did not become a set item is dropped, enchanted or identified as a unique. Which unique is picked by SelectionWeight among those that fit the item.\nMin = 0, Max = 1", new AcceptableValueRange<float>(0f, 1f));
		HealthCriticalEffectsEnabled = BindServer("Balance", "Health Critical Enchantments", value: true, "When false, the enchantments that only act at critical health stop rolling: every '(Health Critical)' effect, Instant Mead, Automatic Mead Consumption and Health Critical Threshold no longer come up from loot, identifying, enchanting or augmenting.\nItems that already carry one keep it and it keeps working, and a runestone holding one can still be etched. Default: True.");
		TransferMagicItemToCrafts = BindServer("Balance", "Transfer Enchants to Crafted Items", value: true, "When enchanted items are used as ingredients in recipes, transfer every enchantment from the consumed items that is valid on the newly crafted item, along with the highest socket count. Default: True.");
		DeferChestLootRoll = BindServer("Balance", "Defer Chest Loot Roll", value: true, "When true, a loot chest's EpicLoot contents are rolled the first time a player reads them (hovers it, opens it, quick-loots it, or breaks it) rather than when the chest spawns.\nThis matters because a dungeon's interior is created as soon as a player enters the zone above it, so with this off a crypt passed by early in a playthrough keeps low-tier fallback loot forever. Deferring means the roll sees the boss keys and Item Drop Limits in effect when the chest is actually reached.\nOnly applies to chests generated from now on; chests that already rolled keep their contents.");
		_bossTrophyDropMode = BindServer("Balance", "Boss Trophy Drop Mode", BossDropMode.OnePerPlayerNearBoss, "Bosses drop one extra trophy for each player after the first, on top of their normal drop. OnePerPlayerOnServer counts every player on the server; OnePerPlayerNearBoss counts only players within 'Boss Trophy Drop Player Range' of the boss. Default leaves the drop unchanged.");
		_bossTrophyDropPlayerRange = BindServer("Balance", "Boss Trophy Drop Player Range", 100f, "Sets the range that bosses check when dropping multiple trophies using the OnePerPlayerNearBoss drop mode.");
		_bossCryptKeyDropMode = BindServer("Balance", "Crypt Key Drop Mode", BossDropMode.OnePerPlayerNearBoss, "Bosses drop one extra crypt key for each player after the first, on top of their normal drop. OnePerPlayerOnServer counts every player on the server; OnePerPlayerNearBoss counts only players within 'Crypt Key Drop Player Range' of the boss. Default keeps vanilla's one key per player on the server.");
		_bossCryptKeyDropPlayerRange = BindServer("Balance", "Crypt Key Drop Player Range", 100f, "Sets the range that bosses check when dropping multiple crypt keys using the OnePerPlayerNearBoss drop mode.");
		_bossWishboneDropMode = BindServer("Balance", "Wishbone Drop Mode", BossDropMode.OnePerPlayerNearBoss, "Bosses drop one extra wishbone for each player after the first, on top of their normal drop. OnePerPlayerOnServer counts every player on the server; OnePerPlayerNearBoss counts only players within 'Wishbone Drop Player Range' of the boss. Default keeps vanilla's one wishbone per player on the server.");
		_bossWishboneDropPlayerRange = BindServer("Balance", "Wishbone Drop Player Range", 100f, "Sets the range that bosses check when dropping multiple wishbones using the OnePerPlayerNearBoss drop mode.");
		BindBossExtraDrop("Moder", "Dragon Tears", 10, out ModerDropMode, out ModerDropPlayerRange);
		BindBossExtraDrop("Yagluth", "Torn Spirits", 3, out YagluthDropMode, out YagluthDropPlayerRange);
		BindBossExtraDrop("Queen", "Majestic Carapaces", 5, out QueenDropMode, out QueenDropPlayerRange);
		BindBossExtraDrop("Fader", "Fader Relics", 5, out FaderDropMode, out FaderDropPlayerRange);
		BindBossExtraDrop("Frozen King", "Sacrificial Blood", 1, out FrozenKingDropMode, out FrozenKingDropPlayerRange);
		EliteRunestoneDrops = BindServer("Balance", "Elite Runestone Drops", value: false, "When true, elite creatures (those on the Tier3EliteMob to Tier9EliteMob loot tables, such as trolls, abominations, fenrings and fuling brutes) also have a chance to drop a blank runestone of their biome's rarity, on top of their normal loot: Magic in the Black Forest, Rare in the Swamp, Epic in the Mountains, Legendary in the Plains and Mistlands, Mythic in the Ashlands, and Mythic or Ancient in the Deep North. Default: False.");
		EliteRunestoneDropChance = BindServer("Balance", "Elite Runestone Drop Chance", 0.1f, "With Elite Runestone Drops on, the chance that an elite creature drops a runestone. It is the same at every star level, and Global Drop Rate Modifier applies to it as to all loot.\nMin = 0, Max = 1", new AcceptableValueRange<float>(0f, 1f));
		AllowRuneSocketing = BindServer("Shardstones & Runes", "Allow Rune Socketing", value: true, "When true, etched runestones can be slotted into shard slots.\nWhen false, no runestone can be slotted. Runestones already in a slot stay there but grant nothing, and can always be taken out (whatever Rune Removal Mode says), but not put back. Turning this back on restores their effects.\nDefault: true.");
		AllowDuplicateSocketedEffects = BindServer("Shardstones & Runes", "Allow Duplicate Socketed Effects", value: false, "When false, an effect that is already socketed on an item cannot be socketed again.");
		AllowShardstoneDuplicateItemEffect = BindServer("Shardstones & Runes", "Allow Shardstone On Matching Item Effect", value: false, "When true, a shardstone may be socketed even when the item already has that same effect from being enchanted/rolled.");
		AllowRunestoneDuplicateItemEffect = BindServer("Shardstones & Runes", "Allow Runestone On Matching Item Effect", value: false, "When true, a runestone may be socketed even when the item already has that same effect from being enchanted/rolled.");
		ShardSocketRemovalMode = BindServer("Shardstones & Runes", "Shard Removal Mode", ShardSocketMode.BreakValueless, "Controls whether a shardstone can be taken back out of a socket once it has been placed. Shards can always be inserted; this only affects removal.\nFree = shards can be freely removed and moved to another item.\nBreakValueless = a shard granting an effect that has no rarity-scaled value (Warmth, for example) must be broken to be removed, destroying it. A shard granting a rarity-scaled value, or granting nothing at all on that item, can still be freely removed.\nBreakAll = every shard must be broken to be removed, destroying it.\nPermanent = every shard is permanent; it can be neither removed nor broken.\nDefault: BreakValueless.");
		RuneSocketRemovalMode = BindServer("Shardstones & Runes", "Rune Removal Mode", RuneSocketMode.Free, "Controls whether a runestone can be taken back out of a socket once it has been placed. This only affects removal, and only while Allow Rune Socketing is on; while it is off, every slotted rune can be freely removed.\nFree = runes can be freely removed and moved to another item.\nBreak = a socketed rune must be broken to be removed, destroying it.\nPermanent = a socketed rune is permanent; it can be neither removed nor broken, and no other rune can be swapped into its socket.\nDefault: Free.");
		ShardStackingMode = BindServer("Shardstones & Runes", "Shard Stack Mode", ShardStackMode.Diminishing, "Controls whether more than one shardstone of the same color may sit on a single item. A shard's effect comes from its color and the item's type, so two shards of one color always grant the same effect.\nBlocked = a color already socketed on an item cannot be socketed into it again.\nDiminishing = allowed, with each further shard of that color contributing a decayed fraction of its value (see Shard Stack Decay Factor).\nFull = allowed at full value; every shard of the color contributes its whole effect.\nShards whose effect has no rarity-scaled value (Warmth, for example) can never be stacked -- halving a yes/no effect would leave a dead socket. Boss and other exclusive shards keep their own one-per-item / one-per-worn-set rule regardless of this setting.\nDefault: Diminishing.");
		ShardStackDecayFactor = BindServer("Shardstones & Runes", "Shard Stack Decay Factor", 0.5f, "Under Shard Stack Mode = Diminishing, the share of its value each further shard of the same color contributes. The shards of a color are ranked strongest first, and the shard at rank R is worth (factor ^ R) of its normal value -- so 0.5 gives full, half, a quarter, an eighth, and so on down the stack.\n0 = additional shards of a color contribute nothing.\n1 = no decay (equivalent to Shard Stack Mode = Full).\nMin = 0, Max = 1", new AcceptableValueRange<float>(0f, 1f));
		RuneDiminishingReturns = BindServer("Shardstones & Runes", "Rune Diminishing Returns", value: true, "When true, a slotted runestone whose effect the item already has -- rolled on the item, from a shardstone, or from another runestone -- contributes only a decayed fraction of its value (see Rune Stack Decay Factor). Such a rune can only be slotted while Allow Duplicate Socketed Effects or Allow Runestone On Matching Item Effect allows it. The runestone itself is not changed: taken back out, it has its full value again.\nRunes whose effect has no rarity-scaled value (Warmth, for example) are never reduced.\nDefault: true.");
		RuneStackDecayFactor = BindServer("Shardstones & Runes", "Rune Stack Decay Factor", 0.5f, "Under Rune Diminishing Returns, the share of its value each repeated runestone contributes. The item's own rolled effect and any shardstone granting the same effect count first, then the item's runestones of that effect, strongest first; the rune at rank R is worth (factor ^ R) of its normal value. With 0.5, a rune repeating an effect the item already rolled is worth half, a second such rune a quarter, and so on.\n0 = repeated runes contribute nothing.\n1 = no decay (equivalent to Rune Diminishing Returns off).\nMin = 0, Max = 1", new AcceptableValueRange<float>(0f, 1f));
		RuneExtractItemMode = BindServer("Shardstones & Runes", "Rune Extract Mode", RuneExtractMode.ReduceEnchants, "Controls what happens to the source item when a rune is extracted from it.\nKeepItem = the item is returned untouched.\nReduceEnchants = the extracted enchantment is removed from the item (item kept).\nReduceEnchantsAndRarity = the extracted enchantment is removed, the item's rarity is reduced one tier, and remaining effect values are clamped to the new rarity's max.\nDestroyItem = the item is consumed.\nIf the extracted enchantment is the item's only enchantment, the item reverts to a normal item.\nDefault: ReduceEnchants.");
		RuneSetExtractItemMode = BindServer("Shardstones & Runes", "Set Rune Extract Mode", RuneSetExtractMode.StripSet, "Controls what happens to the source item when its set is extracted into a set rune (Rune page, Set Extract).\nStripSet = the item keeps its rarity, enchantments and shard slots but is no longer a set piece, and gets a generated name.\nDestroyItem = the item is consumed; socketed stones that are not permanent are returned.\nDefault: StripSet.");
		AllowGiftOnItemsWithSlots = BindServer("Shardstones & Runes", "Allow Brokkr Gift On Items With Slots", value: true, "When true, Brokkr's Gift can extend an item that already has shard slots, up to the most its rarity allows. When false, it only works on an item with no shard slots at all -- an item with slots is refused even when every slot is still empty.\nDefault: true.");
		LegendaryGiftSlotsAdded = BindServer("Shardstones & Runes", "Legendary Brokkr Gift Slots Added", 1, "How many shard slots a Legendary Brokkr's Gift adds. The item's rarity cap still applies on top of this: if fewer slots are free than this grants, the item gains only what fits and the gift is still consumed.\n" + $"Min = 1, Max = {6}", new AcceptableValueRange<int>(1, 6));
		MythicGiftSlotsAdded = BindServer("Shardstones & Runes", "Mythic Brokkr Gift Slots Added", 2, "How many shard slots a Mythic Brokkr's Gift adds. The item's rarity cap still applies on top of this: if fewer slots are free than this grants, the item gains only what fits and the gift is still consumed.\n" + $"Min = 1, Max = {6}", new AcceptableValueRange<int>(1, 6));
		AncientGiftSlotsAdded = BindServer("Shardstones & Runes", "Ancient Brokkr Gift Slots Added", 3, "How many shard slots an Ancient Brokkr's Gift adds. The item's rarity cap still applies on top of this: if fewer slots are free than this grants, the item gains only what fits and the gift is still consumed.\n" + $"Min = 1, Max = {6}", new AcceptableValueRange<int>(1, 6));
		LegendaryGiftSuccessChance = BindServer("Shardstones & Runes", "Legendary Brokkr Gift Success Chance", 100f, "Percent chance that a Legendary Brokkr's Gift adds its slots. On a failed roll the gift is still consumed and nothing is added.\nMin = 0, Max = 100", new AcceptableValueRange<float>(0f, 100f));
		MythicGiftSuccessChance = BindServer("Shardstones & Runes", "Mythic Brokkr Gift Success Chance", 100f, "Percent chance that a Mythic Brokkr's Gift adds its slots. On a failed roll the gift is still consumed and nothing is added.\nMin = 0, Max = 100", new AcceptableValueRange<float>(0f, 100f));
		AncientGiftSuccessChance = BindServer("Shardstones & Runes", "Ancient Brokkr Gift Success Chance", 100f, "Percent chance that an Ancient Brokkr's Gift adds its slots. On a failed roll the gift is still consumed and nothing is added.\nMin = 0, Max = 100", new AcceptableValueRange<float>(0f, 100f));
		SocketOverlayShortcut = BindClient("Shardstones & Runes", "Socket Overlay Shortcut", new KeyboardShortcut(KeyCode.E), "The keys that open the shard slots of the inventory item under the cursor, written as the key that is pressed, then any keys held with it: 'E', or 'E + LeftControl'. When that key is the one bound to Use, a press another mod has already taken is left to it. A shortcut that is only the Use key never opens the shard slots of an item another mod has turned into a container (a backpack, a quiver), because plain Use opens that container; the shard slot panel itself is separate from the chest panel, so it does not compete with such mods for the key.");
		SocketOverlayGamepadButton = BindClient("Shardstones & Runes", "Socket Overlay Gamepad Button", SocketGamepadButton.ButtonX, "The gamepad button that opens the shard slots of the selected inventory item, pressed with the Socket Overlay Gamepad Modifier. Over an item that has shard slots this takes the press from what the game does with it: X uses an item, A picks it up, Y closes the inventory, and with a trigger held they move, split or drop items. None turns the gamepad gesture off.");
		SocketOverlayGamepadModifier = BindClient("Shardstones & Runes", "Socket Overlay Gamepad Modifier", SocketGamepadModifier.RTrigger, "The gamepad button held with the Socket Overlay Gamepad Button. None means the button alone, with neither trigger held.");
		ShardSlotPanelPlacement = BindClient("Shardstones & Runes", "Shard Slot Panel Placement", global::EpicLoot.ShardStones.ShardSlotPanelPlacement.Automatic, "Automatic puts the shard slot panel in the free spot nearest the bottom-right corner of the inventory panel, clear of the chest panel and of the panels other mods add beside the inventory (such as Equipment and Quick Slots' equipment and quick slots), and moves it if one of them later covers it. Manual puts it at Shard Slot Panel Offset. Dragging the panel by its frame sets the offset and switches this to Manual; set it back to Automatic to undo that.");
		ShardSlotPanelOffset = BindClient("Shardstones & Runes", "Shard Slot Panel Offset", ShardSlotPanelOffsetDefault, "Where the shard slot panel sits when Shard Slot Panel Placement is Manual: the distance from the bottom-right corner of the inventory panel to the panel's own top-left corner, in interface units, x to the right and y downwards (negative). Dragging the panel by its frame sets it. The panel is always kept on screen. Takes effect while the panel is open.");
		EnchantingTableUpgradesActive = BindServer("Enchanting Table", "Upgrades Active", value: true, "Toggles Enchanting Table Upgrade Capabilities. If false, enchanting table features will be unlocked set to Level 1");
		EnchantingTableActivatedTabs = BindServer("Enchanting Table", "Table Features Active", EnchantingTabs.Sacrifice | EnchantingTabs.ConvertMaterials | EnchantingTabs.Enchant | EnchantingTabs.Augment | EnchantingTabs.Disenchant | EnchantingTabs.Upgrade | EnchantingTabs.Rune | EnchantingTabs.Storage, "Toggles Enchanting Table Feature on and off completely.");
		AutoDepositMaterials = BindClient("Enchanting Table", "Auto Deposit Materials", value: false, "Opening an enchanting table with its Storage feature unlocked first moves every enchanting material, blank runestone, shardstone, chisel, bounty token and unidentified item from your inventory into the table's storage.");
		TemperBaseChance = BindServer("Enchanting Table", "Temper Base Chance", 0.5f, "Base chance to temper item when below max value. When effect value is at max, the chance is at the base. If value is above max value, the chance is reduces by the decrement chance. Default value: 0.5");
		TemperDecrement = BindServer("Enchanting Table", "Temper Decrement Amount", 0.15f, "Decrement amount when effect value is above max value. Does not apply if value is below max value. Decrement amount is multiplied by the increment amount the value is above max value. Default value: 0.15");
		TemperFailDowngrades = BindServer("Enchanting Table", "Temper Fail Downgrades Effect", value: false, "When tempering fails, the enchantment being tempered drops by one increment, never below the lowest roll for the item's rarity. No other enchantment on the item is touched. If False, a failed temper only costs the payment. Default value: False");
		TemperDestroysItem = BindServer("Enchanting Table", "Temper Fail Destroys Item", value: false, "When tempering fails, the item may be destroyed (see Temper Destroy Chance). If False, a failed temper never destroys the item. Default value: False");
		TemperChanceToDestroy = BindServer("Enchanting Table", "Temper Destroy Chance", 0.5f, "If Fail Destroys Item is enabled, Destroy Chance rolls if item should be destroyed. Default value: 0.5");
		SpendOnlyStorageMods = BindServer("Enchanting Table", "Spend-Only Storage Mods", "Azumatt.AzuCraftyBoxes", "Comma-separated plugin ids of mods that let the enchanting table use items stored outside your inventory, such as nearby chests. The table still spends those items as materials and runes, and can sacrifice or identify them, but it will not enchant, augment, etch, disenchant, reduce or strip one in place: the change would only reach the mod's copy in memory, and the chest reloading would undo it after the materials were spent. Take the item out of the chest to work on it.\nRemove a mod from the list once it saves these changes through Epic Loot's API (DvergerAutomation does, so it is not listed). Default: Azumatt.AzuCraftyBoxes");
		_adventureModeEnabled = BindServer("Adventure", "Adventure Mode Enabled", value: true, "Set to true to enable all the adventure mode features: secret stash, gambling, treasure maps, and bounties. Set to false to disable. This will not actually remove active treasure maps or bounties from your save.");
		_andvaranautRange = BindServer("Adventure", "Andvaranaut Range", 20, "Sets the range that Andvaranaut will activate to locate a treasure chest.");
		_bountyTrackerRange = BindServer("Adventure", "Bounty Tracker Range", 100, "Sets the range at which Skuld's Thread draws its line to a bounty target or one of its minions. The line thins out with distance, so near the edge of the range only a few sparks show.");
		BossBountyMode = BindServer("Adventure", "Gated Bounty Mode", GatedBountyMode.Unlimited, "Sets whether available bounties are ungated or gated by boss kills.");
		EnableLimitedBountiesInProgress = BindServer("Adventure", "Enable Bounty Limit", value: false, "Toggles limiting bounties. Players unable to purchase if enabled and maximum bounty in-progress count is met");
		MaxInProgressBounties = BindServer("Adventure", "Max Bounties Per Player", 5, "Max amount of in-progress bounties allowed per player.");
		RemovePurchasedGambles = BindServer("Adventure", "Remove Purchased Gambles", value: false, "When true, buying a gamble item from Haldor takes that offer off the Gamble list for the rest of the gamble refresh interval, so each offer can be taken once; the offer comes back next interval.\nWhen false the offer stays on the list and can be bought over and over. Default: false.");
		ShowRarityInRecipeList = BindClient("Interface", "Show Rarity In Recipe List", value: true, "Shows the magic item rarity background behind item icons in the crafting panel's recipe list and detail panel, the same way it is shown in your inventory.");
		ShowEnchantSelectionChance = BindServer("Interface", "Show Enchant Selection Chance", value: false, "When true, the Enchant and Augment panels show the weighted chance that each available effect is selected on a single roll, displayed right after the bullet for each effect.");
		EffectRarityFlareMode = BindClient("Interface", "Effect Rarity Flare", EffectRarityFlare.Animated, "Marks magic effects that are rare to roll, derived from each effect's SelectionWeight relative to the median weight of every loaded effect -- no effect is singled out by name.\nOff = no marker.\nStatic = a coloured star rating after the effect, one to three stars by how rare it is.\nAnimated = as Static, and in the item tooltip and the enchanting table those lines also drift and shimmer.");
		UniqueItemEmbers = BindClient("Interface", "Unique Item Embers", value: true, "If set to true, the inventory cell of a unique item (a named item from legendaries.json that is not a set piece) gets a border, the rune breathes and embers drift up the cell, in the Unique Item Color. If set to false, unique items show the rune marker only.");
		ShowEquippedAndHotbarItemsInSacrificeTab = BindClient("Interface", "ShowEquippedAndHotbarItemsInSacrificeTab", value: false, "If set to false, hides the items that are equipped, on your hotbar or in the quick slots of Equipment and Quick Slots in the Sacrifice items list.");
		ShowStorageCounts = BindClient("Interface", "Show Storage Counts", value: true, "Shows, after each material cost at the enchanting table, how many of it are available from storage outside your inventory, such as a craft-from-containers mod (as a green +N). Hover the material for the full line.");
		RespectItemFavorites = BindClient("Interface", "Respect Item Favorites", value: true, "When Item Favorite Framework is installed, items you favorited there, and anything in a favorited inventory slot, are left out of every list that destroys or consumes the item: Sacrifice, Identify, Disenchant, Set Extract, Rune Extract (unless the extract mode keeps the item) and the runes offered for etching.");
		ShowFavoriteStars = BindClient("Interface", "Show Favorite Stars", value: true, "When Item Favorite Framework is installed, items you favorited there show a star on their icon in the enchanting table and temper lists.");
		UIAudioVolumeAdjustment = BindClient("Interface", "AudioVolumeAdjustment", 1f, "Multiplies the crafting UI sound volume by this percentage [0.0-1.0].\n1 = full UI sounds\n0 = no UI sounds", new AcceptableValueRange<float>(0f, 1f));
		TooltipMaxWidth = BindClient("Interface", "Tooltip Max Width", 400, "Maximum width of the item tooltip box, in pixels. The box narrows to fit shorter text, and longer lines wrap at this width.", new AcceptableValueRange<int>(150, 1200));
		TooltipMaxHeight = BindClient("Interface", "Tooltip Max Height", 850, "Maximum height of the item tooltip box, in pixels. The box shrinks to fit its content, and content taller than this scrolls. Never taller than the screen.", new AcceptableValueRange<int>(350, 4000));
		TraderPanelPositionX = BindClient("Interface", "Trader Panel X Position", -200f, "The horizontal on-screen position (RectTransform anchoredPosition X, anchored to the top-right of the trader window) of the EpicLoot adventure trader panel. Dragging the panel in-game (by its corner handle, or anywhere while holding the Trader Panel Drag Key) updates this automatically. Default: -200. More negative moves it left, toward 0 (and positive) moves it right.");
		TraderPanelPositionY = BindClient("Interface", "Trader Panel Y Position", -155f, "The vertical on-screen position (RectTransform anchoredPosition Y, anchored to the top-right of the trader window) of the EpicLoot adventure trader panel. Dragging the panel in-game (by its corner handle, or anywhere while holding the Trader Panel Drag Key) updates this automatically. Default: -155.");
		TemperPanelPositionX = BindClient("Interface", "Temper Panel X Position", -200f, "The horizontal on-screen position (RectTransform anchoredPosition X, anchored to the top-right of the trader window) of the EpicLoot tempering panel. Dragging the panel in-game (by its corner handle, or anywhere while holding the Trader Panel Drag Key) updates this automatically. Default: -200.");
		TemperPanelPositionY = BindClient("Interface", "Temper Panel Y Position", -155f, "The vertical on-screen position (RectTransform anchoredPosition Y, anchored to the top-right of the trader window) of the EpicLoot tempering panel. Dragging the panel in-game (by its corner handle, or anywhere while holding the Trader Panel Drag Key) updates this automatically. Default: -155.");
		LootBeamLimit = BindClient("Interface", "Loot Beam Limit", 100, "How many dropped magic items and enchanting materials show their glow at once; the ones nearest the camera do. Each glow costs a little every frame, so with hundreds of drops on the ground a lower limit keeps the game smooth. 0 shows none.", new AcceptableValueRange<int>(0, 500));
		TraderPanelDragKey = BindClient("Interface", "Trader Panel Drag Key", KeyCode.LeftAlt, "Hold this key to drag the adventure trader and tempering panels from anywhere on them, their lists and buttons included. Without it the panels stay put, so clicking them never moves them. The arrow handle in each panel's top-right corner drags it without the key. Set to None to move the panels by the handle only.");
		ShowQuickConfigButton = BindClient("Interface", "Show Quick Configure Button", value: true, "Lists Epic Loot in the shared Mod Config button on the main menu and the pause menu, which opens the Quick Configure panel: a paged editor over the settings most worlds change, including a few values from the JSON configs. Turn off to hide the entry; the panel can still be reached by other mods' launchers if they offer it. Applies without a restart.");
		ShowAdvancedQuickConfigPages = BindClient("Interface", "Show Advanced Quick Configure Pages", value: false, "Whether the Quick Configure panel shows every page or only the Balance page (after the welcome page in first-time setup). The Show Advanced Configs and Hide Advanced Configs buttons on the Balance page set this, and the panel remembers it the next time it opens.");
		_magicRarityColor = BindClient("Item Colors", "Magic Rarity Color", "Blue", "The color of Magic rarity items, the lowest magic item tier. (Optional, use an HTML hex color starting with # to have a custom color.)\nAvailable options: Red, Orange, Yellow, Green, Teal, Blue, Indigo, Purple, Pink, Gray");
		_magicMaterialIconColor = BindClient("Item Colors", "Magic Crafting Material Icon Index", 5, "Indicates the color of the icon used for magic crafting materials. A number between 0 and 9.\nAvailable options: 0=Red, 1=Orange, 2=Yellow, 3=Green, 4=Teal, 5=Blue, 6=Indigo, 7=Purple, 8=Pink, 9=Gray");
		_rareRarityColor = BindClient("Item Colors", "Rare Rarity Color", "Yellow", "The color of Rare rarity items, the second magic item tier. (Optional, use an HTML hex color starting with # to have a custom color.)\nAvailable options: Red, Orange, Yellow, Green, Teal, Blue, Indigo, Purple, Pink, Gray");
		_rareMaterialIconColor = BindClient("Item Colors", "Rare Crafting Material Icon Index", 2, "Indicates the color of the icon used for rare crafting materials. A number between 0 and 9.\nAvailable options: 0=Red, 1=Orange, 2=Yellow, 3=Green, 4=Teal, 5=Blue, 6=Indigo, 7=Purple, 8=Pink, 9=Gray");
		_epicRarityColor = BindClient("Item Colors", "Epic Rarity Color", "Purple", "The color of Epic rarity items, the third magic item tier. (Optional, use an HTML hex color starting with # to have a custom color.)\nAvailable options: Red, Orange, Yellow, Green, Teal, Blue, Indigo, Purple, Pink, Gray");
		_epicMaterialIconColor = BindClient("Item Colors", "Epic Crafting Material Icon Index", 7, "Indicates the color of the icon used for epic crafting materials. A number between 0 and 9.\nAvailable options: 0=Red, 1=Orange, 2=Yellow, 3=Green, 4=Teal, 5=Blue, 6=Indigo, 7=Purple, 8=Pink, 9=Gray");
		_legendaryRarityColor = BindClient("Item Colors", "Legendary Rarity Color", "Teal", "The color of Legendary rarity items, the fourth magic item tier. (Optional, use an HTML hex color starting with # to have a custom color.)\nAvailable options: Red, Orange, Yellow, Green, Teal, Blue, Indigo, Purple, Pink, Gray");
		_legendaryMaterialIconColor = BindClient("Item Colors", "Legendary Crafting Material Icon Index", 4, "Indicates the color of the icon used for legendary crafting materials. A number between 0 and 9.\nAvailable options: 0=Red, 1=Orange, 2=Yellow, 3=Green, 4=Teal, 5=Blue, 6=Indigo, 7=Purple, 8=Pink, 9=Gray");
		_mythicRarityColor = BindClient("Item Colors", "Mythic Rarity Color", "Orange", "The color of Mythic rarity items, the fifth magic item tier. (Optional, use an HTML hex color starting with # to have a custom color.)\nAvailable options: Red, Orange, Yellow, Green, Teal, Blue, Indigo, Purple, Pink, Gray");
		_mythicMaterialIconColor = BindClient("Item Colors", "Mythic Crafting Material Icon Index", 1, "Indicates the color of the icon used for mythic crafting materials. A number between 0 and 9.\nAvailable options: 0=Red, 1=Orange, 2=Yellow, 3=Green, 4=Teal, 5=Blue, 6=Indigo, 7=Purple, 8=Pink, 9=Gray");
		_ancientRarityColor = BindClient("Item Colors", "Ancient Rarity Color", "Red", "The color of Ancient rarity items, the highest magic item tier. (Optional, use an HTML hex color starting with # to have a custom color.)\nAvailable options: Red, Orange, Yellow, Green, Teal, Blue, Indigo, Purple, Pink, Gray");
		_ancientMaterialIconColor = BindClient("Item Colors", "Ancient Crafting Material Icon Index", 0, "Indicates the color of the icon used for ancient crafting materials. A number between 0 and 9.\nAvailable options: 0=Red, 1=Orange, 2=Yellow, 3=Green, 4=Teal, 5=Blue, 6=Indigo, 7=Purple, 8=Pink, 9=Gray");
		_setItemColor = BindClient("Item Colors", "Set Item Color", "#26ffff", "The color of set item text and the set item icon. Use a hex color, default is cyan");
		_uniqueItemColor = BindClient("Item Colors", "Unique Item Color", "#ffd75e", "The color of the unique item label, icon and cell effects. Use a hex color, default is gold");
		AbilityKeyCodes[0] = BindClient("Abilities", "Ability Hotkey 1", "g", "Hotkey for Ability Slot 1.");
		AbilityKeyCodes[1] = BindClient("Abilities", "Ability Hotkey 2", "h", "Hotkey for Ability Slot 2.");
		AbilityKeyCodes[2] = BindClient("Abilities", "Ability Hotkey 3", "j", "Hotkey for Ability Slot 3.");
		AbilityGamepadUseAltKey = BindClient("Abilities", "Ability Gamepad Buttons Use Modifier", value: true, "Ability gamepad buttons, and the set hotkey gamepad buttons below, only fire while the game's gamepad modifier is held: LT on the Default and Alternative 2 layouts (where it is also block), LB on Alternative 1. The same modifier the game uses for dodge and camera zoom. These buttons do nothing in build mode. Off makes each button fire on its own, which takes it away from its vanilla action while its ability can be used.");
		(KeyCode, string)[] array = new (KeyCode, string)[3]
		{
			(KeyCode.JoystickButton9, "JoystickButton9 is the right stick click (Start on macOS). With the modifier held, the game uses it only for crouch on the Alternative layouts"),
			(KeyCode.JoystickButton8, "JoystickButton8 is the left stick click. With the modifier held, the game uses it to toggle auto pickup, and for crouch (Default layout) or run (Alternative layouts)"),
			(KeyCode.JoystickButton2, "JoystickButton2 is the X button (Square). With the modifier held, the game uses it only for interact on the Alternative layouts")
		};
		for (int i = 0; i < 3; i++)
		{
			AbilityGamepadButtons[i] = BindClient("Abilities", $"Ability Gamepad Button {i + 1}", array[i].Item1, $"Gamepad button (JoystickButton0-19) for Ability Slot {i + 1}, pressed with the modifier above. " + array[i].Item2 + ", which the ability takes over while the slot holds an activated ability. None unbinds it.");
		}
		AbilityBarAnchor = BindClient("Abilities", "Ability Bar Anchor", TextAnchor.LowerLeft, "The point on the HUD to anchor the ability bar. Changing this also changes the pivot of the ability bar to that corner. For reference: the ability bar size is 208 by 64.");
		AbilityBarPosition = BindClient("Abilities", "Ability Bar Position", new Vector2(150f, 170f), "The position offset from the Ability Bar Anchor at which to place the ability bar.");
		AbilityBarLayoutAlignment = BindClient("Abilities", "Ability Bar Layout Alignment", TextAnchor.LowerLeft, "The Ability Bar is a Horizontal Layout Group. This value indicates how the elements inside are aligned. Choices with 'Center' in them will keep the items centered on the bar, even if there are fewer than the maximum allowed. 'Left' will be left aligned, and similar for 'Right'.");
		AbilityBarIconSpacing = BindClient("Abilities", "Ability Bar Icon Spacing", 8f, "The number of units between the icons on the ability bar.");
		OverwhelmingLaunchKey = BindClient("Abilities", "Overwhelming Launch Hotkey", KeyCode.T, "Key that hurls your weapon while the Overwhelming Launch set bonus is active and a melee weapon is held. While that is true the key does only this: whatever vanilla action shares it (T is the emote wheel) is suppressed. None disables the keyboard binding.");
		OverwhelmingLaunchGamepadButton = BindClient("Abilities", "Overwhelming Launch Gamepad Button", KeyCode.JoystickButton9, "Gamepad button (JoystickButton0-19) for Overwhelming Launch, pressed with the modifier of Ability Gamepad Buttons Use Modifier. JoystickButton9 is the right stick click, the same chord as Ability Slot 1 and the other set hotkeys: no one can wear two sets that need a press. While a launchable weapon is held, the button's vanilla action is suppressed. None unbinds it.");
		SpiritAnimalKey = BindClient("Abilities", "Spirit Animal Hotkey", KeyCode.Y, "Key that binds the tamed creature under the crosshair as your spirit animal while the Spirit Animal set bonus is active. A confirmation is shown first. None disables the keyboard binding.");
		SpiritAnimalGamepadButton = BindClient("Abilities", "Spirit Animal Gamepad Button", KeyCode.JoystickButton9, "Gamepad button (JoystickButton0-19) for binding a spirit animal, pressed with the modifier of Ability Gamepad Buttons Use Modifier. JoystickButton9 is the right stick click, the same chord as Ability Slot 1 and the other set hotkeys: no one can wear two sets that need a press. While a tamed creature that can be bound is under the crosshair, the button's vanilla action is suppressed. None unbinds it.");
		EarthshakerKey = BindClient("Abilities", "Earthshaker Hotkey", KeyCode.T, "Key that dives and slams the ground while the Earthshaker set bonus is active and you are in the air. Shares T with Overwhelming Launch, since no one can wear both full sets. While airborne with the set, the key does only this: whatever vanilla action shares it (T is the emote wheel) is suppressed. None disables the keyboard binding.");
		EarthshakerGamepadButton = BindClient("Abilities", "Earthshaker Gamepad Button", KeyCode.JoystickButton9, "Gamepad button (JoystickButton0-19) for Earthshaker, pressed with the modifier of Ability Gamepad Buttons Use Modifier. JoystickButton9 is the right stick click, the same chord as Ability Slot 1 and the other set hotkeys: no one can wear two sets that need a press. While you are airborne with the set, the button's vanilla action is suppressed. None unbinds it.");
		ShowOwnFalconWings = BindClient("Abilities", "Show Own Falcon Wings", value: true, "Show the dark wings of the Freyja's Falcon set on your own character. Turn off if they block your view; other players still see them.");
		EitrInfusionKey = BindClient("Abilities", "Eitr Infusion Hotkey", KeyCode.T, "Key that pours your eitr into your weapon while the Eitr Infusion set bonus is active. Shares T with Overwhelming Launch and Earthshaker, since no one can wear two of those full sets. While the full set is worn, the key does only this: whatever vanilla action shares it (T is the emote wheel) is suppressed. None disables the keyboard binding.");
		EitrInfusionGamepadButton = BindClient("Abilities", "Eitr Infusion Gamepad Button", KeyCode.JoystickButton9, "Gamepad button (JoystickButton0-19) for Eitr Infusion, pressed with the modifier of Ability Gamepad Buttons Use Modifier. JoystickButton9 is the right stick click, the same chord as Ability Slot 1 and the other set hotkeys: no one can wear two sets that need a press. While the full set is worn, the button's vanilla action is suppressed. None unbinds it.");
		ShieldThrowKey = BindClient("Abilities", "Shield Throw Hotkey", KeyCode.T, "Key that throws your shield while the Shield Throw set bonus is active and a shield is in your hand. Shares T with Overwhelming Launch, Earthshaker and Eitr Infusion, since no one can wear two of those full sets. While that is true the key does only this: whatever vanilla action shares it (T is the emote wheel) is suppressed. None disables the keyboard binding.");
		ShieldThrowGamepadButton = BindClient("Abilities", "Shield Throw Gamepad Button", KeyCode.JoystickButton9, "Gamepad button (JoystickButton0-19) for Shield Throw, pressed with the modifier of Ability Gamepad Buttons Use Modifier. JoystickButton9 is the right stick click, the same chord as Ability Slot 1 and the other set hotkeys: no one can wear two sets that need a press. While the full set is worn with a shield in hand, the button's vanilla action is suppressed. None unbinds it.");
		_loggingEnabled = BindClient("Debug", "Logging Enabled", value: true, "Enable logging");
		_logLevel = BindClient("Debug", "Log Level", LogLevel.Error, "Only log messages of the selected level or higher");
		WelcomeWizardMode = BindClient("Debug", "Welcome Wizard", FirstRunMode.Auto, "Whether the Quick Configure setup wizard opens by itself on the main menu, with a Welcome page (balance preset, drop mix, features, and every other page). Auto opens it once per user: whether you have seen it is shared by every mod manager profile, in ModQuickConfig/FirstRun.cfg next to your Valheim saves. ShowNextLaunch opens it on the next launch and then goes back to Auto. Never stops it opening by itself in this profile. The panel can be reopened any time from the Mod Config button on the main or pause menu.");
		VerifyPenaltyScalingCache = BindClient("Debug", "Verify Penalty Scaling Cache", value: false, "Recomputes the movement-penalty measurement on every read and logs any disagreement with the per-step cached value. Costs a full status-effect speed pass per read -- for diagnosing a suspected stale scaling factor only, do not leave on.");
		EnableHotReloadPatches = BindServer("Debug", "Enable Hot Reloading Patches", value: true, "Controls whether or not patch edits can be live-reloaded. Can cause lag when recompiling patches.");
		AlwaysRefreshCoreConfigs = BindServer("Debug", "Always Refresh Core Configs", value: false, "Overwrites your core configuration with the mod default values on startup. THIS WILL DELETE ANY MODIFICATIONS TO THE CORE CONFIG.");
	}

	private static void RegisterSettingChangedHandlers()
	{
		TraderPanelPositionX.SettingChanged += (object _, EventArgs _) =>
		{
			MerchantPanel.Instance?.ApplyConfiguredPosition();
		};
		TraderPanelPositionY.SettingChanged += (object _, EventArgs _) =>
		{
			MerchantPanel.Instance?.ApplyConfiguredPosition();
		};
		TemperPanelPositionX.SettingChanged += (object _, EventArgs _) =>
		{
			TemperPanel.Instance?.ApplyConfiguredPosition();
		};
		TemperPanelPositionY.SettingChanged += (object _, EventArgs _) =>
		{
			TemperPanel.Instance?.ApplyConfiguredPosition();
		};
		_adventureModeEnabled.SettingChanged += (object _, EventArgs _) =>
		{
			MinimapController.RefreshAdventurePinFilters();
		};
		RemovePurchasedGambles.SettingChanged += (object _, EventArgs _) =>
		{
			if (MerchantPanel.Instance != null && MerchantPanel.Instance.gameObject.activeInHierarchy)
			{
				MerchantPanel.Instance.RefreshAll();
			}
		};
		UIAudioVolumeAdjustment.SettingChanged += (object _, EventArgs _) =>
		{
			EnchantingUIController.RefreshUIAudioLevels();
		};
		EnchantingTableUpgradesActive.SettingChanged += (object _, EventArgs _) =>
		{
			EnchantingTableUI.UpdateUpgradeActivation();
		};
		EnchantingTableActivatedTabs.SettingChanged += (object _, EventArgs _) =>
		{
			EnchantingTableUI.UpdateTabActivation();
		};
		ShowQuickConfigButton.SettingChanged += (object _, EventArgs _) =>
		{
			QuickConfigureTool.ApplyRegistration();
		};
		EliteRunestoneDrops.SettingChanged += (object _, EventArgs _) =>
		{
			EliteRunestoneTables.Refresh();
		};
		EliteRunestoneDropChance.SettingChanged += (object _, EventArgs _) =>
		{
			EliteRunestoneTables.Refresh();
		};
		AllowRuneSocketing.SettingChanged += (object _, EventArgs _) =>
		{
			ShardSocketManager.OnRuneSocketRulesChanged();
		};
		RuneDiminishingReturns.SettingChanged += (object _, EventArgs _) =>
		{
			ShardSocketManager.OnRuneSocketRulesChanged();
		};
		RuneStackDecayFactor.SettingChanged += (object _, EventArgs _) =>
		{
			ShardSocketManager.OnRuneSocketRulesChanged();
		};
		ShardStackingMode.SettingChanged += (object _, EventArgs _) =>
		{
			Shards.ReapplySocketStacking();
		};
		ShardStackDecayFactor.SettingChanged += (object _, EventArgs _) =>
		{
			Shards.ReapplySocketStacking();
		};
		NormalizeSocketOverlayShortcut();
		SocketOverlayShortcut.SettingChanged += (object _, EventArgs _) =>
		{
			NormalizeSocketOverlayShortcut();
		};
		ConfigEntry<string>[] array = new ConfigEntry<string>[6] { _magicRarityColor, _rareRarityColor, _epicRarityColor, _legendaryRarityColor, _mythicRarityColor, _ancientRarityColor };
		for (int num = 0; num < array.Length; num++)
		{
			array[num].SettingChanged += (object _, EventArgs _) =>
			{
				SetRarityColor.RefreshAll();
			};
		}
	}

	private static void NormalizeSocketOverlayShortcut()
	{
		KeyboardShortcut value = SocketOverlayInput.Normalize(SocketOverlayShortcut.Value);
		if (!value.Equals(SocketOverlayShortcut.Value))
		{
			SocketOverlayShortcut.Value = value;
		}
	}

	private static ConfigEntry<T> BindClient<T>(string section, string key, T value, string description, AcceptableValueBase acceptableValues = null)
	{
		return Track(ConfigBinder.BindClientConfigInOrder(section, key, value, description, acceptableValues), section, key);
	}

	private static ConfigEntry<T> BindServer<T>(string section, string key, T value, string description, AcceptableValueBase acceptableValues = null)
	{
		return Track(ConfigBinder.BindServerConfigInOrder(section, key, value, description, acceptableValues), section, key);
	}

	private static void BindBossExtraDrop(string boss, string drop, int amount, out ConfigEntry<BossExtraDropMode> mode, out ConfigEntry<float> range)
	{
		mode = BindServer("Balance", boss + " Drop Mode", BossExtraDropMode.OneExtraPerNearbyPlayer, $"How many {drop} {boss} drops ({amount} normally) when several players take part.\n" + "OneExtraPerNearbyPlayer: one more for each player after the first within '" + boss + " Drop Player Range'.\n" + $"MultiplyByNearbyPlayers: the whole drop once for each of those players ({amount * 4} for four players).\n" + "Default leaves the drop unchanged.");
		range = BindServer("Balance", boss + " Drop Player Range", 100f, "How far from " + boss + " a player may be to count for '" + boss + " Drop Mode'.");
	}

	private static ConfigEntry<T> Track<T>(ConfigEntry<T> entry, string section, string key)
	{
		BoundEntries.Add((entry, section + "::" + key));
		return entry;
	}

	private static void ReadPreviousConfigValues()
	{
		PreviousConfigValues.Clear();
		PreviousRawSections.Clear();
		if (!File.Exists(cfg.ConfigFilePath))
		{
			return;
		}
		string text = string.Empty;
		string item = string.Empty;
		bool flag = false;
		string[] array = File.ReadAllLines(cfg.ConfigFilePath);
		for (int i = 0; i < array.Length; i++)
		{
			string text2 = array[i].Trim();
			if (text2.Length == 0 || text2[0] == '#')
			{
				continue;
			}
			if (text2[0] == '[' && text2[text2.Length - 1] == ']')
			{
				text = text2.Substring(1, text2.Length - 2).Trim();
				item = text;
				Match match = Regex.Match(text, "^\\d+\\s*-\\s*");
				flag = match.Success;
				text = (flag ? text.Substring(match.Length) : text);
				continue;
			}
			int num = text2.IndexOf('=');
			if (num > 0)
			{
				string key = text + "::" + text2.Substring(0, num).Trim();
				if (flag || !PreviousConfigValues.ContainsKey(key))
				{
					PreviousConfigValues[key] = text2.Substring(num + 1).Trim();
				}
				if (!PreviousRawSections.TryGetValue(key, out var value))
				{
					value = new List<string>();
					PreviousRawSections[key] = value;
				}
				if (!value.Contains(item))
				{
					value.Add(item);
				}
			}
		}
	}

	private static void MigrateWelcomeWizard()
	{
		string key = "Debug::Show Welcome Message, automatically set to false once config is viewed.";
		if (PreviousConfigValues.TryGetValue(key, out var value) && bool.TryParse(value, out var result) && !result && !GUIManager.IsHeadless())
		{
			ConfigUIFirstRun.MarkSeen("EpicLoot", 1);
			EpicLoot.Log("The Welcome Wizard had already been closed in this profile; recorded it as seen for every profile.");
		}
		if (!PreviousRawSections.TryGetValue(key, out var value2))
		{
			return;
		}
		foreach (string item in value2)
		{
			ConfigUIFirstRun.TakeLegacyEntry(cfg, item, "Show Welcome Message, automatically set to false once config is viewed.", out var _);
		}
	}

	private static void MigrateSocketOverlayShortcut()
	{
		string key = "Shardstones & Runes::Socket Overlay Shortcut";
		if (!PreviousConfigValues.ContainsKey("Shardstones & Runes::Shard Slot Panel Offset") && PreviousConfigValues.TryGetValue(key, out var value) && value == new KeyboardShortcut(KeyCode.E, KeyCode.LeftControl).Serialize())
		{
			SocketOverlayShortcut.Value = new KeyboardShortcut(KeyCode.E);
			PreviousConfigValues[key] = SocketOverlayShortcut.Value.Serialize();
		}
		KeyCode? keyCode = null;
		KeyCode value3;
		if (TryReadPreviousSocketKey("Socket Overlay Key", out var value2))
		{
			if (value2 != KeyCode.LeftControl)
			{
				keyCode = value2;
			}
		}
		else if (TryReadPreviousSocketKey("Socket Overlay Modifier", out value3) && value3 != KeyCode.LeftAlt)
		{
			keyCode = value3;
		}
		if (keyCode.HasValue && !PreviousConfigValues.ContainsKey("Shardstones & Runes::Socket Overlay Shortcut"))
		{
			SocketOverlayShortcut.Value = ((keyCode.Value == KeyCode.None) ? new KeyboardShortcut(KeyCode.E) : new KeyboardShortcut(KeyCode.E, keyCode.Value));
		}
		string[] array = new string[3] { "Socket Overlay Key", "Always Require Socket Overlay Key", "Socket Overlay Modifier" };
		foreach (string text in array)
		{
			if (!PreviousRawSections.TryGetValue("Shardstones & Runes::" + text, out var value4))
			{
				continue;
			}
			foreach (string item in value4)
			{
				ConfigUIFirstRun.TakeLegacyEntry(cfg, item, text, out var _);
			}
		}
	}

	private static void MigrateShardSlotPanelPlacement()
	{
		if (!PreviousConfigValues.ContainsKey("Shardstones & Runes::Shard Slot Panel Placement") && PreviousConfigValues.TryGetValue("Shardstones & Runes::Shard Slot Panel Offset", out var value))
		{
			Vector2 a;
			try
			{
				a = (Vector2)TomlTypeConverter.ConvertToValue(value, typeof(Vector2));
			}
			catch (Exception)
			{
				return;
			}
			if (Vector2.Distance(a, ShardSlotPanelOffsetDefault) > 0.5f)
			{
				ShardSlotPanelPlacement.Value = global::EpicLoot.ShardStones.ShardSlotPanelPlacement.Manual;
			}
		}
	}

	private static bool TryReadPreviousSocketKey(string key, out KeyCode value)
	{
		value = KeyCode.None;
		if (PreviousConfigValues.TryGetValue("Shardstones & Runes::" + key, out var value2))
		{
			return Enum.TryParse<KeyCode>(value2, ignoreCase: true, out value);
		}
		return false;
	}

	private static void ApplyPreviousConfigValues()
	{
		foreach (var (configEntryBase, key) in BoundEntries)
		{
			if (PreviousConfigValues.TryGetValue(key, out var value) || (RelocatedSettings.TryGetValue(key, out var value2) && PreviousConfigValues.TryGetValue(value2, out value)))
			{
				configEntryBase.SetSerializedValue(value);
			}
		}
		BoundEntries.Clear();
		PreviousConfigValues.Clear();
		PreviousRawSections.Clear();
	}

	public static void InitializeConfig()
	{
		SychronizeConfig("loottables.json", LootRoller.Initialize, LootTablesRPC, LootRoller.GetCFG);
		SychronizeConfig("magiceffects.json", MagicItemEffectDefinitions.Initialize, MagicEffectsRPC, MagicItemEffectDefinitions.GetMagicItemEffectDefinitions);
		SychronizeConfig("shardstones.json", Shards.InitializeShardDefinitions, ShardStonesRPC, Shards.GetCFG);
		SychronizeConfig("shardstoneconversions.json", ShardStoneConversions.Initialize, ShardStoneConversionsRPC, ShardStoneConversions.GetCFG);
		SychronizeConfig("biomedata.json", BiomeDataManager.Initialize, BiomeDataRPC, BiomeDataManager.GetCFG);
		SychronizeConfig("adventuredata.json", AdventureDataManager.Initialize, AdventureDataRPC, AdventureDataManager.GetCFG);
		SychronizeConfig("iteminfo.json", GatedItemTypeHelper.Initialize, ItemConfigRPC, GatedItemTypeHelper.GetCFG);
		SychronizeConfig("enchantcosts.json", EnchantCostsHelper.Initialize, EnchantingCostsRPC, EnchantCostsHelper.GetCFG);
		SychronizeConfig("itemnames.json", MagicItemNames.Initialize, ItemNamesRPC, MagicItemNames.GetCFG);
		SychronizeConfig("legendaries.json", UniqueLegendaryHelper.Initialize, LegendariesRPC, UniqueLegendaryHelper.GetCFG);
		SychronizeConfig("abilities.json", AbilityDefinitions.Initialize, AbilitiesRPC, AbilityDefinitions.GetCFG);
		SychronizeConfig("materialconversions.json", MaterialConversions.Initialize, MaterialConversionRPC, MaterialConversions.GetCFG);
		SychronizeConfig("enchantingupgrades.json", EnchantingTableUpgrades.InitializeConfig, EnchantingUpgradesRPC, EnchantingTableUpgrades.GetCFG);
		SychronizeConfig("itemsorter.json", AutoAddEnchantableItems.InitializeConfig, AutoSorterConfigurationRPC, AutoAddEnchantableItems.GetCFG);
		SetupBaseConfigFileWatch(GetOverhaulDirectoryPath());
		SetupPatchConfigFileWatch(FilePatching.PatchesDirPath);
		ItemManager.OnItemsRegistered += InitializeRecipeOnReady;
	}

	private static void InitializeRecipeOnReady()
	{
		RecipesHelper.Initialize(RecipesHelper.Config);
		ItemManager.OnItemsRegistered -= InitializeRecipeOnReady;
	}

	public static string GetLocalizationDirectoryPath()
	{
		return Directory.CreateDirectory(Path.Combine(Paths.ConfigPath, "EpicLoot", "localizations")).FullName;
	}

	public static string GetOverhaulDirectoryPath()
	{
		return Directory.CreateDirectory(Path.Combine(Paths.ConfigPath, "EpicLoot", "baseconfig")).FullName;
	}

	internal static bool IsBalanceTemplateFile(string fileName)
	{
		return Array.IndexOf(BalanceTemplateFiles, fileName) >= 0;
	}

	public static string GetDefaultEmbeddedFileLocation(string configName)
	{
		if (!configName.EndsWith(".json"))
		{
			configName += ".json";
		}
		string result = "EpicLoot.config." + configName;
		if (IsBalanceTemplateFile(configName))
		{
			result = "EpicLoot.config.overhauls." + BalanceConfigurationType.Value + "." + configName;
		}
		return result;
	}

	public static void CreateBaseConfigurations(string baseCfgLocation, string filename)
	{
		EpicLoot.Log("Base config file " + baseCfgLocation + " being created from embedded default config.");
		string contents = EpicLoot.ReadEmbeddedResourceFile(GetDefaultEmbeddedFileLocation(filename));
		File.WriteAllText(baseCfgLocation, contents);
	}

	public static void SychronizeConfig<T>(string filename, Action<T> setupMethod, CustomRPC targetRPC, Func<T> getConfig) where T : class
	{
		string baseCfgLocation = Path.Combine(GetOverhaulDirectoryPath(), filename);
		try
		{
			FilePatching.LoadPatchedJSON(filename.Split(new char[1] { '.' })[0]);
		}
		catch (Exception ex)
		{
			EpicLoot.LogErrorForce("Could not write the baseconfig file " + filename + ": " + ex.Message);
		}
		LoadLocalConfig();
		EpicLoot.Log("Finished loading and applying patches for baseconfig file " + filename + ".");
		SynchronizationManager.Instance.AddInitialSynchronization(targetRPC, SendInitialConfig);
		ServerConfigSession.Require(filename, LoadLocalConfig);
		BaseConfigReloaders.RemoveAll(((string FileName, Func<bool> ReloadFromDisk) reloader) => reloader.FileName == filename);
		BaseConfigReloaders.Add((filename, ReloadFromDisk));
		ConfigFileReloader.Watch(baseCfgLocation, ReloadFromDisk);
		void LoadLocalConfig()
		{
			try
			{
				setupMethod(ReadBaseConfigFile());
			}
			catch (Exception ex2)
			{
				EpicLoot.LogWarningForce("The existing baseconfig file " + filename + " is invalid! Defaults will be used.\n" + ex2.Message);
				try
				{
					string value = EpicLoot.ReadEmbeddedResourceFile(GetDefaultEmbeddedFileLocation(filename));
					setupMethod(JsonConvert.DeserializeObject<T>(value));
				}
				catch (Exception arg)
				{
					EpicLoot.LogErrorForce($"Failed to load even the embedded default for {filename}: {arg}");
				}
			}
			ConfigFileReloader.MarkApplied(baseCfgLocation);
		}
		T ReadBaseConfigFile()
		{
			return JsonConvert.DeserializeObject<T>(File.ReadAllText(baseCfgLocation)) ?? throw new InvalidDataException("file deserialized to null");
		}
		bool ReloadFromDisk()
		{
			if (!File.Exists(baseCfgLocation))
			{
				return false;
			}
			try
			{
				setupMethod(ReadBaseConfigFile());
			}
			catch (Exception ex3)
			{
				EpicLoot.LogWarningForce("Config file " + baseCfgLocation + " is invalid and config will not be updated." + ex3);
				return false;
			}
			if (ZNet.instance != null && ZNet.instance.IsServer() && ZNet.instance.m_peers.Count > 0)
			{
				List<ZNetPeer> peers = ZNet.instance.m_peers;
				try
				{
					targetRPC.SendPackage(peers, SendConfig(JsonConvert.SerializeObject(getConfig())));
					EpicLoot.LogForce($"Reloaded {filename} from disk and pushed it to {peers.Count} connected peer(s).");
				}
				catch (Exception arg2)
				{
					EpicLoot.LogErrorForce($"Reloaded {filename} from disk but pushing it to peers failed: {arg2}");
				}
			}
			else
			{
				EpicLoot.LogForce("Reloaded " + filename + " from disk.");
			}
			return true;
		}
		ZPackage SendInitialConfig()
		{
			return SendConfig(JsonConvert.SerializeObject(getConfig()));
		}
	}

	public static void StartupProcessModifiedLocalizations()
	{
		string[] files = Directory.GetFiles(LocalizationDir, "*", SearchOption.AllDirectories);
		EpicLoot.Log("Processing localization startup file patches: " + string.Join(",", files));
		string[] array = files;
		foreach (string text in array)
		{
			if (!text.Contains(".json"))
			{
				EpicLoot.Log("File: " + text + " is not a supported format, ignoring.");
				continue;
			}
			FileInfo fileInfo = new FileInfo(text);
			string text2 = text.Trim().Split(new char[1] { Path.DirectorySeparatorChar }).Last()
				.Split(new char[1] { '.' })
				.First()
				.Trim();
			if (!LocalizationLanguages.Contains(text2))
			{
				EpicLoot.LogWarning(text2 + " is not a supported language [" + string.Join(", ", LocalizationLanguages.ToArray()) + "]");
				continue;
			}
			try
			{
				Dictionary<string, string> dictionary = JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(text));
				if (dictionary == null)
				{
					EpicLoot.LogErrorForce("Localization override " + fileInfo.Name + " is empty or not a JSON object; skipping it.");
				}
				else
				{
					CheckAndUpdateLocalization(dictionary, text2);
					if (text2 == "Chinese") CheckAndUpdateLocalization(dictionary, "Chinese_Trad");
				}
			}
			catch (Exception ex)
			{
				EpicLoot.LogErrorForce("Could not parse localization override " + fileInfo.Name + ": " + ex.Message + ". Skipping it.");
			}
		}
	}

	internal static List<string> ReloadBaseConfigsFromDisk(ICollection<string> fileNames)
	{
		List<string> list = new List<string>();
		if (!ConfigFileReloader.OwnsConfigOnDisk())
		{
			EpicLoot.Log("Not reloading " + ((fileNames == null) ? "the baseconfig files" : string.Join(", ", fileNames)) + ": this client is connected to a server whose configs are in effect. They are read after disconnecting.");
			return list;
		}
		string overhaulDirectoryPath = GetOverhaulDirectoryPath();
		foreach (var (text, func) in BaseConfigReloaders)
		{
			if (fileNames == null || fileNames.Contains(text))
			{
				if (!func())
				{
					list.Add(text);
				}
				ConfigFileReloader.MarkApplied(Path.Combine(overhaulDirectoryPath, text));
			}
		}
		return list;
	}

	internal static void RunPatchHotReload()
	{
		List<string> list = FilePatching.ReloadAndApplyAllPatches();
		if (list.Count == 0)
		{
			EpicLoot.LogForce("Patch files changed, but no config file needed rebuilding. Check the log above for a patch file that failed to parse.");
			return;
		}
		if (!ConfigFileReloader.OwnsConfigOnDisk())
		{
			AutoAddEnchantableItems.RunOnNextWorldLoad();
			EpicLoot.LogForce("Patch files changed; rebuilt " + string.Join(", ", list) + ". This client is connected to a server whose configs are in effect, so the change applies after disconnecting.");
			return;
		}
		EpicLoot.LogForce("Patch files changed; rebuilt and reloaded " + string.Join(", ", list) + ".");
		HashSet<string> hashSet = new HashSet<string>(list.Select((string target) => target + ".json"));
		ReloadBaseConfigsFromDisk(hashSet);
		if (hashSet.Contains("loottables.json"))
		{
			CreatureSorterRunner.RunIfWorldLoaded("patch reload");
		}
		if (AutoAddEquipment.Value || AutoRemoveEquipmentNotFound.Value)
		{
			if (ZNetScene.instance == null)
			{
				AutoAddEnchantableItems.RunOnNextWorldLoad();
				EpicLoot.LogForce("Patches were rebuilt, but the equipment auto-add pass needs a loaded world and was skipped; it runs again when you load one.");
			}
			else
			{
				AutoAddEnchantableItems.CheckAndAddAllEnchantableItems(deregister: false, force: true);
			}
		}
	}

	private static void IngestPatchFilesFromDisk(object s, FileSystemEventArgs e)
	{
		if (EnableHotReloadPatches.Value && !Directory.Exists(e.FullPath) && e.FullPath.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
		{
			EpicLoot.Log("Processing patch file update: " + e.FullPath);
			PatchReloadDebouncer.Schedule();
		}
	}

	internal static void DisposeWatchers()
	{
		_baseConfigWatcher?.Dispose();
		_baseConfigWatcher = null;
		_patchWatcher?.Dispose();
		_patchWatcher = null;
	}

	public static void SetupBaseConfigFileWatch(string path)
	{
		if (_baseConfigWatcher != null)
		{
			_baseConfigWatcher.EnableRaisingEvents = false;
			_baseConfigWatcher.Dispose();
			_baseConfigWatcher = null;
		}
		FileSystemWatcher fileSystemWatcher = new FileSystemWatcher(path, "*.json");
		fileSystemWatcher.Created += OnBaseConfigFileEvent;
		fileSystemWatcher.Changed += OnBaseConfigFileEvent;
		fileSystemWatcher.Renamed += OnBaseConfigFileEvent;
		fileSystemWatcher.Deleted += OnBaseConfigFileEvent;
		fileSystemWatcher.NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size;
		fileSystemWatcher.IncludeSubdirectories = false;
		fileSystemWatcher.EnableRaisingEvents = true;
		_baseConfigWatcher = fileSystemWatcher;
	}

	private static void OnBaseConfigFileEvent(object sender, FileSystemEventArgs e)
	{
		ConfigFileReloader.CheckSoon();
	}

	public static void SetupPatchConfigFileWatch(string path)
	{
		if (_patchWatcher != null)
		{
			_patchWatcher.EnableRaisingEvents = false;
			_patchWatcher.Dispose();
			_patchWatcher = null;
		}
		FileSystemWatcher fileSystemWatcher = new FileSystemWatcher(path);
		fileSystemWatcher.Created += IngestPatchFilesFromDisk;
		fileSystemWatcher.Changed += IngestPatchFilesFromDisk;
		fileSystemWatcher.Renamed += IngestPatchFilesFromDisk;
		fileSystemWatcher.Deleted += IngestPatchFilesFromDisk;
		fileSystemWatcher.NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite;
		fileSystemWatcher.IncludeSubdirectories = true;
		fileSystemWatcher.SynchronizingObject = ThreadingHelper.SynchronizingObject;
		fileSystemWatcher.EnableRaisingEvents = true;
		_patchWatcher = fileSystemWatcher;
	}

	internal static void CheckAndUpdateLocalization(Dictionary<string, string> localizationUpdates, string language)
	{
		EpicLoot.Log($"Applying {localizationUpdates.Count} {language} localization override(s).");
		foreach (KeyValuePair<string, string> localizationUpdate in localizationUpdates)
		{
			Jotunn.Managers.LocalizationManager.Instance.GetLocalization().ClearToken(in language, localizationUpdate.Key);
			Jotunn.Managers.LocalizationManager.Instance.GetLocalization().AddTranslation(in language, localizationUpdate.Key, localizationUpdate.Value);
		}
	}

	private static IEnumerator OnClientRecieveLootConfigs(long sender, ZPackage package)
	{
		return ApplyClientConfig<LootConfig>(sender, "loottables.json", package, LootRoller.Initialize);
	}

	private static IEnumerator OnClientRecieveMagicConfigs(long sender, ZPackage package)
	{
		return ApplyClientConfig<MagicItemEffectsList>(sender, "magiceffects.json", package, MagicItemEffectDefinitions.Initialize);
	}

	private static IEnumerator OnClientRecieveItemInfoConfigs(long sender, ZPackage package)
	{
		return ApplyClientConfig<ItemInfoConfig>(sender, "iteminfo.json", package, GatedItemTypeHelper.Initialize);
	}

	private static IEnumerator OnClientRecieveEnchantingCostsConfigs(long sender, ZPackage package)
	{
		return ApplyClientConfig<EnchantingCostsConfig>(sender, "enchantcosts.json", package, EnchantCostsHelper.Initialize);
	}

	private static IEnumerator OnClientRecieveItemNameConfigs(long sender, ZPackage package)
	{
		return ApplyClientConfig<ItemNameConfig>(sender, "itemnames.json", package, MagicItemNames.Initialize);
	}

	private static IEnumerator OnClientRecieveBiomeDataConfigs(long sender, ZPackage package)
	{
		return ApplyClientConfig<BiomeDataConfig>(sender, "biomedata.json", package, BiomeDataManager.Initialize);
	}

	private static IEnumerator OnClientRecieveAdventureDataConfigs(long sender, ZPackage package)
	{
		return ApplyClientConfig<AdventureDataConfig>(sender, "adventuredata.json", package, AdventureDataManager.Initialize);
	}

	private static IEnumerator OnClientRecieveLegendaryItemConfigs(long sender, ZPackage package)
	{
		return ApplyClientConfig<LegendaryItemConfig>(sender, "legendaries.json", package, UniqueLegendaryHelper.Initialize);
	}

	private static IEnumerator OnClientRecieveAbilityConfigs(long sender, ZPackage package)
	{
		return ApplyClientConfig<AbilityConfig>(sender, "abilities.json", package, AbilityDefinitions.Initialize);
	}

	private static IEnumerator OnClientRecieveMaterialConversionConfigs(long sender, ZPackage package)
	{
		return ApplyClientConfig<MaterialConversionsConfig>(sender, "materialconversions.json", package, MaterialConversions.Initialize);
	}

	private static IEnumerator OnClientRecieveEnchantingUpgradesConfigs(long sender, ZPackage package)
	{
		return ApplyClientConfig<EnchantingUpgradesConfig>(sender, "enchantingupgrades.json", package, EnchantingTableUpgrades.InitializeConfig);
	}

	private static IEnumerator OnClientRecieveAutoSorterConfigs(long sender, ZPackage package)
	{
		return ApplyClientConfig<AutoAddEnchantableItems.AutoSorterConfiguration>(sender, "itemsorter.json", package, AutoAddEnchantableItems.InitializeConfig);
	}

	private static IEnumerator OnClientRecieveShardStonesConfigs(long sender, ZPackage package)
	{
		return ApplyClientConfig<ShardStonesConfig>(sender, "shardstones.json", package, Shards.InitializeShardDefinitions);
	}

	private static IEnumerator OnClientRecieveShardStoneConversionsConfigs(long sender, ZPackage package)
	{
		return ApplyClientConfig<MaterialConversionsConfig>(sender, "shardstoneconversions.json", package, ShardStoneConversions.Initialize);
	}

	private static IEnumerator ApplyClientConfig<T>(long sender, string name, ZPackage package, Action<T> initialize) where T : class
	{
		if (ServerConfigSession.Apply(sender, name, () =>
		{
			T value = JsonConvert.DeserializeObject<T>(package.ReadString()) ?? throw new InvalidDataException("Empty server configuration.");
			initialize(value);
		}))
		{
			EpicLoot.LogForce("Applied server-pushed " + name + ".");
			try
			{
				ServerConfigApplied?.Invoke(name);
			}
			catch (Exception arg)
			{
				EpicLoot.LogErrorForce($"A handler of the server-pushed {name} failed: {arg}");
			}
		}
		yield break;
	}

	public static ZPackage SendConfig(string zpackage_content)
	{
		ZPackage zPackage = new ZPackage();
		zPackage.Write(zpackage_content);
		return zPackage;
	}

	public static IEnumerator OnServerRecieveConfigs(long sender, ZPackage package)
	{
		EpicLoot.Log("Server received config from client, rejecting due to being the server.");
		yield return null;
	}
}
