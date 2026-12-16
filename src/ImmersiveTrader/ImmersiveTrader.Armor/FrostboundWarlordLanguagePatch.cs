using HarmonyLib;

namespace ImmersiveTrader.Armor;

[HarmonyPatch(typeof(Localization), "SetupLanguage")]
internal static class FrostboundWarlordLanguagePatch
{
	private static void Postfix(Localization __instance, string language)
	{
		FrostboundWarlord.AddWords(__instance, language);
	}
}
