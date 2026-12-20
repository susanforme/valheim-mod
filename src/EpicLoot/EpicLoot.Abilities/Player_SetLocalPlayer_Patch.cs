using HarmonyLib;

namespace EpicLoot.Abilities;

[HarmonyPatch(typeof(Player), "SetLocalPlayer")]
public static class Player_SetLocalPlayer_Patch
{
	public static void Postfix(Player __instance)
	{
		__instance.gameObject.AddComponent<AbilityController>();
	}
}
