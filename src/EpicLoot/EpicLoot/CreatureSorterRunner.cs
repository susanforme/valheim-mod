using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Configuration;
using EpicLoot.Biomes;
using EpicLoot.Config;
using EpicLoot.Magic;
using HarmonyLib;
using Jotunn.Managers;
using SoftReferenceableAssets;
using UnityEngine;

namespace EpicLoot;

public static class CreatureSorterRunner
{
	[HarmonyPatch(typeof(ZoneSystem), "SetupLocations")]
	public static class ZoneSystem_SetupLocations_Patch
	{
		[HarmonyPriority(0)]
		public static void Postfix()
		{
			Run("world load", write: true);
			AutoAddEnchantableItems.RunOnHeadlessWorldLoad();
		}
	}

	private sealed class LocationCounts
	{
		public int Read;

		public int Cached;

		public int InMemory;

		public int LeftUnread;

		public override string ToString()
		{
			return $"location prefabs: {Read} read, {Cached} from cache, {InMemory} in memory, {LeftUnread} left unread";
		}
	}

	internal static List<CreatureDecision> LastDecisions;

	private const int MaxBiomesInInformativeMask = 3;

	private static bool _running;

	private static string ReportPath => Path.Combine(Paths.ConfigPath, "EpicLoot", "creaturesorter-report.txt");

	public static void RunIfWorldLoaded(string reason)
	{
		if (!(ZNetScene.instance == null) && !(ZoneSystem.instance == null))
		{
			Run(reason, write: true);
		}
	}

	public static (List<CreatureDecision> Decisions, CreatureSorter.MergeResult Merge)? Run(string reason, bool write, bool readAllLocations = false)
	{
		if (_running || LootRoller.Config == null || ZNetScene.instance == null)
		{
			return null;
		}
		if (write)
		{
			ConfigEntry<bool> autoAddCreaturesToLootTables = ELConfig.AutoAddCreaturesToLootTables;
			if (autoAddCreaturesToLootTables == null || !autoAddCreaturesToLootTables.Value || !OwnsLootConfig())
			{
				return null;
			}
		}
		_running = true;
		try
		{
			Stopwatch stopwatch = Stopwatch.StartNew();
			(List<CreatureDecision>, LocationCounts) tuple = Classify(readAllLocations);
			List<CreatureDecision> item = tuple.Item1;
			LocationCounts item2 = tuple.Item2;
			LastDecisions = item;
			CreatureSorter.MergeResult mergeResult = CreatureSorter.Merge(LootRoller.Config.LootTables, item);
			Dictionary<string, string> explicitRefs = LootRoller.Config.LootTables.Where((LootTable t) => t != null && t.Auto != true && !string.IsNullOrEmpty(t.Object) && !string.IsNullOrEmpty(t.RefObject)).GroupBy((LootTable t) => t.Object, StringComparer.Ordinal).ToDictionary((IGrouping<string, LootTable> g) => g.Key, (IGrouping<string, LootTable> g) => g.First().RefObject, StringComparer.Ordinal);
			int num = CreatureSorter.MarkDisagreements(item, (string name) => (!explicitRefs.TryGetValue(name, out var value)) ? null : value);
			int num2 = Enumerable.Count(item, (CreatureDecision d) => d.Action == CreatureAction.Unresolved || d.Action == CreatureAction.NoTemplate);
			string arg = ((item2 != null) ? $" ({item2})" : "");
			string text = $"Creature sorter ({reason}): {Enumerable.Count(item, (CreatureDecision d) => d.IsCandidate)} creature(s) without " + $"a loot table; {mergeResult.Added.Count} added, {mergeResult.Updated.Count} updated, {mergeResult.Removed.Count} removed, " + $"{num2} could not be placed{arg}, " + string.Format("{0} explicit entr{1} from the rules; ", num, (num == 1) ? "y differs" : "ies differ") + $"{stopwatch.ElapsedMilliseconds} ms.";
			if (write)
			{
				WriteReport(item, mergeResult, text);
				if (mergeResult.Changed)
				{
					LootConfig lootConfig = LootRoller.Config.ShallowCopy();
					lootConfig.LootTables = mergeResult.Tables;
					if (LootConfigFile.Write(lootConfig, "creature sorter") == BaseConfigWriter.Result.Written)
					{
						ELConfig.ReloadBaseConfigsFromDisk(new string[1] { "loottables.json" });
					}
				}
				if (mergeResult.Changed || num2 > 0)
				{
					EpicLoot.LogForce(text + " See creaturesorter-report.txt.");
				}
				else
				{
					EpicLoot.Log(text);
				}
			}
			return (item, mergeResult);
		}
		catch (Exception arg2)
		{
			EpicLoot.LogErrorForce($"Creature sorter ({reason}) failed: {arg2}");
			return null;
		}
		finally
		{
			_running = false;
		}
	}

