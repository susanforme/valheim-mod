using System.Collections.Generic;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

internal static class LocalFx
{
	private static GameObject _root;

	private static readonly Dictionary<(GameObject, bool, bool), GameObject> Templates = new Dictionary<(GameObject, bool, bool), GameObject>();

	internal static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, float scale = 1f, Transform parent = null, float lifetime = 10f, bool noCameraShake = false)
	{
		if (prefab == null)
		{
			return null;
		}
		bool flag = !Mathf.Approximately(scale, 1f);
		GameObject template = GetTemplate(prefab, flag, noCameraShake);
		GameObject gameObject = Object.Instantiate(template, position, rotation, parent);
		if (flag)
		{
			gameObject.transform.localScale = template.transform.localScale * scale;
		}
		if (lifetime > 0f)
		{
			Object.Destroy(gameObject, lifetime);
		}
		return gameObject;
	}

	internal static void Prewarm(GameObject prefab, bool scaled, bool noCameraShake = false)
	{
		if (prefab != null)
		{
			GetTemplate(prefab, scaled, noCameraShake);
		}
	}

	private static GameObject GetTemplate(GameObject prefab, bool scaled, bool noCameraShake)
	{
		(GameObject, bool, bool) key = (prefab, scaled, noCameraShake);
		if (Templates.TryGetValue(key, out var value) && value != null)
		{
			return value;
		}
		if (_root == null)
		{
			_root = new GameObject("EL_LocalFxTemplates");
			_root.SetActive(value: false);
			Object.DontDestroyOnLoad(_root);
		}
		value = Object.Instantiate(prefab, _root.transform, worldPositionStays: false);
		value.name = prefab.name;
		ZSyncTransform[] componentsInChildren = value.GetComponentsInChildren<ZSyncTransform>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Object.DestroyImmediate(componentsInChildren[i]);
		}
		ZNetView[] componentsInChildren2 = value.GetComponentsInChildren<ZNetView>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			Object.DestroyImmediate(componentsInChildren2[i]);
		}
		if (noCameraShake)
		{
			CamShaker[] componentsInChildren3 = value.GetComponentsInChildren<CamShaker>(includeInactive: true);
			for (int i = 0; i < componentsInChildren3.Length; i++)
			{
				Object.DestroyImmediate(componentsInChildren3[i]);
			}
		}
		if (scaled)
		{
			ParticleSystem[] componentsInChildren4 = value.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
			for (int i = 0; i < componentsInChildren4.Length; i++)
			{
				ParticleSystem.MainModule main = componentsInChildren4[i].main;
				main.scalingMode = ParticleSystemScalingMode.Hierarchy;
			}
		}
		Templates[key] = value;
		return value;
	}
}
