using HarmonyLib;

namespace EpicLoot.Abilities;

[HarmonyPatch(typeof(Player), "Update")]
public static class Player_Update_Patch
{
	public static void Prefix(Player __instance)
	{
		if (AbilityController._local != null && AbilityController._local._player == __instance)
		{
			AbilityController._local.CheckGamepadInput();
		}
	}
}
