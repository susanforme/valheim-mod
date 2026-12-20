using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class EikthyrShockingCharge
{
	public const int DefaultMaxCharges = 18;

	public const float DefaultChargesPerValue = 0.3f;

	public const int DefaultMinCharges = 6;

	public const float DefaultDamageFraction = 0.3f;

	public const float DefaultConeLength = 4f;

	public const float DefaultConeMaxWidth = 4f;

	public const float DefaultDischargeIgnoreWindow = 0.3f;

	private const string MaxChargesKey = "MaxCharges";

	private const string ChargesPerValueKey = "ChargesPerValue";

	private const string MinChargesKey = "MinCharges";

	private const string DamageFractionKey = "DamageFraction";

	private const string ConeLengthKey = "ConeLength";

	private const string ConeMaxWidthKey = "ConeMaxWidth";

	private const string DischargeIgnoreWindowKey = "DischargeIgnoreWindow";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float>
	{
		{ "MaxCharges", 18f },
		{ "ChargesPerValue", 0.3f },
		{ "MinCharges", 6f },
		{ "DamageFraction", 0.3f },
		{ "ConeLength", 4f },
		{ "ConeMaxWidth", 4f },
		{ "DischargeIgnoreWindow", 0.3f }
	};

	private const string ShockwaveFx = "fx_eikthyr_forwardshockwave";

	private static int _charges;

	private static float _bankedDamage;

	private static float _ignoreUntil;

	private static bool _fxMissingLogged;

	private const string IndicatorName = "EL_ShockingChargeIndicator";

	private static readonly int IndicatorHash = "EL_ShockingChargeIndicator".GetStableHashCode();

	private static StatusEffect _indicator;

	private static bool _indicatorMissingLogged;

	public static int CurrentCharges => _charges;

	public static int MaxChargeCount => GetChargesNeeded((Player.m_localPlayer != null) ? Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.ShockingCharge) : 0f);

	private static int GetChargesNeeded(float value)
	{
		int intAtLeast = EffectConfig.GetIntAtLeast(MagicEffectType.ShockingCharge, "MaxCharges", 18, 1);
		float num = EffectConfig.Get(MagicEffectType.ShockingCharge, "ChargesPerValue", 0.3f);
		int min = Mathf.Clamp(EffectConfig.GetIntAtLeast(MagicEffectType.ShockingCharge, "MinCharges", 6, 1), 1, intAtLeast);
		return Mathf.Clamp(Mathf.RoundToInt((float)intAtLeast - value * num), min, intAtLeast);
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.ShockingCharge, (float value) => new object[2]
		{
			(float)GetChargesNeeded(value),
			EffectConfig.Get(MagicEffectType.ShockingCharge, "DamageFraction", 0.3f) * 100f
		});
	}

	private static float GetConeLength()
	{
		return Mathf.Max(0.1f, EffectConfig.Get(MagicEffectType.ShockingCharge, "ConeLength", 4f));
	}

	public static void OnDamageDealt(Character __instance, HitData hit, Character attacker)
	{
		if (hit == null || attacker != Player.m_localPlayer || Time.time < _ignoreUntil || __instance == null || __instance.IsPlayer() || __instance.IsTamed())
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.ShockingCharge);
		if (totalActiveMagicEffectValue <= 0f)
		{
			_charges = 0;
			_bankedDamage = 0f;
			return;
		}
		HitData.DamageTypes damage = hit.m_damage;
		float num = damage.GetTotalDamage() - damage.m_chop - damage.m_pickaxe;
		if (!(num <= 0f))
		{
			_bankedDamage += num;
			if (++_charges < GetChargesNeeded(totalActiveMagicEffectValue))
			{
				ShowIndicator(localPlayer);
				return;
			}
			_charges = 0;
			_ignoreUntil = Time.time + EffectConfig.Get(MagicEffectType.ShockingCharge, "DischargeIgnoreWindow", 0.3f);
			float lightningDamage = _bankedDamage * EffectConfig.Get(MagicEffectType.ShockingCharge, "DamageFraction", 0.3f);
			_bankedDamage = 0f;
			FireShockwave(localPlayer, hit.m_dir, lightningDamage);
		}
	}

	private static void FireShockwave(Player player, Vector3 attackDir, float lightningDamage)
	{
		Vector3 dir = new Vector3(attackDir.x, 0f, attackDir.z);
		if (dir.sqrMagnitude < 0.0001f)
		{
			Vector3 forward = player.transform.forward;
			dir = new Vector3(forward.x, 0f, forward.z);
		}
		dir.Normalize();
		Vector3 position = player.transform.position;
		SpawnShockwaveFx(position, dir);
		DamageEnemiesInCone(player, position, dir, lightningDamage);
	}

	private static void SpawnShockwaveFx(Vector3 origin, Vector3 dir)
	{
		GameObject gameObject = ZNetScene.instance?.GetPrefab("fx_eikthyr_forwardshockwave");
		if (gameObject == null)
		{
			if (!_fxMissingLogged)
			{
				EpicLoot.LogWarning("EikthyrShockingCharge: could not find 'fx_eikthyr_forwardshockwave' prefab; shockwave visual will not display.");
				_fxMissingLogged = true;
			}
		}
		else
		{
			Object.Instantiate(gameObject, origin, Quaternion.LookRotation(dir));
		}
	}

	private static void DamageEnemiesInCone(Player player, Vector3 origin, Vector3 dir, float lightningDamage)
	{
		if (lightningDamage <= 0f)
		{
			return;
		}
		float coneLength = GetConeLength();
		float num = EffectConfig.Get(MagicEffectType.ShockingCharge, "ConeMaxWidth", 4f) * 0.5f;
		foreach (Character item in new List<Character>(Character.GetAllCharacters()))
		{
			if (item == null || item.IsPlayer() || item.IsTamed() || item.IsDead() || item.m_nview == null || !item.m_nview.IsValid())
			{
				continue;
			}
			Vector3 vector = item.transform.position - origin;
			vector.y = 0f;
			float num2 = Vector3.Dot(vector, dir);
			if (!(num2 <= 0f) && !(num2 > coneLength))
			{
				Vector3 vector2 = vector - dir * num2;
				float num3 = num2 / coneLength * num;
				if (!(vector2.sqrMagnitude > num3 * num3))
				{
					HitData hitData = new HitData
					{
						m_point = item.GetCenterPoint(),
						m_dir = dir,
						m_ranged = true
					};
					hitData.m_damage.m_lightning = lightningDamage;
					hitData.SetAttacker(player);
					HitSource.DealBonusDamage(item, hitData);
				}
			}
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
		Sprite sprite = ObjectDB.instance?.GetItemPrefab("TrophyEikthyr")?.GetComponent<ItemDrop>()?.m_itemData.GetIcon();
		if (sprite == null)
		{
			if (!_indicatorMissingLogged)
			{
				EpicLoot.LogWarning("EikthyrShockingCharge: could not find 'TrophyEikthyr' icon; charge indicator will not display.");
				_indicatorMissingLogged = true;
			}
			return null;
		}
		SE_ShockingChargeIndicator sE_ShockingChargeIndicator = ScriptableObject.CreateInstance<SE_ShockingChargeIndicator>();
		sE_ShockingChargeIndicator.name = "EL_ShockingChargeIndicator";
		sE_ShockingChargeIndicator.m_name = "$mod_epicloot_se_shockingcharge";
		sE_ShockingChargeIndicator.m_icon = sprite;
		sE_ShockingChargeIndicator.m_ttl = 0f;
		_indicator = sE_ShockingChargeIndicator;
		return _indicator;
	}
}
