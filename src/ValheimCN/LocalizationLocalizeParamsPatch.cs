using System;
using HarmonyLib;

namespace ValheimCN;

[HarmonyPatch(typeof(Localization), "Localize", new Type[]
{
	typeof(string),
	typeof(string[])
})]
internal static class LocalizationLocalizeParamsPatch
{
	private static void Prefix(Localization __instance, Localization ___m_instance, string text, ref string[] words)
	{
		if (words == null || words.Length == 0 || CllcLocalization.IsEnglishAliasTable(__instance, ___m_instance))
		{
			return;
		}
		try
		{
			for (int i = 0; i < words.Length; i++)
			{
				string text2 = words[i];
				if (string.IsNullOrEmpty(text2) || text2.StartsWith("$") || LocalizeCapture.ContainsCJK(text2))
				{
					continue;
				}
				string text3 = LocEngine.TranslateLocalizeOutput(text2, text2);
				if (text3 != text2)
				{
					words[i] = text3;
					continue;
				}
				string text4 = LocEngine.TranslateJoinedIdentList(text2);
				if (text4 != null)
				{
					words[i] = text4;
				}
				else
				{
					LocalizeCapture.Guarded(text2);
				}
			}
		}
		catch
		{
		}
	}
}
