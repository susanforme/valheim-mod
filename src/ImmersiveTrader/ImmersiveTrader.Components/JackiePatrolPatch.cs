using HarmonyLib;

namespace ImmersiveTrader.Components;

[HarmonyPatch(typeof(MonsterAI), "UpdateAI")]
internal static class JackiePatrolPatch
{
	private static bool Prefix(MonsterAI __instance, float dt)
	{
		JackieCompanion component = __instance.GetComponent<JackieCompanion>();
		if (component == null)
		{
			return true;
		}
		component.Drive(__instance, dt);
		return false;
	}
}
