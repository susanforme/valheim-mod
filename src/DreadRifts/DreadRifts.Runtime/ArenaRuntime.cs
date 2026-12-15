using System;
using System.Collections.Generic;
using System.Linq;
using DreadRifts.Core;
using Jotunn.Managers;
using UnityEngine;

namespace DreadRifts.Runtime;

internal sealed class ArenaRuntime
{
	private static readonly Dictionary<string, ArenaRuntime> arenas = new Dictionary<string, ArenaRuntime>();
	public string Id;
	public string RunId;
	public ArenaGeometry Geometry;
	public Vector3 Checkpoint;
	public Vector3 AltarPosition;
	public List<Vector3> Floors;
	public StaticTarget AltarTarget;
	public ArenaBiomeServices BiomeServices;
	public ArenaTransition Transition;
	public ArenaReturnGate ReturnGate;
	public ArenaServiceArch[] ServiceArches;
	public ArenaBallistaMounts BallistaMounts;
	private ArenaSite site;
	private readonly List<Vector3> stationPoints = new List<Vector3>();
	private GameObject altarObject;
	public Vector3 WarehousePoint => ServicePoint("bank");
	public Vector3 HealingPoint => ServicePoint("heal");
	public Quaternion ArrivalRotation => ArenaReturnGate.RotationFor(site);
	public Vector3 ServicePoint(string action)
	{
		return ServiceArches.First((ArenaServiceArch x) => x.Action == action).transform.position;
	}

	public static ArenaRuntime Ensure(RunState run)
	{
		if (TryEnsure(run, out var arena))
		{
			return arena;
		}
		throw new InvalidOperationException("⟦dr_text_207⟧");
	}

	public static bool TryEnsure(RunState run, out ArenaRuntime arena)
	{
		arena = null;
		ArenaSite site = ArenaSites.Current(run);
		if (site == null)
		{
			return false;
		}
		if (site.LayoutVersion != 1 || site.Biome != (int)BiomeTerrain.StageBiome(run.Stage))
		{
			throw new InvalidOperationException("⟦dr_text_208⟧");
		}
		Vector3 vector = RiftWire.Vec(site.Origin);
		BiomeArenaPlacement.Register(site);
		if (!NativeArenaGround.Ensure(site))
		{
			return false;
		}
		if (arenas.TryGetValue(site.Id, out arena))
		{
			arena.UpdateObjective(run);
			return true;
		}
		if (!site.Ready && !ZNet.instance.IsServer())
		{
			return false;
		}
		ArenaGeometry arenaGeometry = ArenaGeometry.CreateWalls(vector);
		try
		{
			if (!site.Ready)
			{
				List<Vector3> list = arenaGeometry.FloorSamples(4f);
				if (list.Count < 100)
				{
					throw new InvalidOperationException("⟦dr_text_209⟧");
				}
				Vector3 checkpoint = Nearest(list, vector + Vector3.back * 18f) + Vector3.up * 1.2f;
				Vector3 value = Nearest(list, vector);
				Vector3[] array = new Vector3[4]
				{
					vector + new Vector3(-12f, 0f, -18f),
					vector + new Vector3(-6f, 0f, -23f),
					vector + new Vector3(6f, 0f, -23f),
					vector + new Vector3(12f, 0f, -18f)
				};
				List<Vector3> services = new List<Vector3>();
				Vector3[] array2 = array;
				foreach (Vector3 target in array2)
				{
					Vector3 item = (from p in list
						where Vector3.Distance(p, checkpoint) >= 3f && services.All((Vector3 q) => Vector3.Distance(p, q) >= 4f)
						orderby HorizontalSquared(p, target)
						select p).First();
					services.Add(item);
				}
				site.Floors = list.Select(RiftWire.Pos).ToList();
				site.Checkpoint = RiftWire.Pos(checkpoint);
				site.Altar = RiftWire.Pos(value);
				site.Services = services.Select(RiftWire.Pos).ToList();
				ArenaSites.SetReady(run, site);
			}
			arena = new ArenaRuntime
			{
				Id = site.Id,
				RunId = run.Id,
				site = site,
				Geometry = arenaGeometry,
				Floors = site.Floors.Select(RiftWire.Vec).ToList(),
				Checkpoint = RiftWire.Vec(site.Checkpoint),
				AltarPosition = RiftWire.Vec(site.Altar)
			};
			arenaGeometry.Portals.RunId = run.Id;
			arenaGeometry.Portals.ArenaId = site.Id;
			arena.MakeStation("guard_stone", arena.AltarPosition, "altar", "⟦dr_text_210⟧");
			arena.ReturnGate = ArenaReturnGate.Create(arena, site);
			arena.StationPoint(0);
			arena.StationPoint(1);
			arena.MakeStation("piece_chest_wood", arena.StationPoint(2), "reward", "⟦dr_text_149⟧");
			arena.StationPoint(3);
			arena.ServiceArches = ArenaServiceArch.Create(arena);
			arena.BallistaMounts = ArenaBallistaMounts.Create(arena);
			List<Vector3> occupiedServices = arena.stationPoints;
			Vector3 firePosition = Nearest(arena.Floors.Where((Vector3 p) => !ArenaReturnGate.BlocksStation(site, p) && occupiedServices.All((Vector3 s) => Vector3.Distance(p, s) >= 4f) && Vector3.Distance(p, RiftWire.Vec(site.Checkpoint)) >= 4f), vector + new Vector3(-17f, 0f, -15f));
			arena.BiomeServices = ArenaBiomeServices.Create(arenaGeometry, run.Stage, firePosition);
			if (site.ReadyCircle == null)
			{
				Vector3 altarForCircle = arena.AltarPosition;
				Vector3 value2 = Nearest(arena.Floors.Where((Vector3 p) => !ArenaReturnGate.BlocksStation(site, p) && Vector3.Distance(p, altarForCircle) >= 5f && occupiedServices.All((Vector3 s) => Vector3.Distance(p, s) >= 5f)), vector + Vector3.back * 10f);
				site.ReadyCircle = RiftWire.Pos(value2);
			}
			arena.Transition = ArenaTransition.Create(arena);
			arenaGeometry.Root.AddComponent<RiftEffects>();
			arena.UpdateObjective(run);
			arenas.Add(site.Id, arena);
			return true;
		}
		catch
		{
			arenaGeometry.Dispose();
			throw;
		}
	}

