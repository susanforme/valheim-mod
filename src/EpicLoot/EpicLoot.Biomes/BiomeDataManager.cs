using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using EpicLoot.Adventure;
using UnityEngine;

namespace EpicLoot.Biomes;

public static class BiomeDataManager
{
	public static BiomeDataConfig Config = new BiomeDataConfig();

	private static readonly Regex NamePattern = new Regex("^[A-Za-z0-9]+$", RegexOptions.Compiled);

	private static readonly Regex DigitsPattern = new Regex("^[0-9]+$", RegexOptions.Compiled);

	private static List<BiomeDefinition> _inOrder = new List<BiomeDefinition>();

	private static Dictionary<string, BiomeDefinition> _byName = new Dictionary<string, BiomeDefinition>(StringComparer.OrdinalIgnoreCase);

	private static Dictionary<Heightmap.Biome, BiomeDefinition> _byBiome = new Dictionary<Heightmap.Biome, BiomeDefinition>();

	private static List<KeyValuePair<Heightmap.Biome, string>> _bossKeysInOrder = new List<KeyValuePair<Heightmap.Biome, string>>();

	private static List<BountyBossConfig> _legacyBosses = new List<BountyBossConfig>();

	private static readonly HashSet<string> _warnedUnresolved = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private static bool _legacyNoticeLogged;

	private static readonly Dictionary<Heightmap.Biome, int> DefaultUnlockKills = new Dictionary<Heightmap.Biome, int>
	{
		{
			Heightmap.Biome.Meadows,
			200
		},
		{
			Heightmap.Biome.BlackForest,
			400
		},
		{
			Heightmap.Biome.Swamp,
			600
		},
		{
			Heightmap.Biome.Mountain,
			700
		},
		{
			Heightmap.Biome.Plains,
			800
		},
		{
			Heightmap.Biome.Mistlands,
			900
		},
		{
			Heightmap.Biome.AshLands,
			1000
		},
		{
			Heightmap.Biome.DeepNorth,
			1200
		}
	};

	public static IReadOnlyList<BiomeDefinition> BiomesInOrder => _inOrder;

	public static IEnumerable<BiomeDefinition> CustomBiomes => _inOrder.Where((BiomeDefinition d) => !d.IsVanilla);

	public static IEnumerable<string> BossKeysInOrder => _bossKeysInOrder.Select((KeyValuePair<Heightmap.Biome, string> x) => x.Value);

	public static event Action? OnBiomeDataInitialized;

	public static void Initialize(BiomeDataConfig config)
	{
		if (config == null)
		{
			EpicLoot.LogWarning("BiomeDataManager.Initialize called with a null config; keeping the currently loaded biome data.");
			return;
		}
		Config = config;
		_warnedUnresolved.Clear();
		_legacyNoticeLogged = false;
		Rebuild();
		EpicLoot.Log("Biome data loaded, progression order: " + string.Join(", ", _inOrder.Select((BiomeDefinition b) => b.Name)));
		OnBiomeDataInitialized?.Invoke();
	}

	public static BiomeDataConfig GetCFG()
	{
		return Config;
	}

	internal static void SetLegacyBosses(IEnumerable<BountyBossConfig> bosses)
	{
		_legacyBosses = bosses?.Where((BountyBossConfig b) => b != null).ToList() ?? new List<BountyBossConfig>();
		Rebuild();
	}

	public static bool TryResolve(string nameOrId, out Heightmap.Biome biome)
	{
		biome = Heightmap.Biome.None;
		if (string.IsNullOrWhiteSpace(nameOrId))
		{
			return false;
		}
		string text = nameOrId.Trim();
		if (_byName.TryGetValue(text, out var value))
		{
			biome = value.Biome;
			return true;
		}
		if (TryParseVanillaName(text, out biome))
		{
			return true;
		}
		if (int.TryParse(text, out var result) && result >= 0)
		{
			biome = (Heightmap.Biome)result;
			return true;
		}
		return false;
	}

	public static Heightmap.Biome Resolve(string nameOrId, Heightmap.Biome fallback = Heightmap.Biome.None)
	{
		if (string.IsNullOrWhiteSpace(nameOrId))
		{
			return fallback;
		}
		if (TryResolve(nameOrId, out var biome))
		{
			return biome;
		}
		if (_warnedUnresolved.Add(nameOrId.Trim()))
		{
			EpicLoot.LogWarningForce("Unknown biome '" + nameOrId + "'. Use a vanilla biome name, a biome defined in biomedata.json, or its numeric Heightmap.Biome value.");
		}
		return fallback;
	}

