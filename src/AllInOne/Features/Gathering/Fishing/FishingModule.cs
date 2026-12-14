using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using ServerSync;
using AllInOne.Angling.Framework;

namespace AllInOne.Angling;

public static class FishingModule
{
	public enum Toggle
	{
		[AllInOne.LocalizedDescription("extensions.enum.Toggle.On")]
		On = 1,
		[AllInOne.LocalizedDescription("extensions.enum.Toggle.Off")]
		Off = 0
	}

	public enum BarAnchor
	{
		[AllInOne.LocalizedDescription("extensions.enum.BarAnchor.Left")]
		Left,
		[AllInOne.LocalizedDescription("extensions.enum.BarAnchor.Right")]
		Right
	}

	public enum TutorialMode
	{
		[AllInOne.LocalizedDescription("extensions.enum.TutorialMode.Always")]
		Always,
		[AllInOne.LocalizedDescription("extensions.enum.TutorialMode.Beginner")]
		Beginner,
		[AllInOne.LocalizedDescription("extensions.enum.TutorialMode.Never")]
		Never
	}

	public enum DifficultyPreset
	{
		[AllInOne.LocalizedDescription("extensions.enum.DifficultyPreset.Relaxed")]
		Relaxed,
		[AllInOne.LocalizedDescription("extensions.enum.DifficultyPreset.Casual")]
		Casual,
		[AllInOne.LocalizedDescription("extensions.enum.DifficultyPreset.Normal")]
		Normal,
		[AllInOne.LocalizedDescription("extensions.enum.DifficultyPreset.Challenging")]
		Challenging,
		[AllInOne.LocalizedDescription("extensions.enum.DifficultyPreset.Brutal")]
		Brutal
	}

	public static readonly ManualLogSource Log;

	private static readonly Harmony harmony = new Harmony(AllInOnePlugin.PluginGuid + ".AnglingUI");

	private static readonly Dictionary<Heightmap.Biome, string> DefaultBiomeLoot;

	public static ConfigEntry<Toggle> minigameEnabled;

	public static ConfigEntry<DifficultyPreset> difficulty;

	public static ConfigEntry<float> biteProximityBonus;

	public static ConfigEntry<Toggle> autoHook;

	public static ConfigEntry<int> barHeightBase;

	public static ConfigEntry<int> barHeightPerLevel;

	public static ConfigEntry<float> startingProgress;

	public static ConfigEntry<float> firstCatchProgress;

	public static ConfigEntry<float> fillRate;

	public static ConfigEntry<float> drainRate;

	public static ConfigEntry<float> barGravity;

	public static ConfigEntry<float> inBarGravityScale;

	public static ConfigEntry<float> difficultyScale;

	public static ConfigEntry<float> escapeDifficultyBonus;

	public static ConfigEntry<float> reelInFrom;

	public static ConfigEntry<float> minLineLength;

	public static ConfigEntry<Toggle> lineBreaks;

	public static ConfigEntry<float> biteRangeBonus;

	public static ConfigEntry<Toggle> beginnerAssist;

	public static ConfigEntry<float> beginnerSkillLevel;

	public static ConfigEntry<float> beginnerDifficultyScale;

	public static ConfigEntry<float> beginnerDrainScale;

	public static ConfigEntry<float> beginnerBarBonus;

	public static ConfigEntry<string> fishOverrides;

	public static ConfigEntry<Toggle> flexibleBait;

	public static ConfigEntry<Toggle> baitTackle;

	public static ConfigEntry<Toggle> lunkers;

	public static ConfigEntry<float> lunkerChance;

	public static ConfigEntry<float> lunkerSkillBonus;

	public static ConfigEntry<float> lunkerTierBonus;

	public static ConfigEntry<float> lunkerDifficultyBonus;

	public static ConfigEntry<float> lunkerWanderScale;

	public static ConfigEntry<float> lunkerSkillScale;

	public static ConfigEntry<int> lunkerQualityBonus;

