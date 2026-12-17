using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace AllInOne;

// Keep a single extra list per world. Valheim schedules the actual spawns on the
// zone owner, including the interval, population and terrain checks.
[HarmonyPatch(typeof(SpawnSystem), "UpdateSpawning")]
internal static class WorldSpawns
{
	private const string Section = "SpawnThat - World";
	private static ConfigEntry<string> rules;
	private static ConfigEntry<bool> enabled;
	private static SpawnSystemList additions;
	private static readonly HashSet<string> Supported = new(typeof(Rule).GetFields().Select(field => field.Name), StringComparer.OrdinalIgnoreCase);
	private static readonly List<SpawnSystemList> originals = new();
	private static readonly List<SpawnSystemList> copies = new();
	private static readonly List<(int List, int Index)> indices = new();
	private static ZNetScene scene;
	private static bool dirty;

	internal static void Clear()
	{
		scene = null;
		additions = null;
		originals.Clear();
		copies.Clear();
		indices.Clear();
		dirty = true;
	}

	internal static void Initialize()
	{
		using var reader = new StreamReader(typeof(WorldSpawns).Assembly.GetManifestResourceStream("AllInOne.WorldSpawns.json"));
		var defaults = JObject.Parse(reader.ReadToEnd());
		string initial = RuleJson.Compact(defaults);
		if (!LegacyModuleConfig.HasValue(Section, "Rules"))
		{
			try
			{
				initial = RuleJson.Compact(Import(Path.GetDirectoryName(Settings.File.ConfigFilePath), defaults));
			}
			catch (Exception ex)
			{
				AllInOnePlugin.Log.LogError(string.Format("Could not load a spawn rule. Check the parameters and creature mods. {0}", ex.Message));
				initial = "";
			}
		}
		enabled = Settings.Module(Section, "Enabled", true, Loc.T("spawns.group"), Loc.T("spawns.enable"), Loc.T("spawns.enableHelp"));
		rules = Settings.Module(Section, "Rules", initial, Loc.T("spawns.group"), Loc.T("spawns.rules"), Loc.T("spawns.rulesHelp"));
		enabled.SettingChanged += (_, _) => dirty = true;
		rules.SettingChanged += (_, _) => dirty = true;
		dirty = true;
	}

	internal static JObject Import(string directory, JObject defaults)
	{
		var result = new JObject();
		foreach (var file in Directory.EnumerateFiles(directory, "spawn_that.world_spawners*.cfg", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal))
		{
			JObject current = null;
			foreach (string row in File.ReadLines(file))
			{
				string line = row.Trim();
				if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
				if (line.StartsWith("[") && line.EndsWith("]"))
				{
					string key = line.Substring(1, line.Length - 2);
					current = null;
					if (!key.StartsWith("WorldSpawner.", StringComparison.OrdinalIgnoreCase) || !int.TryParse(key.Substring(13), out int id)) continue;
					key = "WorldSpawner." + id;
					current = result[key] as JObject;
					if (current == null) result[key] = current = new JObject();
					continue;
				}
				int equal = line.IndexOf('=');
				if (current != null && equal > 0)
				{
					string value = line.Substring(equal + 1).Trim();
					if (value.Length > 0) current[line.Substring(0, equal).Trim()] = value;
				}
			}
		}
		foreach (var row in defaults.Properties())
			if (result[row.Name] == null) result.Add(row.Name, row.Value);
		return result;
	}

	private static void Prefix(SpawnSystem __instance)
	{
		using var trace = new FrameTrace.SpawnTimer(Phase.WorldSpawnRules);
		if (!Settings.Ready || !ZNetScene.instance) return;
		if (!additions || scene != ZNetScene.instance)
		{
			Clear();
			scene = ZNetScene.instance;
			additions = scene.gameObject.AddComponent<SpawnSystemList>();
			additions.m_spawners = new();
			// Spawn That numbers the original entries consecutively across lists, from zero.
			foreach (var original in __instance.m_spawnLists)
			{
				var copy = scene.gameObject.AddComponent<SpawnSystemList>();
				copy.m_spawners = new(original.m_spawners);
				for (int i = 0; i < copy.m_spawners.Count; i++) indices.Add((copies.Count, i));
				originals.Add(original);
				copies.Add(copy);
			}
			dirty = true;
		}
		if (dirty) Rebuild();
		if (__instance.m_spawnLists.Contains(additions)) return;
		var lists = new List<SpawnSystemList>(__instance.m_spawnLists);
		for (int i = 0; i < lists.Count; ++i)
		{
			int slot = originals.IndexOf(lists[i]);
			if (slot >= 0) lists[i] = copies[slot];
		}
		lists.Add(additions);
		__instance.m_spawnLists = lists;
	}

