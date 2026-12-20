using EpicLoot.General;
using Jotunn.Managers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class EitrShield
{
	private static GameObject effect;

	public static void ModifyIncoming(Character __instance, HitData hit)
	{
		if (hit == null || __instance != Player.m_localPlayer)
		{
			return;
		}
		float totalActiveMagicEffectValue = Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.EitrShield, 0.01f);
		if (totalActiveMagicEffectValue <= 0f)
		{
			return;
		}
		float eitr = Player.m_localPlayer.GetEitr();
		if (eitr <= 0f)
		{
			return;
		}
		float num = hit.m_damage.EpicLootGetTotalDamageAgainstPlayer();
		if (num <= 0f)
		{
			return;
		}
		float num2 = Mathf.Min(num * totalActiveMagicEffectValue, eitr);
		if (!(num2 <= 0f))
		{
			Player.m_localPlayer.UseEitr(num2);
			hit.m_damage.Modify(1f - num2 / num);
			if (effect == null)
			{
				effect = PrefabManager.Instance.GetPrefab("fx_GoblinShieldHit");
			}
			if (effect != null)
			{
				Object.Instantiate(effect, __instance.transform.position, Quaternion.identity);
			}
		}
	}
}
