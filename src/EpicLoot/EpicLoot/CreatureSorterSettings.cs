using System;
using System.Collections.Generic;
using System.Linq;

namespace EpicLoot;

public sealed class CreatureSorterSettings
{
	public float WeakRatio = 0.55f;

	public float StrongRatio = 1.5f;

	public float EliteRatio = 2.5f;

	public bool SkipPassive = true;

	public bool ScanLocations = true;

	public HashSet<string> ExcludeFactions;

	public List<string> ExcludeNames;

	public List<string> VariantSuffixes;

	public Dictionary<string, string> FactionBiomes;

	public Dictionary<CreatureClass, CreatureClassExtras> ClassExtras;

	public Dictionary<string, CreatureOverride> Overrides;

	public Dictionary<string, CreatureLadder> Ladders;

	public static readonly string[] DefaultExcludeFactions = new string[3] { "Players", "PlayerSpawned", "TrainingDummy" };

	public static readonly string[] DefaultExcludeNames = new string[6] { "*_Summoned", "*_spiritcaller", "Aspect_*", "*_Fader", "staff_*", "*Test" };

	public static readonly string[] DefaultVariantSuffixes = new string[5] { "_sleeping", "_noarcher", "_cave", "_nochest", "_NonSleeping" };

	public static readonly Dictionary<string, string> DefaultFactionBiomes = new Dictionary<string, string>
	{
		{ "ForestMonsters", "BlackForest" },
		{ "Undead", "Swamp" },
		{ "MountainMonsters", "Mountain" },
		{ "PlainsMonsters", "Plains" },
		{ "SeaMonsters", "Ocean" },
		{ "MistlandsMonsters", "Mistlands" },
		{ "Dverger", "Mistlands" },
		{ "Demon", "AshLands" },
		{ "DeepNorth", "DeepNorth" }
	};

	public static readonly Dictionary<string, CreatureLadder> DefaultLadders = new Dictionary<string, CreatureLadder>
	{
		{
			"Meadows",
			Ladder(15f, "Tier0Mob", "Tier0Mob", "Tier1Mob", "Tier1Mob", "Tier2Mob")
		},
		{
			"BlackForest",
			Ladder(80f, "Tier1Mob", "Tier2Mob", "Tier2Mob", "Tier3EliteMob", "Tier3EliteMob")
		},
		{
			"Ocean",
			Ladder(400f, "Tier3Mob", "Tier5Mob", "Tier5Mob", "Tier5EliteMob", "Tier5EliteMob")
		},
		{
			"Swamp",
			Ladder(100f, "Tier3Mob", "Tier3Mob", "Tier4Mob", "Tier4EliteMob", "Tier4EliteMob")
		},
		{
			"Mountain",
			Ladder(90f, "Tier4Mob", "Tier4Mob", "Tier5Mob", "Tier5EliteMob", "Tier5EliteMob")
		},
		{
			"Plains",
			Ladder(175f, "Tier5Mob", "Tier5Mob", "Tier6Mob", "Tier6EliteMob", "Tier6EliteMob")
		},
		{
			"Mistlands",
			Ladder(350f, "Tier6Mob", "Tier7Mob", "Tier7Mob", "Tier7EliteMob", "Tier7EliteMob")
		},
		{
			"AshLands",
			Ladder(600f, "Tier7Mob", "Tier8Mob", "Tier8Mob", "Tier8EliteMob", "Tier8EliteMob")
		},
		{
			"DeepNorth",
			Ladder(400f, "Tier8Mob", "Tier8Mob", "Tier9Mob", "Tier9EliteMob", "Tier9EliteMob")
		}
	};

	public static readonly string[] DefaultSkips = new string[9] { "Hen", "BlobFrost", "SeekerBrood", "Ghost_Void", "Ghost_old", "FrozenKing", "DvergerTest", "Skeleton_aspect", "BlobAspect" };

