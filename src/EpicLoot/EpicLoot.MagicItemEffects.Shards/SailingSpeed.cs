using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class SailingSpeed
{
	[HarmonyPatch(typeof(Ship), "GetSailForce")]
	private static class Ship_GetSailForce_Patch
	{
		private static void Postfix(Ship __instance, ref Vector3 __result)
		{
			Player localPlayer = Player.m_localPlayer;
			if (!(localPlayer == null) && __instance.m_players.Contains(localPlayer))
			{
				float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.SailingSpeed, 0.01f);
				if (totalActiveMagicEffectValue > 0f)
				{
					__result *= 1f + totalActiveMagicEffectValue;
				}
			}
		}
	}
}
