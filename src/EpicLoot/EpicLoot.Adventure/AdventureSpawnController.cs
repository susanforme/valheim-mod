using System;
using System.Collections;
using System.Collections.Generic;
using EpicLoot.Biomes;
using EpicLoot.Data;
using Jotunn.Managers;
using UnityEngine;

namespace EpicLoot.Adventure;

internal class AdventureSpawnController : MonoBehaviour
{
	private enum PlacementTier
	{
		Clear,
		NearWard,
		InsideWard,
		Fallback
	}

	private enum Rejection
	{
		ZoneNotLoaded,
		WrongBiome,
		NoFloor,
		Obstructed,
		Underwater,
		Lava,
		Count
	}

	private enum PlacementStage
	{
		NotStarted,
		WaitingForIndex,
		WaitingForArea,
		Searching,
		Spawning
	}

	private struct Candidate
	{
		public Vector3 Position;

		public bool Usable;

		public PlacementTier Tier;

		public PrivateArea Ward;

		public int Penalty;
	}

	internal const string PrefabName = "EL_SpawnController";

	internal static readonly int PrefabHash = "EL_SpawnController".GetStableHashCode();

	internal const string BountyKey = "bount_spawn";

	internal const string TreasureKey = "treasure_spawn";

	internal const string PlacedKey = "placed";

	internal const string SpawnPointKey = "spawnPoint";

	private const string IsBountyKey = "isBounty";

	private const string SearchingKey = "searchingForSpawn";

	internal static readonly Vector3 UnsetSpawnPoint = new Vector3(1f, 1f, 1f);

	internal const float OverdueSeconds = 30f;

	protected ZNetView zNetView;

	private const float MissingPrefabRetrySeconds = 30f;

	private const float IndexWaitTimeoutSeconds = 10f;

	private const float AreaPollSeconds = 0.25f;

	private const int MaxCandidates = 200;

	private const int CandidatesPerFrame = 10;

	private const float SearchRadiusFraction = 0.8f;

	private const float MaxMinionSpread = 4f;

	private bool reportedMissingPrefab;

	private string missingPrefab;

	private float nextSearchTime;

	private bool startedPlacement;

	private float ownedSeconds;

	private bool reportedOverdue;

	private PlacementStage stage;

	private float searchStartTime;

	private float areaReadyTime;

	private Vector3 searchCentre;

	private int candidatesTried;

	private readonly int[] rejections = new int[6];

	private int nearWardCandidates;

	private int insideWardCandidates;

	private PlacementTier placedTier;

	private PrivateArea placedWard;

	private float placedDistance;

	private static readonly List<ZDO> ZoneObjectsScratch = new List<ZDO>();

	private readonly Dictionary<Vector2s, bool> zoneReadyCache = new Dictionary<Vector2s, bool>();

	private BountyInfo defaultBounty = new BountyInfo();

	private TreasureMapChestInfo defaultTreasure = new TreasureMapChestInfo();

	public float StartingHeight = 1000f;

	private BountyInfoZNetProperty bounty { get; set; }

	private TreasureMapChestInfoZNetProperty treasure { get; set; }

	private BoolZNetProperty placed { get; set; }

	private BoolZNetProperty searchingForSpawn { get; set; }

	private Vector3ZNetProperty spawnPoint { get; set; }

	private BoolZNetProperty isBounty { get; set; }

	public void Awake()
	{
		if (!gameObject.TryGetComponent<ZNetView>(out zNetView))
		{
			gameObject.AddComponent<ZNetView>();
			zNetView = gameObject.GetComponent<ZNetView>();
			zNetView.m_persistent = true;
		}
		if ((bool)zNetView)
		{
			bounty = new BountyInfoZNetProperty("bount_spawn", zNetView, defaultBounty);
			treasure = new TreasureMapChestInfoZNetProperty("treasure_spawn", zNetView, defaultTreasure);
			isBounty = new BoolZNetProperty("isBounty", zNetView, defaultValue: false);
			placed = new BoolZNetProperty("placed", zNetView, defaultValue: false);
			searchingForSpawn = new BoolZNetProperty("searchingForSpawn", zNetView, defaultValue: false);
			spawnPoint = new Vector3ZNetProperty("spawnPoint", zNetView, UnsetSpawnPoint);
		}
	}

