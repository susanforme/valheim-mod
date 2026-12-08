using HarmonyLib;

namespace ValheimCN;

[HarmonyPatch(typeof(FejdStartup), "UpdateGamepad")]
internal static class MainMenuInputBlockGamepad
{
	private static bool Prefix()
	{
		return !CNPanel.IsOpen;
	}
}
