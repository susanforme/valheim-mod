using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.Adventure;

internal class AdventureSpawnWatchdog : MonoBehaviour
{
	private sealed class Watch
	{
		public float ArrivedAt = -1f;

		public float ReportedAt = -1f;

		public bool Resolved;

		public bool Recovered;

		public bool DeferralLogged;
	}

	private struct Snapshot
	{
		public ZDO Spawner;

		public int Creatures;

		public bool ChestFound;

		public bool Placed
		{
			get
			{
				if (Creatures <= 0)
				{
					return ChestFound;
				}
				return true;
			}
		}
	}

	private const float PulseSeconds = 5f;

	private const float ArrivalMargin = 16f;

	private static readonly int BountyIdHash = "BountyID".GetStableHashCode();

	private static readonly int ChestBiomeHash = "TreasureMapChest.Biome".GetStableHashCode();

	private static readonly int ChestIntervalHash = "TreasureMapChest.Interval".GetStableHashCode();

	private static readonly int SpawnPointHash = "spawnPoint".GetStableHashCode();

	private static AdventureSpawnWatchdog _instance;

	private readonly Dictionary<string, Watch> _watches = new Dictionary<string, Watch>();

	private readonly HashSet<string> _activeKeys = new HashSet<string>();

	private readonly List<string> _staleKeys = new List<string>();

	private readonly List<ZDO> _zdoScratch = new List<ZDO>();

	private ZNet _trackedNet;

	internal static void Create()
	{
		if (!(_instance != null))
		{
			GameObject gameObject = new GameObject("EL_AdventureSpawnWatchdog");
			Object.DontDestroyOnLoad(gameObject);
			gameObject.AddComponent<AdventureSpawnWatchdog>();
		}
	}

	[UsedImplicitly]
	private void Awake()
	{
		_instance = this;
		InvokeRepeating("Pulse", 5f, 5f);
	}

	[UsedImplicitly]
	private void Pulse()
	{
		if (ZNet.instance != _trackedNet)
		{
			_trackedNet = ZNet.instance;
			_watches.Clear();
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || ZNet.instance == null || ZDOMan.instance == null || ZoneSystem.instance == null || ZNetScene.instance == null || !EpicLoot.IsAdventureModeEnabled())
		{
			return;
		}
		AdventureSaveData adventureSaveData = localPlayer.GetAdventureSaveData();
		if (adventureSaveData == null)
		{
			return;
		}
		long playerID = localPlayer.GetPlayerID();
		Vector3 position = localPlayer.transform.position;
		float arrivalRadius = MinimapController.AreaRadius + 16f;
		_activeKeys.Clear();
		foreach (BountyInfo bounty in adventureSaveData.Bounties)
		{
			if (bounty.State == BountyState.InProgress)
			{
				string text = "bounty:" + bounty.ID;
				_activeKeys.Add(text);
				Vector3 circleCentre = AdventureSpawnController.GetCircleCentre(bounty.Position, bounty.MinimapCircleOffset);
				Check(text, circleCentre, position, arrivalRadius, bounty, null, playerID);
			}
		}
		foreach (TreasureMapChestInfo treasureMap in adventureSaveData.TreasureMaps)
		{
			if (treasureMap.State == TreasureMapState.Purchased)
			{
				string text2 = $"treasure:{treasureMap.Interval}:{treasureMap.Biome}";
				_activeKeys.Add(text2);
				Vector3 circleCentre2 = AdventureSpawnController.GetCircleCentre(treasureMap.Position, treasureMap.MinimapCircleOffset);
				Check(text2, circleCentre2, position, arrivalRadius, null, treasureMap, playerID);
			}
		}
		if (_watches.Count <= _activeKeys.Count)
		{
			return;
		}
		_staleKeys.Clear();
		foreach (string key in _watches.Keys)
		{
			if (!_activeKeys.Contains(key))
			{
				_staleKeys.Add(key);
			}
		}
		foreach (string staleKey in _staleKeys)
		{
			_watches.Remove(staleKey);
		}
	}

