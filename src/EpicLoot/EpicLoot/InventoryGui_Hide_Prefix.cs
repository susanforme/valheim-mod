using EpicLoot.Compendium;
using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot;

[HarmonyPatch(typeof(InventoryGui), "Hide")]
internal static class InventoryGui_Hide_Prefix
{
	[UsedImplicitly]
	private static bool Prefix()
	{
		return !MagicPages.InSearchField();
	}
}
