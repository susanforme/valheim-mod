using System;
using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class SummonBatWhenActivatingAdrenaline
{
	private const string BatSourcePrefab = "Bat";

	private const string TamedBatPrefab = "EL_TamedBat";

	public const float DefaultBatLifetime = 30f;

	public const float DefaultCooldown = 10f;

	public const float DefaultSpawnRadius = 2f;

	public const float DefaultSummonCountOffset = -1f;

	public const float DefaultConcurrentPerSummon = 2f;

	private const string BatLifetimeKey = "BatLifetime";

	private const string CooldownKey = "Cooldown";

	private const string SpawnRadiusKey = "SpawnRadius";

	private const string SummonCountOffsetKey = "SummonCountOffset";

	private const string ConcurrentPerSummonKey = "ConcurrentPerSummon";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float>
	{
		{ "BatLifetime", 30f },
		{ "Cooldown", 10f },
		{ "SpawnRadius", 2f },
		{ "SummonCountOffset", -1f },
		{ "ConcurrentPerSummon", 2f }
	};

	private static float _lastSummonTime = -999f;

	private static GameObject _batContainer;

	private static GameObject _batTemplate;

	private static bool _sourceMissingLogged;

	private static bool _prefabMissingLogged;

	private static readonly List<GameObject> _activeBats = new List<GameObject>();

	public static void OnAdrenalineActivated(Player player)
	{
		if (!(Time.time - _lastSummonTime < EffectConfig.Get(MagicEffectType.SummonBatWhenActivatingAdrenaline, "Cooldown", 10f)))
		{
			float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.SummonBatWhenActivatingAdrenaline);
			if (!(totalActiveMagicEffectValue <= 0f))
			{
				_lastSummonTime = Time.time;
				SummonBats(player, totalActiveMagicEffectValue);
			}
		}
	}

	public static void RegisterTamedBatPrefab()
	{
		ZNetScene instance = ZNetScene.instance;
		if (instance == null || instance.GetPrefab("EL_TamedBat") != null)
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
			instance.m_namedPrefabs["EL_TamedBat".GetStableHashCode()] = orBuildTemplate;
			EpicLoot.Log("SummonBatWhenActivatingAdrenaline: registered 'EL_TamedBat' with ZNetScene.");
		}
	}

	private static GameObject GetOrBuildTemplate(ZNetScene zns)
	{
		if (_batTemplate != null)
		{
			return _batTemplate;
		}
		GameObject prefab = zns.GetPrefab("Bat");
		if (prefab == null)
		{
			if (!_sourceMissingLogged)
			{
				EpicLoot.LogWarning("SummonBatWhenActivatingAdrenaline: could not find 'Bat' prefab; bats will not summon.");
				_sourceMissingLogged = true;
			}
			return null;
		}
		if (_batContainer == null)
		{
			_batContainer = new GameObject("EL_TamedBatContainer");
			_batContainer.SetActive(value: false);
			UnityEngine.Object.DontDestroyOnLoad(_batContainer);
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, _batContainer.transform);
		gameObject.name = "EL_TamedBat";
		Character component = gameObject.GetComponent<Character>();
		if (component != null)
		{
			component.m_faction = Character.Faction.Players;
			component.m_tamed = true;
		}
		TimedDestruction timedDestruction = gameObject.GetComponent<TimedDestruction>() ?? gameObject.AddComponent<TimedDestruction>();
		timedDestruction.m_timeout = EffectConfig.Get(MagicEffectType.SummonBatWhenActivatingAdrenaline, "BatLifetime", 30f);
		timedDestruction.m_triggerOnAwake = true;
		_batTemplate = gameObject;
		return _batTemplate;
	}

	private static void SummonBats(Player player, float value)
	{
		if (ZNetScene.instance == null)
		{
			return;
		}
		GameObject prefab = ZNetScene.instance.GetPrefab("EL_TamedBat");
		if (prefab == null)
		{
			if (!_prefabMissingLogged)
			{
				EpicLoot.LogWarning("SummonBatWhenActivatingAdrenaline: 'EL_TamedBat' prefab not registered; bats will not summon.");
				_prefabMissingLogged = true;
			}
			return;
		}
		int num = Mathf.Max(1, Mathf.RoundToInt(value + EffectConfig.Get(MagicEffectType.SummonBatWhenActivatingAdrenaline, "SummonCountOffset", -1f)));
		int num2 = Mathf.Max(num, Mathf.RoundToInt((float)num * EffectConfig.Get(MagicEffectType.SummonBatWhenActivatingAdrenaline, "ConcurrentPerSummon", 2f)));
		_activeBats.RemoveAll((GameObject bat) => bat == null);
		Vector3 vector = player.transform.position + Vector3.up;
		for (int num3 = 0; num3 < num; num3++)
		{
			float f = UnityEngine.Mathf.PI * 2f * (float)num3 / (float)num;
			Vector3 position = vector + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * EffectConfig.Get(MagicEffectType.SummonBatWhenActivatingAdrenaline, "SpawnRadius", 2f);
			GameObject gameObject = UnityEngine.Object.Instantiate(prefab, position, Quaternion.identity);
			gameObject.GetComponent<MonsterAI>()?.SetFollowTarget(player.gameObject);
			_activeBats.Add(gameObject);
		}
		while (_activeBats.Count > num2)
		{
			GameObject gameObject2 = _activeBats[0];
			_activeBats.RemoveAt(0);
			if (gameObject2 != null)
			{
				ZNetScene.instance.Destroy(gameObject2);
			}
		}
	}
}
