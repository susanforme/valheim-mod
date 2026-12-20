using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class Trailblazer
{
	[HarmonyPatch(typeof(Player), "Update")]
	private static class Update_Patch
	{
		[UsedImplicitly]
		private static void Postfix(Player __instance)
		{
			if (__instance != Player.m_localPlayer)
			{
				return;
			}
			_spawnTimer -= Time.deltaTime;
			if (__instance.IsDead() || !__instance.HasActiveMagicEffect(MagicEffectType.Trailblazer, out var effectValue) || effectValue <= 0f)
			{
				return;
			}
			Vector3 velocity = __instance.GetVelocity();
			velocity.y = 0f;
			if (velocity.magnitude < EffectConfig.Get(MagicEffectType.Trailblazer, "MinMoveSpeed", 1.5f) || !__instance.IsOnGround() || _spawnTimer > 0f)
			{
				return;
			}
			_spawnTimer = Mathf.Max(0.05f, EffectConfig.Get(MagicEffectType.Trailblazer, "SpawnInterval", 0.35f));
			GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab("EL_TrailblazerFire") : null);
			if (gameObject == null)
			{
				if (!_vfxMissingLogged)
				{
					EpicLoot.LogWarning("Trailblazer: 'EL_TrailblazerFire' prefab not registered; fire trail will not display.");
					_vfxMissingLogged = true;
				}
			}
			else
			{
				Object.Instantiate(gameObject, __instance.transform.position, Quaternion.identity).GetComponent<TrailblazerFire>().Init(__instance, effectValue, EffectConfig.Get(MagicEffectType.Trailblazer, "PatchRadius", 2.5f), GetPatchLifetime(), Mathf.Max(0.05f, EffectConfig.Get(MagicEffectType.Trailblazer, "PatchTickInterval", 0.5f)));
			}
		}
	}

	public const float DefaultMinMoveSpeed = 1.5f;

	public const float DefaultSpawnInterval = 0.35f;

	public const float DefaultPatchRadius = 2.5f;

	public const float DefaultPatchLifetime = 3f;

	public const float DefaultPatchTickInterval = 0.5f;

	private const string MinMoveSpeedKey = "MinMoveSpeed";

	private const string SpawnIntervalKey = "SpawnInterval";

	private const string PatchRadiusKey = "PatchRadius";

	private const string PatchLifetimeKey = "PatchLifetime";

	private const string PatchTickIntervalKey = "PatchTickInterval";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float>
	{
		{ "MinMoveSpeed", 1.5f },
		{ "SpawnInterval", 0.35f },
		{ "PatchRadius", 2.5f },
		{ "PatchLifetime", 3f },
		{ "PatchTickInterval", 0.5f }
	};

	private const string VfxSourcePrefab = "vfx_FireAddFuel";

	private const string VfxClonePrefab = "EL_TrailblazerFire";

	private static GameObject _vfxContainer;

	private static GameObject _vfxTemplate;

	private static bool _sourceMissingLogged;

	private static bool _vfxMissingLogged;

	private static float _spawnTimer;

	private static float GetPatchLifetime()
	{
		return Mathf.Max(0.1f, EffectConfig.Get(MagicEffectType.Trailblazer, "PatchLifetime", 3f));
	}

	public static void RegisterVfxPrefab()
	{
		ZNetScene instance = ZNetScene.instance;
		if (instance == null || instance.GetPrefab("EL_TrailblazerFire") != null)
		{
			return;
		}
		GameObject orBuildTemplate = GetOrBuildTemplate(instance);
		if (!(orBuildTemplate == null))
		{
			if (!instance.m_nonNetViewPrefabs.Contains(orBuildTemplate))
			{
				instance.m_nonNetViewPrefabs.Add(orBuildTemplate);
			}
			instance.m_namedPrefabs["EL_TrailblazerFire".GetStableHashCode()] = orBuildTemplate;
			EpicLoot.Log("Trailblazer: registered 'EL_TrailblazerFire' with ZNetScene.");
		}
	}

	private static GameObject GetOrBuildTemplate(ZNetScene zns)
	{
		if (_vfxTemplate != null)
		{
			return _vfxTemplate;
		}
		GameObject prefab = zns.GetPrefab("vfx_FireAddFuel");
		if (prefab == null)
		{
			if (!_sourceMissingLogged)
			{
				EpicLoot.LogWarning("Trailblazer: could not find 'vfx_FireAddFuel' prefab; fire trail will not display.");
				_sourceMissingLogged = true;
			}
			return null;
		}
		if (_vfxContainer == null)
		{
			_vfxContainer = new GameObject("EL_TrailblazerFireContainer");
			_vfxContainer.SetActive(value: false);
			Object.DontDestroyOnLoad(_vfxContainer);
		}
		GameObject gameObject = Object.Instantiate(prefab, _vfxContainer.transform);
		gameObject.name = "EL_TrailblazerFire";
		Transform transform = gameObject.transform.Find("smoke");
		if (transform != null)
		{
			Object.DestroyImmediate(transform.gameObject);
		}
		else
		{
			EpicLoot.LogWarning("Trailblazer: 'vfx_FireAddFuel' has no 'smoke' child; skipping removal.");
		}
		Transform transform2 = gameObject.transform.Find("fire");
		ParticleSystem particleSystem = ((transform2 != null) ? transform2.GetComponent<ParticleSystem>() : null);
		if (particleSystem != null)
		{
			ParticleSystem.EmissionModule emission = particleSystem.emission;
			emission.rateOverTime = 2f;
			ParticleSystem.MainModule main = particleSystem.main;
			float patchLifetime = GetPatchLifetime();
			if (main.duration < patchLifetime)
			{
				main.duration = patchLifetime;
			}
		}
		else
		{
			EpicLoot.LogWarning("Trailblazer: 'vfx_FireAddFuel' has no 'fire' particle system; skipping emission tweak.");
		}
		gameObject.AddComponent<TrailblazerFire>();
		TimedDestruction timedDestruction = gameObject.GetComponent<TimedDestruction>() ?? gameObject.AddComponent<TimedDestruction>();
		timedDestruction.m_timeout = GetPatchLifetime();
		timedDestruction.m_triggerOnAwake = true;
		_vfxTemplate = gameObject;
		return _vfxTemplate;
	}
}
