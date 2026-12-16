using System;
using System.Collections.Generic;
using HarmonyLib;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(TextsDialog), "UpdateTextsList")]
internal static class CompendiumPatch
{
	private static void Postfix(List<TextsDialog.TextInfo> ___m_texts)
	{
		try
		{
			foreach (KeyValuePair<string, string> item in Compendium.Entries())
			{
				___m_texts.Add(new TextsDialog.TextInfo(item.Key, item.Value));
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Compendium: the wiki could not be added: " + ex.Message);
		}
	}
}