	public static bool TryGetDefinition(Heightmap.Biome biome, out BiomeDefinition definition)
	{
		return _byBiome.TryGetValue(biome, out definition);
	}

	public static bool IsKnown(Heightmap.Biome biome)
	{
		return _byBiome.ContainsKey(biome);
	}

	public static bool IsDiscoveredBy(Player player, Heightmap.Biome biome)
	{
		if (player == null || player.m_knownBiome.Count == 0)
		{
			return false;
		}
		string biomeName = BiomeSector.GetBiomeName(biome);
		if (player.m_knownBiome.Contains(biomeName))
		{
			return true;
		}
		if (Localization.instance != null && player.m_knownBiome.Contains(Localization.instance.Localize(biomeName)))
		{
			return true;
		}
		if (AnyAltBiomeRenames())
		{
			return AnySectorKnownBy(player, biome);
		}
		return false;
	}

	private static bool AnyAltBiomeRenames()
	{
		List<AltBiome> altBiomes = AltBiomeList.m_altBiomes;
		if (altBiomes == null)
		{
			return false;
		}
		for (int i = 0; i < altBiomes.Count; i++)
		{
			AltBiome altBiome = altBiomes[i];
			if (altBiome != null && (!string.IsNullOrEmpty(altBiome.m_namePrefix) || !string.IsNullOrEmpty(altBiome.m_nameSuffix) || !string.IsNullOrEmpty(altBiome.m_nameOverride)))
			{
				return true;
			}
		}
		return false;
	}

	private static bool AnySectorKnownBy(Player player, Heightmap.Biome biome)
	{
		AltBiomeWorldData altBiomeWorldData = WorldGenerator.instance?.m_world?.m_biomeData;
		if (altBiomeWorldData == null || !altBiomeWorldData.IsReady || !altBiomeWorldData.Biomes.TryGetValue(biome, out var value))
		{
			return false;
		}
		List<BiomeSector> sectors = value.Sectors;
		for (int i = 0; i < sectors.Count; i++)
		{
			if (player.IsBiomeKnown(sectors[i]))
			{
				return true;
			}
		}
		return false;
	}

	public static void MarkDiscoveredBy(Player player, Heightmap.Biome biome)
	{
		player?.m_knownBiome.Add(BiomeSector.GetBiomeName(biome));
	}

	public static string GetName(Heightmap.Biome biome)
	{
		if (!_byBiome.TryGetValue(biome, out var value))
		{
			return biome.ToString();
		}
		return value.Name;
	}

	public static string GetLocalizationToken(Heightmap.Biome biome)
	{
		if (_byBiome.TryGetValue(biome, out var value) && !string.IsNullOrEmpty(value.DisplayName))
		{
			return value.DisplayName;
		}
		return "$biome_" + biome.ToString().ToLowerInvariant();
	}

	public static string GetColor(Heightmap.Biome biome)
	{
		if (!_byBiome.TryGetValue(biome, out var value))
		{
			return "white";
		}
		return value.Color;
	}

	public static int GetOrder(Heightmap.Biome biome)
	{
		if (biome == Heightmap.Biome.None)
		{
			return -1;
		}
		if (!_byBiome.TryGetValue(biome, out var value))
		{
			return int.MaxValue;
		}
		return value.Index;
	}

	public static IReadOnlyList<string> GetBossKeys(Heightmap.Biome biome)
	{
		if (!_byBiome.TryGetValue(biome, out var value))
		{
			return Array.Empty<string>();
		}
		return value.BossDefeatedKeys;
	}

	public static int GetUnlockKills(Heightmap.Biome biome)
	{
		if (!_byBiome.TryGetValue(biome, out var value))
		{
			return 0;
		}
		return value.UnlockKills;
	}

	public static bool HasAllBossKeys(Heightmap.Biome biome)
	{
		if (ZoneSystem.instance == null)
		{
			return false;
		}
		foreach (string bossKey in GetBossKeys(biome))
		{
			if (!ZoneSystem.instance.GetGlobalKey(bossKey))
			{
				return false;
			}
		}
		return true;
	}

	public static Heightmap.Biome GetFirstBiomeForBossKey(string bossKey)
	{
		if (string.IsNullOrEmpty(bossKey))
		{
			return Heightmap.Biome.None;
		}
		foreach (KeyValuePair<Heightmap.Biome, string> item in _bossKeysInOrder)
		{
			if (item.Value == bossKey)
			{
				return item.Key;
			}
		}
		return Heightmap.Biome.None;
	}

