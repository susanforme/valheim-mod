using HarmonyLib;

namespace HypnoCode.Sea;

internal static class SeaPiecePatches
{
	[HarmonyPatch(typeof(WearNTear), "UpdateSupport")]
	internal static class NoCollapse
	{
		private static bool Prefix(WearNTear __instance)
		{
			return !SeaPieces.IsTagged(__instance.GetComponent<ZNetView>());
		}
	}
}
