using System;
using EpicLoot.Compendium;
using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(TextsDialog), "Awake")]
internal static class TextsDialog_Awake_Patch
{
	private static void Postfix(TextsDialog __instance)
	{
		if (!EpicLoot.HasAuga || __instance.name.IndexOf("Lore", StringComparison.OrdinalIgnoreCase) < 0)
		{
			__instance.gameObject.AddComponent<MagicPages>();
		}
	}
}
