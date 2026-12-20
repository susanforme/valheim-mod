using System;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch]
public class OffSetAttack
{
	private const int EFFECT_DURATION = 500;

	private static bool _activeOffSet;

	private static bool _activeOffSetSFXPlayed;

	private static long _offSetTriggerTime;

	[HarmonyPatch(typeof(Attack), "OnAttackTrigger")]
	[HarmonyPrefix]
	public static void Prefix(Attack __instance)
	{
		if (!(__instance.m_character != Player.m_localPlayer) && __instance.m_currentAttackCainLevel == 2)
		{
			_offSetTriggerTime = DateTime.Now.Ticks;
			_activeOffSet = true;
			_activeOffSetSFXPlayed = false;
		}
	}

	public static void ReduceIncomingHit(Character __instance, HitData hit)
	{
		if (!_activeOffSet || __instance != Player.m_localPlayer || !hit.HaveAttacker() || !Player.m_localPlayer.HasActiveMagicEffect(MagicEffectType.OffSetAttack, out var effectValue, 0.01f))
		{
			return;
		}
		effectValue = Mathf.Clamp01(effectValue);
		if (DateTime.Now.Ticks <= _offSetTriggerTime + 5000000)
		{
			hit.m_damage.Modify(1f - effectValue);
			hit.m_pushForce = 0f;
			hit.m_staggerMultiplier = 0f;
			if (!_activeOffSetSFXPlayed)
			{
				LocalFx.Spawn(EpicAssets.OffSetSFX, Player.m_localPlayer.transform.position, Quaternion.identity, 1f, null, 4f);
				_activeOffSetSFXPlayed = true;
			}
		}
		else
		{
			_activeOffSet = false;
		}
	}
}