	internal static bool OwnsLootConfig()
	{
		if (ZNet.instance != null)
		{
			return ZNet.instance.IsServer();
		}
		return false;
	}

	private static (List<CreatureDecision>, LocationCounts) Classify(bool readAllLocations)
	{
		CreatureBiomeRegistry registry = new CreatureBiomeRegistry(BiomeDataManager.BiomesInOrder.Select((BiomeDefinition def) => new KeyValuePair<string, IEnumerable<string>>(def.Name, def.BossDefeatedKeys)));
		List<KeyValuePair<string, HashSet<string>>> list = new List<KeyValuePair<string, HashSet<string>>>();
		Dictionary<string, CreatureLadder> dictionary = new Dictionary<string, CreatureLadder>(StringComparer.OrdinalIgnoreCase);
		AutoAddEnchantableItems.AutoSorterConfiguration config = AutoAddEnchantableItems.Config;
		if (config?.BiomeSorterData != null)
		{
			foreach (KeyValuePair<string, AutoAddEnchantableItems.SortingData> biomeSorterDatum in config.BiomeSorterData)
			{
				string biome = CanonicalBiome(registry, biomeSorterDatum.Key);
				if (biome != null && biomeSorterDatum.Value != null)
				{
					if (biomeSorterDatum.Value.BiomeMaterials != null && list.All((KeyValuePair<string, HashSet<string>> pair) => pair.Key != biome))
					{
						list.Add(new KeyValuePair<string, HashSet<string>>(biome, new HashSet<string>(biomeSorterDatum.Value.BiomeMaterials)));
					}
					if (biomeSorterDatum.Value.Creatures != null && !dictionary.ContainsKey(biome))
					{
						dictionary[biome] = biomeSorterDatum.Value.Creatures;
					}
				}
			}
		}
		list.Sort((KeyValuePair<string, HashSet<string>> a, KeyValuePair<string, HashSet<string>> b) => registry.Order(a.Key).CompareTo(registry.Order(b.Key)));
		CreatureSorterSettings creatureSorterSettings = CreatureSorterSettings.From(config?.CreatureSorter, dictionary);
		HashSet<string> autoNames = new HashSet<string>(from t in LootRoller.Config.LootTables
			where t != null && t.Auto == true && t.Object != null
			select t.Object, StringComparer.Ordinal);
		HashSet<string> ownNames = new HashSet<string>(from t in LootRoller.Config.LootTables
			where t != null && t.Auto != true && t.Object != null
			select t.Object, StringComparer.Ordinal);
		Dictionary<string, CreatureFacts> dictionary2 = GatherCreatures();
		GatherSpawnLists(dictionary2, registry);
		GatherRaids(dictionary2, registry);
		List<CreatureDecision> source = CreatureSorter.Classify(dictionary2.Values.ToList(), creatureSorterSettings, registry, list, HasOwnTable, TemplateExists, useFallbacks: false);
		LocationCounts item = null;
		if (creatureSorterSettings.ScanLocations && (readAllLocations || source.Any((CreatureDecision d) => d.Action == CreatureAction.Unresolved && d.Biome == null)))
		{
			item = GatherLocations(dictionary2, registry);
		}
		source = CreatureSorter.Classify(dictionary2.Values.ToList(), creatureSorterSettings, registry, list, HasOwnTable, TemplateExists, useFallbacks: true);
		return (source, item);
		bool HasOwnTable(string name)
		{
			if (!ownNames.Contains(name))
			{
				if (LootRoller.LootTables.TryGetValue(name, out var value))
				{
					if (autoNames.Contains(name))
					{
						return value.Any((LootTable t) => t != null && t.Object == name && string.IsNullOrEmpty(t.RefObject));
					}
					return true;
				}
				return false;
			}
			return true;
		}
		bool TemplateExists(string name)
		{
			if (!autoNames.Contains(name) && LootRoller.LootTables.TryGetValue(name, out var value))
			{
				return value.Count > 0;
			}
			return false;
		}
	}

	private static string CanonicalBiome(CreatureBiomeRegistry registry, string name)
	{
		string text = registry.Canonical(name);
		if (text != null)
		{
			return text;
		}
		if (!BiomeDataManager.TryResolve(name, out var biome) || biome == Heightmap.Biome.None || !BiomeDataManager.IsKnown(biome))
		{
			return null;
		}
		return registry.Canonical(BiomeDataManager.GetName(biome));
	}