	private void Check(string key, Vector3 centre, Vector3 playerPosition, float arrivalRadius, BountyInfo bounty, TreasureMapChestInfo map, long playerID)
	{
		if (!_watches.TryGetValue(key, out var value))
		{
			value = new Watch();
			_watches[key] = value;
		}
		if (value.Resolved)
		{
			return;
		}
		if (Utils.DistanceXZ(playerPosition, centre) > arrivalRadius)
		{
			value.ArrivedAt = -1f;
			return;
		}
		if (value.ArrivedAt < 0f)
		{
			value.ArrivedAt = Time.time;
		}
		float num = Time.time - value.ArrivedAt;
		bool flag = value.ReportedAt >= 0f;
		if (!flag && num < 30f)
		{
			return;
		}
		Snapshot snapshot = TakeSnapshot(centre, bounty, map, playerID);
		if (snapshot.Placed)
		{
			value.Resolved = true;
			if (flag)
			{
				EpicLoot.LogForce(AdventureSpawnController.DescribeSpawn(bounty, map) + " is now here, " + $"{Time.time - value.ReportedAt:0}s after it was reported missing.");
			}
			return;
		}
		if (!flag)
		{
			value.ReportedAt = Time.time;
			EpicLoot.LogWarningForce($"{AdventureSpawnController.DescribeSpawn(bounty, map)} has not appeared {num:0}s after you reached " + $"its map circle at ({centre.x:0}, {centre.z:0}). {DescribeSpawner(snapshot)}");
		}
		if (snapshot.Spawner != null || value.Recovered || num < 30f)
		{
			return;
		}
		Vector3 spawnerPosition = bounty?.Position ?? map.Position;
		if (!CanSeeWholeCircle(centre, spawnerPosition))
		{
			if (!value.DeferralLogged)
			{
				value.DeferralLogged = true;
				EpicLoot.LogForce(AdventureSpawnController.DescribeSpawn(bounty, map) + " will be re-created once its whole map circle is inside this client's simulation area, so that an original out of sight is not duplicated. Move towards the circle's centre.");
			}
		}
		else
		{
			value.Recovered = true;
			Recover(bounty, map, centre);
		}
	}

	private static void Recover(BountyInfo bounty, TreasureMapChestInfo map, Vector3 centre)
	{
		string arg;
		if (bounty != null)
		{
			AdventureSpawnController.CreateForBounty(bounty, centre);
			int num = bounty.Adds.Sum((BountyTargetInfo x) => x.Count);
			arg = (bounty.Slain ? $"its {num} remaining minion(s)" : $"the target and {num} minion(s)");
		}
		else
		{
			AdventureSpawnController.CreateForTreasure(map, centre);
			arg = "a new chest";
		}
		EpicLoot.LogForce(AdventureSpawnController.DescribeSpawn(bounty, map) + ": re-created its spawner at the map circle " + $"({centre.x:0}, {centre.z:0}) from your save data. It will place {arg}.");
	}

	private static bool CanSeeWholeCircle(Vector3 centre, Vector3 spawnerPosition)
	{
		if (ZNet.instance.IsServer())
		{
			return true;
		}
		float areaRadius = MinimapController.AreaRadius;
		Vector2s zone = ZoneSystem.GetZone(centre - new Vector3(areaRadius, 0f, areaRadius));
		Vector2s zone2 = ZoneSystem.GetZone(centre + new Vector3(areaRadius, 0f, areaRadius));
		for (int i = zone.y; i <= zone2.y; i++)
		{
			for (int j = zone.x; j <= zone2.x; j++)
			{
				if (!IsZoneInSight(new Vector2s(j, i)))
				{
					return false;
				}
			}
		}
		return IsZoneInSight(ZoneSystem.GetZone(spawnerPosition));
	}

	private static bool IsZoneInSight(Vector2s zone)
	{
		if (AdventureSpawnController.IsZoneInLocalNearArea(zone))
		{
			return AdventureSpawnController.IsZoneInstantiated(zone);
		}
		return false;
	}