	public static readonly CreatureClassExtras DefaultBossExtras = new CreatureClassExtras
	{
		Modifiers = new LootModifiers
		{
			DropRate = 10f,
			BonusDrops = 1f,
			RarityShift = 0.2f
		}
	};

	private static CreatureLadder Ladder(float health, string weak, string normal, string strong, string elite, string boss)
	{
		return new CreatureLadder
		{
			ReferenceHealth = health,
			Weak = weak,
			Normal = normal,
			Strong = strong,
			Elite = elite,
			Boss = boss
		};
	}

	public static CreatureSorterSettings From(CreatureSorterConfig config, Dictionary<string, CreatureLadder> ladders)
	{
		CreatureSorterSettings creatureSorterSettings = new CreatureSorterSettings();
		if (config?.HealthRatios != null)
		{
			creatureSorterSettings.WeakRatio = Ratio(config.HealthRatios, "Weak", creatureSorterSettings.WeakRatio);
			creatureSorterSettings.StrongRatio = Ratio(config.HealthRatios, "Strong", creatureSorterSettings.StrongRatio);
			creatureSorterSettings.EliteRatio = Ratio(config.HealthRatios, "Elite", creatureSorterSettings.EliteRatio);
		}
		creatureSorterSettings.SkipPassive = config?.SkipPassive ?? true;
		creatureSorterSettings.ScanLocations = config?.ScanLocations ?? true;
		creatureSorterSettings.ExcludeFactions = new HashSet<string>(config?.ExcludeFactions ?? new List<string>(DefaultExcludeFactions), StringComparer.OrdinalIgnoreCase);
		creatureSorterSettings.ExcludeNames = config?.ExcludeNames ?? new List<string>(DefaultExcludeNames);
		creatureSorterSettings.VariantSuffixes = config?.VariantSuffixes ?? new List<string>(DefaultVariantSuffixes);
		creatureSorterSettings.FactionBiomes = new Dictionary<string, string>(config?.FactionBiomes ?? DefaultFactionBiomes, StringComparer.OrdinalIgnoreCase);
		creatureSorterSettings.Overrides = new Dictionary<string, CreatureOverride>(config?.Overrides ?? DefaultSkips.ToDictionary((string name) => name, (string _) => new CreatureOverride
		{
			Skip = true
		}), StringComparer.OrdinalIgnoreCase);
		creatureSorterSettings.ClassExtras = new Dictionary<CreatureClass, CreatureClassExtras>();
		if (config?.ClassExtras != null)
		{
			foreach (KeyValuePair<string, CreatureClassExtras> classExtra in config.ClassExtras)
			{
				if (Enum.TryParse<CreatureClass>(classExtra.Key, ignoreCase: true, out var result) && classExtra.Value != null)
				{
					creatureSorterSettings.ClassExtras[result] = classExtra.Value;
				}
			}
		}
		else
		{
			creatureSorterSettings.ClassExtras[CreatureClass.Boss] = DefaultBossExtras;
		}
		creatureSorterSettings.Ladders = new Dictionary<string, CreatureLadder>(StringComparer.OrdinalIgnoreCase);
		foreach (KeyValuePair<string, CreatureLadder> defaultLadder in DefaultLadders)
		{
			creatureSorterSettings.Ladders[defaultLadder.Key] = defaultLadder.Value;
		}
		if (ladders != null)
		{
			foreach (KeyValuePair<string, CreatureLadder> ladder in ladders)
			{
				if (ladder.Value != null)
				{
					creatureSorterSettings.Ladders[ladder.Key] = ladder.Value;
				}
			}
		}
		return creatureSorterSettings;
	}

	private static float Ratio(Dictionary<string, float> ratios, string key, float fallback)
	{
		foreach (KeyValuePair<string, float> ratio in ratios)
		{
			if (string.Equals(ratio.Key, key, StringComparison.OrdinalIgnoreCase) && ratio.Value > 0f)
			{
				return ratio.Value;
			}
		}
		return fallback;
	}
}
