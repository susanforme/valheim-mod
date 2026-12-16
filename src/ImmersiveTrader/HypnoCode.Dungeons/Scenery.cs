using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class Scenery
{
	private static GameObject holder;

	private static Material stone;

	internal static bool RemoveJoints;

	private static readonly HashSet<string> keepBehaviours = new HashSet<string> { "WaterVolume", "LightFlicker", "LightLod" };

	internal static GameObject Piece(string prefab, Transform parent, Vector3 localPosition, Quaternion localRotation)
	{
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab(prefab) : null);
		if (gameObject == null)
		{
			Host.Log.LogWarning("IT dung scenery: no prefab " + prefab);
			return null;
		}
		if (holder == null)
		{
			holder = new GameObject("IT dung scenery holder");
			holder.SetActive(value: false);
			UnityEngine.Object.DontDestroyOnLoad(holder);
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, holder.transform, worldPositionStays: false);
		gameObject2.name = prefab;
		WearNTear[] components = gameObject2.GetComponents<WearNTear>();
		for (int i = 0; i < components.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(components[i]);
		}
		Piece[] components2 = gameObject2.GetComponents<Piece>();
		for (int i = 0; i < components2.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(components2[i]);
		}
		ZNetView[] components3 = gameObject2.GetComponents<ZNetView>();
		for (int i = 0; i < components3.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(components3[i]);
		}
		gameObject2.transform.SetParent(parent, worldPositionStays: false);
		gameObject2.transform.localPosition = localPosition;
		gameObject2.transform.localRotation = localRotation;
		return gameObject2;
	}

	internal static GameObject Prop(string prefab, Transform parent, Vector3 localPosition, Quaternion localRotation, Vector3 localScale)
	{
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab(prefab) : null);
		if (gameObject == null)
		{
			gameObject = PieceBundle.Find(prefab);
		}
		if (gameObject == null)
		{
			try
			{
				gameObject = WaterSource.LoadPrefabByName(prefab);
			}
			catch (Exception ex)
			{
				Host.Log.LogWarning("IT dung scenery " + prefab + ": " + ex.Message);
			}
		}
		if (gameObject == null)
		{
			try
			{
				ZoneSystem instance2 = ZoneSystem.instance;
				if (instance2 != null)
				{
					foreach (ZoneSystem.ZoneLocation location in instance2.m_locations)
					{
						if (string.Equals(location.m_name, prefab, StringComparison.OrdinalIgnoreCase) && location.m_prefab != null)
						{
							location.m_prefab.Load();
							gameObject = location.m_prefab.Asset;
							break;
						}
					}
				}
			}
			catch (Exception ex2)
			{
				Host.Log.LogWarning("IT dung scenery (location) " + prefab + ": " + ex2.Message);
			}
		}
		if (gameObject == null)
		{
			return null;
		}
		if (holder == null)
		{
			holder = new GameObject("IT dung scenery holder");
			holder.SetActive(value: false);
			UnityEngine.Object.DontDestroyOnLoad(holder);
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, holder.transform, worldPositionStays: false);
		gameObject2.name = prefab;
		if (prefab.StartsWith("sunkencrypt_new_", StringComparison.Ordinal))
		{
			StripCryptJunk(gameObject2);
		}
		Character[] componentsInChildren = gameObject2.GetComponentsInChildren<Character>(includeInactive: true);
		foreach (Character character in componentsInChildren)
		{
			if (character.gameObject != gameObject2)
			{
				UnityEngine.Object.DestroyImmediate(character.gameObject);
			}
		}
		RandomFlyingBird[] componentsInChildren2 = gameObject2.GetComponentsInChildren<RandomFlyingBird>(includeInactive: true);
		foreach (RandomFlyingBird randomFlyingBird in componentsInChildren2)
		{
			if (randomFlyingBird != null && randomFlyingBird.gameObject != gameObject2)
			{
				UnityEngine.Object.DestroyImmediate(randomFlyingBird.gameObject);
			}
		}
		System.Random random = new System.Random(prefab.GetStableHashCode() ^ (Mathf.RoundToInt(localPosition.x * 10f) * 73856093) ^ (Mathf.RoundToInt(localPosition.z * 10f) * 19349663));
		RandomSpawn[] componentsInChildren3 = gameObject2.GetComponentsInChildren<RandomSpawn>(includeInactive: true);
		foreach (RandomSpawn randomSpawn in componentsInChildren3)
		{
			bool flag = random.NextDouble() * 100.0 <= (double)randomSpawn.m_chanceToSpawn;
			if (randomSpawn.m_OffObject != null)
			{
				randomSpawn.m_OffObject.SetActive(!flag);
			}
			if (!flag)
			{
				randomSpawn.gameObject.SetActive(value: false);
			}
		}
		MonoBehaviour[] componentsInChildren4 = gameObject2.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
		for (int num = componentsInChildren4.Length - 1; num >= 0; num--)
		{
			MonoBehaviour monoBehaviour = componentsInChildren4[num];
			if (!(monoBehaviour == null) && !(monoBehaviour is ZNetView) && !keepBehaviours.Contains(monoBehaviour.GetType().Name))
			{
				UnityEngine.Object.DestroyImmediate(monoBehaviour);
			}
		}
		ZNetView[] componentsInChildren5 = gameObject2.GetComponentsInChildren<ZNetView>(includeInactive: true);
		for (int i = 0; i < componentsInChildren5.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren5[i]);
		}
		if (RemoveJoints)
		{
			Joint[] componentsInChildren6 = gameObject2.GetComponentsInChildren<Joint>(includeInactive: true);
			for (int i = 0; i < componentsInChildren6.Length; i++)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChildren6[i]);
			}
		}
		Rigidbody[] componentsInChildren7 = gameObject2.GetComponentsInChildren<Rigidbody>(includeInactive: true);
		for (int i = 0; i < componentsInChildren7.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren7[i]);
		}
		gameObject2.transform.SetParent(parent, worldPositionStays: false);
		gameObject2.transform.localPosition = localPosition;
		gameObject2.transform.localRotation = localRotation;
		gameObject2.transform.localScale = localScale;
		return gameObject2;
	}

	private static void StripCryptJunk(GameObject go)
	{
		List<GameObject> list = new List<GameObject>();
		Transform[] componentsInChildren = go.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform in componentsInChildren)
		{
			if (!(transform.gameObject == go))
			{
				string name = transform.name;
				if (name.StartsWith("waterflow", StringComparison.OrdinalIgnoreCase) || name == "wall")
				{
					list.Add(transform.gameObject);
				}
				else if (name.StartsWith("mudpile", StringComparison.OrdinalIgnoreCase) || name.StartsWith("TreasureChest", StringComparison.OrdinalIgnoreCase) || name.StartsWith("Pickable_", StringComparison.OrdinalIgnoreCase) || name.StartsWith("Spawner_", StringComparison.OrdinalIgnoreCase) || name.StartsWith("WaterCube", StringComparison.OrdinalIgnoreCase) || transform.GetComponent<WaterVolume>() != null || name.IndexOf("Vegvisir", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("runestone", StringComparison.OrdinalIgnoreCase) >= 0 || transform.GetComponent<Vegvisir>() != null || transform.GetComponent<Container>() != null || transform.GetComponent<PickableItem>() != null)
				{
					list.Add(transform.gameObject);
				}
			}
		}
		foreach (GameObject item in list)
		{
			if (item != null)
			{
				UnityEngine.Object.DestroyImmediate(item);
			}
		}
	}

	internal static GameObject Decor(string prefab, Transform parent, Vector3 localPosition, Quaternion localRotation, Vector3 localScale)
	{
		GameObject gameObject = Prop(prefab, parent, localPosition, localRotation, localScale);
		if (gameObject != null)
		{
			Collider[] componentsInChildren = gameObject.GetComponentsInChildren<Collider>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
			}
		}
		return gameObject;
	}

	internal static void NoFx(GameObject go)
	{
		ParticleSystemRenderer[] componentsInChildren = go.GetComponentsInChildren<ParticleSystemRenderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].enabled = false;
		}
		ParticleSystem[] componentsInChildren2 = go.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			componentsInChildren2[i].Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		}
		Light[] componentsInChildren3 = go.GetComponentsInChildren<Light>(includeInactive: true);
		for (int i = 0; i < componentsInChildren3.Length; i++)
		{
			componentsInChildren3[i].enabled = false;
		}
	}

	internal static GameObject Body(string name, Transform parent, Vector3 localPosition, Vector3 size, string layer)
	{
		GameObject gameObject = new GameObject(name);
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = localPosition;
		int num = LayerMask.NameToLayer(layer);
		if (num >= 0)
		{
			gameObject.layer = num;
		}
		gameObject.AddComponent<BoxCollider>().size = size;
		return gameObject;
	}

	internal static Material Stone()
	{
		if (stone != null)
		{
			return stone;
		}
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab("stone_floor_2x2") : null);
		if (gameObject != null)
		{
			MeshRenderer[] componentsInChildren = gameObject.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				Material sharedMaterial = componentsInChildren[i].sharedMaterial;
				if (!(sharedMaterial == null))
				{
					string text = sharedMaterial.name.ToLowerInvariant();
					if (text.Contains("stone") && !text.Contains("worn") && !text.Contains("snow"))
					{
						stone = sharedMaterial;
						break;
					}
				}
			}
		}
		return stone;
	}

	internal static GameObject Box(string name, Transform parent, Vector3 localPosition, Vector3 size, string layer, bool keepCollider)
	{
		GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
		gameObject.name = name;
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = localPosition;
		gameObject.transform.localScale = size;
		Material material = Stone();
		if (material != null)
		{
			gameObject.GetComponent<MeshRenderer>().sharedMaterial = material;
		}
		Collider component = gameObject.GetComponent<Collider>();
		if (!keepCollider && component != null)
		{
			UnityEngine.Object.Destroy(component);
		}
		int num = LayerMask.NameToLayer(layer);
		if (num >= 0)
		{
			gameObject.layer = num;
		}
		return gameObject;
	}
}
