using HarmonyLib;

namespace ImmersiveTrader.Armor;

[HarmonyPatch(typeof(Localization), "SetupLanguage")]
internal static class MoltenWarlordLanguagePatch
{
	private static void Postfix(Localization __instance, string language)
	{
		MoltenWarlord.AddWords(__instance, language);
	}
}
