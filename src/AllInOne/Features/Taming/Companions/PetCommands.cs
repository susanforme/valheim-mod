// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;

namespace AllInOne;

[HarmonyPatch(typeof(Tameable), "Interact")]
internal static class Patch_Tameable_Interact_Command
{
	[HarmonyPrefix, HarmonyPriority(Priority.Low)]
	private static void AllInOne_EnableCommand(Tameable __instance, Humanoid user, bool hold, bool alt, out bool __state, bool __runOriginal)
	{
		__state = false;
		if (!__runOriginal) return;
		if (Settings.Ready && AllInOnePlugin.CommandAllTamed != null && AllInOnePlugin.CommandAllTamed.Value && !(hold || alt) && !__instance.m_commandable && !(user == null) && !(user != Player.m_localPlayer) && !(__instance.m_unsummonDistance > 0f) && !(__instance.m_unsummonOnOwnerLogoutSeconds > 0f) && !(__instance.GetComponent<MonsterAI>() == null) && __instance.IsTamed())
		{
			__instance.m_commandable = true;
			__state = true;
		}
	}

	[HarmonyFinalizer]
	private static void AllInOne_RestoreCommand(Tameable __instance, bool __state)
	{
		if (__state)
		{
			__instance.m_commandable = false;
		}
	}
}
