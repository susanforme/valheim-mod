using EpicLoot.Compendium;
using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(TextsDialog), "Setup")]
internal static class TextsDialog_Setup_Patch
{
	private static void Prefix(TextsDialog __instance)
	{
		__instance.GetComponent<MagicPages>()?.Reset();
	}
}
