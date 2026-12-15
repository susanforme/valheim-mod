using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace DreadRifts.Runtime;

internal sealed class ArenaGeometry : IDisposable
{
	private sealed class SourceLease
	{
		public GameObject Prefab;
		public Action Release;
	}

	public const float MinimumHeight = 5312f;
	private static readonly HashSet<string> appearanceScripts = new HashSet<string> { "LightFlicker", "LightLod", "ZSFX", "LodFadeInOut", "SimpleMeshCombine", "MeshLod", "Billboard" };
	public GameObject Root { get; private set; }
	public GameObject Walls { get; private set; }
	public Bounds Bounds { get; private set; }
	public string Kind { get; private set; }
	public Vector3 GroundOrigin { get; private set; }
	public ArenaPortals Portals { get; private set; }
	public bool OnTerrain => Kind == "fader_walls";
	public static ArenaGeometry Create(string kind, Vector3 floorOrigin)
	{
		if (kind != "north" && kind != "queen" && kind != "fader")
		{
			throw new ArgumentException("⟦dr_error_113⟧");
		}
		if (floorOrigin.y < 5312f || floorOrigin.y > 5400f)
		{
			throw new ArgumentException("⟦dr_error_114⟧");
		}
		SourceLease sourceLease = Acquire(kind);
		GameObject gameObject = null;
		try
		{
			gameObject = new GameObject("DreadRifts Arena " + kind);
			gameObject.SetActive(value: false);
			GameObject gameObject2 = UnityEngine.Object.Instantiate(sourceLease.Prefab, Vector3.zero, Quaternion.identity, gameObject.transform);
			Character[] componentsInChildren = gameObject2.GetComponentsInChildren<Character>(includeInactive: true);
			foreach (Character character in componentsInChildren)
			{
				if ((bool)character && character.gameObject != gameObject2)
				{
					UnityEngine.Object.DestroyImmediate(character.gameObject);
				}
			}
			Bounds bounds = MeshBounds(gameObject2.transform);
			gameObject2.transform.position += floorOrigin - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
			foreach (MonoBehaviour item in gameObject2.GetComponentsInChildren<MonoBehaviour>(includeInactive: true).Reverse())
			{
				if ((bool)item && !appearanceScripts.Contains(item.GetType().Name))
				{
					UnityEngine.Object.DestroyImmediate(item);
				}
			}
			Rigidbody[] componentsInChildren2 = gameObject2.GetComponentsInChildren<Rigidbody>(includeInactive: true);
			foreach (Rigidbody obj in componentsInChildren2)
			{
				obj.isKinematic = true;
				obj.useGravity = false;
			}
			Bounds bounds2 = MeshBounds(gameObject2.transform);
			if (bounds2.max.y > 5490f)
			{
				throw new InvalidOperationException("⟦dr_error_115⟧");
			}
			gameObject.AddComponent<ArenaAssetLease>().Release = sourceLease.Release;
			gameObject.SetActive(value: true);
			gameObject2.SetActive(value: true);
			Physics.SyncTransforms();
			return new ArenaGeometry
			{
				Kind = kind,
				Root = gameObject,
				Bounds = bounds2
			};
		}
		catch
		{
			if ((bool)gameObject)
			{
				UnityEngine.Object.Destroy(gameObject);
			}
			sourceLease.Release();
			throw;
		}
	}

	public List<Vector3> FloorSamples(float spacing = 5f)
	{
		if (spacing < 2f)
		{
			throw new ArgumentOutOfRangeException("spacing");
		}
		if (OnTerrain)
		{
			return BiomeTerrain.FloorSamples(GroundOrigin, 25f, spacing);
		}
		List<Vector3> list = new List<Vector3>();
		for (float num = Bounds.min.x + 5f; num <= Bounds.max.x - 5f; num += spacing)
		{
			for (float num2 = Bounds.min.z + 5f; num2 <= Bounds.max.z - 5f; num2 += spacing)
			{
				foreach (RaycastHit item in from h in Physics.RaycastAll(new Vector3(num, Bounds.max.y + 3f, num2), Vector3.down, Bounds.size.y + 10f, -1, QueryTriggerInteraction.Ignore)
					where h.collider.transform.IsChildOf(Root.transform) && h.normal.y > 0.8f
					orderby h.point.y
					select h)
				{
					if (!Physics.CheckCapsule(item.point + Vector3.up * 0.5f, item.point + Vector3.up * 2f, 0.35f, -1, QueryTriggerInteraction.Ignore))
					{
						list.Add(item.point);
						break;
					}
				}
			}
		}
		return list;
	}

