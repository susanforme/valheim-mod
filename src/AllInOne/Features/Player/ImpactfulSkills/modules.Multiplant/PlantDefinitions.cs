using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ImpactfulSkills.modules.Multiplant;

internal static class PlantDefinitions
{
	[HarmonyPriority(100)]
	[HarmonyPatch(typeof(ZNetScene), "Awake")]
	public static class Patch_ZNetScene_Awake
	{
		private static void Postfix()
		{
			BuildPlantRequirements();
		}
	}

	internal static Dictionary<string, Plantable> PlantableDefinitions = new Dictionary<string, Plantable>();

	internal static readonly int plantSpaceMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid");

	internal static readonly int GhostLayer = LayerMask.NameToLayer("ghost");

	internal const float SpacingSafetyMargin = 0.05f;

	internal static float MaxGrowRadius { get; private set; }

	internal static float MaxExtent { get; private set; }

	internal static void BuildPlantRequirements()
	{
		PlantableDefinitions.Clear();
		MaxGrowRadius = 0f;
		MaxExtent = 0f;
		if (ZNetScene.instance == null || ZNetScene.instance.m_prefabs == null)
		{
			Logger.LogWarning("ZNetScene not ready for plant definitions");
			return;
		}
		foreach (GameObject prefab in ZNetScene.instance.m_prefabs)
		{
			Plant component = prefab.GetComponent<Plant>();
			if (component == null || PlantableDefinitions.ContainsKey(prefab.name))
			{
				continue;
			}
			float num = HorizontalExtent(prefab);
			float num2 = GrownExtent(component);
			float num3 = Mathf.Max(num, num2);
			PlantableDefinitions.Add(prefab.name, new Plantable
			{
				GrowRadius = component.m_growRadius,
				Extent = num3,
				Refgo = prefab
			});
			if (component.m_growRadius > MaxGrowRadius)
			{
				MaxGrowRadius = component.m_growRadius;
			}
			if (num3 > MaxExtent)
			{
				MaxExtent = num3;
			}
			GameObject[] grownPrefabs = component.m_grownPrefabs;
			foreach (GameObject gameObject in grownPrefabs)
			{
				if (!PlantableDefinitions.ContainsKey(gameObject.name))
				{
					PlantableDefinitions.Add(gameObject.name, new Plantable
					{
						Refgo = gameObject,
						GrowRadius = component.m_growRadius,
						Extent = HorizontalExtent(gameObject)
					});
				}
			}
			Logger.LogDebug($"Added plant cache entry: {prefab.name} growRadius={component.m_growRadius:F2} " + $"extent={num3:F2} (seedling={num:F2} grown={num2:F2}) " + $"required={RequiredDistance(component.m_growRadius, num3):F2} " + $"spacing={SpacingFor(component.m_growRadius, num3):F2}");
		}
		Logger.LogInfo($"Loaded {PlantableDefinitions.Count} plantable definitions");
	}

	internal static float HorizontalExtent(GameObject prefab, bool includeMeshColliders = true)
	{
		if (prefab == null)
		{
			return 0f;
		}
		float num = 0f;
		Vector3 position = prefab.transform.position;
		Collider[] componentsInChildren = prefab.GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (Collider collider in componentsInChildren)
		{
			if (!(collider == null) && !collider.isTrigger && (includeMeshColliders || !(collider is MeshCollider)) && (plantSpaceMask & (1 << collider.gameObject.layer)) != 0 && ShapeExtent(collider, out var localCenter, out var halfWidth))
			{
				Vector3 vector = collider.transform.TransformPoint(localCenter) - position;
				float num2 = new Vector2(vector.x, vector.z).magnitude + halfWidth;
				if (num2 > num)
				{
					num = num2;
				}
			}
		}
		return num;
	}