	public static ConfigEntry<Toggle> lunkerTreasure;

	public static ConfigEntry<int> lunkerTreasureRolls;

	public static ConfigEntry<Toggle> depthRewards;

	public static ConfigEntry<float> shallowDepth;

	public static ConfigEntry<float> fullDepth;

	public static ConfigEntry<float> depthTreasureBonus;

	public static ConfigEntry<float> depthSizeBonus;

	public static ConfigEntry<float> depthSkillBonus;

	public static ConfigEntry<float> depthLunkerBonus;

	public static ConfigEntry<Toggle> freshCatch;

	public static ConfigEntry<Toggle> freshCatchNeedsPerfect;

	public static ConfigEntry<float> freshCatchDuration;

	public static ConfigEntry<float> freshCatchCarryWeight;

	public static ConfigEntry<float> freshCatchStaminaRegen;

	public static ConfigEntry<float> freshCatchEitrRegen;

	public static ConfigEntry<Toggle> sizeFromSkill;

	public static ConfigEntry<Toggle> qualityFromSize;

	public static ConfigEntry<int> qualityLossSteps;

	public static ConfigEntry<Toggle> perfectUpgradesQuality;

	public static ConfigEntry<float> skillGainScale;

	public static ConfigEntry<float> skillGainOnLoss;

	public static ConfigEntry<float> skillFillBonus;

	public static ConfigEntry<Toggle> treasureEnabled;

	public static ConfigEntry<float> treasureChance;

	public static ConfigEntry<float> treasureSkillBonus;

	public static ConfigEntry<float> treasureTierBonus;

	public static ConfigEntry<float> treasureFillRate;

	public static ConfigEntry<float> treasureDrainRate;

	public static ConfigEntry<int> treasureRollsMin;

	public static ConfigEntry<int> treasureRollsMax;

	public static ConfigEntry<string> treasureLoot;

	public static ConfigEntry<Toggle> treasureGuard;

	public static ConfigEntry<string> treasureBlocklist;

	public static ConfigEntry<Toggle> treasureKnownOnly;

	public static ConfigEntry<Toggle> treasureBiomeLoot;

	public static ConfigEntry<Toggle> treasureBiomeAddsToBase;

	public static readonly Dictionary<Heightmap.Biome, ConfigEntry<string>> treasureBiomeTables;

	public static ConfigEntry<float> staminaScale;

	public static ConfigEntry<float> reelStaminaScale;

	public static ConfigEntry<Toggle> fishFinder;

	public static ConfigEntry<Toggle> soundEnabled;

	public static ConfigEntry<float> soundVolume;

	public static ConfigEntry<string> reelClipNames;

	public static ConfigEntry<float> shakeStrength;

	public static ConfigEntry<float> uiScale;

	public static ConfigEntry<float> fishIconScale;

	public static ConfigEntry<TutorialMode> tutorial;

	public static ConfigEntry<BarAnchor> uiAnchor;

	public static ConfigEntry<float> uiOffsetX;

	public static ConfigEntry<float> uiOffsetY;

	internal static void ResetSession() => FishingSession.Reset();

	internal static void Shutdown()
	{
		ResetSession();
		if (!Settings.Dedicated) UIRoot.Shutdown();
	}

