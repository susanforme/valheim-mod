using System;
using ValheimCommon;
using HarmonyLib;

namespace DreadRifts.Runtime;

internal static class RiftLocalization
{
	[HarmonyPatch(typeof(Localization), "Localize", new Type[] { typeof(string) })]
	private static class NativeWords
	{
		private static void Prefix(ref string __0)
		{
			// Jötunn builds this label from the stable Hammer category ID.
			if (__0 == "$jotunn_cat_dreadrifts") __0 = "⟦dr_title⟧";
			if (Catalog.Contains(__0))
			{
				__0 = Catalog.Resolve(__0, Language.Chinese);
			}
		}
	}

	private static readonly TokenCatalog Catalog = new(typeof(Plugin).Assembly, "dr_");
	private static bool? lastChinese;

	internal static bool Tick()
	{
		bool current = Language.Chinese;
		if (lastChinese == current) return false;
		lastChinese = current;
		return true;
	}

	internal static string Text(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		string text2 = Catalog.Resolve(text, Language.Chinese);
		if (Localization.instance == null)
		{
			return text2;
		}
		return Localization.instance.Localize(text2);
	}

	internal static void Message(Character character, MessageHud.MessageType type, string text)
	{
		if ((bool)character)
		{
			character.Message(type, Text(text));
		}
	}
}