	private static Dictionary<string, CreatureFacts> GatherCreatures()
	{
		Dictionary<string, CreatureFacts> dictionary = new Dictionary<string, CreatureFacts>(StringComparer.Ordinal);
		foreach (GameObject prefab in ZNetScene.instance.m_prefabs)
		{
			if (prefab == null || dictionary.ContainsKey(prefab.name))
			{
				continue;
			}
			Character component = prefab.GetComponent<Character>();
			if (!(component == null) && !(prefab.GetComponent<Player>() != null))
			{
				CharacterDrop component2 = prefab.GetComponent<CharacterDrop>();
				Tameable component3 = prefab.GetComponent<Tameable>();
				dictionary[prefab.name] = new CreatureFacts
				{
					Name = prefab.name,
					Token = component.m_name,
					Faction = component.m_faction.ToString(),
					Health = component.m_health,
					Boss = component.m_boss,
					HasCharacterDrop = (component2 != null),
					AchievementExcluded = (component.m_killedForAchievements == Utils.AchievementInclusion.Excluded),
					StartsTamed = (component3 != null && component3.m_startsTamed),
					IsOffspring = (prefab.GetComponent<Growup>() != null),
					IsPassive = (prefab.GetComponent<AnimalAI>() != null),
					DropItems = (component2?.m_drops?.Where((CharacterDrop.Drop drop) => drop?.m_prefab != null).Select((CharacterDrop.Drop drop) => drop.m_prefab.name).ToList() ?? new List<string>())
				};
			}
		}
		return dictionary;
	}

	private static void GatherSpawnLists(Dictionary<string, CreatureFacts> facts, CreatureBiomeRegistry registry)
	{
		HashSet<SpawnSystemList> hashSet = new HashSet<SpawnSystemList>();
		GameObject gameObject = ((ZoneSystem.instance != null) ? ZoneSystem.instance.m_zoneCtrlPrefab : null);
		SpawnSystem spawnSystem = ((gameObject != null) ? gameObject.GetComponent<SpawnSystem>() : null);
		if (spawnSystem?.m_spawnLists != null)
		{
			hashSet.UnionWith(spawnSystem.m_spawnLists.Where((SpawnSystemList list) => list != null));
		}
		hashSet.UnionWith(Resources.FindObjectsOfTypeAll<SpawnSystemList>());
		foreach (SpawnSystemList item in hashSet)
		{
			foreach (SpawnSystem.SpawnData item2 in item.m_spawners ?? new List<SpawnSystem.SpawnData>())
			{
				if (item2 == null || !item2.m_enabled || item2.m_devDisabled || item2.m_prefab == null || !string.IsNullOrEmpty(item2.m_requiredPersistentEvent))
				{
					continue;
				}
				CreatureFacts creatureFacts = CreatureFor(facts, item2.m_prefab);
				if (creatureFacts != null)
				{
					if (string.IsNullOrEmpty(item2.m_requiredGlobalKey))
					{
						AddBiome(creatureFacts.SpawnBiomes, EarliestInMask(item2.m_biome, registry));
					}
					else
					{
						AddBiome(creatureFacts.GatedSpawnBiomes, registry.BiomeOfBossKey(item2.m_requiredGlobalKey) ?? EarliestInMask(item2.m_biome, registry));
					}
				}
			}
		}
		foreach (AltBiome altBiome in AltBiomeList.m_altBiomes)
		{
			if (altBiome == null || !altBiome.m_enabled || altBiome.m_spawn == null)
			{
				continue;
			}
			string biome = EarliestInMask(altBiome.m_biome, registry);
			foreach (SpawnSystem.SpawnData item3 in altBiome.m_spawn)
			{
				if (item3 != null && item3.m_enabled && item3.m_prefab != null)
				{
					AddBiome(CreatureFor(facts, item3.m_prefab)?.AltSpawnBiomes, biome);
				}
			}
		}
	}

	private static void GatherRaids(Dictionary<string, CreatureFacts> facts, CreatureBiomeRegistry registry)
	{
		if (RandEventSystem.instance?.m_events == null)
		{
			return;
		}
		foreach (RandomEvent @event in RandEventSystem.instance.m_events)
		{
			if (@event == null || !@event.m_enabled || @event.m_spawn == null)
			{
				continue;
			}
			string text = registry.Earliest(@event.m_notRequiredGlobalKeys?.Select(registry.BiomeOfBossKey));
			string biome = @event.m_requiredGlobalKeys?.Select(registry.BiomeOfBossKey).Where((string text2) => text2 != null).OrderByDescending(registry.Order)
				.FirstOrDefault();
			foreach (SpawnSystem.SpawnData item in @event.m_spawn)
			{
				CreatureFacts creatureFacts = ((item?.m_prefab != null) ? CreatureFor(facts, item.m_prefab) : null);
				if (creatureFacts != null)
				{
					if (text != null)
					{
						AddBiome(creatureFacts.RaidBiomes, text);
					}
					else
					{
						AddBiome(creatureFacts.GatedRaidBiomes, biome);
					}
				}
			}
		}
	}

