using System;
using System.Collections.Generic;
using AllInOne.Terrain.Caves.Digging;
using AllInOne.Terrain.Caves.Util;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Voxels;

internal static partial class VoxelWorld
{
	private sealed class OriginScope : IDisposable
	{
		private readonly byte _previous;

		public OriginScope(byte origin)
		{
			_previous = _origin;
			_origin = origin;
		}

		public void Dispose()
		{
			_origin = _previous;
		}
	}

	private readonly struct RevisionStamp(ZDOID uid, uint revision)
	{
		public readonly ZDOID Uid = uid;

		public readonly uint Revision = revision;
	}

	private sealed class ZoneOps
	{
		public byte[]? Payload;
		public int? Waiting;

		public bool Unreadable;

		public readonly List<CarveOp> Operations = new();

		public readonly HashSet<CarveOp.Key> Keys = new HashSet<CarveOp.Key>();

		public void Take(List<CarveOp> operations)
		{
			Unreadable = false;
			Operations.Clear();
			Keys.Clear();
			foreach (CarveOp operation in operations)
			{
				if (Keys.Add(operation.DedupKey))
				{
					Operations.Add(operation);
				}
			}
		}
	}

	private readonly struct SectorProbe(float time, bool hasData)
	{
		public readonly float Time = time;

		public readonly bool HasData = hasData;
	}

	public const float CarvedGroundGap = 0.35f;

	internal static readonly Dictionary<Heightmap, VoxelZone> Zones = new();

	private static readonly List<Heightmap> TemporaryHeightmaps = new();

	private static readonly List<Heightmap> PumpList = new();

	private const float DeepestHeldDepth = 260f;

	private const float MinDigRadius = 0.25f;

	private const float MaxDigRadius = 8f;

	public const float HardMaxDigRadius = 8f;

	private const float MinPlaneRadius = 0.5f;

	private const float MaxPlaneRadius = 6f;

	private const float MinRaiseDelta = 0.1f;

	private const float MaxRaiseDelta = 8f;

	private const float MinScoopDepth = 0.25f;

	private const float MaxScoopDepth = 2f;

	private const float MaxRaisePower = 8f;

	private static byte _origin = 0;

	private const float PrunePad = 8f;

	private const float AutoPruneRadius = 12f;

	public static float LastSwingPrunedVolume;

	private static readonly List<Bounds> PruneBoxes = new();

	private const float NoEffectQuiet = 2.5f;

	private static float _lastEffectTime = -99f;

	private const int MaxApplyAttempts = 600;

	private static readonly Dictionary<long, RevisionStamp> LastRev = new();

	private static readonly Dictionary<long, int> FailedAttempts = new();

	private static readonly Dictionary<long, ZoneOps> OpCache = new();

	private static readonly Dictionary<long, SectorProbe> SectorProbes = new();

	private static readonly List<ZDO> SectorZdos = new();

	private const float SectorCacheSeconds = 0.5f;

	private static readonly SimulationDistance ThisSectorOnly = new SimulationDistance(0, 0);

	private const int MaxCachedSectors = 512;

	private static readonly List<CarveOp> ReplayedOps = new();

	private const int BulkReplay = 8;

	private const float NearestDigFallback = 8f;

	public static string DebugMode { get; private set; } = "all";

	public static bool DebugChunksVisible
	{
		get
		{
			string debugMode = DebugMode;
			if (debugMode == "all" || debugMode == "voxel")
			{
				return true;
			}
			return false;
		}
	}

	public static bool DebugVanillaVisible => DebugMode == "vanilla";

	public static bool OverworldVisible { get; private set; } = true;

	public static VoxelZone? GetZone(Heightmap? heightmap)
	{
		if (!(heightmap != null) || !Zones.TryGetValue(heightmap, out VoxelZone value))
		{
			return null;
		}
		return value;
	}

	public static VoxelZone? EnsureZone(Heightmap heightmap, List<CarveOp>? initial = null)
	{
		if (Zones.TryGetValue(heightmap, out VoxelZone value))
		{
			return value;
		}
		VoxelZone voxelZone = new();
		var build = PerformanceMetrics.Start();
		if (!voxelZone.Build(heightmap, initial))
		{
			return null;
		}
		Zones[heightmap] = voxelZone;
		if (build.Active) AllInOnePlugin.Log.Debug?.Write(string.Format("Voxelized zone at {0}: grid {1}x{2}x{3}, data built in {4:F1} ms", new object[5]
		{
			heightmap.transform.position,
			voxelZone.NX,
			voxelZone.NY,
			voxelZone.NZ,
			build.ElapsedMilliseconds
		}));
		NotifyNeighbors(heightmap);
		return voxelZone;
	}

