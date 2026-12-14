using System;
using System.Collections.Generic;
using System.Linq;
using Jotunn;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class ClutterCatalog
{
	internal static readonly string[] PrefabNames = new string[10] { "instanced_forest_groundcover", "instanced_forest_groundcover_brown", "instanced_heathflowers", "instanced_heathgrass", "instanced_ormbunke", "instanced_shrub", "instanced_swamp_grass", "instanced_swamp_ormbunke", "instanced_vass", "instanced_waterlilies" };

	internal static readonly string[] BundlePrefabNames = new string[4] { "bush01_meadows", "bush01_heath", "bush02_meadows", "bush02_heath" };

	internal static readonly string[] AllPrefabNames = PrefabNames.Concat(BundlePrefabNames).ToArray();

	private const int BundleAmount = 1;

	private const float BundleScaleMin = 0.8f;

	private const float BundleScaleMax = 1.2f;

	private static readonly Dictionary<string, ClutterDefinition> Definitions = new Dictionary<string, ClutterDefinition>(StringComparer.Ordinal);

	private static ClutterSystem _source;

	internal static void Invalidate()
	{
		_source = null;
	}

	internal static bool EnsureLoaded()
	{
		ClutterSystem instance = ClutterSystem.instance;
		if (instance != null && instance != _source && instance.m_clutter != null)
		{
			Load(instance);
		}
		return Definitions.Count > 0;
	}

	internal static bool TryGet(string prefabName, out ClutterDefinition definition)
	{
		EnsureLoaded();
		definition = null;
		if (!string.IsNullOrEmpty(prefabName))
		{
			return Definitions.TryGetValue(prefabName, out definition);
		}
		return false;
	}

	private static void Load(ClutterSystem system)
	{
		_source = system;
		Definitions.Clear();
		Dictionary<string, ClutterSystem.Clutter> dictionary = new Dictionary<string, ClutterSystem.Clutter>(StringComparer.Ordinal);
		HashSet<string> hashSet = new HashSet<string>(PrefabNames, StringComparer.Ordinal);
		foreach (ClutterSystem.Clutter item in system.m_clutter)
		{
			if (item != null && !(item.m_prefab == null) && hashSet.Contains(item.m_prefab.name) && (!dictionary.TryGetValue(item.m_prefab.name, out var value) || (!value.m_enabled && item.m_enabled)))
			{
				dictionary[item.m_prefab.name] = item;
			}
		}
		List<string> list = new List<string>();
		string[] prefabNames = PrefabNames;
		foreach (string text in prefabNames)
		{
			if (!dictionary.TryGetValue(text, out var value2))
			{
				list.Add(text);
				continue;
			}
			ClutterMesh[] array = ReadMeshes(value2.m_prefab);
			if (array.Length == 0)
			{
				list.Add(text + " (nothing to draw)");
				continue;
			}
			float num = value2.m_scaleMin;
			float num2 = value2.m_scaleMax;
			if (num2 < num)
			{
				float num3 = num2;
				num2 = num;
				num = num3;
			}
			if (num2 <= 0f)
			{
				num = (num2 = 1f);
			}
			Definitions[text] = new ClutterDefinition
			{
				PrefabName = text,
				Amount = Mathf.Max(1, value2.m_amount),
				ScaleMin = Mathf.Max(0.01f, num),
				ScaleMax = Mathf.Max(0.01f, num2),
				TerrainTilt = value2.m_terrainTilt,
				SnapToWater = value2.m_snapToWater,
				RandomOffset = value2.m_randomOffset,
				Meshes = array
			};
		}
		if (list.Count > 0)
		{
			AllInOnePlugin.Log.LogWarning("[MyDirtyHoe] Clutter not found in the game's clutter list, so it has no brush: " + string.Join(", ", list));
		}
		LoadBundleDefinitions();
	}

	internal static bool IsBundlePrefab(string prefabName)
	{
		return Array.IndexOf(BundlePrefabNames, prefabName) >= 0;
	}

	private static void LoadBundleDefinitions()
	{
		List<string> list = new List<string>();
		string[] bundlePrefabNames = BundlePrefabNames;
		foreach (string text in bundlePrefabNames)
		{
			GameObject gameObject = ((LandscapeTools.dirtyhoe == null) ? null : LandscapeTools.dirtyhoe.LoadAsset<GameObject>(text));
			if (gameObject == null)
			{
				list.Add(text);
				continue;
			}
			if (gameObject.GetComponentInChildren<MeshRenderer>(includeInactive: true) == null)
			{
				list.Add(text + " (nothing to draw)");
				continue;
			}
			gameObject.FixReferences(recursive: true);
			Definitions[text] = new ClutterDefinition
			{
				PrefabName = text,
				Amount = 1,
				ScaleMin = 0.8f,
				ScaleMax = 1.2f,
				TerrainTilt = false,
				SnapToWater = false,
				RandomOffset = 0f,
				Meshes = new ClutterMesh[0],
				Visual = gameObject
			};
		}
		if (list.Count > 0)
		{
			AllInOnePlugin.Log.LogWarning("[MyDirtyHoe] Not found in the asset bundle, so it has no brush: " + string.Join(", ", list));
		}
	}

	private static ClutterMesh[] ReadMeshes(GameObject prefab)
	{
		List<ClutterMesh> list = new List<ClutterMesh>();
		InstanceRenderer[] componentsInChildren = prefab.GetComponentsInChildren<InstanceRenderer>(includeInactive: true);
		foreach (InstanceRenderer instanceRenderer in componentsInChildren)
		{
			if (!(instanceRenderer.m_mesh == null) && !(instanceRenderer.m_material == null))
			{
				Vector3 scale = instanceRenderer.m_scale;
				list.Add(new ClutterMesh
				{
					Mesh = instanceRenderer.m_mesh,
					Material = (LandscapeSettings.hdTextures.Value ? HdTextures.Get(instanceRenderer.m_material, "assets/gameobject/hd/") : instanceRenderer.m_material),
					Scale = scale,
					Shadows = instanceRenderer.m_shadowCasting,
					UseLod = instanceRenderer.m_useLod,
					LodMin = instanceRenderer.m_lodMinDistance,
					LodMax = instanceRenderer.m_lodMaxDistance,
					Reach = instanceRenderer.m_mesh.bounds.extents.magnitude * Mathf.Max(scale.x, scale.y, scale.z)
				});
			}
		}
		return list.ToArray();
	}
}
