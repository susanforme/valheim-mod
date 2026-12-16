using HarmonyLib;

namespace ImmersiveTrader.Armor;

[HarmonyPatch(typeof(Localization), "SetupLanguage")]
internal static class EmeraldWarlordLanguagePatch
{
	private static void Postfix(Localization __instance, string language)
	{
		EmeraldWarlord.AddWords(__instance, language);
	}
}
