using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using HarmonyLib;
using Magic_Supremacy;
using UnityEngine;
[HarmonyPatch]
public static class LivingContainerSpawner
{
	private static class DevLog
	{
		public const bool Enabled = false;
		public const bool SpawnTimers = true;
		public const bool SpawnAttempts = true;
		public const bool Dedicated = true;
		public const bool Lifecycle = true;
		public const bool Perf = true;
		public const bool Watcher = true;
		public const bool WatcherVerbose = false;
		public const bool StateReset = true;
	}

	private class LivingContainerDef
	{
		public string Prefab;
		public Heightmap.Biome Biomes;
		public float CheckInterval;
		public float SpawnChance;
		public int MaxInWorld;
		public float MinDistance;
		public float MaxDistance;
		public float MinAltitude;
		public float MaxAltitude;
		public bool AllowInWater;
		public int MaxSpawnAttempts;
		public float DestroyDelay;
		public string VfxPrefab;
		public string PinSprite;
		public string PinText;
		public bool PinAnimate;
		public bool PinDoubleSize;
	}

	private struct ItemsCacheEntry
	{
		public int ItemsLen;
		public int QuickHash;
		public bool IsEmpty;
		public int DecodedCount;
		public float LastTouchTime;
	}

	private struct PrefabContainerTuning
	{
		public int Width;
		public int Height;
		public int LootMin;
		public int LootMax;
		public bool Equals(PrefabContainerTuning other)
		{
			if (Width == other.Width && Height == other.Height && LootMin == other.LootMin)
			{
				return LootMax == other.LootMax;
			}
			return false;
		}
	}

	private class LivingContainerRegistryComponent : MonoBehaviour
	{
		private ZNetView _nview;
		private ZDOID _uid;
		private string _prefab;
		private void Awake()
		{
			try
			{
				_nview = GetComponent<ZNetView>();
				if (_nview == null || !_nview.IsValid())
				{
					return;
				}
				_prefab = Utils.GetPrefabName(gameObject.name);
				BuildDefCache();
				if (DefByPrefab.ContainsKey(_prefab))
				{
					ZDO zDO = null;
					try
					{
						zDO = _nview.GetZDO();
					}
					catch
					{
					}
					if (zDO != null)
					{
						_uid = zDO.m_uid;
						RegisterLoadedRiko(_uid, _nview, _prefab);
					}
				}
			}
			catch
			{
			}
		}

		private void OnDestroy()
		{
			try
			{
				if (_uid != default(ZDOID))
				{
					UnregisterLoadedRiko(_uid);
				}
			}
			catch
			{
			}
		}
	}

	private enum GroundFail
	{
		None,
		WorldGenNoHeight,
		RaycastNoHit,
		WrongBiome,
		InWater,
		WaterTooDeep,
		OceanDepth,
		Lava,
		Altitude,
		Overlap,
		MistlandsBlocked
	}

	[HarmonyPatch(typeof(InventoryGui), "Hide")]
	private static class InventoryGui_Hide_Patch
	{
		private static void Prefix(InventoryGui __instance, out Container __state)
		{
			__state = ((__instance != null) ? __instance.m_currentContainer : null);
		}

		private static void Postfix(Container __state)
		{
			if (__state != null)
			{
				HandleContainerClosed(__state);
			}
		}
	}

	private class LivingContainerPinComponent : MonoBehaviour
	{
		public string PinSprite;
		public string PinText;
		public bool PinAnimate;
		public bool PinDoubleSize;
		private Minimap.PinData _pin;
		private const float PinUpdateInterval_Seconds = 5f;
		private float _nextPinUpdateTime;
		private void Update()
		{
			if (!LivingContainerConfig.IsRikoEnabled())
			{
				if (_pin != null && Minimap.instance != null)
				{
					Minimap.instance.RemovePin(_pin);
					_pin = null;
				}
				UnityEngine.Object.Destroy(this);
				return;
			}
			float time = Time.time;
			if (_pin != null)
			{
				if (!(time < _nextPinUpdateTime))
				{
					_nextPinUpdateTime = time + 5f;
					_pin.m_pos = transform.position;
				}
			}
			else
			{
				TryCreatePin();
			}
		}

		private void TryCreatePin()
		{
			if (!string.IsNullOrEmpty(PinSprite) && !(Minimap.instance == null) && Magic_SupremacyPlugin.PinSprites != null && Magic_SupremacyPlugin.PinSprites.TryGetValue(PinSprite, out var value) && !(value == null))
			{
				Minimap.PinData pinData = Minimap.instance.AddPin(transform.position, Minimap.PinType.None, PinText ?? "", save: false, isChecked: false, 0L);
				pinData.m_icon = value;
				pinData.m_animate = PinAnimate;
				pinData.m_doubleSize = PinDoubleSize;
				pinData.m_save = false;
				_pin = pinData;
				_nextPinUpdateTime = Time.time + 5f;
			}
		}

		private void OnDestroy()
		{
			if (_pin != null && Minimap.instance != null)
			{
				Minimap.instance.RemovePin(_pin);
			}
		}
	}

	private class RikoSpawnStabilizer : MonoBehaviour
	{
		private bool _started;
		public void Init()
		{
			if (!_started)
			{
				_started = true;
				StartCoroutine(StabilizeRoutine());
			}
		}

		private IEnumerator StabilizeRoutine()
		{
			StabilizeOnce(gameObject);
			yield return null;
			StabilizeOnce(gameObject);
			yield return new WaitForSeconds(0.35f);
			StabilizeOnce(gameObject);
		}
	}

	private static readonly LivingContainerDef[] Defs = new LivingContainerDef[6]
	{
		new LivingContainerDef
		{
			Prefab = "EncounterCreatureRikoBlackforest_DO",
			Biomes = Heightmap.Biome.BlackForest,
			CheckInterval = 360f,
			SpawnChance = 0.3f,
			MaxInWorld = 3,
			MinDistance = 18f,
			MaxDistance = 36f,
			MinAltitude = 0f,
			MaxAltitude = 2000f,
			AllowInWater = false,
			MaxSpawnAttempts = 15,
			DestroyDelay = 1f,
			VfxPrefab = "fx_riko_disappear_DO",
			PinSprite = "PinRiko_DO",
			PinText = "",
			PinAnimate = false,
			PinDoubleSize = true
		},
		new LivingContainerDef
		{
			Prefab = "EncounterCreatureRikoSwamp_DO",
			Biomes = Heightmap.Biome.Swamp,
			CheckInterval = 360f,
			SpawnChance = 0.3f,
			MaxInWorld = 3,
			MinDistance = 18f,
			MaxDistance = 36f,
			MinAltitude = -1f,
			MaxAltitude = 2000f,
			AllowInWater = false,
			MaxSpawnAttempts = 18,
			DestroyDelay = 1f,
			VfxPrefab = "fx_riko_disappear_DO",
			PinSprite = "PinRiko_DO",
			PinText = "",
			PinAnimate = false,
			PinDoubleSize = true
		},
		new LivingContainerDef
		{
			Prefab = "EncounterCreatureRikoMountain_DO",
			Biomes = Heightmap.Biome.Mountain,
			CheckInterval = 360f,
			SpawnChance = 0.3f,
			MaxInWorld = 3,
			MinDistance = 18f,
			MaxDistance = 36f,
			MinAltitude = 10f,
			MaxAltitude = 2000f,
			AllowInWater = false,
			MaxSpawnAttempts = 15,
			DestroyDelay = 1f,
			VfxPrefab = "fx_riko_disappear_DO",
			PinSprite = "PinRiko_DO",
			PinText = "",
			PinAnimate = false,
			PinDoubleSize = true
		},
		new LivingContainerDef
		{
			Prefab = "EncounterCreatureRikoPlains_DO",
			Biomes = Heightmap.Biome.Plains,
			CheckInterval = 360f,
			SpawnChance = 0.3f,
			MaxInWorld = 3,
			MinDistance = 18f,
			MaxDistance = 36f,
			MinAltitude = 0f,
			MaxAltitude = 2000f,
			AllowInWater = false,
			MaxSpawnAttempts = 15,
			DestroyDelay = 1f,
			VfxPrefab = "fx_riko_disappear_DO",
			PinSprite = "PinRiko_DO",
			PinText = "",
			PinAnimate = false,
			PinDoubleSize = true
		},
		new LivingContainerDef
		{
			Prefab = "EncounterCreatureRikoMistlands_DO",
			Biomes = Heightmap.Biome.Mistlands,
			CheckInterval = 360f,
			SpawnChance = 0.3f,
			MaxInWorld = 3,
			MinDistance = 15f,
			MaxDistance = 40f,
			MinAltitude = 12f,
			MaxAltitude = 2000f,
			AllowInWater = false,
			MaxSpawnAttempts = 18,
			DestroyDelay = 1f,
			VfxPrefab = "fx_riko_disappear_DO",
			PinSprite = "PinRiko_DO",
			PinText = "",
			PinAnimate = false,
			PinDoubleSize = true
		},
		new LivingContainerDef
		{
			Prefab = "EncounterCreatureRikoAshlands_DO",
			Biomes = Heightmap.Biome.AshLands,
			CheckInterval = 360f,
			SpawnChance = 0.3f,
			MaxInWorld = 3,
			MinDistance = 18f,
			MaxDistance = 36f,
			MinAltitude = 0f,
			MaxAltitude = 2000f,
			AllowInWater = false,
			MaxSpawnAttempts = 15,
			DestroyDelay = 1f,
			VfxPrefab = "fx_riko_disappear_DO",
			PinSprite = "PinRiko_DO",
			PinText = "",
			PinAnimate = false,
			PinDoubleSize = true
		}
	};
	private const float Riko_SeenRadius_Meters = 120f;
	private const float Riko_SeenUpdateInterval_Seconds = 12f;
	private const float Riko_TTL_Minutes = 20f;
	private const float Riko_Grace_Minutes = 2f;
	private const float Riko_TtlScanInterval_Seconds = 45f;
	private const float Riko_DestroyScanInterval_Seconds = 20f;
	private const float Riko_LoadedDestroyCheckInterval_Seconds = 0.2f;
	private const float Riko_EmptyWatcherInterval_Seconds = 30f;
	private const float ConfigRefreshInterval_Seconds = 5f;
	private const int OriginMaxAttempts = 3;
	private const int OriginPickGuard = 16;
	private const int MaxCatchupChecksPerTick_PerDef = 2;
	private const float WorldCountRescanInterval_Seconds = 90f;
	private const float ServerStartupGrace_Seconds = 10f;
	private const float MaxAllowedWaterDepth_Center = 0.08f;
	private const float MaxAllowedWaterDepth_Side = 0.12f;
	private const float DryAreaProbeRadius = 0.9f;
	private const int DryAreaAllowedWetSideSamples = 1;
	private const float MistlandsHeadroomHeight = 2.2f;
	private const float MistlandsHeadroomRadius = 0.45f;
	private const float MistlandsCeilingCheckStart = 0.15f;
	private const float DedNoGroundLogInterval_Seconds = 15f;
	private const string ZdoKey_Killed = "MS_Riko_Killed";
	private const string ZdoKey_SpawnTime = "MS_Riko_SpawnTime";
	private const string ZdoKey_LastSeenTime = "MS_Riko_LastSeenTime";
	private const string ZdoKey_DestroyAt = "MS_Riko_DestroyAt";
	private const string ZdoKey_VfxPlayed = "MS_Riko_VfxPlayed";
	private const string ZdoKey_FinalDestroyCounted = "MS_Riko_FinalDestroyCounted";
	private static readonly Dictionary<string, LivingContainerDef> DefByPrefab = new Dictionary<string, LivingContainerDef>(StringComparer.OrdinalIgnoreCase);
	private static readonly Dictionary<string, int> WorldCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
	private static float[] WorldChecks;
	private static float LastWorldUpdate;
	private static float NextSeenUpdateTime;
	private static float NextDestroyScanTime;
	private static float NextLoadedDestroyCheckTime;
	private static float NextTtlScanTime;
	private static float NextConfigRefreshTime;
	private static float NextWorldCountRescanTime;
	private static readonly Dictionary<string, float> NextAuthoritativeCountCheckTime = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
	private const float AuthoritativeCountRefreshInterval_Seconds = 20f;
	private static bool WorldCountCacheInitialized;
	private static readonly List<Vector3> OriginPositions = new List<Vector3>(32);
	private static readonly FieldInfo ZNetPeer_m_refPos_Field = AccessTools.Field(typeof(ZNetPeer), "m_refPos");
	private static readonly Dictionary<ZDOID, ZNetView> LoadedRikos = new Dictionary<ZDOID, ZNetView>(256);
	private static int LoadedRegistryInvalidSweeps;
	private static List<ZDOID> _registrySweepKeys;
	private static bool PurgeInProgress;
	private static int PurgePrefabIndex;
	private static int PurgeSectorIndex;
	private static readonly List<ZDO> PurgeZdos = new List<ZDO>(256);
	private static float ServerWorldEnterTime = -1f;
	private static bool ServerGraceLogged;
	private static float _dedNextNoGroundLogTime;
	private static int _dedLastPlayers = -999;
	private static int _dedLastPeers = -999;
	private static int _dedLastOriginPos = -999;
	private static float _dedNextHeartbeatTime;
	private static bool _emptyWatcherInProgress;
	private static int _emptyWatcherPrefabIndex;
	private static int _emptyWatcherSectorIndex;
	private static readonly List<ZDO> _emptyWatcherZdos = new List<ZDO>(256);
	private static float _emptyWatcherNextRunTime;
	private static int _hashInUse;
	private static int _hashItems;
	private static readonly Dictionary<ZDOID, ItemsCacheEntry> _itemsCache = new Dictionary<ZDOID, ItemsCacheEntry>(512);
	private static float _itemsCacheNextCleanupTime;
	private const float ItemsCacheCleanupInterval_Seconds = 60f;
	private const float ItemsCacheKeepSeconds = 600f;
	private const int ItemsCacheMaxSize = 4096;
	private static List<ZDOID> _itemsCacheKeysTmp;
	private static readonly Dictionary<string, PrefabContainerTuning> AppliedPrefabTuning = new Dictionary<string, PrefabContainerTuning>(StringComparer.OrdinalIgnoreCase);
	private static readonly int SolidMask = LayerMask.GetMask("terrain", "static_solid", "Default", "piece", "vehicle");
	private static readonly Vector2[] DryAreaProbeOffsets = new Vector2[5]
	{
		new Vector2(0f, 0f),
		new Vector2(1f, 0f),
		new Vector2(-1f, 0f),
		new Vector2(0f, 1f),
		new Vector2(0f, -1f)
	};
	private static void Log(string msg)
	{
	}