	private static void Rebuild()
	{
		dirty = false;
		additions.m_spawners.Clear();
		for (int i = 0; i < copies.Count; ++i)
		{
			copies[i].m_spawners.Clear();
			copies[i].m_spawners.AddRange(originals[i].m_spawners);
		}
		if (!enabled.Value) return;
		JObject rows;
		try { rows = JObject.Parse(rules.Value); }
		catch (Exception error)
		{
			AllInOnePlugin.Log.LogError(string.Format("Could not load a spawn rule. Check the parameters and creature mods. {0}", error.Message));
			return;
		}
		foreach (var pair in rows.Properties())
		{
			try
			{
				if (!pair.Name.StartsWith("WorldSpawner.", StringComparison.OrdinalIgnoreCase) ||
					!int.TryParse(pair.Name.Substring(13), out int id) || id < 0) throw new FormatException(pair.Name);
				SpawnSystem.SpawnData original = null;
				if (id < indices.Count)
				{
					var (group, index) = indices[id];
					original = originals[group].m_spawners[index];
				}
				var rule = original == null ? new Rule() : Rule.From(original);
				using var reader = pair.Value.CreateReader();
				JsonSerializer.CreateDefault().Populate(reader, rule);
				if (!rule.TemplateEnabled) continue;
				// An unsupported precondition must not turn a conditional spawn into
				// an unconditional one. Report it without affecting other rows.
				if (rule.Enabled && pair.Value is JObject fields)
					foreach (var field in fields.Properties())
						if (!Supported.Contains(field.Name) && (field.Name.StartsWith("Condition", StringComparison.OrdinalIgnoreCase) ||
							field.Name.StartsWith("Required", StringComparison.OrdinalIgnoreCase)))
							throw new FormatException(field.Name);
				if (original == null && !rule.Enabled) continue;
				var prefab = scene.GetPrefab(rule.PrefabName);
				if (!prefab) throw new FormatException(rule.PrefabName);
				var data = rule.Create(prefab, original);
				if (original == null) additions.m_spawners.Add(data);
				else
				{
					var (group, index) = indices[id];
					copies[group].m_spawners[index] = data;
				}
			}
			catch (Exception error)
			{
				AllInOnePlugin.Log.LogError(string.Format("Could not load a spawn rule. Check the parameters and creature mods. {0}", pair.Name + " / " + error.Message));
			}
		}
	}

	internal sealed class Rule
	{
		public string Name = "", PrefabName = "", Biomes = "", BiomeArea = "Everything", RequiredGlobalKey = "";
		public bool TemplateEnabled = true, Enabled = true, SpawnDuringDay = true, SpawnDuringNight = true, SpawnInForest = true, SpawnOutsideForest = true, HuntPlayer = false;
		public int GroupSizeMin = 1, GroupSizeMax = 1, MaxSpawned = 1, LevelMin = 1, LevelMax = 1;
		public float SpawnChance = 100, SpawnInterval = 90, GroupRadius = 3, ConditionAltitudeMin = -1000, ConditionAltitudeMax = 1000;
		public float ConditionTiltMin = 0, ConditionTiltMax = 35, OceanDepthMin = 0, OceanDepthMax = 0, GroundOffset = 0.5f;
		public float SpawnRadiusMin = 0, SpawnRadiusMax = 0, SpawnDistance = 0, LevelUpChance = -1;

		public float ConditionDistanceToCenterMin = 0, ConditionDistanceToCenterMax = 0, LevelUpMinCenterDistance = 0;
		public string RequiredEnvironments = "";

