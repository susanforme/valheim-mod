using System;
using System.Collections.Generic;
using EpicLoot.General;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch]
public static class Firebrand
{
	public const float DefaultRadius = 3f;

	public const float DefaultSecondaryPower = 0.5f;

	public const float DefaultPushForce = 40f;

	private const string RadiusKey = "Radius";

	private const string SecondaryPowerKey = "SecondaryPower";

	private const string PushForceKey = "PushForce";

	private const string NovaFxPrefab = "fx_fireskeleton_nova";

	private const string NovaAoePrefab = "skeleton_firenova_aoe";

	public const string QuickNovaFxPrefab = "fx_EL_FirebrandNova";

	private const float ChargeSeconds = 0.1f;

	private static GameObject _container;

	private static GameObject _quickNovaFx;

	private const float NovaHeight = 1f;

	private const float NovaForward = 0.7f;

	private const int ThirdSwing = 2;

	private static readonly WeakReference<Attack> LastNovaAttack = new WeakReference<Attack>(null);

	private static readonly HashSet<string> MissingPrefabLogged = new HashSet<string>();

	private static float Radius => EffectConfig.GetClamped(MagicEffectType.Firebrand, "Radius", 3f, 0.5f, 10f);

	private static float SecondaryPower => EffectConfig.GetClamped(MagicEffectType.Firebrand, "SecondaryPower", 0.5f, 0f, 2f);

