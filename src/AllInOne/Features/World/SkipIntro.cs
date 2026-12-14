// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;

namespace AllInOne;

[HarmonyPatch(typeof(Game), "Start")]
internal static class Patch_Game_Start_SkipIntro
{
	private static readonly AccessTools.FieldRef<Game, bool> _queued = AccessTools.FieldRefAccess<Game, bool>("m_queuedIntro");

	private static void Postfix(Game __instance)
	{
		if (AllInOnePlugin.SkipIntro != null && AllInOnePlugin.SkipIntro.Value)
		{
			_queued(__instance) = false;
		}
	}
}
