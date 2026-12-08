using HarmonyLib;

namespace ValheimCN;

[HarmonyPatch(typeof(FejdStartup), "UpdateKeyboard")]
internal static class MainMenuInputBlockKeyboard
{
	private static bool Prefix()
	{
		return !CNPanel.IsOpen;
	}
}