	private static LocationCounts GatherLocations(Dictionary<string, CreatureFacts> facts, CreatureBiomeRegistry registry)
	{
		LocationCounts locationCounts = new LocationCounts();
		if (ZoneSystem.instance?.m_locations == null)
		{
			return locationCounts;
		}
		CreatureSorterLocationCache creatureSorterLocationCache = CreatureSorterLocationCache.Load();
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		List<(ZoneSystem.ZoneLocation, SoftReference<GameObject>, string, string, string)> list = new List<(ZoneSystem.ZoneLocation, SoftReference<GameObject>, string, string, string)>();
		foreach (ZoneSystem.ZoneLocation location in ZoneSystem.instance.m_locations)
		{
			if (location == null)
			{
				continue;
			}
			SoftReference<GameObject> prefab = location.m_prefab;
			if (!prefab.IsValid)
			{
				continue;
			}
			string text = prefab.m_assetID.ToString();
			hashSet.Add(text);
			string text2 = (location.m_enable ? EarliestInMask(location.m_biome, registry) : null);
			if (text2 == null)
			{
				continue;
			}
			if (prefab.IsLoaded)
			{
				locationCounts.InMemory++;
				AddLocationBiome(facts, ReadSpawns(prefab.Asset), text2);
				continue;
			}
			string text3 = creatureSorterLocationCache.SourceOf(prefab.m_assetID, out var isVanilla);
			if (!isVanilla && KeptLoadedOnceLoaded(location))
			{
				locationCounts.LeftUnread++;
				continue;
			}
			LocationSpawns locationSpawns = creatureSorterLocationCache.Get(text, text3);
			if (locationSpawns != null)
			{
				locationCounts.Cached++;
				AddLocationBiome(facts, locationSpawns.Spawns, text2);
			}
			else
			{
				list.Add((location, prefab, text2, text, text3));
			}
		}
		if (list.Count > 0)
		{
			EpicLoot.LogForce($"Creature sorter: reading {list.Count} location prefab(s) it has not seen with this " + "game version and mod list. They are remembered, so this happens once after an update.");
		}
		foreach (var (zoneLocation, prefab2, biome, key, source) in list)
		{
			locationCounts.Read++;
			LocationSpawns locationSpawns2 = ReadLocationSpawns(zoneLocation, prefab2) ?? new LocationSpawns
			{
				Name = zoneLocation.m_prefabName,
				Unreadable = true,
				Spawns = new List<SpawnedPrefab>()
			};
			locationSpawns2.Source = source;
			creatureSorterLocationCache.Set(key, locationSpawns2);
			AddLocationBiome(facts, locationSpawns2.Spawns, biome);
		}
		creatureSorterLocationCache.SaveIfChanged(hashSet);
		return locationCounts;
	}

	private static void AddLocationBiome(Dictionary<string, CreatureFacts> facts, List<SpawnedPrefab> spawns, string biome)
	{
		foreach (SpawnedPrefab item in spawns ?? new List<SpawnedPrefab>())
		{
			AddBiome(CreatureFor(facts, item)?.LocationBiomes, biome);
		}
	}

	private static bool KeptLoadedOnceLoaded(ZoneSystem.ZoneLocation location)
	{
		try
		{
			return ZoneManager.Instance.GetCustomLocation(location.m_prefabName)?.SoftReference ?? false;
		}
		catch (KeyNotFoundException)
		{
			return false;
		}
	}

	private static LocationSpawns ReadLocationSpawns(ZoneSystem.ZoneLocation location, SoftReference<GameObject> prefab)
	{
		try
		{
			prefab.Load();
			GameObject asset = prefab.Asset;
			return (asset == null) ? null : new LocationSpawns
			{
				Name = asset.name,
				Spawns = ReadSpawns(asset)
			};
		}
		catch (Exception ex)
		{
			EpicLoot.Log("Creature sorter could not inspect location " + location.m_name + ": " + ex.Message);
			return null;
		}
		finally
		{
			UnloadNow(prefab);
		}
	}

