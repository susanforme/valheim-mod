using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects.Shards;

public static class GainAdrenalineWhenSacrificingHealth
{
	[HarmonyPatch(typeof(Character), "UseHealth")]
	private static class UseHealth_Patch
	{
		[UsedImplicitly]
		private static void Postfix(Character __instance, float hp)
		{
			if (!(hp <= 0f) && !(__instance != Player.m_localPlayer))
			{
				float totalActiveMagicEffectValue = Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.GainAdrenalineWhenSacrificingHealth, 0.01f);
				if (totalActiveMagicEffectValue > 0f)
				{
					Player.m_localPlayer.AddAdrenaline(hp * totalActiveMagicEffectValue);
				}
			}
		}
	}
}
