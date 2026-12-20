using System.Collections.Generic;
using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects.Shards;

public static class BurningSpeed
{
	[HarmonyPatch(typeof(SEMan), "ApplyStatusEffectSpeedMods")]
	private static class ApplyStatusEffectSpeedMods_Patch
	{
		[UsedImplicitly]
		private static void Postfix(SEMan __instance, ref float speed)
		{
			if (!(__instance.m_character != Player.m_localPlayer) && IsBurning(__instance))
			{
				float totalActiveMagicEffectValue = Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.BurningSpeed, 0.01f);
				if (totalActiveMagicEffectValue != 0f)
				{
					speed *= 1f + totalActiveMagicEffectValue;
				}
			}
		}
	}

	private static bool IsBurning(SEMan seman)
	{
		List<StatusEffect> statusEffects = seman.GetStatusEffects();
		for (int i = 0; i < statusEffects.Count; i++)
		{
			if (statusEffects[i] is SE_Burning)
			{
				return true;
			}
		}
		return false;
	}
}