	private static List<SpawnedPrefab> ReadSpawns(GameObject asset)
	{
		List<SpawnedPrefab> list = new List<SpawnedPrefab>();
		if (asset == null)
		{
			return list;
		}
		List<GameObject> list2 = new List<GameObject>();
		CreatureSpawner[] componentsInChildren = asset.GetComponentsInChildren<CreatureSpawner>(includeInactive: true);
		foreach (CreatureSpawner creatureSpawner in componentsInChildren)
		{
			list2.Add(creatureSpawner.m_creaturePrefab);
		}
		SpawnArea[] componentsInChildren2 = asset.GetComponentsInChildren<SpawnArea>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			foreach (SpawnArea.SpawnData item in componentsInChildren2[i].m_prefabs ?? new List<SpawnArea.SpawnData>())
			{
				list2.Add(item?.m_prefab);
			}
		}
		OfferingBowl[] componentsInChildren3 = asset.GetComponentsInChildren<OfferingBowl>(includeInactive: true);
		foreach (OfferingBowl offeringBowl in componentsInChildren3)
		{
			list2.Add(offeringBowl.m_bossPrefab);
		}
		TriggerSpawner[] componentsInChildren4 = asset.GetComponentsInChildren<TriggerSpawner>(includeInactive: true);
		foreach (TriggerSpawner triggerSpawner in componentsInChildren4)
		{
			list2.AddRange(triggerSpawner.m_creaturePrefabs ?? Array.Empty<GameObject>());
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (GameObject item2 in list2)
		{
			if (!(item2 == null))
			{
				CreatureSpawner component = item2.GetComponent<CreatureSpawner>();
				string text = ((component != null && component.m_creaturePrefab != null) ? component.m_creaturePrefab.name : null);
				if (hashSet.Add(item2.name + "\n" + text))
				{
					list.Add(new SpawnedPrefab
					{
						Prefab = item2.name,
						Creature = text
					});
				}
			}
		}
		return list;
	}

	private static void UnloadNow(SoftReference<GameObject> prefab)
	{
		try
		{
			SwapOut(prefab.m_assetID);
		}
		catch (Exception ex) when (ex is MissingMemberException || ex is TypeLoadException)
		{
			prefab.Release();
		}
		catch (Exception ex2)
		{
			EpicLoot.Log("Creature sorter could not unload a location prefab: " + ex2.Message);
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void SwapOut(AssetID assetID)
	{
		Runtime.Loader.SwapLoad(Array.Empty<AssetID>(), new AssetID[1] { assetID });
	}

	private static CreatureFacts CreatureFor(Dictionary<string, CreatureFacts> facts, GameObject prefab)
	{
		if (prefab == null)
		{
			return null;
		}
		if (facts.TryGetValue(prefab.name, out var value))
		{
			return value;
		}
		CreatureSpawner component = prefab.GetComponent<CreatureSpawner>();
		if (!(component != null) || !(component.m_creaturePrefab != null) || !facts.TryGetValue(component.m_creaturePrefab.name, out value))
		{
			return null;
		}
		return value;
	}

	private static CreatureFacts CreatureFor(Dictionary<string, CreatureFacts> facts, SpawnedPrefab spawned)
	{
		if (spawned != null && spawned.Prefab != null && facts.TryGetValue(spawned.Prefab, out var value))
		{
			return value;
		}
		if (spawned == null || spawned.Creature == null || !facts.TryGetValue(spawned.Creature, out value))
		{
			return null;
		}
		return value;
	}

	private static string EarliestInMask(Heightmap.Biome mask, CreatureBiomeRegistry registry)
	{
		if (mask == Heightmap.Biome.None)
		{
			return null;
		}
		List<string> list = (from def in BiomeDataManager.BiomesInOrder
			where def.Biome != Heightmap.Biome.None && (mask & def.Biome) != 0
			select def.Name).ToList();
		if (list.Count <= 0 || list.Count > 3)
		{
			return null;
		}
		return registry.Earliest(list);
	}

	private static void AddBiome(List<string> biomes, string biome)
	{
		if (biomes != null && !string.IsNullOrEmpty(biome) && !biomes.Contains(biome))
		{
			biomes.Add(biome);
		}
	}

	private static void WriteReport(List<CreatureDecision> decisions, CreatureSorter.MergeResult merge, string summary)
	{
		try
		{
			File.WriteAllText(ReportPath, CreatureSorter.FormatReport(decisions, merge, $"{summary}\nWritten {DateTime.Now:yyyy-MM-dd HH:mm:ss}. Rules: itemsorter.json CreatureSorter " + "and BiomeSorterData.*.Creatures. Pin a creature under CreatureSorter.Overrides."));
		}
		catch (Exception ex)
		{
			EpicLoot.Log("Could not write " + ReportPath + ": " + ex.Message);
		}
	}
}
