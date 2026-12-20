using EpicLoot.Compendium;
using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot;

[HarmonyPatch(typeof(Chat), "HasFocus")]
internal static class Chat_HasFocus_Patch
{
	[UsedImplicitly]
	private static void Postfix(ref bool __result)
	{
		__result |= MagicPages.InSearchField();
	}
}