		internal static Rule From(SpawnSystem.SpawnData source) => new()
		{
			Name = source.m_name, Enabled = source.m_enabled, PrefabName = source.m_prefab?.name,
			Biomes = source.m_biome.ToString(), BiomeArea = source.m_biomeArea.ToString(),
			RequiredEnvironments = source.m_requiredEnvironments == null ? "" : string.Join(",", source.m_requiredEnvironments),
			GroupSizeMin = source.m_groupSizeMin,
			GroupSizeMax = source.m_groupSizeMax,
			MaxSpawned = source.m_maxSpawned,
			SpawnDuringDay = source.m_spawnAtDay,
			SpawnDuringNight = source.m_spawnAtNight,
			SpawnInForest = source.m_inForest,
			SpawnOutsideForest = source.m_outsideForest,
			SpawnChance = source.m_spawnChance,
			SpawnInterval = source.m_spawnInterval,
			GroupRadius = source.m_groupRadius,
			ConditionAltitudeMin = source.m_minAltitude,
			ConditionAltitudeMax = source.m_maxAltitude,
			ConditionTiltMin = source.m_minTilt,
			ConditionTiltMax = source.m_maxTilt,
			OceanDepthMin = source.m_minOceanDepth,
			OceanDepthMax = source.m_maxOceanDepth,
			LevelMin = source.m_minLevel,
			LevelMax = source.m_maxLevel,
			SpawnRadiusMin = source.m_spawnRadiusMin,
			SpawnRadiusMax = source.m_spawnRadiusMax,
			SpawnDistance = source.m_spawnDistance,
			GroundOffset = source.m_groundOffset,
			HuntPlayer = source.m_huntPlayer,
			LevelUpChance = source.m_overrideLevelupChance,
			RequiredGlobalKey = source.m_requiredGlobalKey,
			ConditionDistanceToCenterMin = source.m_minDistanceFromCenter,
			ConditionDistanceToCenterMax = source.m_maxDistanceFromCenter,
			LevelUpMinCenterDistance = source.m_levelUpMinCenterDistance
		};

		internal SpawnSystem.SpawnData Create(GameObject prefab, SpawnSystem.SpawnData original = null)
		{
			if (!(SpawnChance >= 0 && SpawnChance <= 100 && SpawnInterval >= 1 && SpawnInterval <= 31536000) ||
				GroupSizeMin < 1 || GroupSizeMax < GroupSizeMin || GroupSizeMax > 128 || MaxSpawned < 1 ||
				LevelMax < LevelMin || LevelMin < 1 || ConditionAltitudeMin > ConditionAltitudeMax || ConditionTiltMin > ConditionTiltMax)
				throw new FormatException(PrefabName);
			var data = original?.Clone() ?? new SpawnSystem.SpawnData();
			data.m_enabled = Enabled;
			data.m_requiredEnvironments = RequiredEnvironments.Split(',').Select(e => e.Trim()).Where(e => e.Length > 0).ToList();
			data.m_minDistanceFromCenter = ConditionDistanceToCenterMin;
			data.m_maxDistanceFromCenter = ConditionDistanceToCenterMax;
			data.m_levelUpMinCenterDistance = LevelUpMinCenterDistance;
			data.m_name = Name;
			data.m_prefab = prefab;
			data.m_biome = string.IsNullOrWhiteSpace(Biomes) ? (Heightmap.Biome)int.MaxValue : (Heightmap.Biome)Enum.Parse(typeof(Heightmap.Biome), Biomes, true);
			data.m_biomeArea = (Heightmap.BiomeArea)Enum.Parse(typeof(Heightmap.BiomeArea), BiomeArea, true);
			data.m_groupSizeMin = GroupSizeMin;
			data.m_groupSizeMax = GroupSizeMax;
			data.m_maxSpawned = MaxSpawned;
			data.m_spawnAtDay = SpawnDuringDay;
			data.m_spawnAtNight = SpawnDuringNight;
			data.m_inForest = SpawnInForest;
			data.m_outsideForest = SpawnOutsideForest;
			data.m_spawnChance = SpawnChance;
			data.m_spawnInterval = SpawnInterval;
			data.m_groupRadius = GroupRadius;
			data.m_minAltitude = ConditionAltitudeMin;
			data.m_maxAltitude = ConditionAltitudeMax;
			data.m_minTilt = ConditionTiltMin;
			data.m_maxTilt = ConditionTiltMax;
			data.m_minOceanDepth = OceanDepthMin;
			data.m_maxOceanDepth = OceanDepthMax;
			data.m_minLevel = LevelMin;
			data.m_maxLevel = LevelMax;
			data.m_spawnRadiusMin = SpawnRadiusMin;
			data.m_spawnRadiusMax = SpawnRadiusMax;
			data.m_spawnDistance = SpawnDistance;
			data.m_groundOffset = GroundOffset;
			data.m_huntPlayer = HuntPlayer;
			data.m_overrideLevelupChance = LevelUpChance;
			data.m_requiredGlobalKey = RequiredGlobalKey;
			return data;
		}
	}
}


[HarmonyPatch(typeof(ZoneSystem), "OnDestroy")]
internal static class ClearWorldSpawns
{
	private static void Postfix() => WorldSpawns.Clear();
}
