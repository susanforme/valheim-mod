using HarmonyLib;

namespace ImmersiveTrader.Armor;

[HarmonyPatch(typeof(Localization), "SetupLanguage")]
internal static class VoidforgedWarlordLanguagePatch
{
	private static void Postfix(Localization __instance, string language)
	{
		VoidforgedWarlord.AddWords(__instance, language);
	}
}
