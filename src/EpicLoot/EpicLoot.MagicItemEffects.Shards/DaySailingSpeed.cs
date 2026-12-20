using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class DaySailingSpeed
{
	[HarmonyPatch(typeof(Ship), "GetSailForce")]
	private static class Ship_GetSailForce_Patch
	{
		[UsedImplicitly]
		private static void Postfix(Ship __instance, ref Vector3 __result)
		{
			Player localPlayer = Player.m_localPlayer;
			if (!(localPlayer == null) && EnvMan.IsDay() && __instance.m_players.Contains(localPlayer))
			{
				float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.DaySailingSpeed, 0.01f);
				if (totalActiveMagicEffectValue > 0f)
				{
					__result *= 1f + totalActiveMagicEffectValue;
				}
			}
		}
	}
}
