using System;
using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class MeteorSummoner
{
	private const string MeteorPrefab = "projectile_meteor";

	public const int DefaultMaxCharges = 25;

	public const float DefaultSpawnHeight = 20f;

	public const float DefaultMinDistance = 5f;

	public const float DefaultMaxDistance = 15f;

	public const float DefaultProjectileSpeed = 20f;

	public const float DefaultExplosionRadius = 4f;

	private const string MaxChargesKey = "MaxCharges";

	private const string SpawnHeightKey = "SpawnHeight";

	private const string MinDistanceKey = "MinDistance";

	private const string MaxDistanceKey = "MaxDistance";

	private const string ProjectileSpeedKey = "ProjectileSpeed";

	private const string ExplosionRadiusKey = "ExplosionRadius";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float>
	{
		{ "MaxCharges", 25f },
		{ "SpawnHeight", 20f },
		{ "MinDistance", 5f },
		{ "MaxDistance", 15f },
		{ "ProjectileSpeed", 20f },
		{ "ExplosionRadius", 4f }
	};

	private static int _charges;

	private static bool _meteorMissingLogged;

	private const string IndicatorName = "EL_MeteorSummonerCharge";

	private static readonly int IndicatorHash = "EL_MeteorSummonerCharge".GetStableHashCode();

	private static StatusEffect _indicator;

	private static bool _indicatorMissingLogged;

	public static int CurrentCharges => _charges;

	public static int MaxChargeCount => GetMaxCharges();

	private static int GetMaxCharges()
	{
		return EffectConfig.GetIntAtLeast(MagicEffectType.MeteorSummoner, "MaxCharges", 25, 1);
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.MeteorSummoner, (float value) => new object[2]
		{
			value,
			(float)GetMaxCharges()
		});
	}

	public static void OnDamageDealt(Character __instance, HitData hit, Character attacker)
	{
		Player localPlayer = Player.m_localPlayer;
		if (hit == null || localPlayer == null || __instance == localPlayer || attacker != localPlayer)
		{
			return;
		}
		float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.MeteorSummoner);
		if (totalActiveMagicEffectValue <= 0f)
		{
			_charges = 0;
			return;
		}
		float totalBlockableDamage = hit.GetTotalBlockableDamage();
		if (hit.m_skill != Skills.SkillType.None && !(totalBlockableDamage <= 0f))
		{
			if (_charges < GetMaxCharges())
			{
				_charges++;
			}
			if (_charges < GetMaxCharges() || __instance.IsDead())
			{
				ShowIndicator(localPlayer);
				return;
			}
			_charges = 0;
			SummonMeteor(localPlayer, __instance, totalActiveMagicEffectValue * totalBlockableDamage);
		}
	}

	private static void SummonMeteor(Player player, Character target, float fireDamage)
	{
		GameObject gameObject = ZNetScene.instance?.GetPrefab("projectile_meteor");
		if (gameObject == null)
		{
			if (!_meteorMissingLogged)
			{
				EpicLoot.LogWarning("MeteorSummoner: could not find 'projectile_meteor' prefab; meteor will not spawn.");
				_meteorMissingLogged = true;
			}
			return;
		}
		Vector3 centerPoint = target.GetCenterPoint();
		float num = EffectConfig.Get(MagicEffectType.MeteorSummoner, "MinDistance", 5f);
		float maxInclusive = Mathf.Max(num, EffectConfig.Get(MagicEffectType.MeteorSummoner, "MaxDistance", 15f));
		float f = UnityEngine.Random.Range(0f, UnityEngine.Mathf.PI * 2f);
		float num2 = UnityEngine.Random.Range(num, maxInclusive);
		Vector3 vector = centerPoint + new Vector3(Mathf.Cos(f) * num2, EffectConfig.Get(MagicEffectType.MeteorSummoner, "SpawnHeight", 20f), Mathf.Sin(f) * num2);
		float num3 = Mathf.Max(0.1f, EffectConfig.Get(MagicEffectType.MeteorSummoner, "ProjectileSpeed", 20f));
		Vector3 vector2 = (centerPoint - vector).normalized * num3;
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, vector, Quaternion.LookRotation(vector2));
		HitSource.MarkBonusSource(gameObject2);
		Projectile component = gameObject2.GetComponent<Projectile>();
		if (!(component == null))
		{
			component.m_gravity = 0f;
			component.m_doOwnerRaytest = false;
			HitData hitData = new HitData
			{
				m_damage =
				{
					m_fire = fireDamage
				}
			};
			hitData.SetAttacker(player);
			component.Setup(player, vector2, -1f, hitData, null, null);
			component.m_damage = hitData.m_damage;
			component.m_onlySpawnedProjectilesDealDamage = false;
			component.m_aoe = Mathf.Max(component.m_aoe, EffectConfig.Get(MagicEffectType.MeteorSummoner, "ExplosionRadius", 4f));
		}
	}

	private static void ShowIndicator(Player player)
	{
		SEMan sEMan = player.GetSEMan();
		if (!sEMan.HaveStatusEffect(IndicatorHash))
		{
			StatusEffect orCreateIndicator = GetOrCreateIndicator();
			if (orCreateIndicator != null)
			{
				sEMan.AddStatusEffect(orCreateIndicator, resetTime: false, 0, 0f, -1);
			}
		}
	}

	private static StatusEffect GetOrCreateIndicator()
	{
		if (_indicator != null)
		{
			return _indicator;
		}
		Sprite sprite = ObjectDB.instance?.GetItemPrefab("TrophyGoblinKing")?.GetComponent<ItemDrop>()?.m_itemData.GetIcon();
		if (sprite == null)
		{
			if (!_indicatorMissingLogged)
			{
				EpicLoot.LogWarning("MeteorSummoner: could not find 'TrophyGoblinKing' icon; charge indicator will not display.");
				_indicatorMissingLogged = true;
			}
			return null;
		}
		SE_MeteorChargeIndicator sE_MeteorChargeIndicator = ScriptableObject.CreateInstance<SE_MeteorChargeIndicator>();
		sE_MeteorChargeIndicator.name = "EL_MeteorSummonerCharge";
		sE_MeteorChargeIndicator.m_name = "$mod_epicloot_se_meteorsummoner";
		sE_MeteorChargeIndicator.m_icon = sprite;
		sE_MeteorChargeIndicator.m_ttl = 0f;
		_indicator = sE_MeteorChargeIndicator;
		return _indicator;
	}
}
