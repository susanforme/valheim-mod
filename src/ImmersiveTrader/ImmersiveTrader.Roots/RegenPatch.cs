using HarmonyLib;

namespace ImmersiveTrader.Roots;

[HarmonyPatch(typeof(SEMan), "ModifyStaminaRegen")]
internal static class RegenPatch
{
	private static void Postfix(Character ___m_character, ref float __0)
	{
		__0 *= FoodRules.Multiplier(RootsModule.Percent(___m_character, "stamina regeneration"), increase: true);
	}
}
