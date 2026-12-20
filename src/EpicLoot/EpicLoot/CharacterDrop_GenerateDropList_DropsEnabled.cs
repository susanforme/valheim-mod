using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(CharacterDrop), "GenerateDropList")]
public static class CharacterDrop_GenerateDropList_DropsEnabled
{
	[HarmonyPriority(800)]
	[HarmonyBefore(new string[] { "org.bepinex.plugins.creaturelevelcontrol" })]
	public static void Postfix(CharacterDrop __instance)
	{
		EpicLootDropsHelper.InstantDropsEnabled = __instance.m_dropsEnabled;
	}
}
