using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class Conduit
{
	[HarmonyPatch(typeof(Player), "Update")]
	private static class Player_Update_Patch
	{
		[UsedImplicitly]
		private static void Postfix(Player __instance)
		{
			if (!(__instance != Player.m_localPlayer) && !__instance.IsDead() && IsActive(__instance))
			{
				RefillPool(__instance, __instance.GetTotalActiveMagicEffectValue(MagicEffectType.Conduit));
				ShowIndicator(__instance);
			}
		}
	}

	public const float DefaultDamagePerTrigger = 200f;

	public const float DefaultPoolPerValue = 5f;

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float>
	{
		{ "DamagePerTrigger", 200f },
		{ "PoolPerValue", 5f }
	};

	private const string DamagePerTriggerKey = "DamagePerTrigger";

	private const string PoolPerValueKey = "PoolPerValue";

	private static float _pool;

	private static float _lastRefillTime;

	private const string IndicatorName = "EL_ConduitPool";

	private static readonly int IndicatorHash = "EL_ConduitPool".GetStableHashCode();

	private const string IconItem = "Thunderstone";

	private static StatusEffect _indicator;

	private static bool _iconMissingLogged;

	private static float GetDamagePerTrigger()
	{
		return Mathf.Max(1f, EffectConfig.Get(MagicEffectType.Conduit, "DamagePerTrigger", 200f));
	}

	private static float GetPoolSize(float value)
	{
		return value * Mathf.Max(0f, EffectConfig.Get(MagicEffectType.Conduit, "PoolPerValue", 5f));
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.Conduit, (float value) => new object[3]
		{
			value,
			GetDamagePerTrigger(),
			GetPoolSize(value)
		});
	}

	public static bool IsActive(Player player)
	{
		if (player != null)
		{
			return player.GetTotalActiveMagicEffectValue(MagicEffectType.Conduit) > 0f;
		}
		return false;
	}

	public static string GetPoolText()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return "";
		}
		float poolSize = GetPoolSize(localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.Conduit));
		return $"{Mathf.Min(_pool, poolSize):0}/{poolSize:0}";
	}

	private static float GetRefillRate(Player player)
	{
		float maxEitr = player.GetMaxEitr();
		float num = player.m_eiterRegen;
		if (maxEitr > 0f)
		{
			num += (1f - player.GetEitr() / maxEitr) * player.m_eiterRegen;
		}
		float eitrMultiplier = 1f;
		((Character)player).m_seman.ModifyEitrRegen(ref eitrMultiplier);
		eitrMultiplier += player.GetEquipmentEitrRegenModifier();
		return Mathf.Max(0f, num * eitrMultiplier);
	}

	private static void RefillPool(Player player, float value)
	{
		float time = Time.time;
		_pool = Mathf.Min(GetPoolSize(value), _pool + GetRefillRate(player) * (time - _lastRefillTime));
		_lastRefillTime = time;
	}

	public static void OnDamageDealt(Character __instance, HitData hit, Character attacker, float healthBeforeHit)
	{
		Player localPlayer = Player.m_localPlayer;
		if (hit == null || localPlayer == null || hit.m_damage.m_lightning <= 0f || attacker != localPlayer || __instance == localPlayer || __instance.IsPlayer() || __instance.IsTamed())
		{
			return;
		}
		float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.Conduit);
		if (!(totalActiveMagicEffectValue <= 0f))
		{
			float num = hit.m_damage.m_lightning * MagicEffectsHelper.GetCountedDamageFraction(hit, healthBeforeHit) * totalActiveMagicEffectValue / GetDamagePerTrigger();
			float num2 = Mathf.Min(num, _pool, localPlayer.GetMaxEitr() - localPlayer.GetEitr());
			if (num2 > 0f)
			{
				_pool -= num2;
				localPlayer.AddEitr(num2);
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
		Sprite sprite = ObjectDB.instance?.GetItemPrefab("Thunderstone")?.GetComponent<ItemDrop>()?.m_itemData.GetIcon();
		if (sprite == null)
		{
			if (!_iconMissingLogged)
			{
				_iconMissingLogged = true;
				EpicLoot.LogWarning("[Conduit] could not find the 'Thunderstone' icon; the HUD readout will not display.");
			}
			return null;
		}
		SE_ConduitPool sE_ConduitPool = ScriptableObject.CreateInstance<SE_ConduitPool>();
		sE_ConduitPool.name = "EL_ConduitPool";
		sE_ConduitPool.m_name = "$mod_epicloot_me_conduit_name";
		sE_ConduitPool.m_icon = sprite;
		sE_ConduitPool.m_ttl = 0f;
		_indicator = sE_ConduitPool;
		return _indicator;
	}
}
