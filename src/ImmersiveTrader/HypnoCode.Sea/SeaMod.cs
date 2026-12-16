using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using HypnoCode.Dungeons;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaMod
{
	internal static bool Alongside;

	internal static Type[] PatchTypes
	{
		get
		{
			if (Alongside)
			{
				return new Type[18]
				{
					typeof(SeaFinalePatches.ChestShut),
					typeof(SeaFinalePatches.ChestShutHover),
					typeof(SeaPiecePatches.NoCollapse),
					typeof(IslandNoBuild),
					typeof(SeaDbPatches.DbAwake),
					typeof(SeaDbPatches.DbCopy),
					typeof(SeaTacticsPatches.Control),
					typeof(SeaTacticsPatches.StandsToShoot),
					typeof(SeaTacticsPatches.LessStagger),
					typeof(SeaTacticsPatches.LessBlockStagger),
					typeof(SeaTacticsPatches.MageSpacing),
					typeof(SeaTacticsPatches.OneArrow),
					typeof(SeaTacticsPatches.CastEnds),
					typeof(SeaPushPatches.Blow),
					typeof(SeaPushPatches.Blast),
					typeof(SeaPushPatches.Short),
					typeof(SeaPushPatches.NoLaunch),
					typeof(SeaPushPatches.Walk)
				};
			}
			List<Type> list = new List<Type>
			{
				typeof(SeaShipPatches.ShipStart),
				typeof(SeaShipPatches.ShipPhysics),
				typeof(SeaShipPatches.StorageShut),
				typeof(SeaShipPatches.StorageShutHover),
				typeof(SeaShipPatches.NoMaterials),
				typeof(SeaShipPatches.CrewDry),
				typeof(SeaShipPatches.CrewStays),
				typeof(SeaShipPatches.CrewPlace),
				typeof(SeaShipPatches.CrewNoIdleWalk),
				typeof(SeaShipPatches.CrewDoesNotRun),
				typeof(SeaShipPatches.OwnHull),
				typeof(SeaShipPatches.CrewFaces),
				typeof(BlowThroughHull),
				typeof(SeaShipPatches.CrewNoImpact),
				typeof(SeaShipPatches.HarpoonSkipsOwnShip),
				typeof(SeaShipPatches.Knocked),
				typeof(SeaShipPatches.KnockedFree),
				typeof(SeaPushPatches.Blow),
				typeof(SeaPushPatches.Blast),
				typeof(SeaPushPatches.Short),
				typeof(SeaPushPatches.NoLaunch),
				typeof(SeaPushPatches.Walk),
				typeof(SeaThunderStart),
				typeof(SeaThunderFlash),
				typeof(SeaWeather.Drawn),
				typeof(SeaWeather.Felt),
				typeof(SeaEventMonster.Wake),
				typeof(SeaEventMonster.Home),
				typeof(SeaEventWrecks.Loose),
				typeof(SeaEventWrecks.Built),
				typeof(SeaShoalBite),
				typeof(SeaWreckWatch.Gibbed),
				typeof(SeaDbPatches.DbAwake),
				typeof(SeaDbPatches.DbCopy),
				typeof(SeaTacticsPatches.Control),
				typeof(SeaTacticsPatches.StandsToShoot),
				typeof(SeaTacticsPatches.LessStagger),
				typeof(SeaTacticsPatches.LessBlockStagger),
				typeof(SeaTacticsPatches.MageSpacing),
				typeof(SeaTacticsPatches.OneArrow),
				typeof(SeaTacticsPatches.CastEnds),
				typeof(WreckAfloat)
			};
			list.AddRange(RowanFisher.Patches.All);
			if (Host.SeaIslands)
			{
				list.AddRange(new Type[18]
				{
					typeof(SeaFinalePatches.ChestShut),
					typeof(SeaFinalePatches.ChestShutHover),
					typeof(SeaTerrainPatches.Init),
					typeof(SeaTerrainPatches.Biome),
					typeof(SeaTerrainPatches.BiomeHeight),
					typeof(SeaTerrainPatches.Sector),
					typeof(SeaTerrainPatches.ClearOfPlants),
					typeof(SeaTerrainPatches.NoSpawns),
					typeof(SeaPiecePatches.NoCollapse),
					typeof(SeaLabPatches.Init),
					typeof(SeaLabPatches.Biome),
					typeof(SeaLabPatches.BiomeHeight),
					typeof(SeaLabPatches.NoLocations),
					typeof(SeaLabPatches.StartPoint),
					typeof(IslandNoBuild),
					typeof(SeaLabPatches.NoVegetation),
					typeof(SeaLabPatches.NoGrass),
					typeof(SeaLabPatches.NoCreatures)
				});
			}
			return list.ToArray();
		}
	}

	internal static void Awake(GameObject host, ConfigFile config)
	{
		SeaSettings.Bind(config);
		if (Alongside)
		{
			SeaSettings.RealTerrain = false;
			return;
		}
		host.AddComponent<SeaEventServer>();
		host.AddComponent<SeaEventClient>();
		if (Host.SeaIslands)
		{
			host.AddComponent<SeaIslandDirector>();
		}
	}

	internal static void Register(ZNetScene scene, GameObject storage)
	{
		SeaWorld.Reset();
		Dictionary<int, GameObject> named = (Dictionary<int, GameObject>)AccessTools.Field(typeof(ZNetScene), "m_namedPrefabs").GetValue(scene);
		if (Host.SeaIslands)
		{
			try
			{
				Island(scene, storage, named);
			}
			catch (Exception ex)
			{
				SeaLog.Error("the island prefab failed: " + ex);
			}
		}
		if (Host.SeaIslands)
		{
			try
			{
				Fire(scene, storage, named, "fire_pit", SeaNames.Fire, forever: true, 0f, 0f, 0f);
				Fire(scene, storage, named, "piece_brazierfloor01", SeaNames.Brazier, forever: true, 0f, 0f, 0f);
				Fire(scene, storage, named, "piece_brazierfloor01", SeaNames.RiteBrazier, forever: false, 0f, 2f, 25f);
				Fire(scene, storage, named, "piece_groundtorch_wood", SeaNames.Torch, forever: true, 0f, 0f, 0f);
				Fire(scene, storage, named, "piece_groundtorch_green", SeaNames.TorchGreen, forever: true, 0f, 0f, 0f);
				RewardChest(scene, storage, named, (scene.GetPrefab(Items.CryptChest) != null) ? Items.CryptChest : "TreasureChest_forestcrypt", SeaNames.Reward);
			}
			catch (Exception ex2)
			{
				SeaLog.Error("the fires failed: " + ex2);
			}
		}
		if (Host.SeaIslands)
		{
			try
			{
				Door(scene, storage, named, "wood_door", SeaNames.Door);
				Door(scene, storage, named, "wood_gate", SeaNames.Gate);
			}
			catch (Exception ex3)
			{
				SeaLog.Error("the doors failed: " + ex3);
			}
		}
		try
		{
			Barrel(scene, storage, named, SeaNames.Barrel);
		}
		catch (Exception ex4)
		{
			SeaLog.Error("the barrel failed: " + ex4);
		}
		try
		{
			SeaCorsairs.Register(scene, storage);
		}
		catch (Exception ex5)
		{
			SeaLog.Error("the corsairs failed: " + ex5);
		}
		SeaLog.Info("registered.");
	}

	internal static void Release()
	{
		SeaEventClient instance = SeaEventClient.Instance;
		if (instance != null)
		{
			instance.ClearAll();
		}
		SeaCorsairs.Release();
		SeaTerrain.Clear();
		SeaWorld.Reset();
		SeaIsland.All.Clear();
		PirateShip.All.Clear();
		PirateShip.Hulls.Clear();
	}

	private static void Island(ZNetScene scene, GameObject storage, Dictionary<int, GameObject> named)
	{
		GameObject gameObject = new GameObject(SeaNames.Island);
		gameObject.transform.SetParent(storage.transform, worldPositionStays: false);
		ZNetView zNetView = gameObject.AddComponent<ZNetView>();
		zNetView.m_persistent = true;
		zNetView.m_distant = false;
		zNetView.m_syncInitialScale = false;
		gameObject.AddComponent<SeaIsland>();
		named[SeaNames.Island.GetStableHashCode()] = gameObject;
		if (!scene.m_prefabs.Contains(gameObject))
		{
			scene.m_prefabs.Add(gameObject);
		}
	}

	private static void Barrel(ZNetScene scene, GameObject storage, Dictionary<int, GameObject> named, string name)
	{
		GameObject prefab = scene.GetPrefab("CargoCrate");
		GameObject gameObject = scene.GetPrefab("barrell") ?? scene.GetPrefab("barrel");
		if (prefab == null || gameObject == null)
		{
			SeaLog.Warn("the game has no CargoCrate or no barrel: " + name + " is not made.");
			return;
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(prefab, storage.transform, worldPositionStays: false);
		gameObject2.name = name;
		List<MeshRenderer> list = new List<MeshRenderer>(gameObject2.GetComponentsInChildren<MeshRenderer>(includeInactive: true));
		Vector3 vector = Centre(gameObject2.transform, list);
		LODGroup[] componentsInChildren = gameObject2.GetComponentsInChildren<LODGroup>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
		}
		foreach (MeshRenderer item in list)
		{
			MeshFilter component = item.GetComponent<MeshFilter>();
			UnityEngine.Object.DestroyImmediate(item);
			if (component != null)
			{
				UnityEngine.Object.DestroyImmediate(component);
			}
		}
		LODGroup component2 = gameObject.GetComponent<LODGroup>();
		List<MeshRenderer> list2 = new List<MeshRenderer>();
		if (component2 != null)
		{
			Renderer[] renderers = component2.GetLODs()[0].renderers;
			for (int i = 0; i < renderers.Length; i++)
			{
				MeshRenderer meshRenderer = renderers[i] as MeshRenderer;
				if (meshRenderer != null)
				{
					list2.Add(meshRenderer);
				}
			}
		}
		else
		{
			list2.AddRange(gameObject.GetComponentsInChildren<MeshRenderer>(includeInactive: true));
		}
		GameObject gameObject3 = new GameObject("barrel");
		gameObject3.layer = gameObject2.layer;
		gameObject3.transform.SetParent(gameObject2.transform, worldPositionStays: false);
		gameObject3.transform.localScale = Vector3.one * 0.8f;
		List<MeshRenderer> list3 = new List<MeshRenderer>();
		foreach (MeshRenderer item2 in list2)
		{
			MeshFilter component3 = item2.GetComponent<MeshFilter>();
			if (!(component3 == null) && !(component3.sharedMesh == null))
			{
				GameObject gameObject4 = new GameObject(item2.name);
				gameObject4.layer = gameObject2.layer;
				gameObject4.transform.SetParent(gameObject3.transform, worldPositionStays: false);
				gameObject4.transform.localPosition = gameObject.transform.InverseTransformPoint(item2.transform.position);
				gameObject4.transform.localRotation = Quaternion.Inverse(gameObject.transform.rotation) * item2.transform.rotation;
				gameObject4.transform.localScale = item2.transform.lossyScale;
				gameObject4.AddComponent<MeshFilter>().sharedMesh = component3.sharedMesh;
				MeshRenderer meshRenderer2 = gameObject4.AddComponent<MeshRenderer>();
				meshRenderer2.sharedMaterials = item2.sharedMaterials;
				list3.Add(meshRenderer2);
			}
		}
		if (list3.Count == 0)
		{
			UnityEngine.Object.DestroyImmediate(gameObject2);
			SeaLog.Warn("the game's barrel has no mesh: " + name + " is not made.");
			return;
		}
		gameObject3.transform.localPosition = vector - Centre(gameObject2.transform, list3);
		named[name.GetStableHashCode()] = gameObject2;
		if (!scene.m_prefabs.Contains(gameObject2))
		{
			scene.m_prefabs.Add(gameObject2);
		}
	}

	private static Vector3 Centre(Transform root, List<MeshRenderer> renderers)
	{
		Bounds bounds = default;
		bool flag = false;
		foreach (MeshRenderer renderer in renderers)
		{
			MeshFilter meshFilter = ((renderer != null) ? renderer.GetComponent<MeshFilter>() : null);
			if (meshFilter == null || meshFilter.sharedMesh == null)
			{
				continue;
			}
			Bounds bounds2 = meshFilter.sharedMesh.bounds;
			for (int i = 0; i < 8; i++)
			{
				Vector3 position = bounds2.center + Vector3.Scale(bounds2.extents, new Vector3(((i & 1) == 0) ? (-1f) : 1f, ((i & 2) == 0) ? (-1f) : 1f, ((i & 4) == 0) ? (-1f) : 1f));
				Vector3 vector = root.InverseTransformPoint(renderer.transform.TransformPoint(position));
				if (!flag)
				{
					bounds = new Bounds(vector, Vector3.zero);
					flag = true;
				}
				else
				{
					bounds.Encapsulate(vector);
				}
			}
		}
		if (!flag)
		{
			return Vector3.zero;
		}
		return bounds.center;
	}

	private static void Door(ZNetScene scene, GameObject storage, Dictionary<int, GameObject> named, string source, string name)
	{
		GameObject prefab = scene.GetPrefab(source);
		if (prefab == null || prefab.GetComponent<Door>() == null)
		{
			SeaLog.Warn("the game has no door " + source + ": " + name + " is not made.");
			return;
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, storage.transform, worldPositionStays: false);
		gameObject.name = name;
		WearNTear[] components = gameObject.GetComponents<WearNTear>();
		for (int i = 0; i < components.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(components[i]);
		}
		Piece[] components2 = gameObject.GetComponents<Piece>();
		for (int i = 0; i < components2.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(components2[i]);
		}
		ZNetView component = gameObject.GetComponent<ZNetView>();
		if (component != null)
		{
			component.m_persistent = true;
		}
		named[name.GetStableHashCode()] = gameObject;
		if (!scene.m_prefabs.Contains(gameObject))
		{
			scene.m_prefabs.Add(gameObject);
		}
	}

	private static void RewardChest(ZNetScene scene, GameObject storage, Dictionary<int, GameObject> named, string source, string name)
	{
		GameObject prefab = scene.GetPrefab(source);
		GameObject prefab2 = scene.GetPrefab("Coins");
		if (prefab == null || prefab.GetComponent<Container>() == null || prefab2 == null)
		{
			SeaLog.Warn("the game has no " + source + " or no Coins: " + name + " is not made.");
			return;
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, storage.transform, worldPositionStays: false);
		gameObject.name = name;
		WearNTear[] components = gameObject.GetComponents<WearNTear>();
		for (int i = 0; i < components.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(components[i]);
		}
		Piece[] components2 = gameObject.GetComponents<Piece>();
		for (int i = 0; i < components2.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(components2[i]);
		}
		Container component = gameObject.GetComponent<Container>();
		component.m_name = "Island treasure";
		component.m_autoDestroyEmpty = false;
		component.m_destroyedLootPrefab = null;
		component.m_defaultItems = new DropTable
		{
			m_drops = new List<DropTable.DropData>
			{
				new DropTable.DropData
				{
					m_item = prefab2,
					m_stackMin = 10,
					m_stackMax = 10,
					m_weight = 1f,
					m_dontScale = true
				}
			},
			m_dropMin = 1,
			m_dropMax = 1,
			m_dropChance = 1f,
			m_oneOfEach = false
		};
		ZNetView component2 = gameObject.GetComponent<ZNetView>();
		if (component2 != null)
		{
			component2.m_persistent = true;
		}
		named[name.GetStableHashCode()] = gameObject;
		if (!scene.m_prefabs.Contains(gameObject))
		{
			scene.m_prefabs.Add(gameObject);
		}
	}

	private static void Fire(ZNetScene scene, GameObject storage, Dictionary<int, GameObject> named, string source, string name, bool forever, float startFuel, float maxFuel, float secPerFuel)
	{
		GameObject prefab = scene.GetPrefab(source);
		if (prefab == null || prefab.GetComponent<Fireplace>() == null)
		{
			SeaLog.Warn("the game has no fire " + source + ": " + name + " is not made.");
			return;
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, storage.transform, worldPositionStays: false);
		gameObject.name = name;
		if (!forever)
		{
			WearNTear[] components = gameObject.GetComponents<WearNTear>();
			for (int i = 0; i < components.Length; i++)
			{
				UnityEngine.Object.DestroyImmediate(components[i]);
			}
			Piece[] components2 = gameObject.GetComponents<Piece>();
			for (int i = 0; i < components2.Length; i++)
			{
				UnityEngine.Object.DestroyImmediate(components2[i]);
			}
		}
		Fireplace component = gameObject.GetComponent<Fireplace>();
		component.m_infiniteFuel = forever;
		if (!forever)
		{
			component.m_startFuel = startFuel;
			component.m_maxFuel = maxFuel;
			component.m_secPerFuel = secPerFuel;
		}
		ZNetView component2 = gameObject.GetComponent<ZNetView>();
		if (component2 != null)
		{
			component2.m_persistent = true;
		}
		named[name.GetStableHashCode()] = gameObject;
		if (!scene.m_prefabs.Contains(gameObject))
		{
			scene.m_prefabs.Add(gameObject);
		}
	}
}
