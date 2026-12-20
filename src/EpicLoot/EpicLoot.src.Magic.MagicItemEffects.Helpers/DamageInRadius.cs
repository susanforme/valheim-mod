using System.Collections.Generic;
using UnityEngine;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

public static class DamageInRadius
{
	public static void DamageEnemiesInRadius(Player attacker, Vector3 center, float radius, HitData.DamageTypes damage)
	{
		float num = radius * radius;
		foreach (Character item in new List<Character>(Character.GetAllCharacters()))
		{
			if (!(item == null) && !item.IsPlayer() && !item.IsTamed() && !item.IsDead())
			{
				Vector3 centerPoint = item.GetCenterPoint();
				if (!((centerPoint - center).sqrMagnitude > num))
				{
					HitData hitData = new HitData
					{
						m_point = centerPoint,
						m_dir = (item.transform.position - center).normalized,
						m_damage = damage,
						m_ranged = true
					};
					hitData.SetAttacker(attacker);
					HitSource.DealBonusDamage(item, hitData);
				}
			}
		}
	}
}