	internal static float GrownExtent(Plant plant)
	{
		if (plant == null || plant.m_grownPrefabs == null || plant.m_attachDistance > 0f)
		{
			return 0f;
		}
		float num = Mathf.Max(plant.m_minScale, plant.m_maxScale);
		float num2 = 0f;
		GameObject[] grownPrefabs = plant.m_grownPrefabs;
		foreach (GameObject gameObject in grownPrefabs)
		{
			if (!(gameObject == null))
			{
				float x = gameObject.transform.localScale.x;
				float num3 = ((x > 0f) ? (num / x) : num);
				num2 = Mathf.Max(num2, HorizontalExtent(gameObject, includeMeshColliders: false) * num3);
			}
		}
		return num2;
	}

	private static bool ShapeExtent(Collider collider, out Vector3 localCenter, out float halfWidth)
	{
		Vector3 lossyScale = collider.transform.lossyScale;
		float num = Mathf.Abs(lossyScale.x);
		float num2 = Mathf.Abs(lossyScale.y);
		float num3 = Mathf.Abs(lossyScale.z);
		if (collider is SphereCollider sphereCollider)
		{
			localCenter = sphereCollider.center;
			halfWidth = sphereCollider.radius * Mathf.Max(num, Mathf.Max(num2, num3));
			return true;
		}
		if (collider is CapsuleCollider capsuleCollider)
		{
			localCenter = capsuleCollider.center;
			float a = ((capsuleCollider.direction == 0) ? num2 : num);
			float b = ((capsuleCollider.direction == 2) ? num2 : num3);
			float num4 = capsuleCollider.radius * Mathf.Max(a, b);
			float num5 = ((capsuleCollider.direction == 0) ? num : ((capsuleCollider.direction == 1) ? num2 : num3));
			halfWidth = ((capsuleCollider.direction == 1) ? num4 : Mathf.Max(capsuleCollider.height * num5 * 0.5f, num4));
			return true;
		}
		if (collider is BoxCollider boxCollider)
		{
			localCenter = boxCollider.center;
			float num6 = boxCollider.size.x * num * 0.5f;
			float num7 = boxCollider.size.z * num3 * 0.5f;
			halfWidth = Mathf.Sqrt(num6 * num6 + num7 * num7);
			return true;
		}
		if (collider is MeshCollider meshCollider && meshCollider.sharedMesh != null)
		{
			Bounds bounds = meshCollider.sharedMesh.bounds;
			localCenter = bounds.center;
			float num8 = bounds.extents.x * num;
			float num9 = bounds.extents.z * num3;
			halfWidth = Mathf.Sqrt(num8 * num8 + num9 * num9);
			return true;
		}
		localCenter = Vector3.zero;
		halfWidth = 0f;
		return false;
	}

	internal static float ExtentOf(string prefabName)
	{
		if (PlantableDefinitions.TryGetValue(prefabName, out var value))
		{
			return value.Extent;
		}
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(prefabName) : null);
		if (gameObject == null)
		{
			return 0f;
		}
		float num = Mathf.Max(HorizontalExtent(gameObject), GrownExtent(gameObject.GetComponent<Plant>()));
		PlantableDefinitions[prefabName] = new Plantable
		{
			Refgo = gameObject,
			Extent = num
		};
		if (num > MaxExtent)
		{
			MaxExtent = num;
		}
		return num;
	}

	internal static float RequiredDistance(float growRadius, float neighbourExtent)
	{
		return growRadius + neighbourExtent;
	}

	internal static float RequiredDistance(float growRadiusA, float extentA, float growRadiusB, float extentB)
	{
		return Mathf.Max(growRadiusA + extentB, growRadiusB + extentA);
	}

	internal static float SpacingFor(float growRadius, float extent)
	{
		return Mathf.Max(growRadius * ValConfig.FarmingMultiPlantDistanceBufferModifier.Value + ValConfig.FarmingMultiPlantBufferSpace.Value, RequiredDistance(growRadius, extent) + 0.05f);
	}
}