	private static void LogTimers(string msg)
	{
	}

	private static void LogSpawn(string msg)
	{
	}

	private static void LogDed(string msg)
	{
	}

	private static void LogLife(string msg)
	{
	}

	private static void LogPerf(string msg)
	{
	}

	private static void LogWatcher(string msg)
	{
	}

	private static void LogWatcherVerbose(string msg)
	{
	}

	private static void LogReset(string msg)
	{
	}

	private static void RegisterLoadedRiko(ZDOID uid, ZNetView nv, string prefab)
	{
		if (!(nv == null))
		{
			LoadedRikos[uid] = nv;
			LogPerf($"registry ADD prefab={prefab} uid={uid} loaded={LoadedRikos.Count}");
		}
	}

	private static void UnregisterLoadedRiko(ZDOID uid)
	{
		if (LoadedRikos.Remove(uid))
		{
			LogPerf($"registry REMOVE uid={uid} loaded={LoadedRikos.Count}");
		}
	}

	private static void EnsureRegistryComponent(GameObject go)
	{
		if (!(go == null) && !(go.GetComponent<LivingContainerRegistryComponent>() != null))
		{
			go.AddComponent<LivingContainerRegistryComponent>();
		}
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(ZNet), "Awake")]
	private static void ZNet_Awake_Postfix()
	{
		try
		{
			if (!(ZNet.instance == null) && ZNet.instance.IsServer())
			{
				ResetRuntimeState_Server("ZNet.Awake");
			}
		}
		catch
		{
		}
	}

	private static void ResetRuntimeState_Server(string reason)
	{
		WorldChecks = null;
		LastWorldUpdate = 0f;
		WorldCounts.Clear();
		WorldCountCacheInitialized = false;
		NextWorldCountRescanTime = 0f;
		NextAuthoritativeCountCheckTime.Clear();
		LoadedRikos.Clear();
		LoadedRegistryInvalidSweeps = 0;
		NextSeenUpdateTime = 0f;
		NextDestroyScanTime = 0f;
		NextLoadedDestroyCheckTime = 0f;
		NextTtlScanTime = 0f;
		NextConfigRefreshTime = 0f;
		PurgeInProgress = false;
		PurgePrefabIndex = 0;
		PurgeSectorIndex = 0;
		PurgeZdos.Clear();
		_emptyWatcherInProgress = false;
		_emptyWatcherPrefabIndex = 0;
		_emptyWatcherSectorIndex = 0;
		_emptyWatcherZdos.Clear();
		_emptyWatcherNextRunTime = 0f;
		_itemsCache.Clear();
		_itemsCacheNextCleanupTime = 0f;
		ServerWorldEnterTime = Time.time;
		ServerGraceLogged = false;
		OriginPositions.Clear();
		_dedNextNoGroundLogTime = 0f;
		_dedLastPlayers = -999;
		_dedLastPeers = -999;
		_dedLastOriginPos = -999;
		_dedNextHeartbeatTime = 0f;
		LogReset($"server RuntimeState RESET reason={reason} time={ServerWorldEnterTime:0.00} session={ZDOMan.GetSessionID()}");
	}

	[HarmonyPatch(typeof(ZoneSystem), "Update")]
	[HarmonyPostfix]
	private static void ZoneSystem_Update_Postfix()
	{
		if (!LivingContainerConfig.IsRikoEnabled() || ZNet.instance == null || !ZNet.instance.IsServer() || ZNetScene.instance == null || ZDOMan.instance == null || ObjectDB.instance == null)
		{
			return;
		}
		if (ServerWorldEnterTime < 0f)
		{
			ServerWorldEnterTime = Time.time;
		}
		float num = Time.time - ServerWorldEnterTime;
		bool flag = num < 10f;
		if (flag && !ServerGraceLogged)
		{
			ServerGraceLogged = true;
			LogTimers($"server StartupGrace ACTIVE seconds={10f:0.0} sinceEnter={num:0.00}");
		}
		BuildDefCache();
		if (Time.time >= NextConfigRefreshTime)
		{
			RefreshDefsFromConfig();
			NextConfigRefreshTime = Time.time + 5f;
		}
		List<Player> allPlayers = Player.GetAllPlayers();
		BuildOriginPositions(allPlayers);
		LogDedicatedStateIfNeeded(allPlayers);
		UpdateLastSeenForLoadedRikos();
		ProcessLoadedDestroyDueFast();
		ProcessScheduledDestroyForLoadedRikos();
		TryRunEmptyWatcher_Server();
		TryPurgeExpiredOrKilledRikoZDOs();
		if (OriginPositions.Count == 0)
		{
			return;
		}
		float time = Time.time;
		if (LastWorldUpdate <= 0f)
		{
			LastWorldUpdate = time;
			EnsureWorldChecksInitialized();
			EnsureWorldCounts_Cached(initial: true);
			LogTimers($"server WorldTimers INIT sinceEnter={num:0.00} note=FirstWorldTick");
			return;
		}
		float num2 = time - LastWorldUpdate;
		if (num2 < 5f)
		{
			return;
		}
		LastWorldUpdate = time;
		EnsureWorldChecksInitialized();
		EnsureWorldCounts_Cached(initial: false);
		LogTimers($"server WorldTick sinceEnter={num:0.00} delta={num2:0.00} origins={OriginPositions.Count}");
		for (int i = 0; i < Defs.Length; i++)
		{
			LivingContainerDef livingContainerDef = Defs[i];
			if (livingContainerDef == null)
			{
				continue;
			}
			float num3 = WorldChecks[i];
			WorldChecks[i] -= num2;
			float num4 = WorldChecks[i];
			if (num3 > 0f && (num3 < 5f || num4 <= 0f))
			{
				LogTimers($"server WorldTimer prefab={livingContainerDef.Prefab} before={num3:0.00} after={num4:0.00} delta={num2:0.00} interval={livingContainerDef.CheckInterval:0.0} grace={flag}");
			}
			if (WorldChecks[i] > 0f)
			{
				continue;
			}
			if (flag)
			{
				WorldChecks[i] = Mathf.Max(1f, livingContainerDef.CheckInterval);
				LogTimers($"server WorldTimer BLOCKED_BY_GRACE prefab={livingContainerDef.Prefab} setNext={WorldChecks[i]:0.00}");
				continue;
			}
			int num5 = 0;
			float num6 = Mathf.Max(1f, livingContainerDef.CheckInterval);
			while (WorldChecks[i] <= 0f && num5 < 2)
			{
				TrySpawnWithFallbackOrigins(OriginPositions, livingContainerDef, num, num5);
				WorldChecks[i] += num6;
				num5++;
			}
			if (WorldChecks[i] <= 0f)
			{
				WorldChecks[i] = Mathf.Min(1f, num6);
				LogTimers($"server WorldTimer STILL_OVERDUE prefab={livingContainerDef.Prefab} cappedNext={WorldChecks[i]:0.00}");
			}
			else
			{
				LogTimers($"server WorldTimer ADVANCED prefab={livingContainerDef.Prefab} nextIn={WorldChecks[i]:0.00} catchupUsed={num5}");
			}
		}
	}

	private static void EnsureWorldChecksInitialized()
	{
		if (WorldChecks == null || WorldChecks.Length != Defs.Length)
		{
			WorldChecks = new float[Defs.Length];
			for (int i = 0; i < WorldChecks.Length; i++)
			{
				LivingContainerDef livingContainerDef = Defs[i];
				float num = ((livingContainerDef != null) ? Mathf.Max(1f, livingContainerDef.CheckInterval) : 60f);
				float maxInclusive = Mathf.Min(30f, num * 0.1f);
				WorldChecks[i] = num + UnityEngine.Random.Range(0f, maxInclusive);
			}
			LogTimers($"server WorldChecks CREATED count={WorldChecks.Length}");
		}
	}

	private static void BuildOriginPositions(List<Player> players)
	{
		OriginPositions.Clear();
		if (players != null && players.Count > 0)
		{
			for (int i = 0; i < players.Count; i++)
			{
				Player player = players[i];
				if (!(player == null))
				{
					AddOriginPosition(player.transform.position);
				}
			}
		}
		else
		{
			if (ZNet.instance == null)
			{
				return;
			}
			List<ZNetPeer> list = null;
			try
			{
				list = ZNet.instance.GetPeers();
			}
			catch
			{
			}
			if (list == null || list.Count == 0)
			{
				return;
			}
			for (int j = 0; j < list.Count; j++)
			{
				ZNetPeer zNetPeer = list[j];
				if (zNetPeer == null)
				{
					continue;
				}
				Vector3 vector = Vector3.zero;
				try
				{
					if (ZNetPeer_m_refPos_Field != null && ZNetPeer_m_refPos_Field.GetValue(zNetPeer) is Vector3 vector2)
					{
						vector = vector2;
					}
				}
				catch
				{
				}
				if (!(vector == Vector3.zero))
				{
					AddOriginPosition(vector);
					AddOriginPosition(vector + new Vector3(24f, 0f, 0f));
					AddOriginPosition(vector + new Vector3(-24f, 0f, 0f));
					AddOriginPosition(vector + new Vector3(0f, 0f, 24f));
					AddOriginPosition(vector + new Vector3(0f, 0f, -24f));
				}
			}
		}
	}

	private static void AddOriginPosition(Vector3 pos)
	{
		if (pos == Vector3.zero)
		{
			return;
		}
		for (int i = 0; i < OriginPositions.Count; i++)
		{
			if ((OriginPositions[i] - pos).sqrMagnitude < 1f)
			{
				return;
			}
		}
		OriginPositions.Add(pos);
	}

	private static void LogDedicatedStateIfNeeded(List<Player> players)
	{
	}

	private static bool SafeIsDedicated()
	{
		try
		{
			return ZNet.instance != null && ZNet.instance.IsDedicated();
		}
		catch
		{
			return false;
		}
	}

	private static bool TrySpawnWithFallbackOrigins(List<Vector3> origins, LivingContainerDef def, float sinceEnter, int catchup)
	{
		if (origins == null || origins.Count == 0 || def == null)
		{
			return false;
		}
		int num = 0;
		int num2 = -1;
		int num3 = -1;
		int num4 = -1;
		for (int i = 0; i < 3; i++)
		{
			int num5 = -1;
			Vector3 vector = Vector3.zero;
			int num6 = 0;
			while (num5 < 0 && num6 < 16)
			{
				num6++;
				int num7 = UnityEngine.Random.Range(0, origins.Count);
				if (num7 != num2 && num7 != num3 && num7 != num4)
				{
					Vector3 vector2 = origins[num7];
					if (!(vector2 == Vector3.zero))
					{
						num5 = num7;
						vector = vector2;
					}
				}
			}
			if (num5 < 0)
			{
				for (int j = 0; j < origins.Count; j++)
				{
					if (j != num2 && j != num3 && j != num4)
					{
						Vector3 vector3 = origins[j];
						if (!(vector3 == Vector3.zero))
						{
							num5 = j;
							vector = vector3;
							break;
						}
					}
				}
			}
			if (num5 < 0)
			{
				return false;
			}
			switch (num)
			{
			case 0:
				num2 = num5;
				break;
			case 1:
				num3 = num5;
				break;
			case 2:
				num4 = num5;
				break;
			}
			num++;
			Heightmap.Biome biomeSafe = GetBiomeSafe(vector);
			if (biomeSafe != Heightmap.Biome.None && (biomeSafe & def.Biomes) == 0)
			{
				LogSpawn("server TrySpawn SKIP originBiomeMismatch " + $"originPos=({vector.x:0.0},{vector.y:0.0},{vector.z:0.0}) " + $"originBiome={biomeSafe} needed={def.Biomes} prefab={def.Prefab} " + $"originAttempt={i + 1}/{3}");
				continue;
			}
			LogSpawn($"server TrySpawn CALL originPos=({vector.x:0.0},{vector.y:0.0},{vector.z:0.0}) prefab={def.Prefab} sinceEnter={sinceEnter:0.00} catchup={catchup} originAttempt={i + 1}/{3}");
			if (TrySpawnAtPosition(vector, def))
			{
				return true;
			}
		}
		return false;
	}

	private static bool TrySpawnAtPosition(Vector3 origin, LivingContainerDef def)
	{
		if (def == null)
		{
			return false;
		}
		float value = UnityEngine.Random.value;
		if (value > def.SpawnChance)
		{
			LogSpawn($"server TrySpawn FAIL chance prefab={def.Prefab} rnd={value:0.000} chance={def.SpawnChance:0.000}");
			return false;
		}
		int authoritativeAliveCountForPrefab = GetAuthoritativeAliveCountForPrefab(def.Prefab);
		if (authoritativeAliveCountForPrefab >= def.MaxInWorld)
		{
			LogSpawn($"server TrySpawn FAIL maxInWorld prefab={def.Prefab} count={authoritativeAliveCountForPrefab} max={def.MaxInWorld}");
			return false;
		}
		GameObject prefab = ZNetScene.instance.GetPrefab(def.Prefab);
		if (prefab == null)
		{
			LogSpawn("server TrySpawn FAIL missingPrefab prefab=" + def.Prefab);
			return false;
		}
		ApplyContainerConfigToPrefab(def, prefab);
		int num = Mathf.Max(1, def.MaxSpawnAttempts);
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		int num5 = 0;
		int num6 = 0;
		int num7 = 0;
		int num8 = 0;
		int num9 = 0;
		int num10 = 0;
		int num11 = 0;
		for (int i = 0; i < num; i++)
		{
			Vector3 candidate = PickPoint(origin, def.MinDistance, def.MaxDistance);
			if (!TryGetRikoSpawnPoint(candidate, def, out var spawnPos, out var fail))
			{
				switch (fail)
				{
				case GroundFail.WorldGenNoHeight:
				case GroundFail.RaycastNoHit:
					num2++;
					break;
				case GroundFail.WrongBiome:
					num3++;
					break;
				case GroundFail.InWater:
					num4++;
					break;
				case GroundFail.WaterTooDeep:
					num5++;
					break;
				case GroundFail.OceanDepth:
					num6++;
					break;
				case GroundFail.Lava:
					num7++;
					break;
				case GroundFail.Altitude:
					num8++;
					break;
				case GroundFail.Overlap:
					num9++;
					break;
				case GroundFail.MistlandsBlocked:
					num10++;
					break;
				}
				LogSpawn($"server TrySpawn attempt={i + 1} FAIL prefab={def.Prefab} fail={fail} candidate=({candidate.x:0.0},{candidate.y:0.0},{candidate.z:0.0})");
				continue;
			}
			Quaternion rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
			GameObject gameObject = UnityEngine.Object.Instantiate(prefab, spawnPos, rotation);
			if (gameObject == null)
			{
				num11++;
				LogSpawn($"server TrySpawn attempt={i + 1} FAIL instantiateNull prefab={def.Prefab}");
				continue;
			}
			EnsureRegistryComponent(gameObject);
			AttachPinComponent(gameObject, def);
			Container component = gameObject.GetComponent<Container>();
			if (component != null)
			{
				component.m_autoDestroyEmpty = false;
			}
			FixSpawnInsideGeometry(gameObject);
			ZNetView zNetView = null;
			ZDO zDO = null;
			try
			{
				zNetView = gameObject.GetComponent<ZNetView>();
				if (zNetView != null && zNetView.IsValid())
				{
					zDO = zNetView.GetZDO();
				}
			}
			catch
			{
			}
			if (zDO != null)
			{
				try
				{
					EnsureServerOwnership(zNetView, zDO, "SpawnInitZdo");
					long nowSeconds = GetNowSeconds();
					zDO.Set("MS_Riko_SpawnTime", nowSeconds);
					zDO.Set("MS_Riko_LastSeenTime", nowSeconds);
					zDO.Set("MS_Riko_Killed", 0);
					zDO.Set("MS_Riko_DestroyAt", 0L);
					zDO.Set("MS_Riko_VfxPlayed", 0);
					zDO.Set("MS_Riko_FinalDestroyCounted", 0);
				}
				catch
				{
				}
			}
			WorldCounts[def.Prefab] = ((!WorldCounts.TryGetValue(def.Prefab, out var value2)) ? 1 : (value2 + 1));
			string text = ((zDO != null) ? zDO.m_uid.ToString() : "null");
			LogSpawn($"server TrySpawn SUCCESS prefab={def.Prefab} uid={text} pos=({spawnPos.x:0.0},{spawnPos.y:0.0},{spawnPos.z:0.0}) attempt={i + 1} worldCount={WorldCounts[def.Prefab]}");
			LogSpawn($"server TrySpawn SUMMARY prefab={def.Prefab} attempts={num} " + $"groundFail={num2} biomeFail={num3} waterFail={num4} deepWaterFail={num5} oceanFail={num6} lavaFail={num7} altitudeFail={num8} overlapFail={num9} mistBlockedFail={num10} instFail={num11}");
			return true;
		}
		LogSpawn($"server TrySpawn SUMMARY prefab={def.Prefab} attempts={num} " + $"groundFail={num2} biomeFail={num3} waterFail={num4} deepWaterFail={num5} oceanFail={num6} lavaFail={num7} altitudeFail={num8} overlapFail={num9} mistBlockedFail={num10} instFail={num11}");
		return false;
	}

	private static bool TryGetRikoSpawnPoint(Vector3 candidate, LivingContainerDef def, out Vector3 spawnPos, out GroundFail fail)
	{
		spawnPos = candidate;
		fail = GroundFail.None;
		if (!TryGetGroundPoint(candidate, out var groundPoint, out var fail2))
		{
			fail = fail2;
			return false;
		}
		Heightmap.Biome biomeSafe = GetBiomeSafe(groundPoint);
		if ((biomeSafe & def.Biomes) == 0)
		{
			fail = GroundFail.WrongBiome;
			return false;
		}
		bool flag = (biomeSafe & Heightmap.Biome.Swamp) != 0;
		Heightmap heightmap = Heightmap.FindHeightmap(groundPoint);
		if (heightmap != null && heightmap.GetOceanDepth(groundPoint) > 0.5f)
		{
			fail = GroundFail.OceanDepth;
			return false;
		}
		if ((def.Biomes & Heightmap.Biome.AshLands) != 0)
		{
			bool flag2 = IsAshlandsLavaByWorldGen(groundPoint);
			if (!flag2 && heightmap != null)
			{
				flag2 = heightmap.IsLava(groundPoint, 0.4f);
			}
			if (flag2)
			{
				fail = GroundFail.Lava;
				return false;
			}
		}
		if (!def.AllowInWater && !flag && IsAreaTooWetForRiko(groundPoint, out var _, out var _))
		{
			fail = GroundFail.WaterTooDeep;
			return false;
		}
		if (groundPoint.y < def.MinAltitude || groundPoint.y > def.MaxAltitude)
		{
			fail = GroundFail.Altitude;
			return false;
		}
		Vector3 ground = groundPoint;
		if (SafeIsDedicated())
		{
			TryFindSolidBelow(groundPoint + Vector3.up * 1f, 8f, out ground);
		}
		if ((def.Biomes & Heightmap.Biome.Mistlands) != 0 && (SafeIsDedicated() ? IsMistlandsSpawnSpaceBlocked(ground) : IsMistlandsSpawnSpaceBlocked_Local(ground)))
		{
			fail = GroundFail.MistlandsBlocked;
			return false;
		}
		if (IsBodyOverlapping(ground))
		{
			fail = GroundFail.Overlap;
			return false;
		}
		spawnPos = ground + Vector3.up * 0.03f;
		return true;
	}

	private static bool TryGetGroundPoint(Vector3 candidate, out Vector3 groundPoint, out GroundFail fail)
	{
		groundPoint = candidate;
		fail = GroundFail.None;
		if (SafeIsDedicated())
		{
			if (TryGetWorldGeneratorHeight(candidate.x, candidate.z, out var y))
			{
				groundPoint = new Vector3(candidate.x, y, candidate.z);
				if (Physics.Raycast(candidate + Vector3.up * 200f, Vector3.down, out var hitInfo, 500f, SolidMask, QueryTriggerInteraction.Ignore))
				{
					groundPoint = hitInfo.point;
				}
				return true;
			}
			if (Physics.Raycast(candidate + Vector3.up * 200f, Vector3.down, out var hitInfo2, 500f, SolidMask, QueryTriggerInteraction.Ignore))
			{
				groundPoint = hitInfo2.point;
				return true;
			}
			fail = GroundFail.WorldGenNoHeight;
			ThrottledNoGroundLog(candidate, fail);
			return false;
		}
		if (!Physics.Raycast(candidate + Vector3.up * 200f, Vector3.down, out var hitInfo3, 500f, SolidMask, QueryTriggerInteraction.Ignore))
		{
			fail = GroundFail.RaycastNoHit;
			return false;
		}
		groundPoint = hitInfo3.point;
		return true;
	}

	private static bool TryGetWorldGeneratorHeight(float x, float z, out float y)
	{
		y = 0f;
		try
		{
			if (WorldGenerator.instance == null)
			{
				return false;
			}
			float height = WorldGenerator.instance.GetHeight(x, z, out var _);
			if (float.IsNaN(height) || float.IsInfinity(height))
			{
				return false;
			}
			y = height;
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static Heightmap.Biome GetBiomeSafe(Vector3 pos)
	{
		try
		{
			if (WorldGenerator.instance != null)
			{
				return WorldGenerator.instance.GetBiome(pos);
			}
		}
		catch
		{
		}
		try
		{
			return Heightmap.FindBiome(pos);
		}
		catch
		{
		}
		return Heightmap.Biome.None;
	}

	private static bool IsAshlandsLavaByWorldGen(Vector3 point, float lavaValue = 0.4f)
	{
		try
		{
			if (WorldGenerator.instance == null)
			{
				return false;
			}
			if (WorldGenerator.instance.GetBiome(point) != Heightmap.Biome.AshLands)
			{
				return false;
			}
			WorldGenerator.instance.GetBiomeHeight(Heightmap.Biome.AshLands, point.x, point.z, out var mask);
			return mask.a > lavaValue;
		}
		catch
		{
			return false;
		}
	}

	private static void ThrottledNoGroundLog(Vector3 candidate, GroundFail fail)
	{
	}

	private static bool IsAreaTooWetForRiko(Vector3 centerGround, out float centerDepth, out int wetSideSamples)
	{
		centerDepth = 0f;
		wetSideSamples = 0;
		for (int i = 0; i < DryAreaProbeOffsets.Length; i++)
		{
			Vector2 vector = DryAreaProbeOffsets[i] * 0.9f;
			float x = centerGround.x + vector.x;
			float z = centerGround.z + vector.y;
			if (!TryGetWorldGeneratorHeight(x, z, out var y))
			{
				if (i == 0)
				{
					centerDepth = 999f;
				}
				return true;
			}
			if (!TryGetWaterSurfaceY(new Vector3(x, y, z), out var waterY))
			{
				continue;
			}
			float num = waterY - y;
			if (i == 0)
			{
				centerDepth = num;
				if (num > 0.08f)
				{
					return true;
				}
			}
			else if (num > 0.12f)
			{
				wetSideSamples++;
			}
		}
		return wetSideSamples > 1;
	}

	private static bool TryGetWaterSurfaceY(Vector3 point, out float waterY)
	{
		waterY = 0f;
		List<WaterVolume> instances = WaterVolume.Instances;
		if (instances == null || instances.Count == 0)
		{
			return false;
		}
		WaterVolume waterVolume = null;
		float num = float.MaxValue;
		for (int i = 0; i < instances.Count; i++)
		{
			WaterVolume waterVolume2 = instances[i];
			if (waterVolume2 == null)
			{
				continue;
			}
			Collider collider = null;
			try
			{
				collider = waterVolume2.GetComponent<Collider>();
			}
			catch
			{
			}
			if (collider == null)
			{
				continue;
			}
			float sqrMagnitude = (collider.ClosestPoint(point) - point).sqrMagnitude;
			if (sqrMagnitude < num)
			{
				num = sqrMagnitude;
				waterVolume = waterVolume2;
				if (num <= 1E-06f)
				{
					break;
				}
			}
		}
		if (waterVolume == null)
		{
			return false;
		}
		try
		{
			waterY = waterVolume.GetWaterSurface(point);
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static bool IsMistlandsSpawnSpaceBlocked(Vector3 groundPoint)
	{
		Vector3 vector = groundPoint + Vector3.up * 0.15f;
		Vector3 vector2 = vector + Vector3.up * 2.2f;
		if (!Physics.CheckCapsule(vector, vector2, 0.45f, SolidMask, QueryTriggerInteraction.Ignore))
		{
			return false;
		}
		Vector3[] array = new Vector3[5]
		{
			Vector3.zero,
			new Vector3(0.45f, 0f, 0f),
			new Vector3(-0.45f, 0f, 0f),
			new Vector3(0f, 0f, 0.45f),
			new Vector3(0f, 0f, -0.45f)
		};
		int num = 0;
		for (int i = 0; i < array.Length; i++)
		{
			Vector3 start = vector + array[i];
			Vector3 end = vector2 + array[i];
			if (Physics.CheckCapsule(start, end, 0.45f, SolidMask, QueryTriggerInteraction.Ignore))
			{
				num++;
			}
		}
		return num >= 3;
	}

	private static bool IsMistlandsSpawnSpaceBlocked_Local(Vector3 groundPoint)
	{
		Vector3 vector = groundPoint + Vector3.up * 0.2f;
		Vector3 vector2 = vector + Vector3.up * 1.85f;
		if (!Physics.CheckCapsule(vector, vector2, 0.3f, SolidMask, QueryTriggerInteraction.Ignore))
		{
			return false;
		}
		Vector3[] array = new Vector3[5]
		{
			Vector3.zero,
			new Vector3(0.3f, 0f, 0f),
			new Vector3(-0.3f, 0f, 0f),
			new Vector3(0f, 0f, 0.3f),
			new Vector3(0f, 0f, -0.3f)
		};
		int num = 0;
		for (int i = 0; i < array.Length; i++)
		{
			Vector3 start = vector + array[i];
			Vector3 end = vector2 + array[i];
			if (Physics.CheckCapsule(start, end, 0.3f, SolidMask, QueryTriggerInteraction.Ignore))
			{
				num++;
			}
		}
		return num >= 5;
	}

	private static bool HasAnyKnownRikoInWorld()
	{
		if (LoadedRikos.Count > 0)
		{
			return true;
		}
		foreach (KeyValuePair<string, int> worldCount in WorldCounts)
		{
			if (worldCount.Value > 0)
			{
				return true;
			}
		}
		return false;
	}

	private static void EnsureWorldCounts_Cached(bool initial)
	{
		float time = Time.time;
		if (!WorldCountCacheInitialized)
		{
			RescanWorldCounts_GlobalZdo("init");
			WorldCountCacheInitialized = true;
			NextWorldCountRescanTime = time + 90f;
		}
		else if (!initial && !(time < NextWorldCountRescanTime))
		{
			RescanWorldCounts_GlobalZdo("timer");
			NextWorldCountRescanTime = time + 90f;
		}
	}

	private static void RescanWorldCounts_GlobalZdo(string reason)
	{
		WorldCounts.Clear();
		if (ZDOMan.instance == null)
		{
			return;
		}
		int num = 0;
		int num2 = 0;
		for (int i = 0; i < Defs.Length; i++)
		{
			LivingContainerDef livingContainerDef = Defs[i];
			if (livingContainerDef == null || string.IsNullOrEmpty(livingContainerDef.Prefab))
			{
				continue;
			}
			int index = 0;
			PurgeZdos.Clear();
			bool flag = false;
			int num3 = 0;
			try
			{
				while (!flag && num3 < 10000)
				{
					flag = ZDOMan.instance.GetAllZDOsWithPrefabIterative(livingContainerDef.Prefab, PurgeZdos, ref index);
					num3++;
				}
			}
			catch
			{
				EnsureWorldCounts_LoadedFallback();
				PurgeZdos.Clear();
				LogPerf("WorldCounts RESCAN_FALLBACK reason=" + reason + " note=iterativeFailed");
				return;
			}
			int num4 = 0;
			for (int j = 0; j < PurgeZdos.Count; j++)
			{
				ZDO zDO = PurgeZdos[j];
				if (zDO != null)
				{
					int num5 = 0;
					try
					{
						num5 = zDO.GetInt("MS_Riko_Killed");
					}
					catch
					{
					}
					if (num5 != 1)
					{
						num4++;
					}
				}
			}
			WorldCounts[livingContainerDef.Prefab] = num4;
			num++;
			num2 += PurgeZdos.Count;
		}
		PurgeZdos.Clear();
		LogPerf($"WorldCounts RESCAN_OK reason={reason} prefabs={num} scannedZdos={num2}");
	}

	private static void EnsureWorldCounts_LoadedFallback()
	{
		WorldCounts.Clear();
		foreach (KeyValuePair<ZDOID, ZNetView> loadedRiko in LoadedRikos)
		{
			ZNetView value = loadedRiko.Value;
			if (value == null || !value.IsValid())
			{
				continue;
			}
			string prefabName = Utils.GetPrefabName(value.gameObject.name);
			if (!DefByPrefab.ContainsKey(prefabName))
			{
				continue;
			}
			ZDO zDO = null;
			try
			{
				zDO = value.GetZDO();
			}
			catch
			{
			}
			if (zDO != null)
			{
				int num = 0;
				try
				{
					num = zDO.GetInt("MS_Riko_Killed");
				}
				catch
				{
				}
				if (num == 1)
				{
					continue;
				}
			}
			WorldCounts[prefabName] = ((!WorldCounts.TryGetValue(prefabName, out var value2)) ? 1 : (value2 + 1));
		}
	}

	private static int GetAuthoritativeAliveCountForPrefab(string prefabName)
	{
		if (string.IsNullOrEmpty(prefabName))
		{
			return 0;
		}
		int num = (WorldCounts.TryGetValue(prefabName, out var value) ? value : 0);
		if (ZDOMan.instance == null)
		{
			return num;
		}
		float time = Time.time;
		if (NextAuthoritativeCountCheckTime.TryGetValue(prefabName, out var value2) && time < value2)
		{
			return num;
		}
		int index = 0;
		PurgeZdos.Clear();
		bool flag = false;
		int num2 = 0;
		try
		{
			while (!flag && num2 < 10000)
			{
				flag = ZDOMan.instance.GetAllZDOsWithPrefabIterative(prefabName, PurgeZdos, ref index);
				num2++;
			}
		}
		catch
		{
			NextAuthoritativeCountCheckTime[prefabName] = time + 20f;
			int num3 = num;
			LogPerf($"WorldCounts AUTHORITATIVE_FALLBACK prefab={prefabName} cached={num3} note=iterativeFailed");
			PurgeZdos.Clear();
			return num3;
		}
		int num4 = 0;
		for (int i = 0; i < PurgeZdos.Count; i++)
		{
			ZDO zDO = PurgeZdos[i];
			if (zDO != null)
			{
				int num5 = 0;
				try
				{
					num5 = zDO.GetInt("MS_Riko_Killed");
				}
				catch
				{
				}
				if (num5 != 1)
				{
					num4++;
				}
			}
		}
		PurgeZdos.Clear();
		WorldCounts[prefabName] = num4;
		NextAuthoritativeCountCheckTime[prefabName] = time + 20f;
		LogPerf($"WorldCounts AUTHORITATIVE prefab={prefabName} count={num4}");
		return num4;
	}

	private static void SweepRegistryInvalidEntriesIfNeeded()
	{
		LoadedRegistryInvalidSweeps++;
		if (LoadedRegistryInvalidSweeps < 10)
		{
			return;
		}
		LoadedRegistryInvalidSweeps = 0;
		if (LoadedRikos.Count == 0)
		{
			return;
		}
		if (_registrySweepKeys == null)
		{
			_registrySweepKeys = new List<ZDOID>(128);
		}
		_registrySweepKeys.Clear();
		foreach (KeyValuePair<ZDOID, ZNetView> loadedRiko in LoadedRikos)
		{
			ZNetView value = loadedRiko.Value;
			if (value == null || !value.IsValid())
			{
				_registrySweepKeys.Add(loadedRiko.Key);
			}
		}
		for (int i = 0; i < _registrySweepKeys.Count; i++)
		{
			LoadedRikos.Remove(_registrySweepKeys[i]);
		}
		if (_registrySweepKeys.Count > 0)
		{
			LogPerf($"registry SWEEP removed={_registrySweepKeys.Count} remaining={LoadedRikos.Count}");
		}
	}

	private static void UpdateLastSeenForLoadedRikos()
	{
		float time = Time.time;
		if (time < NextSeenUpdateTime)
		{
			return;
		}
		NextSeenUpdateTime = time + 12f;
		if (LoadedRikos.Count == 0 || OriginPositions.Count == 0)
		{
			return;
		}
		float num = 14400f;
		long nowSeconds = GetNowSeconds();
		SweepRegistryInvalidEntriesIfNeeded();
		foreach (KeyValuePair<ZDOID, ZNetView> loadedRiko in LoadedRikos)
		{
			ZNetView value = loadedRiko.Value;
			if (value == null || !value.IsValid())
			{
				continue;
			}
			string prefabName = Utils.GetPrefabName(value.gameObject.name);
			if (!DefByPrefab.ContainsKey(prefabName))
			{
				continue;
			}
			ZDO zDO = null;
			try
			{
				zDO = value.GetZDO();
			}
			catch
			{
			}
			if (zDO != null)
			{
				int num2 = 0;
				try
				{
					num2 = zDO.GetInt("MS_Riko_Killed");
				}
				catch
				{
				}
				if (num2 == 1)
				{
					continue;
				}
			}
			Vector3 position = value.transform.position;
			bool flag = false;
			for (int i = 0; i < OriginPositions.Count; i++)
			{
				if ((OriginPositions[i] - position).sqrMagnitude <= num)
				{
					flag = true;
					break;
				}
			}
			if (flag)
			{
				try
				{
					zDO?.Set("MS_Riko_LastSeenTime", nowSeconds);
				}
				catch
				{
				}
			}
		}
		LogPerf($"SeenUpdate tick interval={12f:0.0} loaded={LoadedRikos.Count} origins={OriginPositions.Count}");
	}

	private static void TryDestroyKilledRikoFromZdo(ZDO zdo, string prefabName, long nowS, string reason)
	{
		if (zdo == null || string.IsNullOrEmpty(prefabName))
		{
			return;
		}
		long num = 0L;
		try
		{
			num = zdo.GetLong("MS_Riko_DestroyAt", 0L);
		}
		catch
		{
		}
		if (num <= 0)
		{
			num = nowS;
		}
		if (nowS < num)
		{
			return;
		}
		GameObject gameObject = null;
		try
		{
			if (ZNetScene.instance != null)
			{
				gameObject = ZNetScene.instance.FindInstance(zdo.m_uid);
			}
		}
		catch
		{
			gameObject = null;
		}
		if (gameObject != null)
		{
			ZNetView zNetView = null;
			try
			{
				zNetView = gameObject.GetComponent<ZNetView>();
			}
			catch
			{
			}
			if (zNetView != null && zNetView.IsValid())
			{
				DestroyKilledLoadedRiko(zNetView, prefabName, reason, playFx: false);
				return;
			}
		}
		ForceDestroyZDO_AndEnqueue(zdo, prefabName, reason + " notLoaded");
	}

	private static void ProcessLoadedDestroyDueFast()
	{
		float time = Time.time;
		if (time < NextLoadedDestroyCheckTime)
		{
			return;
		}
		NextLoadedDestroyCheckTime = time + 0.2f;
		if (LoadedRikos.Count == 0)
		{
			return;
		}
		long nowSeconds = GetNowSeconds();
		SweepRegistryInvalidEntriesIfNeeded();
		foreach (KeyValuePair<ZDOID, ZNetView> loadedRiko in LoadedRikos)
		{
			ZNetView value = loadedRiko.Value;
			if (value == null || !value.IsValid())
			{
				continue;
			}
			ZDO zDO = null;
			try
			{
				zDO = value.GetZDO();
			}
			catch
			{
			}
			if (zDO == null)
			{
				continue;
			}
			int num = 0;
			long num2 = 0L;
			try
			{
				num = zDO.GetInt("MS_Riko_Killed");
			}
			catch
			{
			}
			if (num != 1)
			{
				continue;
			}
			try
			{
				num2 = zDO.GetLong("MS_Riko_DestroyAt", 0L);
			}
			catch
			{
			}
			if (num2 <= 0)
			{
				num2 = nowSeconds;
			}
			if (nowSeconds >= num2)
			{
				string prefabName = Utils.GetPrefabName(value.gameObject.name);
				if (DefByPrefab.ContainsKey(prefabName))
				{
					DestroyKilledLoadedRiko(value, prefabName, "LoadedFastDue", playFx: false);
				}
			}
		}
	}

	private static void ProcessScheduledDestroyForLoadedRikos()
	{
		float time = Time.time;
		if (time < NextDestroyScanTime)
		{
			return;
		}
		NextDestroyScanTime = time + 20f;
		if (ZNet.instance == null || !ZNet.instance.IsServer() || ZDOMan.instance == null || LoadedRikos.Count == 0)
		{
			return;
		}
		long nowSeconds = GetNowSeconds();
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		for (int i = 0; i < Defs.Length; i++)
		{
			LivingContainerDef livingContainerDef = Defs[i];
			if (livingContainerDef == null || string.IsNullOrEmpty(livingContainerDef.Prefab))
			{
				continue;
			}
			int index = 0;
			PurgeZdos.Clear();
			bool flag = false;
			int num4 = 0;
			try
			{
				while (!flag && num4 < 10000)
				{
					flag = ZDOMan.instance.GetAllZDOsWithPrefabIterative(livingContainerDef.Prefab, PurgeZdos, ref index);
					num4++;
				}
			}
			catch
			{
				PurgeZdos.Clear();
				continue;
			}
			num++;
			num2 += PurgeZdos.Count;
			for (int j = 0; j < PurgeZdos.Count; j++)
			{
				ZDO zDO = PurgeZdos[j];
				if (zDO == null)
				{
					continue;
				}
				int num5 = 0;
				try
				{
					num5 = zDO.GetInt("MS_Riko_Killed");
				}
				catch
				{
				}
				if (num5 == 1)
				{
					long num6 = 0L;
					try
					{
						num6 = zDO.GetLong("MS_Riko_DestroyAt", 0L);
					}
					catch
					{
					}
					if (num6 <= 0)
					{
						num6 = nowSeconds;
					}
					if (nowSeconds >= num6)
					{
						num3++;
						TryDestroyKilledRikoFromZdo(zDO, livingContainerDef.Prefab, nowSeconds, "ScheduledDestroy due");
					}
				}
			}
			PurgeZdos.Clear();
		}
		LogPerf($"DestroyScan tick interval={20f:0.0} " + $"prefabs={num} scannedZdos={num2} dueKilled={num3}");
	}

	private static void TryRunEmptyWatcher_Server()
	{
		if (!LivingContainerConfig.IsRikoEnabled() || ZNet.instance == null || !ZNet.instance.IsServer() || ZDOMan.instance == null || (!_emptyWatcherInProgress && !HasAnyKnownRikoInWorld()))
		{
			return;
		}
		float time = Time.time;
		if (!_emptyWatcherInProgress && time < _emptyWatcherNextRunTime)
		{
			return;
		}
		CleanupItemsCacheIfNeeded();
		EnsureZdoVarHashes();
		BuildDefCache();
		if (!_emptyWatcherInProgress)
		{
			_emptyWatcherInProgress = true;
			_emptyWatcherPrefabIndex = 0;
			_emptyWatcherSectorIndex = 0;
			_emptyWatcherZdos.Clear();
			_emptyWatcherNextRunTime = time + 30f;
		}
		string text = null;
		while (_emptyWatcherPrefabIndex < Defs.Length)
		{
			LivingContainerDef livingContainerDef = Defs[_emptyWatcherPrefabIndex];
			if (livingContainerDef != null && !string.IsNullOrEmpty(livingContainerDef.Prefab))
			{
				text = livingContainerDef.Prefab;
				break;
			}
			_emptyWatcherPrefabIndex++;
		}
		if (text == null)
		{
			_emptyWatcherInProgress = false;
			return;
		}
		bool allZDOsWithPrefabIterative;
		try
		{
			allZDOsWithPrefabIterative = ZDOMan.instance.GetAllZDOsWithPrefabIterative(text, _emptyWatcherZdos, ref _emptyWatcherSectorIndex);
		}
		catch
		{
			_emptyWatcherInProgress = false;
			_emptyWatcherZdos.Clear();
			return;
		}
		if (!allZDOsWithPrefabIterative)
		{
			return;
		}
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		int num5 = 0;
		int num6 = 0;
		int num7 = 0;
		long nowSeconds = GetNowSeconds();
		bool flag = DefByPrefab.TryGetValue(text, out var value);
		for (int i = 0; i < _emptyWatcherZdos.Count; i++)
		{
			ZDO zDO = _emptyWatcherZdos[i];
			if (zDO == null)
			{
				continue;
			}
			num++;
			int num8 = 0;
			long num9 = 0L;
			try
			{
				num8 = zDO.GetInt("MS_Riko_Killed");
			}
			catch
			{
			}
			try
			{
				num9 = zDO.GetLong("MS_Riko_DestroyAt", 0L);
			}
			catch
			{
			}
			if (num8 == 1)
			{
				num2++;
				continue;
			}
			if (num9 > 0)
			{
				num2++;
				continue;
			}
			int num10 = 0;
			try
			{
				if (_hashInUse != 0)
				{
					num10 = zDO.GetInt(_hashInUse);
				}
			}
			catch
			{
				num10 = 0;
			}
			if (num10 != 0)
			{
				num3++;
				continue;
			}
			if (!ZdoInventoryIsEmptyDecoded_Cached(text, zDO, out var _, out var _, out var _))
			{
				num4++;
				continue;
			}
			GameObject gameObject = null;
			try
			{
				gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(zDO.m_uid) : null);
			}
			catch
			{
			}
			if (gameObject != null)
			{
				long num11 = 0L;
				if (flag && value != null && value.DestroyDelay > 0f)
				{
					num11 = Mathf.CeilToInt(value.DestroyDelay);
				}
				long destroyAtS = nowSeconds + num11;
				bool flag2 = TryMarkKilledIfNeeded(zDO, text, destroyAtS, "EmptyWatcher");
				if (flag2)
				{
					num5++;
				}
				if (!flag2)
				{
					continue;
				}
				ZNetView zNetView = null;
				try
				{
					zNetView = gameObject.GetComponent<ZNetView>();
				}
				catch
				{
				}
				if (zNetView != null && zNetView.IsValid())
				{
					TriggerLoadedRikoVanishWithFx(zNetView, text, "EmptyWatcher loaded");
					num6++;
					if (num11 <= 0)
					{
						DestroyKilledLoadedRiko(zNetView, text, "EmptyWatcher loaded delay=0", playFx: false);
					}
				}
			}
			else
			{
				ForceDestroyZDO_AndEnqueue(zDO, text, "EmptyWatcher notLoaded immediate");
				num7++;
			}
		}
		LogWatcher($"server EmptyWatcher SUMMARY prefab={text} scanned={num} skippedKilled={num2} skippedInUse={num3} skippedNotEmpty={num4} " + $"markedKilled={num5} immediateLoaded={num6} immediateZdo={num7} cacheSize={_itemsCache.Count}");
		_emptyWatcherPrefabIndex++;
		_emptyWatcherSectorIndex = 0;
		_emptyWatcherZdos.Clear();
		if (_emptyWatcherPrefabIndex >= Defs.Length)
		{
			_emptyWatcherInProgress = false;
		}
	}

	private static void EnsureZdoVarHashes()
	{
		if (_hashInUse != 0 && _hashItems != 0)
		{
			return;
		}
		try
		{
			FieldInfo fieldInfo = AccessTools.Field(typeof(ZDOVars), "s_inUse");
			if (fieldInfo != null && fieldInfo.GetValue(null) is int num && num != 0)
			{
				_hashInUse = num;
			}
		}
		catch
		{
		}
		try
		{
			FieldInfo fieldInfo2 = AccessTools.Field(typeof(ZDOVars), "s_items");
			if (fieldInfo2 != null && fieldInfo2.GetValue(null) is int num2 && num2 != 0)
			{
				_hashItems = num2;
			}
		}
		catch
		{
		}
		if (_hashInUse == 0)
		{
			try
			{
				_hashInUse = "InUse".GetStableHashCode();
			}
			catch
			{
			}
		}
		if (_hashItems == 0)
		{
			try
			{
				_hashItems = "items".GetStableHashCode();
			}
			catch
			{
			}
		}
	}

	private static int ComputeQuickHash(byte[] data)
	{
		if (data == null || data.Length == 0)
		{
			return 0;
		}
		int num = 17;
		int num2 = data.Length;
		num = num * 31 + num2;
		int num3 = Mathf.Min(16, num2);
		for (int i = 0; i < num3; i++)
		{
			num = num * 31 + data[i];
		}
		int num4 = Mathf.Min(16, num2 - num3);
		for (int j = 0; j < num4; j++)
		{
			num = num * 31 + data[num2 - 1 - j];
		}
		return num;
	}

	private static bool ZdoInventoryIsEmptyDecoded_Cached(string rootPrefabName, ZDO zdo, out int decodedCount, out int itemsLen, out string itemsPreview)
	{
		decodedCount = -1;
		itemsLen = -1;
		itemsPreview = "";
		if (zdo == null)
		{
			return false;
		}
		EnsureZdoVarHashes();
		byte[] array = null;
		try
		{
			if (_hashItems != 0)
			{
				array = zdo.GetByteArray(_hashItems);
			}
		}
		catch
		{
			array = null;
		}
		itemsLen = array?.Length ?? 0;
		if (array == null)
		{
			decodedCount = -1;
			return false;
		}
		int num = ComputeQuickHash(array);
		if (_itemsCache.TryGetValue(zdo.m_uid, out var value) && value.ItemsLen == itemsLen && value.QuickHash == num)
		{
			value.LastTouchTime = Time.time;
			_itemsCache[zdo.m_uid] = value;
			decodedCount = value.DecodedCount;
			return value.IsEmpty;
		}
		try
		{
			int w = 4;
			int h = 1;
			if (LivingContainerConfig.RikoConfigs.TryGetValue(GetRikoId(rootPrefabName), out var value2))
			{
				try
				{
					w = Mathf.Max(1, value2.ContainerWidth.Value);
				}
				catch
				{
				}
				try
				{
					h = Mathf.Max(1, value2.ContainerHeight.Value);
				}
				catch
				{
				}
			}
			Inventory inventory = new Inventory("MS_Riko_tmp", null, w, h);
			ZPackage pkg = new ZPackage(array);
			inventory.Load(pkg);
			int num2;
			try
			{
				num2 = inventory.NrOfItems();
			}
			catch
			{
				num2 = 0;
			}
			decodedCount = num2;
			bool flag = num2 == 0;
			_itemsCache[zdo.m_uid] = new ItemsCacheEntry
			{
				ItemsLen = itemsLen,
				QuickHash = num,
				IsEmpty = flag,
				DecodedCount = num2,
				LastTouchTime = Time.time
			};
			return flag;
		}
		catch
		{
			decodedCount = -2;
			_itemsCache[zdo.m_uid] = new ItemsCacheEntry
			{
				ItemsLen = itemsLen,
				QuickHash = num,
				IsEmpty = false,
				DecodedCount = -2,
				LastTouchTime = Time.time
			};
			return false;
		}
	}

	private static void CleanupItemsCacheIfNeeded()
	{
		float time = Time.time;
		if (time < _itemsCacheNextCleanupTime)
		{
			return;
		}
		_itemsCacheNextCleanupTime = time + 60f;
		if (_itemsCache.Count == 0)
		{
			return;
		}
		float num = ((_itemsCache.Count > 4096) ? 210f : 600f);
		if (_itemsCacheKeysTmp == null)
		{
			_itemsCacheKeysTmp = new List<ZDOID>(256);
		}
		_itemsCacheKeysTmp.Clear();
		foreach (KeyValuePair<ZDOID, ItemsCacheEntry> item in _itemsCache)
		{
			if (time - item.Value.LastTouchTime > num)
			{
				_itemsCacheKeysTmp.Add(item.Key);
			}
		}
		for (int i = 0; i < _itemsCacheKeysTmp.Count; i++)
		{
			_itemsCache.Remove(_itemsCacheKeysTmp[i]);
		}
		if (_itemsCache.Count <= 4096)
		{
			return;
		}
		_itemsCacheKeysTmp.Clear();
		int num2 = Mathf.Min(_itemsCache.Count - 4096, 512);
		foreach (KeyValuePair<ZDOID, ItemsCacheEntry> item2 in _itemsCache)
		{
			_itemsCacheKeysTmp.Add(item2.Key);
			if (_itemsCacheKeysTmp.Count >= num2)
			{
				break;
			}
		}
		for (int j = 0; j < _itemsCacheKeysTmp.Count; j++)
		{
			_itemsCache.Remove(_itemsCacheKeysTmp[j]);
		}
	}

	private static bool EnsureServerOwnership(ZNetView nv, ZDO zdo, string reason)
	{
		if (ZNet.instance == null || !ZNet.instance.IsServer())
		{
			return false;
		}
		bool flag = false;
		try
		{
			if (nv != null && nv.IsValid())
			{
				if (nv.IsOwner())
				{
					return true;
				}
				try
				{
					nv.ClaimOwnership();
				}
				catch
				{
				}
				if (nv.IsOwner())
				{
					flag = true;
				}
			}
		}
		catch
		{
		}
		try
		{
			if (!flag && zdo != null)
			{
				if (!zdo.IsOwner())
				{
					zdo.SetOwner(ZDOMan.GetSessionID());
				}
				if (zdo.IsOwner())
				{
					flag = true;
				}
			}
		}
		catch
		{
		}
		if (!flag)
		{
			bool flag2 = false;
			bool flag3 = false;
			try
			{
				flag2 = nv != null && nv.IsValid() && nv.IsOwner();
			}
			catch
			{
			}
			try
			{
				flag3 = zdo?.IsOwner() ?? false;
			}
			catch
			{
			}
			LogLife(string.Format("server Ownership FAIL reason={0} uid={1} nvOwner={2} zdoOwner={3}", reason, (zdo != null) ? zdo.m_uid.ToString() : "null", flag2, flag3));
		}
		return flag;
	}

	private static bool TryMarkKilledIfNeeded(ZDO zdo, string prefab, long destroyAtS, string reason, ZNetView nvMaybe = null)
	{
		if (zdo == null || string.IsNullOrEmpty(prefab))
		{
			return false;
		}
		int num = 0;
		long num2 = 0L;
		try
		{
			num = zdo.GetInt("MS_Riko_Killed");
		}
		catch
		{
		}
		try
		{
			num2 = zdo.GetLong("MS_Riko_DestroyAt", 0L);
		}
		catch
		{
		}
		if (num == 1)
		{
			return false;
		}
		if (num2 > 0)
		{
			return false;
		}
		if (!EnsureServerOwnership(nvMaybe, zdo, "MarkKilled(" + reason + ")"))
		{
			LogLife($"server MarkKilled SKIP_NOT_OWNER prefab={prefab} uid={zdo.m_uid} reason={reason}");
			return false;
		}
		try
		{
			zdo.Set("MS_Riko_Killed", 1);
			zdo.Set("MS_Riko_DestroyAt", destroyAtS);
		}
		catch
		{
			LogLife($"server MarkKilled SET_FAIL prefab={prefab} uid={zdo.m_uid} reason={reason}");
			return false;
		}
		_itemsCache.Remove(zdo.m_uid);
		LogLife($"server MarkKilled OK prefab={prefab} uid={zdo.m_uid} destroyAt={destroyAtS} reason={reason}");
		return true;
	}

	private static bool TryPlayVfxOnce(ZDO zdo, LivingContainerDef def, GameObject go, string prefabName, string reason)
	{
		if (zdo == null || def == null || go == null)
		{
			return false;
		}
		try
		{
			if (zdo.GetInt("MS_Riko_VfxPlayed") == 1)
			{
				return false;
			}
			zdo.Set("MS_Riko_VfxPlayed", 1);
		}
		catch
		{
		}
		bool flag = SpawnVfx(def, go);
		LogLife($"server VFX PLAY prefab={prefabName} uid={zdo.m_uid} spawned={flag} reason={reason}");
		return flag;
	}

	private static bool TryDecrementWorldCountOnFinalDestroy(ZDO zdo, string prefab, string reason)
	{
		if (zdo == null || string.IsNullOrEmpty(prefab))
		{
			return false;
		}
		try
		{
			if (zdo.GetInt("MS_Riko_FinalDestroyCounted") == 1)
			{
				return false;
			}
			zdo.Set("MS_Riko_FinalDestroyCounted", 1);
		}
		catch
		{
		}
		if (!WorldCounts.TryGetValue(prefab, out var value))
		{
			return false;
		}
		int num = Mathf.Max(0, value - 1);
		WorldCounts[prefab] = num;
		LogPerf($"WorldCounts FINAL_DEC prefab={prefab} {value}->{num} reason={reason} uid={zdo.m_uid}");
		return true;
	}

	private static void TriggerLoadedRikoVanishWithFx(ZNetView nv, string prefabName, string reason)
	{
		if (!(nv == null) && nv.IsValid())
		{
			ZDO zDO = null;
			try
			{
				zDO = nv.GetZDO();
			}
			catch
			{
			}
			if (EnsureServerOwnership(nv, zDO, "TriggerLoadedVanish(" + reason + ")") && DefByPrefab.TryGetValue(prefabName, out var value) && value != null)
			{
				bool flag = TryPlayVfxOnce(zDO, value, nv.gameObject, prefabName, reason);
				LogLife(string.Format("server TriggerLoadedVanish prefab={0} uid={1} ok={2} reason={3}", prefabName, (zDO != null) ? zDO.m_uid.ToString() : "null", flag, reason));
			}
		}
	}

	private static void DestroyKilledLoadedRiko(ZNetView nv, string prefabName, string reason, bool playFx)
	{
		if (nv == null || !nv.IsValid())
		{
			return;
		}
		ZDO zDO = null;
		try
		{
			zDO = nv.GetZDO();
		}
		catch
		{
		}
		if (!EnsureServerOwnership(nv, zDO, "DestroyLoaded(" + reason + ")"))
		{
			return;
		}
		LivingContainerDef value = null;
		DefByPrefab.TryGetValue(prefabName, out value);
		if (playFx && value != null)
		{
			TryPlayVfxOnce(zDO, value, nv.gameObject, prefabName, reason);
		}
		try
		{
			TryDecrementWorldCountOnFinalDestroy(zDO, prefabName, "LoadedDestroy(" + reason + ")");
			nv.Destroy();
			LogLife(string.Format("server LoadedDestroy OK prefab={0} uid={1} playFx={2} reason={3}", prefabName, (zDO != null) ? zDO.m_uid.ToString() : "null", playFx, reason));
		}
		catch
		{
			try
			{
				if (zDO != null)
				{
					ForceDestroyZDO_AndEnqueue(zDO, prefabName, "LoadedDestroyFallback(" + reason + ")");
				}
			}
			catch
			{
			}
		}
	}

	private static void ForceDestroyZDO_AndEnqueue(ZDO zdo, string prefabName, string reason)
	{
		if (zdo == null || ZDOMan.instance == null)
		{
			return;
		}
		try
		{
			if (!zdo.IsOwner())
			{
				zdo.SetOwner(ZDOMan.GetSessionID());
			}
		}
		catch
		{
		}
		try
		{
			if (zdo.IsOwner())
			{
				TryDecrementWorldCountOnFinalDestroy(zdo, prefabName, "DestroyZDO(" + reason + ")");
				ZDOMan.instance.DestroyZDO(zdo);
				LogLife($"server Enqueued DestroyZDO reason={reason} uid={zdo.m_uid}");
			}
			else
			{
				LogLife($"server DestroyZDO NOT_OWNER reason={reason} uid={zdo.m_uid}");
			}
		}
		catch
		{
		}
		_itemsCache.Remove(zdo.m_uid);
	}

	private static void TryPurgeExpiredOrKilledRikoZDOs()
	{
		if (ZNet.instance == null || !ZNet.instance.IsServer() || ZDOMan.instance == null || (!PurgeInProgress && !HasAnyKnownRikoInWorld()))
		{
			return;
		}
		float time = Time.time;
		if (!PurgeInProgress)
		{
			if (time < NextTtlScanTime)
			{
				return;
			}
			NextTtlScanTime = time + 45f;
			PurgeInProgress = true;
			PurgePrefabIndex = 0;
			PurgeSectorIndex = 0;
			PurgeZdos.Clear();
		}
		string text = null;
		while (PurgePrefabIndex < Defs.Length)
		{
			LivingContainerDef livingContainerDef = Defs[PurgePrefabIndex];
			if (livingContainerDef != null && !string.IsNullOrEmpty(livingContainerDef.Prefab))
			{
				text = livingContainerDef.Prefab;
				break;
			}
			PurgePrefabIndex++;
		}
		if (text == null)
		{
			PurgeInProgress = false;
			return;
		}
		bool allZDOsWithPrefabIterative;
		try
		{
			allZDOsWithPrefabIterative = ZDOMan.instance.GetAllZDOsWithPrefabIterative(text, PurgeZdos, ref PurgeSectorIndex);
		}
		catch
		{
			PurgeInProgress = false;
			return;
		}
		if (!allZDOsWithPrefabIterative)
		{
			return;
		}
		long nowSeconds = GetNowSeconds();
		long num = 1200L;
		long num2 = 120L;
		for (int i = 0; i < PurgeZdos.Count; i++)
		{
			ZDO zDO = PurgeZdos[i];
			if (zDO == null)
			{
				continue;
			}
			int num3 = 0;
			long num4 = 0L;
			try
			{
				num3 = zDO.GetInt("MS_Riko_Killed");
			}
			catch
			{
			}
			if (num3 == 1)
			{
				try
				{
					num4 = zDO.GetLong("MS_Riko_DestroyAt", 0L);
				}
				catch
				{
				}
				if (num4 > 0 && nowSeconds < num4)
				{
					continue;
				}
				try
				{
					if (ZNetScene.instance.FindInstance(zDO.m_uid) != null)
					{
						continue;
					}
				}
				catch
				{
				}
				ForceDestroyZDO_AndEnqueue(zDO, text, "TTL killed=1 due");
				continue;
			}
			long num5 = 0L;
			long num6 = 0L;
			try
			{
				num5 = zDO.GetLong("MS_Riko_SpawnTime", 0L);
				num6 = zDO.GetLong("MS_Riko_LastSeenTime", 0L);
			}
			catch
			{
				continue;
			}
			if (num5 <= 0)
			{
				try
				{
					zDO.Set("MS_Riko_SpawnTime", nowSeconds);
				}
				catch
				{
				}
				try
				{
					zDO.Set("MS_Riko_LastSeenTime", nowSeconds);
				}
				catch
				{
				}
				continue;
			}
			if (num6 <= 0)
			{
				try
				{
					zDO.Set("MS_Riko_LastSeenTime", nowSeconds);
				}
				catch
				{
				}
				continue;
			}
			long num7 = nowSeconds - num5;
			long num8 = nowSeconds - num6;
			if (num7 < num || num8 < num2)
			{
				continue;
			}
			try
			{
				if (ZNetScene.instance.FindInstance(zDO.m_uid) != null)
				{
					continue;
				}
			}
			catch
			{
			}
			TryMarkKilledIfNeeded(zDO, text, nowSeconds, "TTL expired");
			ForceDestroyZDO_AndEnqueue(zDO, text, "TTL expired");
		}
		PurgePrefabIndex++;
		PurgeSectorIndex = 0;
		PurgeZdos.Clear();
		if (PurgePrefabIndex >= Defs.Length)
		{
			PurgeInProgress = false;
		}
	}

	[HarmonyPatch(typeof(ZNetView), "Awake")]
	[HarmonyPostfix]
	private static void ZNetView_Awake_Postfix(ZNetView __instance)
	{
		if (!LivingContainerConfig.IsRikoEnabled() || __instance == null)
		{
			return;
		}
		GameObject gameObject = __instance.gameObject;
		if (gameObject == null)
		{
			return;
		}
		BuildDefCache();
		string prefabName = Utils.GetPrefabName(gameObject.name);
		if (!DefByPrefab.TryGetValue(prefabName, out var value))
		{
			return;
		}
		AttachPinComponent(gameObject, value);
		EnsureRegistryComponent(gameObject);
		ZDO zDO = null;
		try
		{
			zDO = __instance.GetZDO();
		}
		catch
		{
		}
		if (zDO == null)
		{
			return;
		}
		int num = 0;
		long num2 = 0L;
		try
		{
			num = zDO.GetInt("MS_Riko_Killed");
		}
		catch
		{
		}
		try
		{
			num2 = zDO.GetLong("MS_Riko_DestroyAt", 0L);
		}
		catch
		{
		}
		if (num == 1 && ZNet.instance != null && ZNet.instance.IsServer())
		{
			long nowSeconds = GetNowSeconds();
			if (num2 <= 0 || nowSeconds >= num2)
			{
				DestroyKilledLoadedRiko(__instance, prefabName, "ZNetView.Awake killed due", playFx: true);
				return;
			}
			LogLife($"server KilledObject KEEP_UNTIL prefab={prefabName} uid={zDO.m_uid} now={nowSeconds} destroyAt={num2}");
		}
		try
		{
			long nowSeconds2 = GetNowSeconds();
			if (zDO.GetLong("MS_Riko_SpawnTime", 0L) <= 0)
			{
				zDO.Set("MS_Riko_SpawnTime", nowSeconds2);
			}
			if (zDO.GetInt("MS_Riko_VfxPlayed", -1) < 0)
			{
				zDO.Set("MS_Riko_VfxPlayed", 0);
			}
			if (zDO.GetInt("MS_Riko_FinalDestroyCounted", -1) < 0)
			{
				zDO.Set("MS_Riko_FinalDestroyCounted", 0);
			}
		}
		catch
		{
		}
	}

	private static void HandleContainerClosed(Container container)
	{
		if (container == null || ZNet.instance == null || !ZNet.instance.IsServer())
		{
			return;
		}
		BuildDefCache();
		GameObject gameObject = container.gameObject;
		if (gameObject == null)
		{
			return;
		}
		string prefabName = Utils.GetPrefabName(gameObject.name);
		if (!DefByPrefab.TryGetValue(prefabName, out var value))
		{
			return;
		}
		ZNetView component = gameObject.GetComponent<ZNetView>();
		if (component == null || !component.IsValid())
		{
			return;
		}
		Inventory inventory = container.GetInventory();
		if (inventory == null || inventory.NrOfItems() != 0)
		{
			return;
		}
		ZDO zDO = null;
		try
		{
			zDO = component.GetZDO();
		}
		catch
		{
		}
		if (zDO == null)
		{
			return;
		}
		long nowSeconds = GetNowSeconds();
		long num = ((value.DestroyDelay > 0f) ? Mathf.CeilToInt(value.DestroyDelay) : 0);
		long num2 = nowSeconds + num;
		bool flag = TryMarkKilledIfNeeded(zDO, prefabName, num2, "ContainerEmpty", component);
		LogLife($"server ContainerEmpty MARK_KILLED prefab={prefabName} uid={zDO.m_uid} delay={value.DestroyDelay:0.00} destroyAt={num2} now={nowSeconds} changed={flag}");
		if (flag)
		{
			TriggerLoadedRikoVanishWithFx(component, prefabName, "ContainerEmpty");
			if (num <= 0)
			{
				DestroyKilledLoadedRiko(component, prefabName, "ContainerEmpty delay=0", playFx: false);
			}
		}
	}

	private static void ApplyContainerConfigToPrefab(LivingContainerDef def, GameObject prefab)
	{
		if (def == null || prefab == null || !LivingContainerConfig.RikoConfigs.TryGetValue(GetRikoId(def), out var value))
		{
			return;
		}
		Container component = prefab.GetComponent<Container>();
		if (component == null)
		{
			return;
		}
		PrefabContainerTuning prefabContainerTuning = new PrefabContainerTuning
		{
			Width = Mathf.Max(1, value.ContainerWidth.Value),
			Height = Mathf.Max(1, value.ContainerHeight.Value),
			LootMin = Mathf.Max(0, value.ContainerLootMin.Value),
			LootMax = Mathf.Max(0, value.ContainerLootMax.Value)
		};
		if (prefabContainerTuning.LootMax < prefabContainerTuning.LootMin)
		{
			prefabContainerTuning.LootMax = prefabContainerTuning.LootMin;
		}
		if (!AppliedPrefabTuning.TryGetValue(def.Prefab, out var value2) || !value2.Equals(prefabContainerTuning))
		{
			component.m_width = prefabContainerTuning.Width;
			component.m_height = prefabContainerTuning.Height;
			if (component.m_defaultItems != null)
			{
				component.m_defaultItems.m_dropMin = prefabContainerTuning.LootMin;
				component.m_defaultItems.m_dropMax = prefabContainerTuning.LootMax;
			}
			component.m_autoDestroyEmpty = false;
			AppliedPrefabTuning[def.Prefab] = prefabContainerTuning;
		}
	}

	[HarmonyPatch(typeof(Container), "Awake")]
	[HarmonyPrefix]
	private static void Container_Awake_ApplyRikoSize_Prefix(Container __instance)
	{
		if (__instance == null)
		{
			return;
		}
		GameObject gameObject = ((__instance.m_rootObjectOverride != null) ? __instance.m_rootObjectOverride.gameObject : __instance.gameObject);
		if (!(gameObject == null))
		{
			string prefabName = Utils.GetPrefabName(gameObject.name);
			BuildDefCache();
			if (DefByPrefab.ContainsKey(prefabName) && LivingContainerConfig.RikoConfigs.TryGetValue(GetRikoId(prefabName), out var value))
			{
				__instance.m_width = Mathf.Max(1, value.ContainerWidth.Value);
				__instance.m_height = Mathf.Max(1, value.ContainerHeight.Value);
			}
		}
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(Container), "AddDefaultItems")]
	private static void Container_AddDefaultItems_Prefix(Container __instance)
	{
		if (__instance == null || ZNet.instance == null || !ZNet.instance.IsServer())
		{
			return;
		}
		ZNetView component = __instance.GetComponent<ZNetView>();
		if (component == null || !component.IsValid() || !component.IsOwner())
		{
			return;
		}
		string prefabName = Utils.GetPrefabName(component.gameObject.name);
		BuildDefCache();
		if (!DefByPrefab.ContainsKey(prefabName) || !LivingContainerConfig.RikoConfigs.TryGetValue(GetRikoId(prefabName), out var value))
		{
			return;
		}
		DropTable defaultItems = __instance.m_defaultItems;
		if (defaultItems == null)
		{
			return;
		}
		string text = value.LootTable?.Value ?? string.Empty;
		if (string.IsNullOrWhiteSpace(text))
		{
			return;
		}
		string[] array = text.Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
		if (defaultItems.m_drops == null)
		{
			defaultItems.m_drops = new List<DropTable.DropData>();
		}
		defaultItems.m_drops.Clear();
		string[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			string text2 = array2[i].Trim();
			if (string.IsNullOrWhiteSpace(text2) || text2.StartsWith("#") || text2.StartsWith("//"))
			{
				continue;
			}
			string[] array3 = text2.Split(',');
			if (array3.Length < 4)
			{
				continue;
			}
			string name = array3[0].Trim();
			if (int.TryParse(array3[1].Trim(), out var result) && int.TryParse(array3[2].Trim(), out var result2) && float.TryParse(array3[3].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result3))
			{
				GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(name);
				if (!(itemPrefab == null))
				{
					DropTable.DropData item = new DropTable.DropData
					{
						m_item = itemPrefab,
						m_stackMin = Mathf.Max(1, result),
						m_stackMax = Mathf.Max(result, result2),
						m_weight = Mathf.Max(0f, result3),
						m_dontScale = false
					};
					defaultItems.m_drops.Add(item);
				}
			}
		}
	}

	private static void AttachPinComponent(GameObject go, LivingContainerDef def)
	{
		if (!(go == null) && def != null && !string.IsNullOrEmpty(def.PinSprite))
		{
			LivingContainerPinComponent livingContainerPinComponent = go.GetComponent<LivingContainerPinComponent>();
			if (livingContainerPinComponent == null)
			{
				livingContainerPinComponent = go.AddComponent<LivingContainerPinComponent>();
			}
			livingContainerPinComponent.PinSprite = def.PinSprite;
			livingContainerPinComponent.PinText = def.PinText ?? "";
			livingContainerPinComponent.PinAnimate = def.PinAnimate;
			livingContainerPinComponent.PinDoubleSize = def.PinDoubleSize;
		}
	}

	private static bool SpawnVfx(LivingContainerDef def, GameObject go)
	{
		if (def == null || string.IsNullOrEmpty(def.VfxPrefab))
		{
			return false;
		}
		if (ZNetScene.instance == null || go == null)
		{
			return false;
		}
		GameObject prefab = ZNetScene.instance.GetPrefab(def.VfxPrefab);
		if (prefab == null)
		{
			LogLife("server VFX MISSING prefab=" + def.VfxPrefab);
			return false;
		}
		try
		{
			if (prefab.GetComponent<ZNetView>() != null)
			{
				bool flag = UnityEngine.Object.Instantiate(prefab, go.transform.position, go.transform.rotation) != null;
				LogLife($"server VFX NET_SPAWN prefab={def.VfxPrefab} ok={flag}");
				return flag;
			}
			UnityEngine.Object.Instantiate(prefab, go.transform.position, go.transform.rotation);
			LogLife("server VFX LOCAL_SPAWN prefab=" + def.VfxPrefab + " ok=true");
			return true;
		}
		catch (Exception ex)
		{
			LogLife("server VFX SPAWN_FAIL prefab=" + def.VfxPrefab + " error=" + ex.GetType().Name);
			return false;
		}
	}

	private static void FixSpawnInsideGeometry(GameObject go)
	{
		if (!(go == null))
		{
			RikoSpawnStabilizer rikoSpawnStabilizer = go.GetComponent<RikoSpawnStabilizer>();
			if (rikoSpawnStabilizer == null)
			{
				rikoSpawnStabilizer = go.AddComponent<RikoSpawnStabilizer>();
			}
			rikoSpawnStabilizer.Init();
		}
	}

	private static void StabilizeOnce(GameObject go)
	{
		if (!(go == null))
		{
			Vector3 position = go.transform.position;
			go.transform.position = position + Vector3.up * 0.35f;
			if (TryFindSolidBelow(go.transform.position + Vector3.up * 0.25f, 8f, out var ground))
			{
				go.transform.position = ground + Vector3.up * 0.03f;
			}
			else
			{
				go.transform.position = position + Vector3.up * 0.1f;
			}
			if (IsBodyOverlapping(go.transform.position))
			{
				go.transform.position += Vector3.up * 0.6f;
			}
		}
	}

	private static bool TryFindSolidBelow(Vector3 origin, float maxDist, out Vector3 ground)
	{
		ground = origin;
		RaycastHit[] array = Physics.RaycastAll(origin, Vector3.down, maxDist, SolidMask, QueryTriggerInteraction.Ignore);
		if (array == null || array.Length == 0)
		{
			return false;
		}
		Array.Sort(array, (RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance));
		RaycastHit[] array2 = array;
		for (int num = 0; num < array2.Length; num++)
		{
			RaycastHit raycastHit = array2[num];
			if (!(raycastHit.collider == null) && !raycastHit.collider.isTrigger)
			{
				ground = raycastHit.point + raycastHit.normal * 0.02f;
				return true;
			}
		}
		return false;
	}

	private static bool IsBodyOverlapping(Vector3 basePos)
	{
		Vector3 start = basePos + Vector3.up * 0.25f;
		Vector3 end = basePos + Vector3.up * 1.05f;
		float radius = 0.2f;
		return Physics.CheckCapsule(start, end, radius, SolidMask, QueryTriggerInteraction.Ignore);
	}

	private static Vector3 PickPoint(Vector3 o, float min, float max)
	{
		float num = UnityEngine.Random.Range(min, max);
		Vector2 vector = UnityEngine.Random.insideUnitCircle.normalized * num;
		return new Vector3(o.x + vector.x, o.y + 2f, o.z + vector.y);
	}

	private static void BuildDefCache()
	{
		if (DefByPrefab.Count <= 0)
		{
			LivingContainerDef[] defs = Defs;
			foreach (LivingContainerDef livingContainerDef in defs)
			{
				ApplyConfig(livingContainerDef);
				DefByPrefab[livingContainerDef.Prefab] = livingContainerDef;
			}
		}
	}

	private static void RefreshDefsFromConfig()
	{
		for (int i = 0; i < Defs.Length; i++)
		{
			ApplyConfig(Defs[i]);
		}
	}

	private static void ApplyConfig(LivingContainerDef def)
	{
		if (def != null && LivingContainerConfig.RikoConfigs.TryGetValue(GetRikoId(def), out var value))
		{
			def.CheckInterval = Mathf.Max(1f, value.CheckInterval.Value);
			def.SpawnChance = Mathf.Clamp01(value.SpawnChance.Value);
			def.MaxInWorld = Mathf.Max(0, value.MaxInWorld.Value);
			def.MinDistance = Mathf.Max(0f, value.MinDistance.Value);
			def.MaxDistance = Mathf.Max(def.MinDistance, value.MaxDistance.Value);
			def.MinAltitude = value.MinAltitude.Value;
			def.MaxAltitude = Mathf.Max(def.MinAltitude, value.MaxAltitude.Value);
		}
	}

	private static string GetRikoId(LivingContainerDef def)
	{
		if (def == null)
		{
			return string.Empty;
		}
		return GetRikoId(def.Prefab);
	}

	private static string GetRikoId(string prefabName)
	{
		string text = prefabName ?? string.Empty;
		if (!text.StartsWith("EncounterCreatureRiko", StringComparison.Ordinal) || !text.EndsWith("_DO", StringComparison.Ordinal))
		{
			return text;
		}
		return text.Substring("EncounterCreatureRiko".Length, text.Length - "EncounterCreatureRiko".Length - "_DO".Length);
	}

	private static long GetNowSeconds()
	{
		try
		{
			if (ZNet.instance != null)
			{
				long num = ZNet.instance.GetTime().Ticks / 10000000;
				if (num > 0)
				{
					return num;
				}
			}
		}
		catch
		{
		}
		return DateTime.UtcNow.Ticks / 10000000;
	}
}
