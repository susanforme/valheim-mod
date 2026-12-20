using HarmonyLib;

namespace EpicLoot.Magic.MagicItemEffects;

[HarmonyPatch]
internal static class DartingThoughts
{
	[HarmonyPatch(typeof(SEMan), "ModifyEitrRegen")]
	public static class ModifyEitrRegen_SEMan_DartingThoughts_Patch
	{
		public static void Postfix(SEMan __instance, ref float eitrMultiplier)
		{
			if (__instance.m_character.IsPlayer() && Player.m_localPlayer != null && Player.m_localPlayer.HasActiveMagicEffect(MagicEffectType.DartingThoughts, out var effectValue, 0.01f))
			{
				eitrMultiplier += effectValue;
			}
		}
	}

	[HarmonyPatch(typeof(Player), "GetTotalFoodValue")]
	public static class ModifyMaxEitr
	{
		public static void Postfix(Player __instance, ref float eitr)
		{
			if (__instance.HasActiveMagicEffect(MagicEffectType.DartingThoughts, out var effectValue, 0.01f))
			{
				eitr *= 1f - effectValue * 0.5f;
				if (eitr < 0f)
				{
					eitr = 0f;
				}
			}
		}
	}

	private const float MaxEitrPenaltyRatio = 0.5f;

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.DartingThoughts, (float value) => new object[2]
		{
			value,
			value * 0.5f
		});
	}
}