	public void Update()
	{
		if (!zNetView || !zNetView.IsValid() || !zNetView.IsOwner())
		{
			return;
		}
		if (placed.Get())
		{
			ZNetScene.instance.Destroy(gameObject);
			return;
		}
		CheckOverdue();
		if (Time.time < nextSearchTime)
		{
			return;
		}
		if (!startedPlacement)
		{
			EpicLoot.Log("Starting search for valid spawn location...");
			searchingForSpawn.Set(value: true);
			startedPlacement = true;
			BountyInfo bountyInfo = bounty.Get();
			if (bountyInfo.PlayerID != 0L)
			{
				StartCoroutine(DeterminespawnPoint(GetCircleCentre(bountyInfo.Position, bountyInfo.MinimapCircleOffset), bountyInfo.Biome, WaterPlacement.Surface));
			}
			TreasureMapChestInfo treasureMapChestInfo = treasure.Get();
			if (treasureMapChestInfo.PlayerID != 0L)
			{
				StartCoroutine(DeterminespawnPoint(GetCircleCentre(treasureMapChestInfo.Position, treasureMapChestInfo.MinimapCircleOffset), treasureMapChestInfo.Biome, WaterPlacement.Seabed));
			}
		}
		if (!searchingForSpawn.Get() || !(spawnPoint.Get() == UnsetSpawnPoint))
		{
			stage = PlacementStage.Spawning;
			if (isBounty.Get())
			{
				SpawnBountyTargets(bounty.Get());
			}
			else
			{
				SpawnChest(treasure.Get());
			}
			if (placed.Get())
			{
				ZNetScene.instance.Destroy(gameObject);
			}
		}
	}

	internal static void CreateForBounty(BountyInfo bountyInfo, Vector3 position)
	{
		AdventureSpawnController adventureSpawnController = Create(position);
		adventureSpawnController.SetBounty(bountyInfo);
		adventureSpawnController.SetIsBounty();
	}

	internal static void CreateForTreasure(TreasureMapChestInfo treasureInfo, Vector3 position)
	{
		Create(position).SetTreasure(treasureInfo);
	}

	private static AdventureSpawnController Create(Vector3 position)
	{
		Quaternion rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
		return UnityEngine.Object.Instantiate(PrefabManager.Instance.GetPrefab("EL_SpawnController"), position, rotation).GetComponent<AdventureSpawnController>();
	}

	public void SetBounty(BountyInfo bountyInfo)
	{
		bounty.ForceSet(bountyInfo);
	}

	public void SetIsBounty()
	{
		isBounty.ForceSet(value: true);
	}

	public void SetTreasure(TreasureMapChestInfo treasureInfo)
	{
		treasure.ForceSet(treasureInfo);
	}

	internal static Vector3 GetCircleCentre(Vector3 position, Vector3 minimapCircleOffset)
	{
		return position + minimapCircleOffset;
	}

