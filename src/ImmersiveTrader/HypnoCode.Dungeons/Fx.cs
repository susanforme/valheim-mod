using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class Fx
{
	private static GameObject holder;

	private static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();

	private static readonly Dictionary<string, GameObject> templates = new Dictionary<string, GameObject>();

	internal static void Forget(string name)
	{
		cache.Remove(name);
	}

	internal static Material Borrow(string prefab, string material)
	{
		GameObject gameObject = Source(prefab);
		if (gameObject == null)
		{
			return null;
		}
		ParticleSystemRenderer[] componentsInChildren = gameObject.GetComponentsInChildren<ParticleSystemRenderer>(includeInactive: true);
		foreach (ParticleSystemRenderer particleSystemRenderer in componentsInChildren)
		{
			if (particleSystemRenderer.sharedMaterial != null && particleSystemRenderer.sharedMaterial.name.StartsWith(material))
			{
				return particleSystemRenderer.sharedMaterial;
			}
			if (particleSystemRenderer.trailMaterial != null && particleSystemRenderer.trailMaterial.name.StartsWith(material))
			{
				return particleSystemRenderer.trailMaterial;
			}
		}
		return null;
	}

	internal static ParticleSystem CloneSystem(string prefab, string material, string objectName = null)
	{
		string key = prefab + "|" + material + "|" + objectName;
		if (!templates.TryGetValue(key, out var value) || value == null)
		{
			GameObject gameObject = Source(prefab);
			if (gameObject == null)
			{
				return null;
			}
			if (holder == null)
			{
				holder = new GameObject("IT dung effect holder");
				holder.SetActive(value: false);
				UnityEngine.Object.DontDestroyOnLoad(holder);
			}
			GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, holder.transform, worldPositionStays: false);
			ParticleSystem particleSystem = null;
			ParticleSystem[] componentsInChildren = gameObject2.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
			foreach (ParticleSystem particleSystem2 in componentsInChildren)
			{
				ParticleSystemRenderer component = particleSystem2.GetComponent<ParticleSystemRenderer>();
				if (component != null && component.sharedMaterial != null && component.sharedMaterial.name.StartsWith(material) && (objectName == null || particleSystem2.gameObject.name == objectName))
				{
					particleSystem = particleSystem2;
					break;
				}
			}
			if (particleSystem == null)
			{
				UnityEngine.Object.DestroyImmediate(gameObject2);
				templates[key] = null;
				return null;
			}
			MonoBehaviour[] componentsInChildren2 = particleSystem.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
			for (int i = 0; i < componentsInChildren2.Length; i++)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChildren2[i]);
			}
			particleSystem.name = "TD " + material;
			particleSystem.transform.SetParent(holder.transform, worldPositionStays: false);
			UnityEngine.Object.Destroy(gameObject2);
			value = particleSystem.gameObject;
			templates[key] = value;
		}
		GameObject gameObject3 = UnityEngine.Object.Instantiate(value);
		gameObject3.name = value.name;
		return gameObject3.GetComponent<ParticleSystem>();
	}

	private static GameObject Source(string name)
	{
		if (cache.TryGetValue(name, out var value))
		{
			return value;
		}
		ZNetScene instance = ZNetScene.instance;
		value = ((instance != null) ? instance.GetPrefab(name) : null);
		if (value == null)
		{
			try
			{
				value = WaterSource.LoadPrefabByName(name);
			}
			catch (Exception ex)
			{
				Host.Log.LogWarning("IT dung effect " + name + ": " + ex.Message);
			}
		}
		if (value == null)
		{
			Host.Log.LogWarning("IT dung effect " + name + " not found.");
		}
		cache[name] = value;
		return value;
	}

	internal static float EmissionSeconds(string name, float fallback)
	{
		GameObject gameObject = Source(name);
		if (gameObject == null)
		{
			return fallback;
		}
		float num = 0f;
		ParticleSystem[] componentsInChildren = gameObject.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			ParticleSystem.MainModule main = componentsInChildren[i].main;
			if (!main.loop && main.duration > num)
			{
				num = main.duration;
			}
		}
		if (!(num > 0.1f))
		{
			return fallback;
		}
		return num;
	}

	internal static GameObject Play(string name, Vector3 position, Quaternion rotation, float life = 6f, float scale = 1f, string[] only = null)
	{
		GameObject gameObject = Source(name);
		if (gameObject == null)
		{
			return null;
		}
		if (holder == null)
		{
			holder = new GameObject("IT dung effect holder");
			holder.SetActive(value: false);
			UnityEngine.Object.DontDestroyOnLoad(holder);
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, holder.transform, worldPositionStays: false);
		ZSyncTransform[] componentsInChildren = gameObject2.GetComponentsInChildren<ZSyncTransform>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
		}
		Aoe[] componentsInChildren2 = gameObject2.GetComponentsInChildren<Aoe>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren2[i]);
		}
		ZNetView[] componentsInChildren3 = gameObject2.GetComponentsInChildren<ZNetView>(includeInactive: true);
		for (int i = 0; i < componentsInChildren3.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren3[i]);
		}
		if (only != null)
		{
			ParticleSystem[] componentsInChildren4 = gameObject2.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
			foreach (ParticleSystem particleSystem in componentsInChildren4)
			{
				if (Array.IndexOf(only, particleSystem.gameObject.name) < 0)
				{
					ParticleSystemRenderer component = particleSystem.GetComponent<ParticleSystemRenderer>();
					if (component != null)
					{
						UnityEngine.Object.DestroyImmediate(component);
					}
					UnityEngine.Object.DestroyImmediate(particleSystem);
				}
			}
		}
		gameObject2.transform.SetParent(null, worldPositionStays: false);
		gameObject2.transform.SetPositionAndRotation(position, rotation);
		if (!Mathf.Approximately(scale, 1f))
		{
			gameObject2.transform.localScale = Vector3.one * scale;
		}
		UnityEngine.Object.Destroy(gameObject2, life);
		return gameObject2;
	}

	internal static Mesh BorrowMesh(string prefab, string material, out Material found)
	{
		found = null;
		GameObject gameObject = Source(prefab);
		if (gameObject == null)
		{
			return null;
		}
		ParticleSystemRenderer[] componentsInChildren = gameObject.GetComponentsInChildren<ParticleSystemRenderer>(includeInactive: true);
		foreach (ParticleSystemRenderer particleSystemRenderer in componentsInChildren)
		{
			if (particleSystemRenderer.renderMode == ParticleSystemRenderMode.Mesh && !(particleSystemRenderer.mesh == null) && !(particleSystemRenderer.sharedMaterial == null) && particleSystemRenderer.sharedMaterial.name.StartsWith(material))
			{
				found = particleSystemRenderer.sharedMaterial;
				return particleSystemRenderer.mesh;
			}
		}
		return null;
	}

	internal static void Shake(Vector3 at, float range = 30f, float strength = 0.15f)
	{
		if (GameCamera.instance != null)
		{
			GameCamera.instance.AddShake(at, range, strength, continous: false);
		}
	}
}
