using System;
using EpicLoot.Compendium;
using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(TextsDialog), "ShowText", new Type[] { typeof(TextsDialog.TextInfo) })]
internal static class TextsDialog_ShowText_Patch
{
	private static void Postfix(TextsDialog __instance, TextsDialog.TextInfo text)
	{
		if (__instance.TryGetComponent<MagicPages>(out var component))
		{
			component.Reset();
			if (text is MagicTextInfo text2)
			{
				component.OnSelectText(text2);
			}
		}
	}
}
