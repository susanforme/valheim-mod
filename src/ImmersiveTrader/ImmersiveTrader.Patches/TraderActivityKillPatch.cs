using HarmonyLib;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(Character), "OnDeath")]
internal static class TraderActivityKillPatch
{
	[HarmonyPrefix]
	private static void Prefix(Character __instance)
	{
		if (!(__instance == null) && !__instance.IsPlayer() && !__instance.IsTamed())
		{
			string prefabName = Utils.GetPrefabName(__instance.gameObject);
			if (!__instance.IsBoss() || !PersonalBossProgression.TryGetBossKey(prefabName, out string _))
			{
				MultiplayerNetwork.ReportCreatureDeath(prefabName, __instance.transform.position, boss: false);
			}
		}
	}
}