	public static void RemoveZone(Heightmap heightmap, bool restoreHeightmap)
	{
		ForgetZone(heightmap.transform.position);
		if (Zones.TryGetValue(heightmap, out VoxelZone value))
		{
			value.Dispose(restoreHeightmap);
			Zones.Remove(heightmap);
			if (restoreHeightmap) TerrainDomain.SurfaceChanged(heightmap);
			DistantLod.RefreshAt(heightmap);
			NotifyNeighbors(heightmap);
		}
	}

	public static VoxelZone? GetActiveZoneAt(Vector3 position)
	{
		if (Zones.Count == 0) return null;
		VoxelZone zone = GetZone(Heightmap.FindHeightmap(position));
		if (zone == null || !zone.IsActive)
		{
			return null;
		}
		return zone;
	}

	public static bool IsCarvedZoneAt(Vector3 position)
	{
		return GetActiveZoneAt(position)?.HasCarvedGeometry ?? false;
	}

	public static void NotifyNeighbors(Heightmap heightmap)
	{
		ForEachNeighborZone(heightmap, (VoxelZone zone) =>
		{
			zone.OnNeighborChanged();
		});
	}

	public static void DirtyNeighborsForOp(Heightmap heightmap, CarveOp operation)
	{
		ForEachNeighborZone(heightmap, (VoxelZone zone) =>
		{
			zone.MarkOpDirty(operation);
		});
	}

	public static void MeshNeighborsForOpNow(Heightmap heightmap, CarveOp operation)
	{
		ForEachNeighborZone(heightmap, (VoxelZone zone) =>
		{
			zone.MeshOpNow(operation);
		});
	}

	public static void DirtyNeighborRims(Heightmap heightmap)
	{
		ForEachNeighborZone(heightmap, (VoxelZone zone) =>
		{
			zone.MarkRimDirty();
		});
	}

	private static void ForEachNeighborZone(Heightmap heightmap, Action<VoxelZone> action)
	{
		foreach (Vector3 item in NeighborPositions(heightmap))
		{
			VoxelZone zone = GetZone(Heightmap.FindHeightmap(item));
			if (zone != null)
			{
				action(zone);
			}
		}
	}

	private static IEnumerable<Vector3> NeighborPositions(Heightmap heightmap)
	{
		float size = (float)heightmap.m_width * heightmap.m_scale;
		Vector3 center = heightmap.transform.position;
		int zOffset = -1;
		while (zOffset <= 1)
		{
			int num;
			for (int xOffset = -1; xOffset <= 1; xOffset = num)
			{
				if (xOffset != 0 || zOffset != 0)
				{
					yield return center + new Vector3((float)xOffset * size, 0f, (float)zOffset * size);
				}
				num = xOffset + 1;
			}
			num = zOffset + 1;
			zOffset = num;
		}
	}

	public static void SetDebugView(string mode, Vector3 center, float radius)
	{
		DebugMode = mode;
		bool flag = ((mode == "all" || mode == "voxel") ? true : false);
		bool chunksVisible = flag;
		flag = ((mode == "all" || mode == "vanilla") ? true : false);
		bool flag2 = flag;
		flag = ((mode == "all" || mode == "lod") ? true : false);
		bool visible = flag;
		TemporaryHeightmaps.Clear();
		Heightmap.FindHeightmap(center, radius, TemporaryHeightmaps);
		foreach (Heightmap temporaryHeightmap in TemporaryHeightmaps)
		{
			VoxelZone zone = GetZone(temporaryHeightmap);
			zone?.SetChunksVisible(chunksVisible);
			if (!(temporaryHeightmap.m_meshRenderer == null))
			{
				bool flag3 = !(zone?.IsActive ?? false);
				temporaryHeightmap.m_meshRenderer.enabled = ((mode == "all") ? flag3 : flag2);
			}
		}
		DistantLod.SetVisible(visible);
	}

	public static void OnHeightmapDestroyed(Heightmap heightmap)
	{
		RemoveZone(heightmap, restoreHeightmap: false);
	}

