using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Hud), "UpdateCrosshair")]
internal static class HideHoverWhileQuestWindow
{
	private static void Postfix(Hud __instance)
	{
		if (QuestWindow.IsOpen && (bool)__instance.m_hoverName)
		{
			__instance.m_hoverName.text = "";
		}
	}
}
