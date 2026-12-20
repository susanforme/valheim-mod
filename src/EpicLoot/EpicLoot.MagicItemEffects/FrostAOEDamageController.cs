using System.Collections;
using System.Collections.Generic;
using EpicLoot.General;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public class FrostAOEDamageController : MonoBehaviour
{
	private Player _player;

	private float _frostDamage;

	public HashSet<Character> Colliders { get; } = new HashSet<Character>();

	[UsedImplicitly]
	private void OnTriggerEnter(Collider other)
	{
		Character component = other.GetComponent<Character>();
		if (component != null && !Colliders.Contains(component))
		{
			Colliders.Add(component);
		}
	}

	[UsedImplicitly]
	private void OnTriggerExit(Collider other)
	{
		Character component = other.GetComponent<Character>();
		if (component != null)
		{
			Colliders.Remove(component);
		}
	}

	public void SetDamage(HitData.DamageTypes damage, Player player)
	{
		_player = player;
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.FrostDamageAOE, 0.01f);
		_frostDamage = damage.EpicLootGetTotalDamage() * totalActiveMagicEffectValue;
	}

	public void Start()
	{
		StartCoroutine(DamageCoroutine());
	}

	private IEnumerator DamageCoroutine()
	{
		yield return new WaitForSeconds(0.3f);
		if (_player == null)
		{
			ZNetScene.instance.Destroy(gameObject);
			yield break;
		}
		foreach (Character collider in Colliders)
		{
			if (!(collider == null) && !(collider == _player) && (_player.IsPVPEnabled() || BaseAI.IsEnemy(_player, collider)))
			{
				HitData hitData = new HitData();
				hitData.m_point = collider.transform.position;
				hitData.m_dir = (collider.transform.position - _player.transform.position).normalized;
				hitData.m_damage.m_frost = _frostDamage;
				hitData.SetAttacker(_player);
				HitSource.DealBonusDamage(collider, hitData);
			}
		}
		ZNetScene.instance.Destroy(gameObject);
	}
}
