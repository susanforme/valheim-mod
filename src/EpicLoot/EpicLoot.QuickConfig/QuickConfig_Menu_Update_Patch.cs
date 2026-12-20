using HarmonyLib;

namespace EpicLoot.QuickConfig;

[HarmonyPatch(typeof(Menu), "Update")]
internal static class QuickConfig_Menu_Update_Patch
{
	private static bool Prefix()
	{
		return !QuickConfigureTool.TakeEscape();
	}
}
