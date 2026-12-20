using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class GainAdrenalineWhenApplyingPoison
{
	public const float DefaultTickInterval = 3f;

	public const float DefaultRadius = 30f;

	private const string TickIntervalKey = "TickInterval";

	private const string RadiusKey = "Radius";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float>
	{
		{ "TickInterval", 3f },
		{ "Radius", 30f }
	};

	private const float DefaultBaseTtl = 2f;

	private const float DefaultTtlPerDamage = 2f;

	private const float DefaultTtlPower = 0.5f;

	private static readonly Dictionary<Character, float> _poisonedUntil = new Dictionary<Character, float>();

	private static readonly List<Character> _stale = new List<Character>();

	internal static float GetTickInterval()
	{
		return Mathf.Max(0.5f, EffectConfig.Get(MagicEffectType.GainAdrenalineWhenApplyingPoison, "TickInterval", 3f));
	}

	private static float GetRadius()
	{
		return Mathf.Max(0f, EffectConfig.Get(MagicEffectType.GainAdrenalineWhenApplyingPoison, "Radius", 30f));
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.GainAdrenalineWhenApplyingPoison, (float value) => new object[3]
		{
			value,
			GetTickInterval(),
			GetRadius()
		});
	}

	internal static void ClearTracking()
	{
		_poisonedUntil.Clear();
	}

	public static void OnDamageDealt(Character victim, HitData hit, Character attacker)
	{
		if (!(victim == null) && hit != null && !(hit.m_damage.m_poison <= 0f) && !(attacker != Player.m_localPlayer) && !victim.IsPlayer() && !victim.IsTamed() && Player.m_localPlayer.HasActiveMagicEffect(MagicEffectType.GainAdrenalineWhenApplyingPoison))
		{
			float num = Time.time + GetPoisonDuration(victim, hit.m_damage.m_poison);
			if (!_poisonedUntil.TryGetValue(victim, out var value) || num > value)
			{
				_poisonedUntil[victim] = num;
			}
		}
	}

	internal static void Pulse(Player player, float value)
	{
		if (player.IsDead() || player.GetMaxAdrenaline() <= 0f)
		{
			return;
		}
		float time = Time.time;
		float radius = GetRadius();
		float num = radius * radius;
		Vector3 position = player.transform.position;
		int num2 = 0;
		_stale.Clear();
		foreach (KeyValuePair<Character, float> item in _poisonedUntil)
		{
			Character key = item.Key;
			if (key == null || key.IsDead() || time >= item.Value)
			{
				_stale.Add(key);
			}
			else if (key.m_nview != null && key.m_nview.IsValid() && key.m_nview.IsOwner() && !key.GetSEMan().HaveStatusEffect(SEMan.s_statusEffectPoison))
			{
				_stale.Add(key);
			}
			else if (!((key.transform.position - position).sqrMagnitude > num))
			{
				num2++;
			}
		}
		foreach (Character item2 in _stale)
		{
			_poisonedUntil.Remove(item2);
		}
		_stale.Clear();
		if (num2 > 0)
		{
			player.AddAdrenaline(value * Mathf.Sqrt(num2));
		}
	}

	private static float GetPoisonDuration(Character victim, float poison)
	{
		if (victim.GetSEMan().GetStatusEffect(SEMan.s_statusEffectPoison) is SE_Poison sE_Poison)
		{
			return sE_Poison.GetRemaningTime();
		}
		SE_Poison sE_Poison2 = ((ObjectDB.instance != null) ? (ObjectDB.instance.GetStatusEffect(SEMan.s_statusEffectPoison) as SE_Poison) : null);
		float num = ((sE_Poison2 != null) ? sE_Poison2.m_baseTTL : 2f);
		float num2 = ((sE_Poison2 != null) ? sE_Poison2.m_TTLPerDamage : 2f);
		float p = ((sE_Poison2 != null) ? sE_Poison2.m_TTLPower : 0.5f);
		return num + Mathf.Pow(poison * num2, p);
	}
}
