using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using HypnoCode.Dungeons;
using ImmersiveTrader.Components;
using ImmersiveTrader.Models;
using ImmersiveTrader.Patches;
using UnityEngine;

namespace ImmersiveTrader;

internal static class ExistingWorldCampGeneration
{
	private sealed class Outcome
	{
		public bool Placed;

		public bool Explored;
	}

	private const string CampPrefix = "ImmersiveTrader_Location_";

	private const int MinMietegSites = 10;

	private static bool _running;

	private static ZoneSystem? _activeWorld;

	private const int MaxAutoTries = 3;

	private const float RetryAfter = 300f;

	private static ZoneSystem? _autoWorld;

	private static int _autoTries;

	private static float _autoNext;

	private static bool _autoSettled;

	private static string _failure = string.Empty;

	private static readonly List<string> Searched = new List<string>();

	private static readonly MethodInfo? SendIcons = typeof(ZoneSystem).GetMethod("SendLocationIcons", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly MethodInfo? RegisterOne = typeof(ZoneSystem).GetMethod("RegisterLocation", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly MethodInfo? HaveLocationNearby = typeof(ZoneSystem).GetMethod("HaveLocationInRange", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly MethodInfo? PlaceOne = typeof(ZoneSystem).GetMethod("PlaceLocations", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly FieldInfo? ClearAreas = typeof(ZoneSystem).GetField("m_tempClearAreas", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly FieldInfo? SpawnedObjects = typeof(ZoneSystem).GetField("m_tempSpawnedObjects", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly FieldInfo? GeneratedZones = typeof(ZoneSystem).GetField("m_generatedZones", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly HashSet<Vector2s> FailedMaterialization = new HashSet<Vector2s>();

	private static ZoneSystem? _materializationWorld;

	private static bool _placementSaveQueued;

	private static readonly FieldInfo? ObjectsById = typeof(ZDOMan).GetField("m_objectsByID", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

	private static HashSet<Vector2s> _baseZones = new HashSet<Vector2s>();

	private static Vector2s[]? _worldZones;

	internal static bool StillSearching
	{
		get
		{
			if (!_running && !(_autoWorld != ZoneSystem.instance))
			{
				if (!_autoSettled)
				{
					return _autoTries < 3;
				}
				return false;
			}
			return true;
		}
	}

	private static void Note(string text)
	{
		if (Searched.Count >= 40)
		{
			Searched.RemoveAt(0);
		}
		Searched.Add(DateTime.Now.ToString("HH:mm:ss") + " " + text);
	}

	internal static List<string> SearchLog()
	{
		return new List<string>(Searched);
	}

	internal static string PlayerCounts()
	{
		ZoneSystem instance = ZoneSystem.instance;
		if (instance == null)
		{
			return "The world is not loaded yet.";
		}
		if (ContentCheck.Generating)
		{
			return "The world is still generating its locations - check again later.";
		}
		List<string> names = instance.m_locationInstances.Values.Select((ZoneSystem.LocationInstance i) => i.m_location?.m_prefabName ?? "").ToList();
		List<TraderDefinition> list = TraderRegistry.Traders.Where((TraderDefinition t) => !t.IsLegendary).ToList();
		int num = Enumerable.Count(list, (TraderDefinition t) => names.Any((string n) => string.Equals(n, "ImmersiveTrader_Location_" + t.Id, StringComparison.OrdinalIgnoreCase)));
		int num2 = Enumerable.Count(names, (string n) => n.StartsWith("ImmersiveTrader_MietegSite_", StringComparison.Ordinal));
		string text = DungeonRun.PlotsReport(prepare: false);
		Match match = Regex.Match(text, "(\\d+) of (\\d+) free");
		if (match.Success)
		{
			text = "Dungeon plots: " + match.Groups[2].Value + ", free: " + match.Groups[1].Value;
		}
		return $"Traders: {num}/{list.Count}\nLegendary: {num2}/{16}\n{text}";
	}

	internal static string PlayerTraders()
	{
		if (ContentCheck.Generating)
		{
			return "The world is still generating its locations - check again later.";
		}
		string text = CampWatchdog.Describe(places: false);
		if (text.Length <= 0)
		{
			return "The world is not loaded yet.";
		}
		return text;
	}

	internal static string Status()
	{
		if (ZNet.instance == null || !ZNet.instance.IsServer() || ZoneSystem.instance == null)
		{
			return "Run this command as a server administrator in a loaded world.";
		}
		List<ZoneSystem.ZoneLocation> list = RegisteredLocations(ZoneSystem.instance);
		if (list.Count == 0)
		{
			return "ImmersiveTrader locations are not registered yet. Try again after the world finishes loading.";
		}
		int num = Enumerable.Count(list, (ZoneSystem.ZoneLocation location) => location.m_prefabName.StartsWith("ImmersiveTrader_Location_", StringComparison.Ordinal));
		int num2 = Enumerable.Count(list, (ZoneSystem.ZoneLocation location) => location.m_prefabName.StartsWith("ImmersiveTrader_Location_", StringComparison.Ordinal) && HasInstance(ZoneSystem.instance, location.m_prefabName));
		int num3 = list.Count - num;
		int num4 = Enumerable.Count(list, (ZoneSystem.ZoneLocation location) => location.m_prefabName.StartsWith("ImmersiveTrader_MietegSite_", StringComparison.Ordinal) && HasInstance(ZoneSystem.instance, location.m_prefabName));
		int num5 = Enumerable.Count(ZoneSystem.instance.m_locationInstances, (KeyValuePair<Vector2s, ZoneSystem.LocationInstance> entry) => !entry.Value.m_placed && IsGenerated(ZoneSystem.instance, entry.Key) && (entry.Value.m_location.m_prefabName.StartsWith("ImmersiveTrader_Location_", StringComparison.Ordinal) || entry.Value.m_location.m_prefabName.StartsWith("ImmersiveTrader_MietegSite_", StringComparison.Ordinal)));
		string text = CampWatchdog.Describe();
		return string.Format("ImmersiveTrader locations in this save: camps {0}/{1}, Mieteg sites {2}/{3} (force guarantees every camp and at least {4} sites);{5} forced locations await zone reload. Generation {6}.", num2, num, num4, num3, Math.Min(10, num3), num5, (_running && _activeWorld == ZoneSystem.instance) ? "is running" : "is idle") + ((text.Length > 0) ? ("\n" + text) : string.Empty);
	}

	internal static string Start(Action<string> report)
	{
		ZNet instance = ZNet.instance;
		ZoneSystem zones = ZoneSystem.instance;
		if (instance == null || !instance.IsServer() || zones == null || WorldGenerator.instance == null)
		{
			return "The server world must be fully loaded before generating camps.";
		}
		if (!zones.LocationsGenerated)
		{
			return "Valheim is still generating world locations. Wait for it to finish and retry.";
		}
		if (_running && _activeWorld == zones)
		{
			return "ImmersiveTrader camp generation is already running.";
		}
		if (_running && _activeWorld != zones)
		{
			_running = false;
		}
		if (RegisterOne == null || HaveLocationNearby == null || PlaceOne == null || ClearAreas == null || SpawnedObjects == null || GeneratedZones == null)
		{
			return "This Valheim version has no compatible mid-game location API. No world data was changed.";
		}
		List<ZoneSystem.ZoneLocation> list = (from location in RegisteredLocations(zones)
			where !HasInstance(zones, location.m_prefabName)
			select location).ToList();
		if (list.Count == 0)
		{
			string text = CampWatchdog.RunNow();
			return "All ImmersiveTrader camps and Mieteg sites already exist in this save. " + ((text.Length > 0) ? (text + " Run 'it camps status' for each camp.") : "Nothing changed.");
		}
		_running = true;
		_activeWorld = zones;
		_failure = string.Empty;
		try
		{
			zones.StartCoroutine(Drive(Force(zones, list, report)));
			return $"Force-searching for {list.Count} missing locations in this world. Explored zones are checked directly, then safe unexplored zones; a camp with no regular spot is put on the flattest free place left and its ground is levelled. The server will report and save the result.";
		}
		catch (Exception arg)
		{
			_running = false;
			_activeWorld = null;
			Plugin.Log.LogError($"Could not start existing-world camp generation: {arg}");
			return "Could not start camp generation. Check the server log; no locations were added.";
		}
	}

	private static List<ZoneSystem.ZoneLocation> RegisteredLocations(ZoneSystem zones)
	{
		return (from @group in zones.m_locations.Where((ZoneSystem.ZoneLocation location) => location.m_enable && (location.m_prefabName.StartsWith("ImmersiveTrader_Location_", StringComparison.Ordinal) || location.m_prefabName.StartsWith("ImmersiveTrader_MietegSite_", StringComparison.Ordinal))).GroupBy((ZoneSystem.ZoneLocation location) => location.m_prefabName, StringComparer.Ordinal)
			select @group.First()).ToList();
	}

	private static bool HasInstance(ZoneSystem zones, string name)
	{
		return zones.m_locationInstances.Values.Any((ZoneSystem.LocationInstance instance) => string.Equals(instance.m_location?.m_prefabName, name, StringComparison.Ordinal));
	}

	private static bool IsGenerated(ZoneSystem zones, Vector2s zone)
	{
		if (GeneratedZones?.GetValue(zones) is HashSet<Vector2s> hashSet)
		{
			return hashSet.Contains(zone);
		}
		return false;
	}

	private static IEnumerator Drive(IEnumerator search)
	{
		while (true)
		{
			bool flag;
			try
			{
				flag = search.MoveNext();
			}
			catch (Exception ex)
			{
				_failure = ex.GetBaseException().Message;
				_running = false;
				_activeWorld = null;
				Note($"the search stopped on an error (try {_autoTries}/{3}): {ex.GetBaseException().Message}");
				Plugin.Log.LogError($"Camp search stopped on an error (try {_autoTries}/{3}): {ex}");
				break;
			}
			if (!flag)
			{
				break;
			}
			yield return null;
		}
	}

	private static IEnumerator Force(ZoneSystem zones, List<ZoneSystem.ZoneLocation> missing, Action<string> report)
	{
		int added = 0;
		int exploredAdded = 0;
		int lastResort = 0;
		int optionalSites = 0;
		List<string> unresolved = new List<string>();
		List<ZoneSystem.ZoneLocation> pending = new List<ZoneSystem.ZoneLocation>();
		try
		{
			HashSet<Vector2s> obj = GeneratedZones.GetValue(zones) as HashSet<Vector2s>;
			Vector2s[] generated = ((obj != null) ? obj.ToArray() : null) ?? Array.Empty<Vector2s>();
			Note($"search started: {generated.Length} explored zones in this save");
			Plugin.Log.LogInfo($"Forced location search: {generated.Length} explored zones in this save.");
			IEnumerator baseZones = ComputeBaseZones();
			while (true)
			{
				bool flag;
				try
				{
					flag = baseZones.MoveNext();
				}
				catch (Exception ex)
				{
					Plugin.Log.LogWarning("Forced location search: the zones round a player base could not be worked out (" + ex.GetBaseException().Message + "); the search goes on without them.");
					break;
				}
				if (!flag)
				{
					break;
				}
				yield return null;
			}
			foreach (ZoneSystem.ZoneLocation location in missing)
			{
				if (ZoneSystem.instance != zones || ZNet.instance == null || !ZNet.instance.IsServer())
				{
					unresolved.Add(location.m_prefabName + " (server world changed)");
					break;
				}
				if (HasInstance(zones, location.m_prefabName))
				{
					continue;
				}
				bool found = false;
				System.Random random = new System.Random(WorldGenerator.instance.GetSeed() + location.m_prefabName.GetStableHashCode() + 717);
				int exploredCandidates = 0;
				int freshCandidates = 0;
				int terrainCandidates = 0;
				int occupied = 0;
				Dictionary<string, int> rejected = new Dictionary<string, int>(StringComparer.Ordinal);
				foreach (var (stage, apart) in Passes(location))
				{
					if (found)
					{
						break;
					}
					float num = stage switch
					{
						0 => Mathf.Max(0f, location.m_minDistance),
						1 => Mathf.Max(250f, location.m_minDistance * 0.7f),
						_ => 250f,
					};
					float num2 = stage switch
					{
						0 => (location.m_maxDistance > 0f) ? location.m_maxDistance : 9500f,
						1 => Mathf.Min(9500f, Mathf.Max(location.m_maxDistance * 1.25f, num + 500f)),
						_ => 9500f,
					};
					if (num2 <= num)
					{
						num2 = Mathf.Min(9500f, num + 500f);
					}
					int attempt = 0;
					foreach (Vector3 pointCandidate in ForceCandidates(generated, location, random, num, num2, stage))
					{
						int num3 = attempt + 1;
						attempt = num3;
						if (num3 % 128 == 0)
						{
							yield return null;
						}
						Vector3 accepted = pointCandidate;
						Vector2s zone = ZoneSystem.GetZone(accepted);
						if (!TraderCampSpacingPatch.ZoneFree(zones, zone, location))
						{
							occupied++;
							continue;
						}
						bool flag2 = IsGenerated(zones, zone);
						if (flag2)
						{
							exploredCandidates++;
						}
						else
						{
							freshCandidates++;
						}
						if ((location.m_biome & WorldGenerator.instance.GetBiome(accepted)) != 0)
						{
							terrainCandidates++;
						}
						if (!AcceptForcedPoint(zones, location, accepted, stage, apart, out accepted, out string reason))
						{
							rejected[reason] = ((!rejected.TryGetValue(reason, out var value)) ? 1 : (value + 1));
							continue;
						}
						CampTakesPlace.Placing = location;
						try
						{
							RegisterOne.Invoke(zones, new object[3] { location, accepted, false });
						}
						catch (Exception arg)
						{
							Plugin.Log.LogError($"Could not register forced camp {location.m_prefabName}: {arg}");
							break;
						}
						finally
						{
							CampTakesPlace.Placing = null;
						}
						found = HasInstance(zones, location.m_prefabName);
						if (!found)
						{
							continue;
						}
						added++;
						if (flag2)
						{
							exploredAdded++;
						}
						Plugin.Log.LogInfo(string.Format("Forced {0} into {1} zone {2} at {3} (search stage {4}). It will materialize when that zone loads.", location.m_prefabName, flag2 ? "explored" : "unexplored", zone, accepted, stage + 1));
						break;
					}
				}
				if (!found)
				{
					pending.Add(location);
					string text = string.Join(", ", from entry in rejected.OrderByDescending((KeyValuePair<string, int> entry) => entry.Value).Take(5)
						select $"{entry.Key}={entry.Value}");
					Plugin.Log.LogWarning($"No regular point for {location.m_prefabName}: checked {exploredCandidates} explored and {freshCandidates} unexplored empty-zone points; {occupied} occupied; {terrainCandidates} had the requested biome. Rejections: {text}. Existing locations and player structures remain protected.");
				}
			}
			foreach (ZoneSystem.ZoneLocation location in pending)
			{
				if (ZoneSystem.instance != zones || ZNet.instance == null || !ZNet.instance.IsServer())
				{
					unresolved.Add(location.m_prefabName + " (server world changed)");
					break;
				}
				if (!IsCamp(location) && SiteCount(zones) >= 10)
				{
					optionalSites++;
					continue;
				}
				Outcome outcome = new Outcome();
				IEnumerator search = PlaceAnywhere(zones, location, outcome);
				while (true)
				{
					bool flag3;
					try
					{
						flag3 = search.MoveNext();
					}
					catch (Exception arg2)
					{
						Plugin.Log.LogError($"Last-resort search failed for {location.m_prefabName}: {arg2}");
						break;
					}
					if (!flag3)
					{
						break;
					}
					yield return null;
				}
				if (!outcome.Placed)
				{
					unresolved.Add(location.m_prefabName);
					continue;
				}
				added++;
				lastResort++;
				if (outcome.Explored)
				{
					exploredAdded++;
				}
			}
			bool flag4 = false;
			if (added > 0 && ZoneSystem.instance == zones && ZNet.instance != null && ZNet.instance.IsServer())
			{
				try
				{
					SendIcons?.Invoke(zones, new object[1] { 0L });
				}
				catch (Exception ex2)
				{
					Plugin.Log.LogWarning("Could not refresh location icons: " + ex2.Message);
				}
				MultiplayerNetwork.BroadcastTraderLocations();
				try
				{
					ZNet.instance.Save(sync: true);
					flag4 = true;
				}
				catch (Exception arg3)
				{
					Plugin.Log.LogError($"Could not save forced camp locations: {arg3}");
				}
			}
			if (added > 0)
			{
				try
				{
					CampWatchdog.RunNow();
				}
				catch (Exception)
				{
				}
			}
			string text2 = string.Format("ImmersiveTrader force: registered {0}/{1} missing locations ({2} explored, {3} unexplored); world save {4}. Complete prefabs appear when their zones load or reload.", added, missing.Count, exploredAdded, added - exploredAdded, flag4 ? "requested" : ((added > 0) ? "FAILED" : "unchanged"));
			if (lastResort > 0)
			{
				text2 += $" {lastResort} had no regular spot and took the flattest free place left; rough ground is levelled under them.";
			}
			if (optionalSites > 0)
			{
				text2 += $" {optionalSites} optional Mieteg sites were left out (minimum {10} reached).";
			}
			if (unresolved.Count > 0)
			{
				text2 = text2 + " Still missing: " + string.Join(", ", unresolved) + ".";
			}
			_running = false;
			_activeWorld = null;
			_autoSettled = true;
			_failure = string.Empty;
			text2 = text2 + " " + Status();
			Note(text2);
			Plugin.Log.LogInfo(text2);
			report(text2);
		}
		finally
		{
			_running = false;
			_activeWorld = null;
		}
	}

	private static IEnumerable<(int stage, float apart)> Passes(ZoneSystem.ZoneLocation location)
	{
		if (!TraderPlacementCheck.IsStarter(location))
		{
			for (int stage = 0; stage < 3; stage++)
			{
				yield return (stage: stage, apart: -1f);
			}
			yield break;
		}
		for (float apart = 1000f; apart >= 599.5f; apart -= 100f)
		{
			yield return (stage: 0, apart: apart);
		}
		yield return (stage: 1, apart: 600f);
		yield return (stage: 2, apart: 600f);
	}

	private static IEnumerable<Vector3> ForceCandidates(Vector2s[] generated, ZoneSystem.ZoneLocation location, System.Random random, float min, float max, int stage)
	{
		float target = Mathf.Clamp((location.m_minDistance + location.m_maxDistance) * 0.5f, min, max);
		foreach (Vector2s item in generated.OrderBy((Vector2s z) => Math.Abs(ZoneSystem.GetZonePos(z).magnitude - target)))
		{
			Vector3 centre = ZoneSystem.GetZonePos(item);
			if (!(centre.magnitude < min - 48f) && !(centre.magnitude > max + 48f))
			{
				yield return centre;
				for (int i = 0; i < 8; i++)
				{
					double num = ((double)i + 0.5) * Math.PI / 4.0;
					yield return centre + new Vector3((float)Math.Cos(num) * 16f, 0f, (float)Math.Sin(num) * 16f);
				}
			}
		}
		int attempts = stage switch
		{
			1 => 60000,
			0 => 30000,
			_ => 180000,
		};
		for (int i = 0; i < attempts; i++)
		{
			double num2 = random.NextDouble() * Math.PI * 2.0;
			double num3 = Math.Sqrt((double)(min * min) + random.NextDouble() * (double)(max * max - min * min));
			yield return new Vector3((float)(Math.Cos(num2) * num3), 0f, (float)(Math.Sin(num2) * num3));
		}
	}

	private static bool AcceptForcedPoint(ZoneSystem zones, ZoneSystem.ZoneLocation location, Vector3 point, int stage, float apart, out Vector3 accepted, out string reason)
	{
		accepted = point;
		reason = "none";
		WorldGenerator instance = WorldGenerator.instance;
		if ((location.m_biomeArea & instance.GetBiomeArea(ZoneSystem.GetZonePos(ZoneSystem.GetZone(point)))) == 0)
		{
			reason = "biome-area";
			return false;
		}
		if ((location.m_biome & instance.GetBiome(point)) == 0)
		{
			reason = "biome";
			return false;
		}
		point.y = instance.GetHeight(point.x, point.z, out var mask);
		float num = point.y - zones.m_waterLevel;
		if (num < location.m_minAltitude || num > location.m_maxAltitude)
		{
			reason = "altitude";
			return false;
		}
		if (location.m_inForest)
		{
			float forestFactor = WorldGenerator.GetForestFactor(point);
			if (forestFactor < location.m_forestTresholdMin || forestFactor > location.m_forestTresholdMax)
			{
				reason = "forest";
				return false;
			}
		}
		float num2 = ((stage == 0) ? location.m_maxTerrainDelta : Mathf.Max(location.m_maxTerrainDelta, Mathf.Min(20f, location.m_maxTerrainDelta * ((stage == 1) ? 1.5f : 2f))));
		instance.GetTerrainDelta(point, location.m_exteriorRadius, out var delta, out var _);
		if (delta < location.m_minTerrainDelta || delta > num2)
		{
			reason = "terrain-slope";
			return false;
		}
		if (stage == 0 && (mask.a <= location.m_minimumVegetation || mask.a >= location.m_maximumVegetation))
		{
			reason = "vegetation";
			return false;
		}
		float num3 = ((!(apart > 0f)) ? (stage switch
		{
			0 => location.m_minDistanceFromSimilar,
			1 => Mathf.Max(250f, location.m_minDistanceFromSimilar * 0.65f),
			_ => Mathf.Max(140f, location.m_exteriorRadius + 40f),
		}) : apart);
		float num4 = num3;
		if ((bool)HaveLocationNearby.Invoke(zones, new object[5]
		{
			location.m_prefab.m_assetID,
			location.m_group,
			point,
			num4,
			false
		}))
		{
			reason = "location-spacing/coast/lava";
			return false;
		}
		if (_baseZones.Contains(ZoneSystem.GetZone(point)))
		{
			reason = "player-base-zone";
			return false;
		}
		if (NearPlayerStructures(point, Mathf.Max(35f, location.m_exteriorRadius + 12f)))
		{
			reason = "player-structure";
			return false;
		}
		accepted = point;
		return true;
	}

	private static IEnumerator ComputeBaseZones()
	{
		HashSet<Vector2s> zones = new HashSet<Vector2s>();
		Dictionary<int, bool> pieces = new Dictionary<int, bool>();
		if (ObjectsById?.GetValue(ZDOMan.instance) is IDictionary dictionary && ZNetScene.instance != null)
		{
			List<ZDO> objects = new List<ZDO>(dictionary.Count);
			foreach (object value in dictionary.Values)
			{
				if (value is ZDO item)
				{
					objects.Add(item);
				}
			}
			for (int n = 0; n < objects.Count; n++)
			{
				if ((n + 1) % 4000 == 0)
				{
					yield return null;
				}
				try
				{
					AddBaseZones(objects[n], pieces, zones);
				}
				catch (Exception)
				{
				}
			}
		}
		_baseZones = zones;
		Plugin.Log.LogInfo($"Forced location search: {zones.Count} zones lie round a player base (they are used last).");
	}

	private static void AddBaseZones(ZDO zdo, Dictionary<int, bool> pieces, HashSet<Vector2s> zones)
	{
		if (zdo == null || !zdo.IsValid() || zdo.GetLong(ZDOVars.s_creator, 0L) == 0L)
		{
			return;
		}
		int prefab = zdo.GetPrefab();
		if (!pieces.TryGetValue(prefab, out var value))
		{
			GameObject prefab2 = ZNetScene.instance.GetPrefab(prefab);
			value = (pieces[prefab] = prefab2 != null && prefab2.GetComponent<Piece>() != null);
		}
		if (!value)
		{
			return;
		}
		Vector2s zone = ZoneSystem.GetZone(zdo.GetPosition());
		for (int i = -1; i <= 1; i++)
		{
			for (int j = -1; j <= 1; j++)
			{
				zones.Add(new Vector2s(zone.x + i, zone.y + j));
			}
		}
	}

	internal static void AutoForce(ZoneSystem zones)
	{
		if (_running || ZNet.instance == null || !ZNet.instance.IsServer() || !zones.LocationsGenerated || ZoneSystem.instance != zones)
		{
			return;
		}
		List<ZoneSystem.ZoneLocation> list = RegisteredLocations(zones);
		if (list.Count == 0)
		{
			return;
		}
		if (_autoWorld != zones)
		{
			_autoWorld = zones;
			_autoTries = 0;
			_autoNext = 0f;
			_autoSettled = false;
			_failure = string.Empty;
			try
			{
				Survey(zones, list);
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Camps: the survey of this save failed: " + ex.GetBaseException().Message);
			}
		}
		if (_autoSettled)
		{
			return;
		}
		List<string> list2 = (from location in list
			where IsCamp(location) && !HasInstance(zones, location.m_prefabName)
			select location.m_prefabName.Substring("ImmersiveTrader_Location_".Length)).ToList();
		int num = Enumerable.Count(list, (ZoneSystem.ZoneLocation location) => !IsCamp(location) && HasInstance(zones, location.m_prefabName));
		int num2 = Math.Min(10, Enumerable.Count(list, (ZoneSystem.ZoneLocation location) => !IsCamp(location)));
		if (list2.Count == 0 && num >= num2)
		{
			_autoSettled = true;
		}
		else if (_autoTries < 3 && !(Time.realtimeSinceStartup < _autoNext))
		{
			_autoTries++;
			_autoNext = Time.realtimeSinceStartup + 300f;
			string arg = ((list2.Count > 0) ? ("no place for the camps of " + string.Join(", ", list2)) : "") + ((list2.Count > 0 && num < num2) ? "; " : "") + ((num < num2) ? $"{num} Mieteg sites (at least {num2})" : "");
			Note($"this world has {arg}: the server searches (try {_autoTries}/{3})");
			string text = Start((string message) =>
			{
				Plugin.Log.LogWarning("Camps: " + message);
			});
			Plugin.Log.LogWarning($"Camps: this world has {arg}. The server places them by itself (nobody has to type a command; try {_autoTries}/{3}): " + text);
		}
	}

	internal static string SearchNote()
	{
		if (_running)
		{
			return $" (the server is placing the missing camps now, try {_autoTries}/{3})";
		}
		if (_failure.Length == 0)
		{
			return string.Empty;
		}
		string text = ((_failure.Length > 120) ? (_failure.Substring(0, 120) + "...") : _failure);
		if (_autoTries >= 3)
		{
			return $" (the search stopped on an error {_autoTries} times and gave up: {text})";
		}
		int num = Math.Max(1, (int)Math.Ceiling((_autoNext - Time.realtimeSinceStartup) / 60f));
		return $" (the search stopped on an error: {text}; try {_autoTries}/{3}, the next in about {num} min)";
	}

	private static IEnumerable<int> HashesOf(ZoneSystem.ZoneLocation location)
	{
		HashSet<int> hashSet = new HashSet<int>();
		try
		{
			string name = LocationPrefab.Name(location);
			if (!string.IsNullOrEmpty(name))
			{
				hashSet.Add(name.GetStableHashCode());
			}
		}
		catch (Exception)
		{
		}
		if (!string.IsNullOrEmpty(location.m_prefabName))
		{
			hashSet.Add(location.m_prefabName.GetStableHashCode());
		}
		return hashSet;
	}

	private static void Survey(ZoneSystem zones, List<ZoneSystem.ZoneLocation> registered)
	{
		List<ZoneSystem.ZoneLocation> list = registered.Where(IsCamp).ToList();
		Dictionary<int, ZoneSystem.ZoneLocation> dictionary = new Dictionary<int, ZoneSystem.ZoneLocation>();
		foreach (ZoneSystem.ZoneLocation item in list)
		{
			foreach (int item2 in HashesOf(item))
			{
				dictionary[item2] = item;
			}
		}
		Dictionary<ZoneSystem.ZoneLocation, Vector3> dictionary2 = new Dictionary<ZoneSystem.ZoneLocation, Vector3>();
		if (dictionary.Count > 0 && ObjectsById?.GetValue(ZDOMan.instance) is IDictionary dictionary3)
		{
			foreach (object value2 in dictionary3.Values)
			{
				if (value2 is ZDO zDO)
				{
					int num;
					try
					{
						num = zDO.GetInt(ZDOVars.s_location);
					}
					catch (Exception)
					{
						continue;
					}
					if (num != 0 && dictionary.TryGetValue(num, out var value) && !dictionary2.ContainsKey(value))
					{
						dictionary2[value] = zDO.GetPosition();
					}
				}
			}
		}
		int num2 = Enumerable.Count(list, (ZoneSystem.ZoneLocation camp) => HasInstance(zones, camp.m_prefabName));
		int num3 = 0;
		foreach (KeyValuePair<ZoneSystem.ZoneLocation, Vector3> item3 in dictionary2)
		{
			if (HasInstance(zones, item3.Key.m_prefabName))
			{
				continue;
			}
			Vector2s zone = ZoneSystem.GetZone(item3.Value);
			if (zones.m_locationInstances.ContainsKey(zone))
			{
				Plugin.Log.LogWarning($"Camps: {item3.Key.m_prefabName} stands at {item3.Value}, but another location holds that zone; it is not put back into the list.");
				continue;
			}
			try
			{
				RegisterOne.Invoke(zones, new object[3] { item3.Key, item3.Value, true });
			}
			catch (Exception ex2)
			{
				Plugin.Log.LogWarning("Camps: " + item3.Key.m_prefabName + " could not be put back into the list: " + ex2.GetBaseException().Message);
				continue;
			}
			if (HasInstance(zones, item3.Key.m_prefabName))
			{
				num3++;
				Plugin.Log.LogWarning($"Camps: {item3.Key.m_prefabName} stood at {item3.Value} with no place in this world's list: put back into the list where it stands (no second camp is made).");
			}
		}
		if (num3 > 0)
		{
			try
			{
				SendIcons?.Invoke(zones, new object[1] { 0L });
			}
			catch (Exception)
			{
			}
			try
			{
				MultiplayerNetwork.BroadcastTraderLocations();
			}
			catch (Exception)
			{
			}
			try
			{
				ZNet.instance.Save(sync: true);
			}
			catch (Exception arg)
			{
				Plugin.Log.LogError($"Could not save the camps put back into the list: {arg}");
			}
		}
		int num4 = Enumerable.Count(registered, (ZoneSystem.ZoneLocation location) => !IsCamp(location) && HasInstance(zones, location.m_prefabName));
		int num5 = Enumerable.Count(registered, (ZoneSystem.ZoneLocation location) => !IsCamp(location));
		string text = $"Camps in this save: {num2 + num3}/{list.Count} have a place in the list ({num2} were listed, {num3} put back), {dictionary2.Count} stand in the world; Mieteg sites {num4}/{num5}.";
		Note(text);
		if (num2 + num3 == list.Count && num4 >= Math.Min(10, num5))
		{
			Plugin.Log.LogInfo(text);
		}
		else
		{
			Plugin.Log.LogWarning(text);
		}
	}

	private static bool IsCamp(ZoneSystem.ZoneLocation location)
	{
		return location.m_prefabName.StartsWith("ImmersiveTrader_Location_", StringComparison.Ordinal);
	}

	private static int SiteCount(ZoneSystem zones)
	{
		return Enumerable.Count(zones.m_locationInstances.Values, (ZoneSystem.LocationInstance instance) => (instance.m_location?.m_prefabName ?? string.Empty).StartsWith("ImmersiveTrader_MietegSite_", StringComparison.Ordinal));
	}

	private static IEnumerator PlaceAnywhere(ZoneSystem zones, ZoneSystem.ZoneLocation location, Outcome outcome)
	{
		float target = ((location.m_maxDistance > 0f) ? ((location.m_minDistance + location.m_maxDistance) * 0.5f) : location.m_minDistance);
		Vector2s[] order = (from zone in WorldZones()
			orderby Math.Abs(ZoneSystem.GetZonePos(zone).magnitude - target)
			select zone).ToArray();
		yield return null;
		Dictionary<string, int> rejected = new Dictionary<string, int>(StringComparer.Ordinal);
		int checkedPoints = 0;
		for (int pass = 0; pass < 4; pass++)
		{
			bool anyBiome = pass % 2 == 1;
			bool strictBases = pass < 2;
			Vector3 best = default;
			float bestRoughness = float.MaxValue;
			int free = 0;
			int points = 0;
			Vector2s[] array = order;
			foreach (Vector2s vector2s in array)
			{
				if (!TraderCampSpacingPatch.ZoneFree(zones, vector2s, location))
				{
					continue;
				}
				Vector3 centre = ZoneSystem.GetZonePos(vector2s);
				for (int i = 0; i < 5; i++)
				{
					int num2 = points + 1;
					points = num2;
					if (num2 % 512 == 0)
					{
						yield return null;
					}
					Vector3 point = ((i == 0) ? centre : (centre + new Vector3((i < 3) ? 12f : (-12f), 0f, (i % 2 == 1) ? 12f : (-12f))));
					checkedPoints++;
					if (!AcceptAnywhere(zones, location, anyBiome, strictBases, ref point, out float roughness, out string reason))
					{
						rejected[reason] = ((!rejected.TryGetValue(reason, out var value)) ? 1 : (value + 1));
						continue;
					}
					free++;
					if (roughness < bestRoughness)
					{
						bestRoughness = roughness;
						best = point;
					}
				}
				if (free >= 40 || (free > 0 && bestRoughness <= location.m_maxTerrainDelta))
				{
					break;
				}
			}
			if (free != 0)
			{
				CampTakesPlace.Placing = location;
				try
				{
					RegisterOne.Invoke(zones, new object[3] { location, best, false });
				}
				finally
				{
					CampTakesPlace.Placing = null;
				}
				if (HasInstance(zones, location.m_prefabName))
				{
					outcome.Placed = true;
					outcome.Explored = IsGenerated(zones, ZoneSystem.GetZone(best));
					Plugin.Log.LogInfo(string.Format("Forced {0} at {1} as a last resort ({2}{3}, {4:0} m from the centre, ground span {5:0.#} m, best of {6} free places).", location.m_prefabName, best, anyBiome ? "any biome" : "own biome", strictBases ? "" : ", near a player base", Utils.LengthXZ(best), bestRoughness, free));
					yield break;
				}
			}
		}
		string arg = string.Join(", ", from entry in rejected.OrderByDescending((KeyValuePair<string, int> entry) => entry.Value).Take(6)
			select $"{entry.Key}={entry.Value}");
		Note("no free place in the whole world for " + location.m_prefabName);
		Plugin.Log.LogError($"No free place in the whole world for {location.m_prefabName}: {checkedPoints} points checked in four passes. Rejections: {arg}.");
	}

	private static Vector2s[] WorldZones()
	{
		if (_worldZones != null)
		{
			return _worldZones;
		}
		List<Vector2s> list = new List<Vector2s>();
		Vector2s zone = ZoneSystem.GetZone(new Vector3(9800f, 0f, 9800f));
		for (int i = -zone.x; i <= zone.x; i++)
		{
			for (int j = -zone.y; j <= zone.y; j++)
			{
				Vector2s vector2s = new Vector2s(i, j);
				if (ZoneSystem.GetZonePos(vector2s).magnitude < 9800f)
				{
					list.Add(vector2s);
				}
			}
		}
		return _worldZones = list.ToArray();
	}

	private static bool AcceptAnywhere(ZoneSystem zones, ZoneSystem.ZoneLocation location, bool anyBiome, bool strictBases, ref Vector3 point, out float roughness, out string reason)
	{
		roughness = 0f;
		reason = "none";
		WorldGenerator instance = WorldGenerator.instance;
		Heightmap.Biome biome = instance.GetBiome(point);
		bool num;
		if (!anyBiome)
		{
			num = (location.m_biome & biome) == 0;
		}
		else
		{
			if (biome != Heightmap.Biome.AshLands)
			{
				goto IL_0053;
			}
			num = (location.m_biome & biome) == 0;
		}
		if (num)
		{
			reason = "biome";
			return false;
		}
		goto IL_0053;
		IL_0053:
		point.y = instance.GetHeight(point.x, point.z);
		float num2 = point.y - zones.m_waterLevel;
		bool num3;
		if (!location.m_snapToWater)
		{
			num3 = num2 < 2f;
		}
		else
		{
			if (num2 < -8f)
			{
				goto IL_00a4;
			}
			num3 = num2 > -1f;
		}
		if (!num3)
		{
			if (ZoneSystem.IsLavaPreHeightmap(point, 0.25f) || !AshlandsCampPlacement.Accept(location.m_group, point))
			{
				reason = "lava";
				return false;
			}
			float num4 = Mathf.Max(5f, location.m_exteriorRadius);
			if (!location.m_snapToWater)
			{
				float num5 = Mathf.Min(num4, 30f) * 0.6f;
				for (int i = 0; i < 8; i++)
				{
					Vector3 vector = Quaternion.Euler(0f, (float)i * 45f, 0f) * Vector3.forward;
					if (instance.GetHeight(point.x + vector.x * num5, point.z + vector.z * num5) < zones.m_waterLevel + 0.5f)
					{
						reason = "shore";
						return false;
					}
				}
			}
			foreach (ZoneSystem.LocationInstance value in zones.m_locationInstances.Values)
			{
				ZoneSystem.ZoneLocation location2 = value.m_location;
				if (location2 != null && (!TraderCampSpacingPatch.IsCamp(location) || !TraderCampSpacingPatch.GivesWay(value)))
				{
					float num6 = ((location2.m_prefabName ?? string.Empty).StartsWith("ImmersiveTrader_", StringComparison.Ordinal) ? TraderCampSpacingPatch.LastResortGap(location, location2) : (num4 + location2.m_exteriorRadius + 8f));
					if (Utils.DistanceXZ(value.m_position, point) < num6)
					{
						reason = "other-location";
						return false;
					}
				}
			}
			if (strictBases && _baseZones.Contains(ZoneSystem.GetZone(point)))
			{
				reason = "player-base-zone";
				return false;
			}
			if (NearPlayerStructures(point, Mathf.Max(35f, location.m_exteriorRadius + 12f)))
			{
				reason = "player-structure";
				return false;
			}
			roughness = RoughGroundLeveling.Roughness(point, num4);
			return true;
		}
		goto IL_00a4;
		IL_00a4:
		reason = "water-or-altitude";
		return false;
	}

	private static bool NearPlayerStructures(Vector3 point, float radius)
	{
		if (ZDOMan.instance == null || ZNetScene.instance == null)
		{
			return true;
		}
		List<ZDO> list = new List<ZDO>();
		ZDOMan.instance.FindSectorObjects(ZoneSystem.GetZone(point), new SimulationDistance(1, 0), list);
		float num = radius * radius;
		foreach (ZDO item in list)
		{
			Vector3 position = item.GetPosition();
			float num2 = position.x - point.x;
			float num3 = position.z - point.z;
			if (!(num2 * num2 + num3 * num3 > num))
			{
				GameObject prefab = ZNetScene.instance.GetPrefab(item.GetPrefab());
				if (prefab == null)
				{
					return true;
				}
				if (prefab.GetComponent<Piece>() != null || prefab.GetComponent<Container>() != null || prefab.GetComponent<Ship>() != null || prefab.GetComponent<Player>() != null || prefab.name.IndexOf("terrain_comp", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return true;
				}
			}
		}
		return false;
	}

	internal static void Materialize(ZoneSystem zones, Vector2s zone, GameObject root)
	{
		if (_materializationWorld != zones)
		{
			FailedMaterialization.Clear();
			_materializationWorld = zones;
			_placementSaveQueued = false;
		}
		if (ZNet.instance == null || !ZNet.instance.IsServer() || root == null || !IsGenerated(zones, zone) || FailedMaterialization.Contains(zone) || !zones.m_locationInstances.TryGetValue(zone, out var value) || value.m_placed || !value.m_location.m_prefabName.StartsWith("ImmersiveTrader_", StringComparison.Ordinal))
		{
			return;
		}
		try
		{
			IList list = ClearAreas.GetValue(zones) as IList;
			List<GameObject> list2 = SpawnedObjects.GetValue(zones) as List<GameObject>;
			Heightmap componentInChildren = root.GetComponentInChildren<Heightmap>();
			if (list == null || list2 == null || componentInChildren == null)
			{
				Plugin.Log.LogWarning($"Could not place {value.m_location.m_prefabName} in zone {zone}: the game's zone data was not found (clear areas {list != null}, spawned list {list2 != null}, ground {componentInChildren != null}).");
				return;
			}
			list.Clear();
			list2.Clear();
			PlaceOne.Invoke(zones, new object[7]
			{
				zone,
				ZoneSystem.GetZonePos(zone),
				root.transform,
				componentInChildren,
				list,
				ZoneSystem.SpawnMode.Full,
				list2
			});
			if (zones.m_locationInstances.TryGetValue(zone, out var value2) && value2.m_placed)
			{
				Plugin.Log.LogInfo($"Materialized forced location {value.m_location.m_prefabName} in generated zone {zone}.");
				if (!_placementSaveQueued)
				{
					_placementSaveQueued = true;
					zones.StartCoroutine(SaveMaterializedLocations(zones));
				}
			}
			else
			{
				Plugin.Log.LogWarning($"Forced location {value.m_location.m_prefabName} was not marked placed after zone spawn {zone}.");
			}
		}
		catch (Exception arg)
		{
			FailedMaterialization.Add(zone);
			Plugin.Log.LogError($"Could not materialize forced location in zone {zone}; will not retry blindly: {arg}");
		}
	}

	private static IEnumerator SaveMaterializedLocations(ZoneSystem zones)
	{
		yield return null;
		_placementSaveQueued = false;
		if (ZoneSystem.instance != zones || ZNet.instance == null || !ZNet.instance.IsServer())
		{
			yield break;
		}
		try
		{
			ZNet.instance.Save(sync: true);
		}
		catch (Exception arg)
		{
			Plugin.Log.LogError($"Could not save materialized camps: {arg}");
		}
	}
}
