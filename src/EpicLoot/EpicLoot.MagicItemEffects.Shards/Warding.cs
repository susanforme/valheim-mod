using System;
using Jotunn.Managers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class Warding
{
	private static GameObject sfx;

	private static GameObject vfx;

	public static void UseMoreStaminaOnBlock(HitData hit)
	{
		Player localPlayer = Player.m_localPlayer;
		float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.Warding, 0.01f);
		if (totalActiveMagicEffectValue == 0f)
		{
			return;
		}
		float val = localPlayer.GetMaxStamina() * totalActiveMagicEffectValue;
		float num = Math.Min(hit.GetTotalPhysicalDamage(), val);
		if (localPlayer.GetStamina() < num)
		{
			return;
		}
		localPlayer.UseStamina(num);
		if (num > 5f)
		{
			if (sfx == null)
			{
				sfx = PrefabManager.Instance.GetPrefab("sfx_wood_blocked_overlay");
			}
			if (vfx == null)
			{
				vfx = PrefabManager.Instance.GetPrefab("vfx_MeadHasty");
			}
			if (sfx != null)
			{
				UnityEngine.Object.Instantiate(sfx, ((Humanoid)localPlayer).m_visEquipment.m_leftHand.position, Quaternion.identity);
			}
			if (vfx != null)
			{
				UnityEngine.Object.Instantiate(vfx, ((Humanoid)localPlayer).m_visEquipment.m_leftHand.position, Quaternion.identity);
			}
		}
		float num2 = Math.Min(hit.m_damage.m_pierce, num);
		hit.m_damage.m_pierce -= num2;
		num -= num2;
		num2 = Math.Min(hit.m_damage.m_blunt, num);
		hit.m_damage.m_blunt -= num2;
		num -= num2;
		num2 = Math.Min(hit.m_damage.m_slash, num);
		hit.m_damage.m_slash -= num2;
		num -= num2;
	}
}
