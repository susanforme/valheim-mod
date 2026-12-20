using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch]
public static class Attack_Patch
{
	public static Attack ActiveAttack;

	[HarmonyPatch(typeof(Attack), "DoMeleeAttack")]
	[HarmonyPrefix]
	[HarmonyPriority(0)]
	public static void Attack_DoMeleeAttack_Prefix(Attack __instance, out Attack __state)
	{
		__state = ActiveAttack;
		if (__instance.m_character != null && __instance.m_character == Player.m_localPlayer)
		{
			ActiveAttack = __instance;
		}
	}

	[HarmonyPatch(typeof(Attack), "DoMeleeAttack")]
	[HarmonyFinalizer]
	public static void Attack_DoMeleeAttack_Finalizer(Attack __state)
	{
		ActiveAttack = __state;
	}
}
