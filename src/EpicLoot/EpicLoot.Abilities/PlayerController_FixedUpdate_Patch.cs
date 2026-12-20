using HarmonyLib;

namespace EpicLoot.Abilities;

[HarmonyPatch(typeof(PlayerController), "FixedUpdate")]
public static class PlayerController_FixedUpdate_Patch
{
	public static void Prefix(PlayerController __instance)
	{
		if (AbilityController._local != null && AbilityController._local._player == __instance.m_character)
		{
			AbilityController._local.ConsumeHeldGamepadButtons();
		}
	}
}