	public static string GetPrevBossKey(string bossKey)
	{
		if (string.IsNullOrEmpty(bossKey))
		{
			return null;
		}
		int num = _bossKeysInOrder.FindIndex((KeyValuePair<Heightmap.Biome, string> x) => x.Value == bossKey);
		if (num > 0)
		{
			return _bossKeysInOrder[num - 1].Value;
		}
		return null;
	}

	public static bool IsVanillaValue(Heightmap.Biome biome)
	{
		if (biome != Heightmap.Biome.None && biome != Heightmap.Biome.All)
		{
			return Enum.IsDefined(typeof(Heightmap.Biome), biome);
		}
		return false;
	}

	private static void Rebuild()
	{
		List<(BiomeDefinition, int, int)> list = new List<(BiomeDefinition, int, int)>();
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		HashSet<Heightmap.Biome> hashSet2 = new HashSet<Heightmap.Biome>();
		List<BiomeEntryConfig> list2 = Config?.Biomes ?? new List<BiomeEntryConfig>();
		for (int i = 0; i < list2.Count; i++)
		{
			int num = i + 1;
			if (TryBuildDefinition(list2[i], num, out var def, out var order))
			{
				if (!hashSet.Add(def.Name))
				{
					Warn($"biomedata.json entry #{num}: duplicate biome name '{def.Name}', keeping the first one.");
				}
				else if (!hashSet2.Add(def.Biome))
				{
					Warn($"biomedata.json entry #{num}: duplicate biome ID {(int)def.Biome} ('{def.Name}'), keeping the first one.");
				}
				else
				{
					list.Add((def, order, num));
				}
			}
		}
		_inOrder = list.OrderBy(((BiomeDefinition def, int order, int position) x) => x.order).ThenBy(((BiomeDefinition def, int order, int position) x) => x.position).Select(((BiomeDefinition def, int order, int position) x) => x.def)
			.ToList();
		_byName = new Dictionary<string, BiomeDefinition>(StringComparer.OrdinalIgnoreCase);
		_byBiome = new Dictionary<Heightmap.Biome, BiomeDefinition>();
		foreach (BiomeDefinition item in _inOrder)
		{
			_byName[item.Name] = item;
			_byBiome[item.Biome] = item;
		}
		MergeLegacyBosses();
		for (int num2 = 0; num2 < _inOrder.Count; num2++)
		{
			_inOrder[num2].Index = num2;
		}
		_bossKeysInOrder = _inOrder.SelectMany((BiomeDefinition biomeDefinition) => biomeDefinition.BossDefeatedKeys.Select((string key) => new KeyValuePair<Heightmap.Biome, string>(biomeDefinition.Biome, key))).ToList();
	}

	private static void MergeLegacyBosses()
	{
		List<string> list = new List<string>();
		foreach (BountyBossConfig legacyBoss in _legacyBosses)
		{
			string text = legacyBoss.Biome?.Trim();
			if (string.IsNullOrEmpty(text))
			{
				continue;
			}
			if (!TryResolve(text, out var biome) || biome == Heightmap.Biome.None || biome == Heightmap.Biome.All)
			{
				Warn("adventuredata.json Bounties.Bosses entry '" + text + "' does not name a known biome; skipped.");
				continue;
			}
			if (_byBiome.ContainsKey(biome))
			{
				list.Add(text);
				continue;
			}
			bool flag = IsVanillaValue(biome);
			BiomeDefinition biomeDefinition = new BiomeDefinition();
			string name;
			if (!flag)
			{
				int num = (int)biome;
				name = num.ToString();
			}
			else
			{
				name = biome.ToString();
			}
			biomeDefinition.Name = name;
			biomeDefinition.Biome = biome;
			biomeDefinition.BossDefeatedKeys = (string.IsNullOrWhiteSpace(legacyBoss.BossDefeatedKey) ? new List<string>() : new List<string> { legacyBoss.BossDefeatedKey.Trim() });
			biomeDefinition.UnlockKills = ResolveUnlockKills(null, biome);
			biomeDefinition.IsVanilla = flag;
			biomeDefinition.IsLegacy = true;
			BiomeDefinition biomeDefinition2 = biomeDefinition;
			_inOrder.Add(biomeDefinition2);
			_byName[biomeDefinition2.Name] = biomeDefinition2;
			_byBiome[biomeDefinition2.Biome] = biomeDefinition2;
			EpicLoot.LogWarning("adventuredata.json Bounties.Bosses entry '" + text + "' is not in biomedata.json and was appended to the end of the biome order. Bounties.Bosses is deprecated; define the biome in biomedata.json.");
		}
		if (list.Count > 0 && !_legacyNoticeLogged)
		{
			_legacyNoticeLogged = true;
			EpicLoot.Log("adventuredata.json Bounties.Bosses is deprecated; its entries for " + string.Join(", ", list) + " are ignored because biome order and boss keys now come from biomedata.json.");
		}
	}

