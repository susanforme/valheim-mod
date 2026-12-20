using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects.Shards;

public static class GainEitrWhenSacrificingHealth
{
	[HarmonyPatch(typeof(Character), "UseHealth")]
	private static class UseHealth_Patch
	{
		[UsedImplicitly]
		private static void Postfix(Character __instance, float hp)
		{
			Player localPlayer = Player.m_localPlayer;
			if (!(hp <= 0f) && !(__instance != localPlayer) && !(localPlayer.GetMaxEitr() <= 0f))
			{
				float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.GainEitrWhenSacrificingHealth, 0.01f);
				if (totalActiveMagicEffectValue > 0f)
				{
					localPlayer.AddEitr(hp * totalActiveMagicEffectValue);
				}
			}
		}
	}
}
