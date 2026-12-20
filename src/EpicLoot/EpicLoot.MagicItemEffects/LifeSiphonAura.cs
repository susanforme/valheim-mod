using System;
using System.Collections.Generic;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public class LifeSiphonAura : MonoBehaviour
{
	private const float CheckInterval = 0.5f;

	private const float FadeTime = 2f;

	private static readonly Dictionary<Character, LifeSiphonAura> Auras = new Dictionary<Character, LifeSiphonAura>();

	private Character _target;

	private long _until;

	private float _destroyAt = -1f;

	internal static bool TryGet(Character target, out LifeSiphonAura aura)
	{
		if (Auras.TryGetValue(target, out aura))
		{
			return aura != null;
		}
		return false;
	}

	public void Begin(Character target, long until)
	{
		_target = target;
		_until = until;
		Auras[target] = this;
		InvokeRepeating("Check", 0.5f, 0.5f);
	}

	private void OnDestroy()
	{
		if (_target != null && Auras.TryGetValue(_target, out var value) && value == this)
		{
			Auras.Remove(_target);
			return;
		}
		foreach (KeyValuePair<Character, LifeSiphonAura> item in new List<KeyValuePair<Character, LifeSiphonAura>>(Auras))
		{
			if (item.Key == null || item.Value == this)
			{
				Auras.Remove(item.Key);
			}
		}
	}

	public void Extend(long until)
	{
		_until = Math.Max(_until, until);
		if (_destroyAt >= 0f)
		{
			_destroyAt = -1f;
			ParticleSystem[] componentsInChildren = GetComponentsInChildren<ParticleSystem>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].Play();
			}
		}
	}

	private void Check()
	{
		if (_target == null || _target.IsDead())
		{
			UnityEngine.Object.Destroy(gameObject);
			return;
		}
		if (_destroyAt >= 0f)
		{
			if (Time.time >= _destroyAt)
			{
				UnityEngine.Object.Destroy(gameObject);
			}
			return;
		}
		ZDO zDO = ((_target.m_nview != null) ? _target.m_nview.GetZDO() : null);
		if (zDO != null)
		{
			_until = Math.Max(_until, zDO.GetLong(LifeSiphon.UntilHash, 0L));
		}
		if (_until <= LifeSiphon.NowTicks)
		{
			ParticleSystem[] componentsInChildren = GetComponentsInChildren<ParticleSystem>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].Stop(withChildren: false, ParticleSystemStopBehavior.StopEmitting);
			}
			_destroyAt = Time.time + 2f;
		}
	}
}