	private static float PushForce => EffectConfig.GetClamped(MagicEffectType.Firebrand, "PushForce", 40f, 0f, 200f);

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.Firebrand, (float value) => new object[3]
		{
			value,
			GetRadius(),
			value * SecondaryPower
		});
	}

	private static float GetRadius()
	{
		return Mathf.Round(Radius * 100f) / 100f;
	}

	public static bool IsFirebrandWeapon(ItemDrop.ItemData item)
	{
		ItemDrop.ItemData.SharedData sharedData = item?.m_shared;
		if (sharedData != null && sharedData.m_itemType == ItemDrop.ItemData.ItemType.TwoHandedWeapon)
		{
			if (sharedData.m_skillType != Skills.SkillType.Axes)
			{
				return sharedData.m_skillType == Skills.SkillType.Swords;
			}
			return true;
		}
		return false;
	}

	[HarmonyPatch(typeof(Attack), "DoMeleeAttack")]
	[HarmonyPostfix]
	private static void Attack_DoMeleeAttack_Postfix(Attack __instance)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || __instance.m_character != localPlayer || ((Humanoid)localPlayer).m_currentAttack != __instance || (LastNovaAttack.TryGetTarget(out var target) && target == __instance) || !localPlayer.HasActiveMagicEffect(MagicEffectType.Firebrand, out var effectValue) || effectValue <= 0f)
		{
			return;
		}
		ItemDrop.ItemData weapon = __instance.m_weapon;
		if (IsFirebrandWeapon(weapon))
		{
			float power = GetPower(__instance, weapon);
			if (!(power <= 0f))
			{
				LastNovaAttack.SetTarget(__instance);
				Erupt(localPlayer, weapon, effectValue / 100f * power);
			}
		}
	}

	private static float GetPower(Attack attack, ItemDrop.ItemData weapon)
	{
		string attackAnimation = attack.m_attackAnimation;
		if (string.IsNullOrEmpty(attackAnimation))
		{
			return 0f;
		}
		ItemDrop.ItemData.SharedData shared = weapon.m_shared;
		if (shared.m_attack != null && attackAnimation == shared.m_attack.m_attackAnimation)
		{
			if (attack.m_attackChainLevels <= 2 || attack.m_currentAttackCainLevel != 2)
			{
				return 0f;
			}
			return 1f;
		}
		if (shared.m_secondaryAttack != null && attackAnimation == shared.m_secondaryAttack.m_attackAnimation)
		{
			return SecondaryPower;
		}
		return 0f;
	}

	private static void Erupt(Player player, ItemDrop.ItemData weapon, float damageFraction)
	{
		float num = damageFraction * weapon.GetDamage().EpicLootGetTotalDamage();
		if (num <= 0f)
		{
			return;
		}
		Transform transform = player.transform;
		Vector3 position = transform.position + Vector3.up * 1f + transform.forward * 0.7f;
		Quaternion rotation = transform.rotation;
		GameObject gameObject = ((_quickNovaFx != null) ? _quickNovaFx : FindPrefab("fx_fireskeleton_nova"));
		if (gameObject != null)
		{
			UnityEngine.Object.Instantiate(gameObject, position, rotation);
		}
		GameObject gameObject2 = FindPrefab("skeleton_firenova_aoe");
		if (gameObject2 == null)
		{
			return;
		}
		GameObject gameObject3 = UnityEngine.Object.Instantiate(gameObject2, position, rotation);
		Aoe component = gameObject3.GetComponent<Aoe>();
		if (component == null)
		{
			if (MissingPrefabLogged.Add("skeleton_firenova_aoe.Aoe"))
			{
				EpicLoot.LogError("[Firebrand] the 'skeleton_firenova_aoe' prefab has no Aoe; the nova deals no damage.");
			}
			ZNetScene.instance.Destroy(gameObject3);
			return;
		}
		component.m_owner = player;
		component.m_hitOwner = false;
		component.m_hitSame = (component.m_hitFriendly = player.IsPVPEnabled());
		component.m_skill = weapon.m_shared.m_skillType;
		component.m_attackForce = PushForce;
		component.m_radius = Radius;
		component.m_damage = new HitData.DamageTypes
		{
			m_fire = num
		};
		HitSource.MarkBonusSource(gameObject3);
	}

	public static void RegisterPrefabs()
	{
		ZNetScene instance = ZNetScene.instance;
		if (instance == null)
		{
			return;
		}
		if (_quickNovaFx == null)
		{
			_quickNovaFx = BuildQuickNovaFx(instance);
		}
		if (!(_quickNovaFx == null))
		{
			if (!instance.m_prefabs.Contains(_quickNovaFx))
			{
				instance.m_prefabs.Add(_quickNovaFx);
			}
			instance.m_namedPrefabs["fx_EL_FirebrandNova".GetStableHashCode()] = _quickNovaFx;
		}
	}

	private static GameObject BuildQuickNovaFx(ZNetScene zns)
	{
		GameObject prefab = zns.GetPrefab("fx_fireskeleton_nova");
		if (prefab == null)
		{
			return null;
		}
		if (_container == null)
		{
			_container = new GameObject("EL_FirebrandContainer");
			_container.SetActive(value: false);
			UnityEngine.Object.DontDestroyOnLoad(_container);
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, _container.transform);
		gameObject.name = "fx_EL_FirebrandNova";
		float num = 0f;
		ParticleSystem[] componentsInChildren = gameObject.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			ParticleSystem.MainModule main = componentsInChildren[i].main;
			float num2 = MaxDelay(main.startDelay);
			if (num2 > 0.1f)
			{
				main.startDelay = 0.1f;
				num = Mathf.Max(num, num2 - 0.1f);
			}
		}
		ZSFX[] componentsInChildren2 = gameObject.GetComponentsInChildren<ZSFX>(includeInactive: true);
		foreach (ZSFX obj in componentsInChildren2)
		{
			obj.m_minDelay = Mathf.Min(obj.m_minDelay, 0.1f);
			obj.m_maxDelay = Mathf.Min(obj.m_maxDelay, 0.1f);
		}
		float num3 = ((num > 0f) ? (0.1f / (0.1f + num)) : 1f);
		LightFlicker[] componentsInChildren3 = gameObject.GetComponentsInChildren<LightFlicker>(includeInactive: true);
		foreach (LightFlicker lightFlicker in componentsInChildren3)
		{
			lightFlicker.m_fadeInDuration *= num3;
			if (lightFlicker.m_ttl > 0f)
			{
				lightFlicker.m_ttl = Mathf.Max(lightFlicker.m_fadeInDuration + lightFlicker.m_fadeDuration, lightFlicker.m_ttl - num);
			}
		}
		TimedDestruction[] componentsInChildren4 = gameObject.GetComponentsInChildren<TimedDestruction>(includeInactive: true);
		foreach (TimedDestruction timedDestruction in componentsInChildren4)
		{
			timedDestruction.m_timeout = Mathf.Max(1f, timedDestruction.m_timeout - num);
		}
		return gameObject;
	}

	private static float MaxDelay(ParticleSystem.MinMaxCurve curve)
	{
		return curve.mode switch
		{
			ParticleSystemCurveMode.Constant => curve.constant,
			ParticleSystemCurveMode.TwoConstants => curve.constantMax,
			_ => curve.curveMultiplier,
		};
	}

	private static GameObject FindPrefab(string name)
	{
		GameObject obj = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(name) : null);
		if (obj == null && MissingPrefabLogged.Add(name))
		{
			EpicLoot.LogError("[Firebrand] could not find the '" + name + "' prefab; the nova will not work as expected.");
		}
		return obj;
	}
}