	private void SpawnBountyTargets(BountyInfo bounty)
	{
		Vector3 vector = spawnPoint.Get();
		List<(GameObject, bool)> list = new List<(GameObject, bool)>();
		if (!bounty.Slain)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(bounty.Target.MonsterID);
			if (prefab == null)
			{
				ReportMissingPrefab("target", bounty.ID, bounty.Target.MonsterID);
				return;
			}
			list.Add((prefab, false));
		}
		foreach (BountyTargetInfo add in bounty.Adds)
		{
			for (int i = 0; i < add.Count; i++)
			{
				GameObject prefab2 = ZNetScene.instance.GetPrefab(add.MonsterID);
				if (prefab2 == null)
				{
					ReportMissingPrefab("add", bounty.ID, add.MonsterID);
					return;
				}
				list.Add((prefab2, true));
			}
		}
		string text = (bounty.Slain ? ("bounty minions of '" + bounty.Target.MonsterID + "'") : ("bounty target '" + bounty.Target.MonsterID + "'"));
		if (list.Count == 0)
		{
			EpicLoot.LogForce("Adventure " + text + " (" + BiomeDataManager.GetName(bounty.Biome) + ") had nothing left to spawn.");
			placed.ForceSet(value: true);
			return;
		}
		bool flag = WorldBiomeIndex.IsOpenWater(bounty.Biome);
		float num = Mathf.Clamp(MinimapController.AreaRadius * 0.19999999f, 0f, 4f);
		List<ZDO> placedZdos = new List<ZDO>(list.Count);
		foreach (var item3 in list)
		{
			GameObject item = item3.Item1;
			bool item2 = item3.Item2;
			Vector3 vector2 = vector;
			if (item2 && num > 0f)
			{
				Vector2 vector3 = UnityEngine.Random.insideUnitCircle * num;
				vector2.x += vector3.x;
				vector2.z += vector3.y;
				if (!flag && ZoneSystem.instance.FindFloor(vector2 + Vector3.up * 2f, out var height))
				{
					vector2.y = height;
				}
			}
			if (flag && item.TryGetComponent<Character>(out var component))
			{
				vector2.y = ZoneSystem.instance.m_waterLevel - component.m_swimDepth;
			}
			GameObject gameObject = UnityEngine.Object.Instantiate(item, vector2, Quaternion.identity);
			gameObject.AddComponent<BountyTarget>().Initialize(bounty, item.name, item2);
			AddPlacedZdo(gameObject, placedZdos);
		}
		AdventureSpawnSaveMarker.MarkPlaced(placedZdos);
		LogPlacement(text, bounty.Biome);
		placed.ForceSet(value: true);
	}

	private void SpawnChest(TreasureMapChestInfo treasure)
	{
		Vector3 p = spawnPoint.Get();
		GameObject prefab = ZNetScene.instance.GetPrefab("loot_chest_stone");
		ZoneSystem.instance.GetGroundData(ref p, out var normal, out var _, out var _, out var _);
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, p, Quaternion.FromToRotation(Vector3.up, normal));
		TreasureMapChest treasureMapChest = gameObject.AddComponent<TreasureMapChest>();
		Piece component = gameObject.GetComponent<Piece>();
		if (component != null)
		{
			component.m_primaryTarget = false;
			component.m_randomTarget = false;
			component.m_targetNonPlayerBuilt = false;
		}
		treasureMapChest.Setup(treasure.PlayerID, treasure.Biome, treasure.Interval);
		List<ZDO> placedZdos = new List<ZDO>(1);
		AddPlacedZdo(gameObject, placedZdos);
		AdventureSpawnSaveMarker.MarkPlaced(placedZdos);
		LogPlacement("treasure chest", treasure.Biome);
		placed.ForceSet(value: true);
	}

	private static void AddPlacedZdo(GameObject placedObject, List<ZDO> placedZdos)
	{
		if (placedObject.TryGetComponent<ZNetView>(out var component) && component.GetZDO() != null)
		{
			placedZdos.Add(component.GetZDO());
		}
	}

	private void LogPlacement(string what, Heightmap.Biome biome)
	{
		string text = BiomeDataManager.GetName(biome);
		if (searchStartTime <= 0f)
		{
			EpicLoot.LogForce("Adventure " + what + " (" + text + ") placed at a spawn point chosen earlier.");
		}
		else
		{
			EpicLoot.LogForce($"Adventure {what} ({text}) placed after {Time.time - searchStartTime:0.0}s: " + $"area wait {areaReadyTime - searchStartTime:0.0}s, {candidatesTried} spots tried " + $"({DescribeRejections()}), {placedDistance:0}m from the circle's centre, {DescribeTier()}.");
		}
	}

	private string DescribeTier()
	{
		string text = AdventureWardCheck.DescribeWard(placedWard);
		return placedTier switch
		{
			PlacementTier.Clear => "clear of wards",
			PlacementTier.NearWard => "near a ward but outside its protected area, as nothing clear of wards was available (ward " + text + ")",
			PlacementTier.InsideWard => "inside a ward's protected area, as nothing outside one was available (ward " + text + ")",
			_ => "on the least-bad spot in the circle, as none met the placement rules",
		};
	}

	private string DescribeRejections()
	{
		List<string> parts = new List<string>();
		Add(rejections[0], "in unloaded zones");
		Add(rejections[1], "outside the biome");
		Add(rejections[2], "with no floor");
		Add(rejections[3], "obstructed");
		Add(rejections[4], "underwater");
		Add(rejections[5], "on lava");
		Add(nearWardCandidates, "near a ward");
		Add(insideWardCandidates, "inside a ward");
		if (parts.Count != 0)
		{
			return string.Join(", ", parts);
		}
		return "none rejected";
		void Add(int count, string label)
		{
			if (count > 0)
			{
				parts.Add($"{count} {label}");
			}
		}
	}

	private void CheckOverdue()
	{
		ownedSeconds += Time.deltaTime;
		if (!reportedOverdue && !(ownedSeconds < 30f))
		{
			reportedOverdue = true;
			string arg;
			if (ZNet.instance.IsDedicated())
			{
				arg = "dedicated server";
			}
			else
			{
				arg = (ZNet.instance.IsServer() ? "host" : "client");
			}
			EpicLoot.LogWarningForce(DescribeSpawn(isBounty.Get() ? bounty.Get() : null, treasure.Get()) + " has not " + $"been placed after this {arg} owned its spawner for {ownedSeconds:0}s: {DescribeStage()}.");
		}
	}

	internal static string DescribeSpawn(BountyInfo bountyInfo, TreasureMapChestInfo treasureInfo)
	{
		if (bountyInfo != null)
		{
			return "Adventure bounty target '" + bountyInfo.Target.MonsterID + "' (" + BiomeDataManager.GetName(bountyInfo.Biome) + ", " + bountyInfo.ID + ")";
		}
		return $"Adventure treasure chest ({BiomeDataManager.GetName(treasureInfo.Biome)}, interval {treasureInfo.Interval})";
	}

	private string DescribeStage()
	{
		switch (stage)
		{
		case PlacementStage.WaitingForIndex:
			return $"waiting for the world biome index (state {WorldBiomeIndex.State})";
		case PlacementStage.WaitingForArea:
			return "waiting for the area around the map circle to load - " + DescribeUnsettledArea(searchCentre);
		case PlacementStage.Searching:
			return $"still searching the circle, {candidatesTried} spots tried ({DescribeRejections()})";
		case PlacementStage.Spawning:
			if (missingPrefab == null)
			{
				return "a spot was chosen, but the spawn has not completed";
			}
			return "a spot was chosen, but the creature prefab '" + missingPrefab + "' does not exist";
		default:
			return "the search has not started";
		}
	}

	internal IEnumerator DeterminespawnPoint(Vector3 circleCentre, Heightmap.Biome biome, WaterPlacement waterPlacement = WaterPlacement.Reject)
	{
		searchStartTime = Time.time;
		searchCentre = circleCentre;
		candidatesTried = 0;
		Array.Clear(rejections, 0, rejections.Length);
		nearWardCandidates = 0;
		insideWardCandidates = 0;
		zoneReadyCache.Clear();
		stage = PlacementStage.WaitingForIndex;
		WorldBiomeIndex.EnsureBuilt();
		float indexDeadline = Time.unscaledTime + 10f;
		while (WorldBiomeIndex.State == BiomeIndexState.Building && Time.unscaledTime < indexDeadline)
		{
			yield return null;
			if (!StillOwner())
			{
				AbandonSearch();
				yield break;
			}
		}
		stage = PlacementStage.WaitingForArea;
		while (!IsAreaSettled(circleCentre))
		{
			yield return new WaitForSeconds(0.25f);
			if (!StillOwner())
			{
				AbandonSearch();
				yield break;
			}
		}
		yield return null;
		if (!StillOwner())
		{
			AbandonSearch();
			yield break;
		}
		areaReadyTime = Time.time;
		zoneReadyCache.Clear();
		stage = PlacementStage.Searching;
		float searchRadius = MinimapController.AreaRadius * 0.8f;
		float wardBuffer = Mathf.Max(0f, AdventureDataManager.Config.TreasureMap.MinimapAreaRadius);
		float waterSurface = ZoneSystem.instance.m_waterLevel;
		bool spawnInOpenWater = WorldBiomeIndex.IsOpenWater(biome) && waterPlacement != WaterPlacement.Reject;
		bool haveUsable = false;
		Candidate best = default;
		bool haveFallback = false;
		Candidate fallback = default;
		int candidatesThisFrame = 0;
		for (int attempt = 0; attempt < 200; attempt++)
		{
			int num = candidatesThisFrame + 1;
			candidatesThisFrame = num;
			if (num >= 10)
			{
				candidatesThisFrame = 0;
				yield return null;
				if (!StillOwner())
				{
					AbandonSearch();
					yield break;
				}
			}
			float num2 = Mathf.Sqrt(UnityEngine.Random.value) * searchRadius;
			float f = UnityEngine.Random.Range(0f, UnityEngine.Mathf.PI * 2f);
			Vector3 sample = circleCentre + new Vector3(Mathf.Cos(f) * num2, 0f, Mathf.Sin(f) * num2);
			Candidate candidate = EvaluateCandidate(sample, biome, spawnInOpenWater, waterSurface, wardBuffer);
			if (candidate.Usable)
			{
				if (!haveUsable || candidate.Tier < best.Tier)
				{
					best = candidate;
					haveUsable = true;
				}
				if (candidate.Tier == PlacementTier.Clear)
				{
					break;
				}
			}
			else if (!haveUsable && (!haveFallback || candidate.Penalty < fallback.Penalty))
			{
				fallback = candidate;
				haveFallback = true;
			}
		}
		Candidate candidate2;
		if (haveUsable)
		{
			candidate2 = best;
		}
		else
		{
			Candidate candidate3 = EvaluateCandidate(circleCentre, biome, spawnInOpenWater, waterSurface, wardBuffer);
			candidate2 = ((!candidate3.Usable && haveFallback && candidate3.Penalty > fallback.Penalty) ? fallback : candidate3);
			if (!candidate2.Usable)
			{
				candidate2.Tier = PlacementTier.Fallback;
				candidate2.Ward = null;
			}
		}
		Vector3 position = candidate2.Position;
		if (spawnInOpenWater && waterPlacement == WaterPlacement.Surface)
		{
			position.y = waterSurface;
		}
		if (position.y >= StartingHeight - 1f)
		{
			position.y = 400f;
		}
		placedTier = candidate2.Tier;
		placedWard = candidate2.Ward;
		placedDistance = Utils.DistanceXZ(circleCentre, position);
		EpicLoot.Log($"Selected Spawn point X {position.x}, Y {position.y}, Z {position.z}");
		stage = PlacementStage.Spawning;
		spawnPoint.ForceSet(position);
	}

	private Candidate EvaluateCandidate(Vector3 sample, Heightmap.Biome biome, bool spawnInOpenWater, float waterSurface, float wardBuffer)
	{
		candidatesTried++;
		Candidate result = new Candidate
		{
			Position = sample,
			Penalty = int.MaxValue
		};
		if (!IsCandidateZoneReady(ZoneSystem.GetZone(sample)))
		{
			rejections[0]++;
			return result;
		}
		ZoneSystem.instance.GetGroundData(ref sample, out var _, out var biome2, out var _, out var hmap);
		if (hmap == null)
		{
			rejections[0]++;
			return result;
		}
		result.Position = sample;
		float y = sample.y;
		Rejection? firstFailure = null;
		int penalty = 0;
		if (biome2 != biome)
		{
			Fail(Rejection.WrongBiome, 2);
		}
		if (ZoneSystem.instance.FindFloor(new Vector3(sample.x, y + 100f, sample.z), out var height))
		{
			float num = height - y;
			if (num > 0.5f)
			{
				Fail(Rejection.Obstructed, 4);
			}
			else if (num > 0f)
			{
				result.Position.y = height;
			}
		}
		else
		{
			Fail(Rejection.NoFloor, 4);
		}
		if (!spawnInOpenWater && result.Position.y < waterSurface - 1f)
		{
			Fail(Rejection.Underwater, 3);
		}
		if (biome == Heightmap.Biome.AshLands && hmap.GetVegetationMask(result.Position) > 0.45f)
		{
			Fail(Rejection.Lava, 8);
		}
		if (firstFailure.HasValue)
		{
			rejections[(int)firstFailure.Value]++;
			result.Penalty = penalty;
			return result;
		}
		result.Usable = true;
		result.Penalty = 0;
		switch (AdventureWardCheck.GetWardProximity(result.Position, wardBuffer, out result.Ward))
		{
		case WardProximity.InsideWard:
			result.Tier = PlacementTier.InsideWard;
			insideWardCandidates++;
			break;
		case WardProximity.NearWard:
			result.Tier = PlacementTier.NearWard;
			nearWardCandidates++;
			break;
		default:
			result.Tier = PlacementTier.Clear;
			break;
		}
		return result;
		void Fail(Rejection reason, int cost)
		{
			Rejection valueOrDefault = firstFailure.GetValueOrDefault();
			if (!firstFailure.HasValue)
			{
				valueOrDefault = reason;
				firstFailure = valueOrDefault;
			}
			penalty += cost;
		}
	}

	private bool StillOwner()
	{
		if (zNetView != null && zNetView.IsValid())
		{
			return zNetView.IsOwner();
		}
		return false;
	}

	private void AbandonSearch()
	{
		EpicLoot.Log("Adventure spawner changed owner mid-search; leaving the search to the new owner.");
		startedPlacement = false;
		stage = PlacementStage.NotStarted;
	}

	private bool IsAreaSettled(Vector3 point)
	{
		if (ZNet.instance.IsDedicated())
		{
			return ZNetScene.instance.IsAreaReady(point);
		}
		Vector2s zone = ZoneSystem.GetZone(point);
		if (!IsZoneInLocalNearArea(zone))
		{
			return false;
		}
		for (int i = zone.y - 1; i <= zone.y + 1; i++)
		{
			for (int j = zone.x - 1; j <= zone.x + 1; j++)
			{
				Vector2s zone2 = new Vector2s(j, i);
				if (IsZoneInLocalNearArea(zone2) && !IsZoneInstantiated(zone2))
				{
					return false;
				}
			}
		}
		return true;
	}

	private static string DescribeUnsettledArea(Vector3 point)
	{
		Vector2s zone = ZoneSystem.GetZone(point);
		bool flag = ZNet.instance.IsDedicated();
		if (!flag && !IsZoneInLocalNearArea(zone))
		{
			float num = Utils.DistanceXZ(ZNet.instance.GetReferencePosition(), point);
			return $"the circle's zone {DescribeZone(zone)} is outside this client's simulation area, {num:0}m away";
		}
		List<string> list = new List<string>();
		for (int i = zone.y - 1; i <= zone.y + 1; i++)
		{
			for (int j = zone.x - 1; j <= zone.x + 1; j++)
			{
				Vector2s vector2s = new Vector2s(j, i);
				if (flag || IsZoneInLocalNearArea(vector2s))
				{
					ZDO waitingOn;
					if (!ZoneSystem.instance.IsZoneLoaded(vector2s))
					{
						list.Add("zone " + DescribeZone(vector2s) + " not loaded");
					}
					else if (TryFindUninstantiatedObject(vector2s, out waitingOn))
					{
						GameObject prefab = ZNetScene.instance.GetPrefab(waitingOn.GetPrefab());
						string arg = ((prefab != null) ? prefab.name : waitingOn.GetPrefab().ToString());
						list.Add($"zone {DescribeZone(vector2s)} still creating '{arg}' ({waitingOn.m_uid})");
					}
				}
			}
		}
		if (list.Count != 0)
		{
			return string.Join(", ", list);
		}
		return "it has just finished loading";
	}

	private static string DescribeZone(Vector2s zone)
	{
		return $"({zone.x}, {zone.y})";
	}

	private bool IsCandidateZoneReady(Vector2s zone)
	{
		if (ZNet.instance.IsDedicated())
		{
			return true;
		}
		if (!zoneReadyCache.TryGetValue(zone, out var value))
		{
			value = IsZoneInLocalNearArea(zone) && IsZoneInstantiated(zone);
			zoneReadyCache[zone] = value;
		}
		return value;
	}

	internal static bool IsZoneInLocalNearArea(Vector2s zone)
	{
		Vector2s zone2 = ZoneSystem.GetZone(ZNet.instance.GetReferencePosition());
		SimulationDistance syncedSimulationDistance = ZNet.instance.GetSyncedSimulationDistance();
		int nearSimulationDistance = syncedSimulationDistance.NearSimulationDistance;
		int num = Mathf.Max(Mathf.Abs(zone.x - zone2.x), Mathf.Abs(zone.y - zone2.y));
		if (num == 0)
		{
			return true;
		}
		if (num <= nearSimulationDistance)
		{
			if (!syncedSimulationDistance.IsClassic)
			{
				return ZoneSystem.instance.ZonesWithinRadius(zone2, zone, nearSimulationDistance);
			}
			return true;
		}
		return false;
	}

	internal static bool IsZoneInstantiated(Vector2s zone)
	{
		ZDO waitingOn;
		if (ZoneSystem.instance.IsZoneLoaded(zone))
		{
			return !TryFindUninstantiatedObject(zone, out waitingOn);
		}
		return false;
	}

	private static bool TryFindUninstantiatedObject(Vector2s zone, out ZDO waitingOn)
	{
		waitingOn = null;
		ZoneObjectsScratch.Clear();
		ZDOMan.instance.FindSectorObjects(zone, new SimulationDistance(0, 0), ZoneObjectsScratch);
		foreach (ZDO item in ZoneObjectsScratch)
		{
			if (ZNetScene.instance.IsPrefabZDOValid(item) && !ZNetScene.instance.HaveInstance(item))
			{
				waitingOn = item;
				break;
			}
		}
		ZoneObjectsScratch.Clear();
		return waitingOn != null;
	}

	private void ReportMissingPrefab(string role, string bountyId, string monsterId)
	{
		missingPrefab = monsterId;
		if (!reportedMissingPrefab)
		{
			reportedMissingPrefab = true;
			EpicLoot.LogError("Could not find prefab for bounty " + role + "! BountyID: " + bountyId + ", MonsterID: " + monsterId + ". This bounty cannot spawn until that prefab exists again (is the mod that adds it still installed?). Retrying occasionally.");
		}
		nextSearchTime = Time.time + 30f;
	}

	internal static bool TryReadBounty(ZDO zdo, out BountyInfo bountyInfo)
	{
		return ZdoPackedData.TryDecode(zdo.GetByteArray("bount_spawn"), BountyInfo.FromPackage, out bountyInfo);
	}

	internal static bool TryReadTreasure(ZDO zdo, out TreasureMapChestInfo treasureInfo)
	{
		return ZdoPackedData.TryDecode(zdo.GetByteArray("treasure_spawn"), TreasureMapChestInfo.FromPackage, out treasureInfo);
	}
}