	private static bool TryBuildDefinition(BiomeEntryConfig entry, int position, out BiomeDefinition def, out int order)
	{
		def = null;
		order = int.MaxValue;
		if (entry == null)
		{
			Warn($"biomedata.json entry #{position} is empty; skipped.");
			return false;
		}
		string text = entry.Name?.Trim();
		if (string.IsNullOrEmpty(text))
		{
			Warn($"biomedata.json entry #{position} has no Name; skipped.");
			return false;
		}
		if (!NamePattern.IsMatch(text) || DigitsPattern.IsMatch(text))
		{
			Warn($"biomedata.json entry #{position}: biome name '{text}' must be letters and digits only " + "(no spaces or underscores) with at least one letter; skipped.");
			return false;
		}
		Heightmap.Biome biome2;
		bool isVanilla;
		if (TryParseVanillaName(text, out var biome))
		{
			if (biome == Heightmap.Biome.None || biome == Heightmap.Biome.All)
			{
				Warn($"biomedata.json entry #{position}: '{text}' is reserved; skipped.");
				return false;
			}
			if (entry.ID.HasValue && entry.ID.Value != (int)biome)
			{
				Warn($"biomedata.json entry '{text}': ID {entry.ID.Value} ignored, the vanilla biome {biome} is always {(int)biome}.");
			}
			biome2 = biome;
			text = biome.ToString();
			isVanilla = true;
		}
		else
		{
			if (!entry.ID.HasValue || entry.ID.Value <= 0)
			{
				Warn("biomedata.json entry '" + text + "' is not a vanilla biome and has no ID. A custom biome needs the Heightmap.Biome value its biome mod assigns (Expand World Data uses 1024, 2048, 4096, ...); skipped.");
				return false;
			}
			int value = entry.ID.Value;
			if ((value & (value - 1)) != 0)
			{
				Warn($"biomedata.json entry '{text}': ID {value} is not a power of two. Biome values are single flags; skipped.");
				return false;
			}
			biome2 = (Heightmap.Biome)value;
			if (IsVanillaValue(biome2) || biome2 == Heightmap.Biome.All)
			{
				Warn($"biomedata.json entry '{text}': ID {value} is the vanilla biome {biome2}; use the name '{biome2}' instead; skipped.");
				return false;
			}
			isVanilla = false;
		}
		List<string> bossDefeatedKeys = (from key in entry.BossDefeatedKeys ?? new List<string>()
			where !string.IsNullOrWhiteSpace(key)
			select key.Trim()).Distinct().ToList();
		def = new BiomeDefinition
		{
			Name = text,
			Biome = biome2,
			BossDefeatedKeys = bossDefeatedKeys,
			UnlockKills = ResolveUnlockKills(entry.UnlockKills, biome2),
			Color = ParseColor(entry.Color, text),
			DisplayName = (string.IsNullOrWhiteSpace(entry.DisplayName) ? null : entry.DisplayName.Trim()),
			IsVanilla = isVanilla
		};
		order = entry.Order ?? int.MaxValue;
		return true;
	}

	private static int ResolveUnlockKills(int? configured, Heightmap.Biome biome)
	{
		if (configured.HasValue)
		{
			return Math.Max(0, configured.Value);
		}
		if (!DefaultUnlockKills.TryGetValue(biome, out var value))
		{
			return 0;
		}
		return value;
	}

	private static bool TryParseVanillaName(string value, out Heightmap.Biome biome)
	{
		biome = Heightmap.Biome.None;
		if (DigitsPattern.IsMatch(value))
		{
			return false;
		}
		if (Enum.TryParse<Heightmap.Biome>(value, ignoreCase: true, out var result) && Enum.IsDefined(typeof(Heightmap.Biome), result))
		{
			biome = result;
			return true;
		}
		return false;
	}

	private static string ParseColor(string color, string biomeName)
	{
		if (string.IsNullOrWhiteSpace(color))
		{
			return "white";
		}
		string text = color.Trim();
		if (ColorUtility.TryParseHtmlString(text, out var _))
		{
			return text;
		}
		Warn("biomedata.json entry '" + biomeName + "': Color '" + color + "' is not a valid HTML color; using white.");
		return "white";
	}

	private static void Warn(string message)
	{
		EpicLoot.LogWarningForce(message);
	}
}