	private static float HorizontalSquared(Vector3 a, Vector3 b)
	{
		return new Vector2(a.x - b.x, a.z - b.z).sqrMagnitude;
	}

	private static Vector3 Nearest(IEnumerable<Vector3> floors, Vector3 target)
	{
		return floors.OrderBy((Vector3 p) => HorizontalSquared(p, target)).First();
	}

	private Vector3 StationPoint(int index)
	{
		Vector3 target = RiftWire.Vec(site.Services[index]);
		Vector3 vector = Nearest(Floors.Where((Vector3 p) => !ArenaReturnGate.BlocksStation(site, p) && Vector3.Distance(p, Checkpoint) >= 3f && stationPoints.All((Vector3 q) => Vector3.Distance(p, q) >= 4f)), target);
		stationPoints.Add(vector);
		return vector;
	}

	internal void UpdateObjective(RunState run)
	{
		if ((bool)altarObject)
		{
			altarObject.SetActive(Expedition.Objective(run.Level) == ObjectiveKind.Defend && run.Phase != RunPhase.Intermission && run.Phase != RunPhase.Complete);
		}
	}

	public bool CheckpointSupported()
	{
		if (BiomeTerrain.TryFloor(Checkpoint, out var floor, checkObstacles: false))
		{
			return Mathf.Abs(floor.y + 1.2f - Checkpoint.y) < 1f;
		}
		return false;
	}

	public Vector3 SpawnPoint(int index)
	{
		Vector3 center = RiftWire.Vec(site.Origin);
		float f = (float)index * 2.3999631f;
		Vector3 target = center + new Vector3(Mathf.Sin(f), 0f, Mathf.Cos(f)) * 16f;
		Vector3[] array = Floors.Where((Vector3 x) => Vector3.Distance(x, Checkpoint) > 14f && HorizontalSquared(x, center) < 441f && Vector3.Distance(x, AltarPosition) > 4f && stationPoints.All((Vector3 p) => Vector3.Distance(x, p) > 4f)).ToArray();
		if (array.Length == 0)
		{
			throw new InvalidOperationException("⟦dr_text_213⟧");
		}
		return Nearest(array, target) + Vector3.up * 0.6f;
	}