	public bool Contains(Vector3 point, float margin = 5f)
	{
		if (OnTerrain)
		{
			if (point.y >= GroundOrigin.y - 15f - margin && point.y <= GroundOrigin.y + 200f + margin)
			{
				return new Vector2(point.x - GroundOrigin.x, point.z - GroundOrigin.z).sqrMagnitude <= (32f + margin) * (32f + margin);
			}
			return false;
		}
		if (point.y >= Bounds.min.y - margin && point.y <= Bounds.max.y + margin && Mathf.Abs(point.x - Bounds.center.x) <= Bounds.extents.x + margin)
		{
			return Mathf.Abs(point.z - Bounds.center.z) <= Bounds.extents.z + margin;
		}
		return false;
	}

	public static ArenaGeometry CreateWalls(Vector3 groundOrigin)
	{
		if (!BiomeTerrain.Finite(groundOrigin) || groundOrigin.y < -100f || groundOrigin.y > 2000f)
		{
			throw new ArgumentException("⟦dr_error_116⟧");
		}
		SourceLease sourceLease = Acquire("fader");
		GameObject gameObject = null;
		try
		{
			gameObject = new GameObject("DreadRifts Arena fader_walls");
			gameObject.SetActive(value: false);
			GameObject gameObject2 = UnityEngine.Object.Instantiate(sourceLease.Prefab, groundOrigin, Quaternion.identity, gameObject.transform);
			UnityEngine.Random.State state = UnityEngine.Random.state;
			try
			{
				UnityEngine.Random.InitState(9417363);
				RandomSpawn[] componentsInChildren = gameObject2.GetComponentsInChildren<RandomSpawn>(includeInactive: true);
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					componentsInChildren[i].Prepare();
				}
				componentsInChildren = gameObject2.GetComponentsInChildren<RandomSpawn>(includeInactive: true);
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					componentsInChildren[i].Randomize(groundOrigin);
				}
			}
			finally
			{
				UnityEngine.Random.state = state;
			}
			Character[] componentsInChildren2 = gameObject2.GetComponentsInChildren<Character>(includeInactive: true);
			foreach (Character character in componentsInChildren2)
			{
				if ((bool)character && character.gameObject != gameObject2)
				{
					UnityEngine.Object.DestroyImmediate(character.gameObject);
				}
			}
			foreach (ZNetView item in gameObject2.GetComponentsInChildren<ZNetView>(includeInactive: true).Reverse())
			{
				if ((bool)item && Radius(item.transform.position, groundOrigin) < 24f && item.gameObject != gameObject2)
				{
					UnityEngine.Object.DestroyImmediate(item.gameObject);
				}
			}
			MeshFilter[] componentsInChildren3 = gameObject2.GetComponentsInChildren<MeshFilter>(includeInactive: true);
			foreach (MeshFilter meshFilter in componentsInChildren3)
			{
				if ((bool)meshFilter && (bool)meshFilter.sharedMesh && Radius(meshFilter.transform.TransformPoint(meshFilter.sharedMesh.bounds.center), groundOrigin) < 24f)
				{
					UnityEngine.Object.DestroyImmediate(meshFilter.gameObject);
				}
			}
			Collider[] componentsInChildren4 = gameObject2.GetComponentsInChildren<Collider>(includeInactive: true);
			foreach (Collider collider in componentsInChildren4)
			{
				if ((bool)collider && Radius(collider.transform.position, groundOrigin) < 24f)
				{
					UnityEngine.Object.DestroyImmediate(collider);
				}
			}
			Light[] componentsInChildren5 = gameObject2.GetComponentsInChildren<Light>(includeInactive: true);
			foreach (Light light in componentsInChildren5)
			{
				if ((bool)light && Radius(light.transform.position, groundOrigin) < 24f)
				{
					UnityEngine.Object.DestroyImmediate(light);
				}
			}
			ParticleSystem[] componentsInChildren6 = gameObject2.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
			foreach (ParticleSystem particleSystem in componentsInChildren6)
			{
				if ((bool)particleSystem && Radius(particleSystem.transform.position, groundOrigin) < 24f)
				{
					UnityEngine.Object.DestroyImmediate(particleSystem.gameObject);
				}
			}
			foreach (MonoBehaviour item2 in gameObject2.GetComponentsInChildren<MonoBehaviour>(includeInactive: true).Reverse())
			{
				if ((bool)item2 && !appearanceScripts.Contains(item2.GetType().Name))
				{
					UnityEngine.Object.DestroyImmediate(item2);
				}
			}
			Rigidbody[] componentsInChildren7 = gameObject2.GetComponentsInChildren<Rigidbody>(includeInactive: true);
			foreach (Rigidbody obj in componentsInChildren7)
			{
				obj.isKinematic = true;
				obj.useGravity = false;
			}
			if (gameObject2.GetComponentsInChildren<MeshFilter>(includeInactive: true).Length < 20)
			{
				throw new InvalidOperationException("⟦dr_error_117⟧");
			}
			Bounds bounds = MeshBounds(gameObject2.transform);
			gameObject.AddComponent<ArenaAssetLease>().Release = sourceLease.Release;
			ArenaPortals portals = ArenaStartSide.Create(gameObject.transform, groundOrigin);
			gameObject.SetActive(value: true);
			gameObject2.SetActive(value: true);
			Physics.SyncTransforms();
			return new ArenaGeometry
			{
				Kind = "fader_walls",
				Root = gameObject,
				Walls = gameObject2,
				Bounds = bounds,
				GroundOrigin = groundOrigin,
				Portals = portals
			};
		}
		catch
		{
			if ((bool)gameObject)
			{
				UnityEngine.Object.Destroy(gameObject);
			}
			sourceLease.Release();
			throw;
		}
	}

	private static float Radius(Vector3 point, Vector3 origin)
	{
		return new Vector2(point.x - origin.x, point.z - origin.z).magnitude;
	}

	public void Dispose()
	{
		if ((bool)Root)
		{
			UnityEngine.Object.Destroy(Root);
		}
		Root = null;
	}

	private static SourceLease Acquire(string kind)
	{
		string name;
		if (kind == "fader")
		{
			name = "FaderLocation";
		}
		else
		{
			name = ((kind == "north") ? "DN_Bossroom" : "Mistlands_DvergrBossEntrance1");
		}
		ZoneSystem.ZoneLocation location = ZoneManager.Instance.GetZoneLocation(name);
		if (location == null)
		{
			throw new InvalidOperationException("⟦dr_error_118⟧");
		}
		location.m_prefab.Load();
		try
		{
			if (kind == "fader")
			{
				return new SourceLease
				{
					Prefab = location.m_prefab.Asset,
					Release = Once(() =>
					{
						location.m_prefab.Release();
					})
				};
			}
			if (kind == "north")
			{
				Transform transform = (from t in location.m_prefab.Asset.GetComponentsInChildren<Transform>(includeInactive: true)
					select new
					{
						Node = t,
						Count = t.GetComponentsInChildren<MeshFilter>(includeInactive: true).Length,
						Bounds = MeshBounds(t)
					} into x
					where x.Count > 0 && x.Bounds.min.y > location.m_prefab.Asset.transform.position.y + 1000f
					orderby x.Count descending
					select x.Node).FirstOrDefault();
				if (!transform)
				{
					throw new InvalidOperationException("⟦dr_error_119⟧");
				}
				return new SourceLease
				{
					Prefab = transform.gameObject,
					Release = Once(() =>
					{
						location.m_prefab.Release();
					})
				};
			}
			DungeonGenerator componentInChildren = location.m_prefab.Asset.GetComponentInChildren<DungeonGenerator>(includeInactive: true);
			AccessTools.Method(typeof(DungeonGenerator), "SetupAvailableRooms").Invoke(componentInChildren, null);
			foreach (object item in (IEnumerable)AccessTools.Field(typeof(DungeonGenerator), "m_availableRooms").GetValue(componentInChildren))
			{
				object reference = AccessTools.Field(item.GetType(), "m_prefab").GetValue(item);
				AccessTools.Method(reference.GetType(), "Load").Invoke(reference, null);
				GameObject gameObject = (GameObject)reference.GetType().GetProperty("Asset").GetValue(reference);
				if (gameObject.name == "dvergr_new_bossroom_ENTRANCE02")
				{
					return new SourceLease
					{
						Prefab = gameObject,
						Release = Once(() =>
						{
							AccessTools.Method(reference.GetType(), "Release").Invoke(reference, null);
							location.m_prefab.Release();
						})
					};
				}
				AccessTools.Method(reference.GetType(), "Release").Invoke(reference, null);
			}
			throw new InvalidOperationException("⟦dr_error_120⟧");
		}
		catch
		{
			location.m_prefab.Release();
			throw;
		}
	}

	private static Action Once(Action action)
	{
		bool released = false;
		return () =>
		{
			if (!released)
			{
				released = true;
				action();
			}
		};
	}

	private static Bounds MeshBounds(Transform root)
	{
		bool flag = false;
		Bounds result = new Bounds(root.position, Vector3.zero);
		MeshFilter[] componentsInChildren = root.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			if (!meshFilter.sharedMesh)
			{
				continue;
			}
			Bounds bounds = meshFilter.sharedMesh.bounds;
			for (int j = 0; j < 8; j++)
			{
				Vector3 vector = meshFilter.transform.TransformPoint(bounds.center + Vector3.Scale(bounds.extents, new Vector3(((j & 1) != 0) ? 1 : (-1), ((j & 2) != 0) ? 1 : (-1), ((j & 4) != 0) ? 1 : (-1))));
				if (!flag)
				{
					result = new Bounds(vector, Vector3.zero);
					flag = true;
				}
				else
				{
					result.Encapsulate(vector);
				}
			}
		}
		return result;
	}
}
