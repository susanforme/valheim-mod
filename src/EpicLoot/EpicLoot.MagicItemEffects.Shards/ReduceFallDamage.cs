using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class ReduceFallDamage
{
	[HarmonyPatch(typeof(SEMan), "ModifyFallDamage")]
	private static class ModifyFallDamage_Patch
	{
		[UsedImplicitly]
		private static void Postfix(SEMan __instance, ref float damage)
		{
			if (!(__instance.m_character != Player.m_localPlayer) && !(damage <= 0f))
			{
				float totalActiveMagicEffectValue = Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.ReduceFallDamage);
				if (totalActiveMagicEffectValue > 0f)
				{
					damage = Mathf.Max(0f, damage - totalActiveMagicEffectValue);
				}
			}
		}
	}
}
