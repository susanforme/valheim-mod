using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class ConsumeEitrFirstForBloodCosts
{
	[HarmonyPatch(typeof(Character), "UseHealth")]
	private static class UseHealth_Patch
	{
		[UsedImplicitly]
		private static void Prefix(Character __instance, ref float hp)
		{
			if (hp <= 0f || __instance != Player.m_localPlayer)
			{
				return;
			}
			Player localPlayer = Player.m_localPlayer;
			float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.ConsumeEitrFirstForBloodCosts, 0.01f);
			if (!(totalActiveMagicEffectValue <= 0f))
			{
				float num = Mathf.Min(hp * totalActiveMagicEffectValue, localPlayer.GetEitr());
				if (num > 0f)
				{
					localPlayer.UseEitr(num);
					hp -= num;
				}
			}
		}
	}
}
