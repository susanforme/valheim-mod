using HarmonyLib;
using ImmersiveTrader.Components;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(EnemyHud), "TestShow")]
internal static class TraderCreatureHudPatch
{
	private static void Postfix(Character c, ref bool __result)
	{
		if (__result && !(c == null) && (c.GetComponent<TraderNpc>() != null || c.GetComponentInParent<TraderNpc>() != null || c.GetComponentInChildren<TraderNpc>(includeInactive: true) != null))
		{
			__result = false;
		}
	}
}
