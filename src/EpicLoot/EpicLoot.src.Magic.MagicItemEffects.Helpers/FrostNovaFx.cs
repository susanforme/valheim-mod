using System.Collections.Generic;
using UnityEngine;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

public static class FrostNovaFx
{
	private const string NovaFx = "fx_fenring_icenova";

	private const float SfxDelayReduction = 1.2f;

	private static readonly Dictionary<string, GameObject> Templates = new Dictionary<string, GameObject>();

	private static GameObject _container;

	private static bool _novaMissingLogged;

	private static readonly HashSet<string> UnregisteredLogged = new HashSet<string>();

	public static void RegisterPrefab(string templateName, float speedMultiplier = 1f)
	{
		ZNetScene instance = ZNetScene.instance;
		if (instance == null || instance.GetPrefab(templateName) != null)
		{
			return;
		}
		GameObject orBuildTemplate = GetOrBuildTemplate(instance, templateName, speedMultiplier);
		if (!(orBuildTemplate == null))
		{
			if (!instance.m_prefabs.Contains(orBuildTemplate))
			{
				instance.m_prefabs.Add(orBuildTemplate);
			}
			instance.m_namedPrefabs[templateName.GetStableHashCode()] = orBuildTemplate;
		}
	}

	public static void Spawn(string templateName, Vector3 position)
	{
		GameObject gameObject = ZNetScene.instance?.GetPrefab(templateName);
		if (gameObject == null)
		{
			if (UnregisteredLogged.Add(templateName))
			{
				EpicLoot.LogWarning("FrostNovaFx: '" + templateName + "' prefab not registered; frost nova visual will not display.");
			}
		}
		else
		{
			Object.Instantiate(gameObject, position, Quaternion.identity);
		}
	}

	private static GameObject GetOrBuildTemplate(ZNetScene zns, string templateName, float speedMultiplier)
	{
		if (Templates.TryGetValue(templateName, out var value) && value != null)
		{
			return value;
		}
		GameObject prefab = zns.GetPrefab("fx_fenring_icenova");
		if (prefab == null)
		{
			if (!_novaMissingLogged)
			{
				EpicLoot.LogWarning("FrostNovaFx: could not find 'fx_fenring_icenova' prefab; frost nova visual will not display.");
				_novaMissingLogged = true;
			}
			return null;
		}
		if (_container == null)
		{
			_container = new GameObject("EL_FrostNovaContainer");
			_container.SetActive(value: false);
			Object.DontDestroyOnLoad(_container);
		}
		GameObject gameObject = Object.Instantiate(prefab, _container.transform);
		gameObject.name = templateName;
		TrimParticleSystems(gameObject);
		TrimSfx(gameObject);
		if (!Mathf.Approximately(speedMultiplier, 1f) && speedMultiplier > 0f)
		{
			ApplySpeed(gameObject, speedMultiplier);
		}
		Templates[templateName] = gameObject;
		return gameObject;
	}

	private static void TrimParticleSystems(GameObject root)
	{
		ParticleSystem[] componentsInChildren = root.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		foreach (ParticleSystem obj in componentsInChildren)
		{
			ParticleSystem.MainModule main = obj.main;
			main.startDelay = 0f;
			ParticleSystem.EmissionModule emission = obj.emission;
			int burstCount = emission.burstCount;
			if (burstCount > 0)
			{
				ParticleSystem.Burst[] array = new ParticleSystem.Burst[burstCount];
				emission.GetBursts(array);
				for (int j = 0; j < array.Length; j++)
				{
					array[j].cycleCount = 1;
				}
				emission.SetBursts(array);
			}
		}
	}

	private static void TrimSfx(GameObject root)
	{
		bool flag = false;
		ZSFX[] componentsInChildren = root.GetComponentsInChildren<ZSFX>(includeInactive: true);
		foreach (ZSFX zSFX in componentsInChildren)
		{
			if (flag)
			{
				Object.DestroyImmediate(zSFX.gameObject);
				continue;
			}
			zSFX.m_minDelay = Mathf.Max(0f, zSFX.m_minDelay - 1.2f);
			zSFX.m_maxDelay = Mathf.Max(0f, zSFX.m_maxDelay - 1.2f);
			flag = true;
		}
	}

	private static void ApplySpeed(GameObject root, float speedMultiplier)
	{
		ParticleSystem[] componentsInChildren = root.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			ParticleSystem.MainModule main = componentsInChildren[i].main;
			main.simulationSpeed *= speedMultiplier;
		}
		ZSFX[] componentsInChildren2 = root.GetComponentsInChildren<ZSFX>(includeInactive: true);
		foreach (ZSFX obj in componentsInChildren2)
		{
			obj.m_minDelay /= speedMultiplier;
			obj.m_maxDelay /= speedMultiplier;
		}
	}
}
