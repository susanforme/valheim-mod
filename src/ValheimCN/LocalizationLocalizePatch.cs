using System;
using HarmonyLib;

namespace ValheimCN;

[HarmonyPatch(typeof(Localization), "Localize", new Type[] { typeof(string) })]
internal static class LocalizationLocalizePatch
{
	private static void Prefix(ref string text)
	{
		try
		{
			if (!string.IsNullOrEmpty(text))
			{
				// Crafting localizes both the item name and the full tooltip here. Resolve shipyard data before UI attribution.
				text = PrefabDisplayText.TryTranslateShipyardRecipe(text)
					?? (text[0] == '$' && LocEngine.ShouldTranslate() ? PrefabDisplayText.TryTranslate(text) : null) ?? text;
			}
			text = ItemTooltipPatch.TranslateDescription(text);
			text = LocEngine.ReplaceDeclaredTokens(ImmersiveTraderGameplayText.TranslateHoverName(text));
		}
		catch
		{
		}
	}

	private static void Postfix(string text, ref string __result)
	{
		text = LocEngine.UnmaskDollarSlots(text);
		__result = LocEngine.UnmaskDollarSlots(__result);
		try
		{
			OfficialKeyBridge.RecordLocalize(text);
		}
		catch
		{
		}
		bool flag = false;
		try
		{
			string text2 = LocEngine.TranslateLocalizeOutput(text, __result);
			if (text2 != __result)
			{
				__result = text2;
				flag = true;
			}
		}
		catch
		{
		}
		if (flag)
		{
			return;
		}
		try
		{
			if (!text.StartsWith("$") && !LocalizeCapture.ContainsCJK(__result))
			{
				LocalizeCapture.Guarded(__result);
			}
		}
		catch
		{
		}
	}
}