	public bool TryPortalSpawn(int portal, int slot, GameObject prefab, out Vector3 position)
	{
		Vector3 vector = ArenaPortals.Direction(portal);
		Vector3 vector2 = Vector3.Cross(Vector3.up, vector);
		CapsuleCollider component = prefab.GetComponent<CapsuleCollider>();
		Vector3 lossyScale = prefab.transform.lossyScale;
		float b = (component ? (component.radius * Mathf.Max(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.z))) : 1f);
		float b2 = (component ? (component.height * Mathf.Abs(lossyScale.y)) : 2f);
		b = Mathf.Max(0.4f, b);
		b2 = Mathf.Max(b * 2f, b2);
		float num = Mathf.Max(14f, 29.4f - b);
		float num2 = Mathf.Min(0.9f, Mathf.Max(0f, 2.5f - b));
		int num3 = slot % 3 - 1;
		float[] array = new float[3] { 0f, 1.5f, 3f };
		foreach (float num4 in array)
		{
			foreach (int item in new int[4] { num3, 0, -1, 1 }.Distinct())
			{
				if (BiomeTerrain.TryFloor(RiftWire.Vec(site.Origin) + vector * (num - num4) + vector2 * ((float)item * num2), out var floor, checkObstacles: false))
				{
					Vector3 point = floor + Vector3.up * (b + 0.2f);
					Vector3 point2 = floor + Vector3.up * (b2 - b + 0.2f);
					if (!Physics.OverlapCapsule(point, point2, b, -1, QueryTriggerInteraction.Ignore).Any((Collider c) => (bool)c && !c.GetComponentInParent<ItemDrop>() && LayerMask.LayerToName(c.gameObject.layer) != "terrain"))
					{
						position = floor + Vector3.up * 0.2f;
						return true;
					}
				}
			}
		}
		position = Vector3.zero;
		return false;
	}

	private void MakeStation(string native, Vector3 point, string action, string label)
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab(native);
		if (!prefab)
		{
			throw new InvalidOperationException("⟦dr_error_126⟧" + native);
		}
		GameObject gameObject = new GameObject("DreadRifts " + action);
		gameObject.transform.SetParent(Geometry.Root.transform, worldPositionStays: false);
		gameObject.SetActive(value: false);
		GameObject gameObject2 = UnityEngine.Object.Instantiate(prefab, point, Quaternion.identity, gameObject.transform);
		foreach (MonoBehaviour item in gameObject2.GetComponentsInChildren<MonoBehaviour>(includeInactive: true).Reverse())
		{
			UnityEngine.Object.DestroyImmediate(item);
		}
		Rigidbody[] componentsInChildren = gameObject2.GetComponentsInChildren<Rigidbody>(includeInactive: true);
		foreach (Rigidbody obj in componentsInChildren)
		{
			obj.isKinematic = true;
			obj.useGravity = false;
		}
		Rigidbody rigidbody = gameObject2.GetComponent<Rigidbody>() ?? gameObject2.AddComponent<Rigidbody>();
		rigidbody.isKinematic = true;
		rigidbody.useGravity = false;
		RiftStation riftStation = gameObject2.AddComponent<RiftStation>();
		riftStation.RunId = RunId;
		riftStation.Action = action;
		riftStation.Label = label;
		if (action == "altar")
		{
			altarObject = gameObject;
			AltarTarget = gameObject2.AddComponent<StaticTarget>();
			AltarTarget.m_primaryTarget = true;
			gameObject2.AddComponent<RiftAltar>().RunId = RunId;
		}
		if (action == "heal")
		{
			Light light = gameObject2.AddComponent<Light>();
			light.color = new Color(0.25f, 1f, 0.5f);
			light.range = 5f;
			light.intensity = 1.3f;
		}
		if (action == "reward")
		{
			Light light2 = gameObject2.AddComponent<Light>();
			light2.color = new Color(1f, 0.68f, 0.22f);
			light2.range = 5f;
			light2.intensity = 1.1f;
		}
		gameObject.SetActive(value: true);
		gameObject2.SetActive(value: true);
	}

	public static ArenaRuntime Find(string runId, Vector3 position)
	{
		return arenas.Values.FirstOrDefault((ArenaRuntime x) => x.RunId == runId && x.Geometry.Contains(position));
	}

	public static ArenaRuntime At(Vector3 position)
	{
		return arenas.Values.FirstOrDefault((ArenaRuntime x) => x.Geometry.Contains(position, 10f));
	}

	public static void Reset()
	{
		foreach (ArenaRuntime value in arenas.Values)
		{
			value.Geometry.Dispose();
		}
		arenas.Clear();
	}
}
