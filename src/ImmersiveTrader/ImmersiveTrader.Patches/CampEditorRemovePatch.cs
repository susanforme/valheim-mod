using HarmonyLib;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(Player), "RemovePiece")]
internal static class CampEditorRemovePatch
{
	private static bool Prefix(Player __instance, ref bool __result)
	{
		if (__instance != Player.m_localPlayer || !CampEditor.RemoveAimed())
		{
			return true;
		}
		__result = true;
		return false;
	}
}
