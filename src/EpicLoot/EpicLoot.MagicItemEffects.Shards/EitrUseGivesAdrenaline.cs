using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects.Shards;

public static class EitrUseGivesAdrenaline
{
	[HarmonyPatch(typeof(Player), "UseEitr")]
	private static class UseEitr_Patch
	{
		[UsedImplicitly]
		private static void Postfix(Player __instance, float v)
		{
			if (!(v <= 0f) && !(__instance != Player.m_localPlayer))
			{
				float totalActiveMagicEffectValue = __instance.GetTotalActiveMagicEffectValue(MagicEffectType.EitrUseGivesAdrenaline, 0.01f);
				if (totalActiveMagicEffectValue > 0f)
				{
					__instance.AddAdrenaline(v * totalActiveMagicEffectValue);
				}
			}
		}
	}
}