	public static void OnHeightmapRegenerated(Heightmap heightmap)
	{
		if (!(heightmap == null) && !heightmap.IsDistantLod)
		{
			VoxelZone zone = GetZone(heightmap);
			if ((zone == null || zone.Rebuild()) && (zone != null || !DrawsDugRim(heightmap) || EnsureZone(heightmap) == null))
			{
				NotifyNeighbors(heightmap);
			}
		}
	}

	private static void EnsureRimZones(Heightmap heightmap, VoxelZone zone, bool rush)
	{
		if (!zone.WritesLowX && !zone.WritesLowZ)
		{
			return;
		}
		float num = (float)heightmap.m_width * heightmap.m_scale;
		Vector3 position = heightmap.transform.position;
		for (int i = -1; i <= 0; i++)
		{
			for (int j = -1; j <= 0; j++)
			{
				if ((j == 0 && i == 0) || (j < 0 && !zone.WritesLowX) || (i < 0 && !zone.WritesLowZ))
				{
					continue;
				}
				Heightmap heightmap2 = Heightmap.FindHeightmap(position + new Vector3((float)j * num, 0f, (float)i * num));
				if (!(heightmap2 == null))
				{
					VoxelZone voxelZone = EnsureZone(heightmap2);
					if (rush)
					{
						voxelZone?.Rush();
					}
				}
			}
		}
	}

	private static bool DrawsDugRim(Heightmap heightmap)
	{
		float num = (float)heightmap.m_width * heightmap.m_scale;
		Vector3 position = heightmap.transform.position;
		for (int i = 0; i <= 1; i++)
		{
			for (int j = 0; j <= 1; j++)
			{
				if (j != 0 || i != 0)
				{
					VoxelZone zone = GetZone(Heightmap.FindHeightmap(position + new Vector3((float)j * num, 0f, (float)i * num)));
					if (zone != null && (j == 0 || zone.WritesLowX) && (i == 0 || zone.WritesLowZ))
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	private static void SyncOverworldVisibility()
	{
		bool flag = RenderGroupSystem.IsGroupActive(RenderGroup.Overworld);
		if (flag == OverworldVisible)
		{
			return;
		}
		OverworldVisible = flag;
		foreach (VoxelZone value in Zones.Values)
		{
			value.SetOverworldVisible(flag);
		}
	}

	private static readonly MeshOrder order = new();
	private sealed class MeshOrder : IComparer<Heightmap>
	{
		internal Heightmap StandingOn;
		internal Vector3 Eye;
		internal bool HaveEye;

		public int Compare(Heightmap left, Heightmap right)
		{
			if (left == right) return 0;
			if (!left || !right) return left ? -1 : 1;
			var first = Zones[left];
			var second = Zones[right];
			int age = second.Urgency.CompareTo(first.Urgency);
			if (age != 0 && (first.Urgency > 1 || second.Urgency > 1)) return age;
			if (left == StandingOn) return -1;
			if (right == StandingOn) return 1;
			if (age != 0) return age;
			int priority = second.IsSwapPending.CompareTo(first.IsSwapPending);
			if (priority != 0 || !HaveEye) return priority;
			return (left.transform.position - Eye).sqrMagnitude.CompareTo((right.transform.position - Eye).sqrMagnitude);
		}
	}

	public static void PumpAllZones()
	{
		VoxelZone.DestroyFinishedOrphans();
		SyncOverworldVisibility();
		if (Zones.Count == 0)
		{
			if (DebugMode != "all")
			{
				DebugMode = "all";
				DistantLod.SetVisible(visible: true);
			}
			return;
		}
		PumpList.Clear();
		// Always drain abandoned meshes, even when the scene is idle. A completed
		// worker still has to hand its collider to Unity on the main thread.
		bool skipIdle = CaveSettings.SkipIdle.Value;
		foreach (var pair in Zones)
			if (!skipIdle || pair.Value.NeedsPump) PumpList.Add(pair.Key);
		if (PumpList.Count == 0) return;
		using var slice = FrameBudget.Enter();
		long meshStart = 0;
		var player = Settings.Dedicated ? null : Player.m_localPlayer;
		order.HaveEye = player;
		order.Eye = player ? player.transform.position : default;
		var standing = order.StandingOn = player ? Heightmap.FindHeightmap(order.Eye) : null;
		if (PumpList.Count > 1) PumpList.Sort(order);
		order.StandingOn = null;
		foreach (Heightmap pump in PumpList)
		{
			if (pump != null && Zones.TryGetValue(pump, out VoxelZone value))
			{
				value.Pump(ref meshStart, pump == standing);
			}
		}
	}
}
