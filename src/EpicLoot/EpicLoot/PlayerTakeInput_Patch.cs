using EpicLoot.Compendium;
using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot;

[HarmonyPatch(typeof(Player), "TakeInput")]
internal static class PlayerTakeInput_Patch
{
	[UsedImplicitly]
	private static void Postfix(ref bool __result)
	{
		__result &= !MagicPages.InSearchField();
	}
}
