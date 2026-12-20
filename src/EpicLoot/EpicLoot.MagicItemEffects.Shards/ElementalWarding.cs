using System;
using Jotunn.Managers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class ElementalWarding
{
	private static GameObject fx;

	public static void UseEitrOnBlock(HitData hit)
	{
		Player localPlayer = Player.m_localPlayer;
		float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.ElementalWarding, 0.01f);
		if (totalActiveMagicEffectValue == 0f)
		{
			return;
		}
		float val = localPlayer.GetMaxEitr() * totalActiveMagicEffectValue;
		float num = Math.Min(hit.GetTotalElementalDamage(), val);
		if (localPlayer.GetEitr() < num)
		{
			return;
		}
		localPlayer.UseEitr(num);
		if (num > 5f)
		{
			if (fx == null)
			{
				fx = PrefabManager.Instance.GetPrefab("fx_StaffShield_Hit");
			}
			if (fx != null)
			{
				UnityEngine.Object.Instantiate(fx, ((Humanoid)localPlayer).m_visEquipment.m_leftHand.position, Quaternion.identity);
			}
		}
		float num2 = Math.Min(hit.m_damage.m_fire, num);
		hit.m_damage.m_fire -= num2;
		num -= num2;
		num2 = Math.Min(hit.m_damage.m_frost, num);
		hit.m_damage.m_frost -= num2;
		num -= num2;
		num2 = Math.Min(hit.m_damage.m_lightning, num);
		hit.m_damage.m_lightning -= num2;
		num -= num2;
	}
}
