using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public class TrailblazerFire : MonoBehaviour
{
	private Player _owner;

	private float _tickDamage;

	private float _radius;

	private float _lifetime;

	private float _lifeLeft;

	private float _tickInterval;

	private float _tickTimer;

	private Light _glow;

	private readonly List<Character> _inRange = new List<Character>();

	public void Init(Player owner, float tickDamage, float radius, float lifetime, float tickInterval)
	{
		_owner = owner;
		_tickDamage = tickDamage;
		_radius = radius;
		_lifetime = lifetime;
		_lifeLeft = lifetime;
		_tickInterval = tickInterval;
		_glow = gameObject.AddComponent<Light>();
		_glow.type = LightType.Point;
		_glow.color = new Color(1f, 0.5f, 0.15f);
		_glow.range = radius * 2f;
		_glow.shadows = LightShadows.None;
	}

	[UsedImplicitly]
	private void Update()
	{
		float deltaTime = Time.deltaTime;
		_lifeLeft -= deltaTime;
		if (_glow != null)
		{
			_glow.intensity = Mathf.Clamp01(_lifeLeft / _lifetime) * (1.4f + Random.Range(-0.15f, 0.15f));
		}
		if (_owner == null || _tickDamage <= 0f)
		{
			return;
		}
		_tickTimer -= deltaTime;
		if (_tickTimer > 0f)
		{
			return;
		}
		_tickTimer = _tickInterval;
		_inRange.Clear();
		Character.GetCharactersInRange(transform.position, _radius, _inRange);
		foreach (Character item in _inRange)
		{
			if (!(item == null) && !item.IsDead() && !item.IsPlayer() && !item.IsTamed())
			{
				HitData hitData = new HitData();
				hitData.m_point = item.transform.position;
				hitData.m_dir = (item.transform.position - transform.position).normalized;
				hitData.m_damage.m_fire = _tickDamage;
				hitData.m_hitType = HitData.HitType.Burning;
				hitData.SetAttacker(_owner);
				HitSource.DealBonusDamage(item, hitData);
			}
		}
	}
}
