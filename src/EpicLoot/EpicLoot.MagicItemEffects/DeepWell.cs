using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class DeepWell
{
	[HarmonyPatch(typeof(SEMan), "ModifyEitrRegen")]
	private static class SEMan_ModifyEitrRegen_Patch
	{
		[HarmonyPostfix]
		[HarmonyPriority(0)]
		private static void Postfix(SEMan __instance, ref float eitrMultiplier)
		{
			Player localPlayer = Player.m_localPlayer;
			if (!(localPlayer == null) && (object)__instance.m_character == localPlayer && localPlayer.HasActiveMagicEffect(MagicEffectType.DeepWell, out var _))
			{
				float a = EitrRegenReduction * 0.01f;
				eitrMultiplier -= Mathf.Min(a, Mathf.Max(eitrMultiplier, 0f));
			}
		}
	}

	public const float DefaultEitrRegenReduction = 30f;

	private const string EitrRegenReductionKey = "EitrRegenReduction";

	private static float EitrRegenReduction => EffectConfig.GetClamped(MagicEffectType.DeepWell, "EitrRegenReduction", 30f, 0f, 100f);

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.DeepWell, (float value) => new object[2] { value, EitrRegenReduction });
	}

	public static void Apply(Player player, ref float eitr)
	{
		if (!(player != Player.m_localPlayer) && !(eitr <= 0f))
		{
			float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.DeepWell, 0.01f);
			if (totalActiveMagicEffectValue > 0f)
			{
				eitr += eitr * totalActiveMagicEffectValue;
			}
		}
	}
}
