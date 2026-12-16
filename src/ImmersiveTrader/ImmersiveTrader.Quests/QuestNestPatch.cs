using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Destructible), "Destroy")]
internal static class QuestNestPatch
{
	private static void Prefix(Destructible __instance, HitData hit)
	{
		if ((__instance ? Utils.GetPrefabName(__instance.gameObject) : "").Contains("GreydwarfNest") && hit != null && hit.GetAttacker() is Player)
		{
			QuestAreaNet.Report("nest", __instance.transform.position);
		}
	}
}
