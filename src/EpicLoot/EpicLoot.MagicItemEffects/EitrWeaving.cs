using System;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch]
public static class EitrWeaving
{
	[HarmonyPatch(typeof(Humanoid), "BlockAttack")]
	private static class PatchParry_EitrWeave
	{
		private static void Postfix(Humanoid __instance, Character attacker, bool __result)
		{
			if (!__result || __instance != Player.m_localPlayer)
			{
				return;
			}
			float totalActiveMagicEffectValue = Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.EitrWeave);
			if (totalActiveMagicEffectValue > 0f)
			{
				ItemDrop.ItemData currentBlocker = __instance.GetCurrentBlocker();
				if (currentBlocker != null && currentBlocker.m_shared.m_timedBlockBonus > 1f && __instance.m_blockTimer != -1f && __instance.m_blockTimer < 0.25f)
				{
					Player.m_localPlayer.AddEitr(Player.m_localPlayer.GetMaxEitr() * GetPercent(totalActiveMagicEffectValue) * 0.01f);
				}
			}
		}
	}

	public const float DefaultMaxEitrPercentPerValue = 0.2f;

	private const string MaxEitrPercentPerValueKey = "MaxEitrPercentPerValue";

	private static float GetPercent(float value)
	{
		return value * EffectConfig.Get(MagicEffectType.EitrWeave, "MaxEitrPercentPerValue", 0.2f);
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.EitrWeave, (float value) => new object[1] { (float)Math.Round(GetPercent(value), 1) });
	}
}
