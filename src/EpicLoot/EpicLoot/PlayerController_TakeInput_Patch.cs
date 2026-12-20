using EpicLoot.Compendium;
using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot;

[HarmonyPatch(typeof(PlayerController), "TakeInput")]
internal static class PlayerController_TakeInput_Patch
{
	[UsedImplicitly]
	private static void Postfix(ref bool __result)
	{
		__result &= !MagicPages.InSearchField();
	}
}
