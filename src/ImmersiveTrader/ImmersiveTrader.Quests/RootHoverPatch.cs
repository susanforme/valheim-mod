using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(ResourceRoot), "GetHoverText")]
internal static class RootHoverPatch
{
	private static void Postfix(ResourceRoot __instance, ref string __result)
	{
		RootSpot rootSpot = (__instance ? __instance.GetComponent<RootSpot>() : null);
		if ((bool)rootSpot)
		{
			__result = __result + "\n" + rootSpot.Prompt();
		}
	}
}