	private Snapshot TakeSnapshot(Vector3 centre, BountyInfo bounty, TreasureMapChestInfo map, long playerID)
	{
		Snapshot result = default;
		string text = map?.Biome.ToString();
		_zdoScratch.Clear();
		ZDOMan.instance.FindSectorObjects(ZoneSystem.GetZone(centre), new SimulationDistance(2, 0), _zdoScratch);
		foreach (ZDO item in _zdoScratch)
		{
			if (item.GetPrefab() == AdventureSpawnController.PrefabHash)
			{
				if (result.Spawner == null && IsSpawnerFor(item, bounty, map, playerID))
				{
					result.Spawner = item;
				}
			}
			else if (bounty != null)
			{
				if (item.GetString(BountyIdHash) == bounty.ID)
				{
					result.Creatures++;
				}
			}
			else if (item.GetString(ChestBiomeHash) == text && item.GetInt(ChestIntervalHash, -1) == map.Interval && item.GetLong(ZDOVars.s_creator, 0L) == playerID)
			{
				result.ChestFound = true;
			}
		}
		_zdoScratch.Clear();
		return result;
	}

	private static bool IsSpawnerFor(ZDO zdo, BountyInfo bounty, TreasureMapChestInfo map, long playerID)
	{
		if (bounty != null)
		{
			if (AdventureSpawnController.TryReadBounty(zdo, out var bountyInfo) && bountyInfo.Target != null)
			{
				return bountyInfo.ID == bounty.ID;
			}
			return false;
		}
		if (AdventureSpawnController.TryReadTreasure(zdo, out var treasureInfo) && treasureInfo.PlayerID == playerID && treasureInfo.Interval == map.Interval)
		{
			return treasureInfo.Biome == map.Biome;
		}
		return false;
	}

	private static string DescribeSpawner(Snapshot snapshot)
	{
		if (snapshot.Spawner == null)
		{
			return "No spawner for it is near the circle and nothing it spawns is here, so either it placed earlier and what it spawned has since died or moved away, or the spawner was lost.";
		}
		long owner = snapshot.Spawner.GetOwner();
		Vector3 vec = snapshot.Spawner.GetVec3(SpawnPointHash, AdventureSpawnController.UnsetSpawnPoint);
		string text = ((vec != AdventureSpawnController.UnsetSpawnPoint) ? $"has chosen a spot at ({vec.x:0}, {vec.z:0})" : "has not chosen a spot yet");
		string text2;
		if (owner == 0L)
		{
			text2 = "Nobody owns it, so no machine is placing it.";
		}
		else
		{
			text2 = ((owner != ZDOMan.GetSessionID()) ? "That machine is placing it, and its log has the reason." : "This machine is placing it; the 'has not been placed' line in this log says what it is waiting on.");
		}
		return $"Its spawner {snapshot.Spawner.m_uid} is here, owned by {DescribeOwner(owner)}, and {text}. {text2}";
	}

	private static string DescribeOwner(long owner)
	{
		if (owner == 0L)
		{
			return "nobody";
		}
		if (owner == ZDOMan.GetSessionID())
		{
			return "you";
		}
		ZNetPeer serverPeer = ZNet.instance.GetServerPeer();
		if (serverPeer != null && serverPeer.m_uid == owner)
		{
			return "the server";
		}
		foreach (ZNet.PlayerInfo player in ZNet.instance.GetPlayerList())
		{
			ZDOID characterID = player.m_characterID;
			if (!characterID.IsNone())
			{
				characterID = player.m_characterID;
				if (characterID.UserID == owner)
				{
					return "player '" + player.m_name + "'";
				}
			}
		}
		ZNetPeer peer = ZNet.instance.GetPeer(owner);
		if (peer != null)
		{
			return "player '" + peer.m_playerName + "'";
		}
		return $"session {owner}, which matches no connected player (disconnected, or dead or respawning)";
	}
}
