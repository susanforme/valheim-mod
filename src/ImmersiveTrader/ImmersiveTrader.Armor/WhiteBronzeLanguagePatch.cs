using HarmonyLib;

namespace ImmersiveTrader.Armor;

[HarmonyPatch(typeof(Localization), "SetupLanguage")]
internal static class WhiteBronzeLanguagePatch
{
	private static void Postfix(Localization __instance, string language)
	{
		WhiteBronze.AddWords(__instance, language);
	}
}