	internal static void Initialize()
	{
		minigameEnabled = config("2 - Minigame", "Enabled", Toggle.On, string.Empty);
		difficulty = config("2 - Minigame", "Difficulty", DifficultyPreset.Normal, string.Empty);
		biteProximityBonus = config("2 - Minigame", "Bite Proximity Bonus", 0.2f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 1f)));
		autoHook = config("2 - Minigame", "Auto Hook", Toggle.On, string.Empty);
		barHeightBase = config("2 - Minigame", "Bar Height", 96, new ConfigDescription(string.Empty, new AcceptableValueRange<int>(32, 400)));
		barHeightPerLevel = config("2 - Minigame", "Bar Height Per Level", 8, new ConfigDescription(string.Empty, new AcceptableValueRange<int>(0, 40)));
		startingProgress = config("2 - Minigame", "Starting Progress", 0.3f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 0.9f)));
		firstCatchProgress = config("2 - Minigame", "First Catch Progress", 0.1f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 0.9f)));
		fillRate = config("2 - Minigame", "Fill Rate", 0.002f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0.0002f, 0.02f)));
		drainRate = config("2 - Minigame", "Drain Rate", 0.003f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0.0002f, 0.02f)));
		barGravity = config("2 - Minigame", "Bar Gravity", 0.25f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0.05f, 1f)));
		skillFillBonus = config("2 - Minigame", "Skill Fill Bonus", 2f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(1f, 5f)));
		inBarGravityScale = config("2 - Minigame", "In Bar Gravity Scale", 0.6f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0.1f, 1f)));
		difficultyScale = config("2 - Minigame", "Difficulty Scale", 1f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0.1f, 3f)));
		escapeDifficultyBonus = config("2 - Minigame", "Escape Difficulty Bonus", 15f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 60f)));
		reelInFrom = config("2 - Minigame", "Reel In From", 0.75f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 1f)));
		minLineLength = config("2 - Minigame", "Minimum Line Length", 4f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0.5f, 25f)));
		biteRangeBonus = config("2 - Minigame", "Bite Range Bonus", 4f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 20f)));
		lineBreaks = config("2 - Minigame", "Line Breaks", Toggle.On, string.Empty);
		beginnerAssist = config("2 - Minigame", "Beginner Assist", Toggle.On, string.Empty);
		beginnerSkillLevel = config("2 - Minigame", "Beginner Skill Level", 10f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 100f)));
		beginnerDifficultyScale = config("2 - Minigame", "Beginner Difficulty Scale", 1f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0.1f, 1f)));
		beginnerDrainScale = config("2 - Minigame", "Beginner Drain Scale", 0.67f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 1f)));
		beginnerBarBonus = config("2 - Minigame", "Beginner Bar Bonus", 40f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 200f)));
		fishOverrides = config("3 - Fish", "Overrides", "", string.Empty);
		fishOverrides.SettingChanged += delegate
		{
			FishTuning.ParseOverrides(fishOverrides.Value);
		};
		FishTuning.ParseOverrides(fishOverrides.Value);
		flexibleBait = config("3 - Fish / Bait", "Flexible Bait", Toggle.On, string.Empty);
		baitTackle = config("3 - Fish / Bait", "Bait Benefits", Toggle.On, string.Empty);
		sizeFromSkill = config("4 - Rewards", "Size From Skill", Toggle.On, string.Empty);
		qualityFromSize = config("4 - Rewards", "Misses Lower Quality", Toggle.On, string.Empty);
		qualityLossSteps = config("4 - Rewards", "Quality Loss Steps", 4, new ConfigDescription(string.Empty, new AcceptableValueRange<int>(1, 40)));
		perfectUpgradesQuality = config("4 - Rewards", "Perfect Upgrades Quality", Toggle.On, string.Empty);
		skillGainScale = config("4 - Rewards", "Skill Gain Scale", 1f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0.01f, 4f)));
		skillGainOnLoss = config("4 - Rewards", "Skill Gain On Loss", 0.5f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 1f)));
		lunkers = config("4 - Rewards / Lunkers", "Enabled", Toggle.On, string.Empty);
		lunkerChance = config("4 - Rewards / Lunkers", "Chance", 0.03f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 1f)));
		lunkerSkillBonus = config("4 - Rewards / Lunkers", "Skill Bonus", 0.05f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 1f)));
		lunkerTierBonus = config("4 - Rewards / Lunkers", "Tier Bonus", 0.04f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 1f)));
		lunkerDifficultyBonus = config("4 - Rewards / Lunkers", "Difficulty Bonus", 15f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 40f)));
		lunkerWanderScale = config("4 - Rewards / Lunkers", "Wander Scale", 1f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(1f, 5f)));
		lunkerSkillScale = config("4 - Rewards / Lunkers", "Skill Scale", 5f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(1f, 20f)));
		lunkerQualityBonus = config("4 - Rewards / Lunkers", "Quality Bonus", 1, new ConfigDescription(string.Empty, new AcceptableValueRange<int>(0, 4)));
		lunkerTreasure = config("4 - Rewards / Lunkers", "Guaranteed Treasure", Toggle.On, string.Empty);
		lunkerTreasureRolls = config("4 - Rewards / Lunkers", "Treasure Rolls", 1, new ConfigDescription(string.Empty, new AcceptableValueRange<int>(0, 10)));
		depthRewards = config("4 - Rewards / Depth", "Enabled", Toggle.On, string.Empty);
		shallowDepth = config("4 - Rewards / Depth", "Shallow Depth", 5f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 50f)));
		fullDepth = config("4 - Rewards / Depth", "Full Depth", 15f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(2f, 100f)));
		depthTreasureBonus = config("4 - Rewards / Depth", "Treasure Bonus", 0.08f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 1f)));
		depthSizeBonus = config("4 - Rewards / Depth", "Size Bonus", 0.25f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 1f)));
		depthSkillBonus = config("4 - Rewards / Depth", "Skill Bonus", 0.25f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 2f)));
		depthLunkerBonus = config("4 - Rewards / Depth", "Lunker Bonus", 0.02f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 1f)));
		freshCatch = config("4 - Rewards / Fresh Catch", "Enabled", Toggle.On, string.Empty);
		freshCatchNeedsPerfect = config("4 - Rewards / Fresh Catch", "Requires Perfect", Toggle.On, string.Empty);
		freshCatchDuration = config("4 - Rewards / Fresh Catch", "Duration", 300f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(10f, 3600f)));
		freshCatchCarryWeight = config("4 - Rewards / Fresh Catch", "Carry Weight", 50f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 300f)));
		freshCatchStaminaRegen = config("4 - Rewards / Fresh Catch", "Stamina Regen", 1.1f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(1f, 2f)));
		freshCatchEitrRegen = config("4 - Rewards / Fresh Catch", "Eitr Regen", 1f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(1f, 2f)));
		treasureEnabled = config("5 - Treasure", "Enabled", Toggle.On, string.Empty);
		treasureChance = config("5 - Treasure", "Chance", 0.15f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 1f)));
		treasureSkillBonus = config("5 - Treasure", "Skill Bonus", 0.15f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 1f)));
		treasureTierBonus = config("5 - Treasure", "Tier Bonus", 0.1f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 1f)));
		treasureFillRate = config("5 - Treasure", "Fill Rate", 0.0135f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0.001f, 0.1f)));
		treasureDrainRate = config("5 - Treasure", "Drain Rate", 0.01f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 0.1f)));
		treasureRollsMin = config("5 - Treasure", "Rolls Min", 1, new ConfigDescription(string.Empty, new AcceptableValueRange<int>(1, 10)));
		treasureRollsMax = config("5 - Treasure", "Rolls Max", 2, new ConfigDescription(string.Empty, new AcceptableValueRange<int>(1, 10)));
		treasureLoot = config("5 - Treasure", "Loot", "Coins:20:60:30, FishingBait:5:15:25, Amber:1:3:20, AmberPearl:1:2:8, Ruby:1:1:4", string.Empty);
		treasureGuard = config("5 - Treasure", "Block Progression Items", Toggle.On, string.Empty);
		treasureBlocklist = config("5 - Treasure", "Blocklist", "", string.Empty);
		treasureKnownOnly = config("5 - Treasure", "Known Items Only", Toggle.On, string.Empty);
		treasureLoot.SettingChanged += delegate
		{
			Treasure.Invalidate();
		};
		treasureGuard.SettingChanged += delegate
		{
			Treasure.Invalidate();
		};
		treasureBlocklist.SettingChanged += delegate
		{
			Treasure.Invalidate();
		};
		treasureBiomeLoot = config("5 - Treasure / Biome", "Biome Tables", Toggle.On, string.Empty);
		treasureBiomeAddsToBase = config("5 - Treasure / Biome", "Adds To Base", Toggle.On, string.Empty);
		foreach (KeyValuePair<Heightmap.Biome, string> item in DefaultBiomeLoot)
		{
			ConfigEntry<string> configEntry = config("5 - Treasure / Biome", item.Key.ToString(), item.Value, string.Empty);
			configEntry.SettingChanged += delegate
			{
				Treasure.Invalidate();
			};
			treasureBiomeTables[item.Key] = configEntry;
		}
		staminaScale = config("6 - Stamina", "Hooked Drain Scale", 1f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 5f)));
		reelStaminaScale = config("6 - Stamina", "Reel Drain Scale", 1f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 5f)));
		fishFinder = config("7 - Interface", "Fish Finder", Toggle.On, string.Empty, synchronizedSetting: false);
		reelClipNames = config("7 - Interface", "Reel Clip", "", string.Empty, synchronizedSetting: false);
		tutorial = config("7 - Interface", "Tutorial", TutorialMode.Beginner, string.Empty, synchronizedSetting: false);
		soundEnabled = config("7 - Interface", "Sound", Toggle.On, string.Empty, synchronizedSetting: false);
		soundVolume = config("7 - Interface", "Sound Volume", 0.7f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 1f)), synchronizedSetting: false);
		shakeStrength = config("7 - Interface", "Shake Strength", 3f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 12f)), synchronizedSetting: false);
		uiScale = config("7 - Interface", "Scale", 0.85f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0.4f, 2f)), synchronizedSetting: false);
		fishIconScale = config("7 - Interface", "Fish Icon Scale", 1.25f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0.5f, 3f)), synchronizedSetting: false);
		uiAnchor = config("7 - Interface", "Anchor", BarAnchor.Right, string.Empty, synchronizedSetting: false);
		uiOffsetX = config("7 - Interface", "Offset X", 0f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(-800f, 800f)), synchronizedSetting: false);
		uiOffsetY = config("7 - Interface", "Offset Y", 0f, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(-500f, 500f)), synchronizedSetting: false);
		if (!AllInOne.Settings.Dedicated) UIRoot.Init(Log, harmony);
	}

	internal static ConfigEntry<T> config<T>(string group, string name, T value, ConfigDescription description, bool synchronizedSetting = true)
	{
		return AllInOne.ExtensionSettings.Bind("Hooked", group, name, value, description.AcceptableValues, !synchronizedSetting);
	}

	internal static ConfigEntry<T> config<T>(string group, string name, T value, string description, bool synchronizedSetting = true)
	{
		return config(group, name, value, new ConfigDescription(string.Empty, null), synchronizedSetting);
	}

	static FishingModule()
	{
		Log = BepInEx.Logging.Logger.CreateLogSource("Hooked");
		DefaultBiomeLoot = new Dictionary<Heightmap.Biome, string>
		{
			[Heightmap.Biome.Meadows] = "Feathers:2:8:20, Dandelion:1:3:15, Resin:5:15:20, Mushroom:1:3:15, Raspberry:5:10:10",
			[Heightmap.Biome.BlackForest] = "GreydwarfEye:3:8:25, Resin:8:20:20, Thistle:2:5:20, BoneFragments:3:8:15, Ruby:1:1:5, FishingBaitForest:5:15:15",
			[Heightmap.Biome.Swamp] = "Guck:2:6:20, Ooze:2:5:20, Bloodbag:2:6:20, WitheredBone:1:2:10, Root:1:3:10, Chain:1:1:5, FishingBaitSwamp:5:15:15",
			[Heightmap.Biome.Mountain] = "Obsidian:3:8:20, FreezeGland:2:5:20, WolfFang:1:4:15, Crystal:1:3:15, SilverNecklace:1:1:4, OnionSeeds:1:3:10, FishingBaitCave:5:15:15",
			[Heightmap.Biome.Plains] = "Needle:3:8:20, Barley:2:6:20, Flax:2:6:20, Cloudberry:3:8:15, LinenThread:1:3:10, FishingBaitPlains:5:15:15",
			[Heightmap.Biome.Mistlands] = "Sap:1:3:20, YggdrasilWood:2:6:20, RoyalJelly:1:3:15, Softtissue:2:5:15, Carapace:1:3:10, Eitr:1:2:5, FishingBaitMistlands:5:15:15",
			[Heightmap.Biome.AshLands] = "CharredBone:2:6:20, Blackwood:3:8:20, MorgenHeart:1:1:4, FishingBaitAshlands:5:15:15",
			[Heightmap.Biome.DeepNorth] = "FreezeGland:2:5:20, Crystal:1:3:15, FishingBaitDeepNorth:5:15:15",
			[Heightmap.Biome.Ocean] = "Chitin:2:6:20, SerpentScale:1:3:15, SerpentMeat:1:2:10, Coins:30:80:20, FishingBaitOcean:5:15:15"
		};
		minigameEnabled = null;
		difficulty = null;
		biteProximityBonus = null;
		autoHook = null;
		barHeightBase = null;
		barHeightPerLevel = null;
		startingProgress = null;
		firstCatchProgress = null;
		fillRate = null;
		drainRate = null;
		barGravity = null;
		inBarGravityScale = null;
		difficultyScale = null;
		escapeDifficultyBonus = null;
		reelInFrom = null;
		minLineLength = null;
		lineBreaks = null;
		biteRangeBonus = null;
		beginnerAssist = null;
		beginnerSkillLevel = null;
		beginnerDifficultyScale = null;
		beginnerDrainScale = null;
		beginnerBarBonus = null;
		fishOverrides = null;
		flexibleBait = null;
		baitTackle = null;
		lunkers = null;
		lunkerChance = null;
		lunkerSkillBonus = null;
		lunkerTierBonus = null;
		lunkerDifficultyBonus = null;
		lunkerWanderScale = null;
		lunkerSkillScale = null;
		lunkerQualityBonus = null;
		lunkerTreasure = null;
		lunkerTreasureRolls = null;
		depthRewards = null;
		shallowDepth = null;
		fullDepth = null;
		depthTreasureBonus = null;
		depthSizeBonus = null;
		depthSkillBonus = null;
		depthLunkerBonus = null;
		freshCatch = null;
		freshCatchNeedsPerfect = null;
		freshCatchDuration = null;
		freshCatchCarryWeight = null;
		freshCatchStaminaRegen = null;
		freshCatchEitrRegen = null;
		sizeFromSkill = null;
		qualityFromSize = null;
		qualityLossSteps = null;
		perfectUpgradesQuality = null;
		skillGainScale = null;
		skillGainOnLoss = null;
		skillFillBonus = null;
		treasureEnabled = null;
		treasureChance = null;
		treasureSkillBonus = null;
		treasureTierBonus = null;
		treasureFillRate = null;
		treasureDrainRate = null;
		treasureRollsMin = null;
		treasureRollsMax = null;
		treasureLoot = null;
		treasureGuard = null;
		treasureBlocklist = null;
		treasureKnownOnly = null;
		treasureBiomeLoot = null;
		treasureBiomeAddsToBase = null;
		treasureBiomeTables = new Dictionary<Heightmap.Biome, ConfigEntry<string>>();
		staminaScale = null;
		reelStaminaScale = null;
		fishFinder = null;
		soundEnabled = null;
		soundVolume = null;
		reelClipNames = null;
		shakeStrength = null;
		uiScale = null;
		fishIconScale = null;
		tutorial = null;
		uiAnchor = null;
		uiOffsetX = null;
		uiOffsetY = null;
	}
}
