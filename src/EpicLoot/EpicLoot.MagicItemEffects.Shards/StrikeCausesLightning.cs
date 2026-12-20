using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class StrikeCausesLightning
{
	public const float DefaultDamagePerValue = 3.6f;

	public const float DefaultRadius = 1f;

	private const string DamagePerValueKey = "DamagePerValue";

	private const string RadiusKey = "Radius";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float>
	{
		{ "DamagePerValue", 3.6f },
		{ "Radius", 1f }
	};

	private const string VisualSourcePrefab = "lightningAOE";

	private const string VisualClonePrefab = "EL_StrikeCausesLightningVisual";

	private const float VisualLifetime = 5f;

	private static GameObject _visualContainer;

	private static GameObject _visualTemplate;

	private static bool _sourceMissingLogged;

	private static bool _visualMissingLogged;

	public static void RegisterVisualPrefab()
	{
		ZNetScene instance = ZNetScene.instance;
		if (instance == null || instance.GetPrefab("EL_StrikeCausesLightningVisual") != null)
		{
			return;
		}
		GameObject orBuildTemplate = GetOrBuildTemplate(instance);
		if (!(orBuildTemplate == null))
		{
			if (!instance.m_prefabs.Contains(orBuildTemplate))
			{
				instance.m_prefabs.Add(orBuildTemplate);
			}
			instance.m_namedPrefabs["EL_StrikeCausesLightningVisual".GetStableHashCode()] = orBuildTemplate;
			EpicLoot.Log("StrikeCausesLightning: registered 'EL_StrikeCausesLightningVisual' with ZNetScene.");
		}
	}

	private static GameObject GetOrBuildTemplate(ZNetScene zns)
	{
		if (_visualTemplate != null)
		{
			return _visualTemplate;
		}
		GameObject prefab = zns.GetPrefab("lightningAOE");
		if (prefab == null)
		{
			if (!_sourceMissingLogged)
			{
				EpicLoot.LogWarning("StrikeCausesLightning: could not find 'lightningAOE' prefab; strike visual will not display.");
				_sourceMissingLogged = true;
			}
			return null;
		}
		if (_visualContainer == null)
		{
			_visualContainer = new GameObject("EL_StrikeCausesLightningContainer");
			_visualContainer.SetActive(value: false);
			Object.DontDestroyOnLoad(_visualContainer);
		}
		GameObject gameObject = Object.Instantiate(prefab, _visualContainer.transform);
		gameObject.name = "EL_StrikeCausesLightningVisual";
		Aoe[] componentsInChildren = gameObject.GetComponentsInChildren<Aoe>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Object.DestroyImmediate(componentsInChildren[i]);
		}
		TimedDestruction timedDestruction = gameObject.GetComponent<TimedDestruction>() ?? gameObject.AddComponent<TimedDestruction>();
		timedDestruction.m_timeout = 5f;
		timedDestruction.m_triggerOnAwake = true;
		_visualTemplate = gameObject;
		return _visualTemplate;
	}

	public static void OnDamageDealt(Character __instance, HitData hit, Character attacker)
	{
		Player localPlayer = Player.m_localPlayer;
		if (hit != null && !(localPlayer == null) && !(__instance == localPlayer) && !(attacker != localPlayer) && !__instance.IsPlayer() && !__instance.IsTamed() && !__instance.IsDead())
		{
			float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.StrikeCausesLightning);
			if (!(totalActiveMagicEffectValue <= 0f) && !(Random.value > totalActiveMagicEffectValue * 0.01f))
			{
				DamageInRadius.DamageEnemiesInRadius(null, __instance.GetCenterPoint(), EffectConfig.Get(MagicEffectType.StrikeCausesLightning, "Radius", 1f), new HitData.DamageTypes
				{
					m_lightning = totalActiveMagicEffectValue * EffectConfig.Get(MagicEffectType.StrikeCausesLightning, "DamagePerValue", 3.6f)
				});
				SpawnVisual(__instance.transform.position);
			}
		}
	}

	private static void SpawnVisual(Vector3 position)
	{
		GameObject gameObject = ZNetScene.instance?.GetPrefab("EL_StrikeCausesLightningVisual");
		if (gameObject == null)
		{
			if (!_visualMissingLogged)
			{
				EpicLoot.LogWarning("StrikeCausesLightning: 'EL_StrikeCausesLightningVisual' prefab not registered; strike visual will not display.");
				_visualMissingLogged = true;
			}
		}
		else
		{
			Object.Instantiate(gameObject, position, Quaternion.identity);
		}
	}
}
