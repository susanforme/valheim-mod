using System.Collections.Generic;
using HarmonyLib;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(Character), "OnDeath")]
internal static class PersonalBossProgression
{
	private static readonly Dictionary<string, string> BossKeys = new Dictionary<string, string>
	{
		["Eikthyr"] = "defeated_eikthyr",
		["gd_king"] = "defeated_gdking",
		["Bonemass"] = "defeated_bonemass",
		["Dragon"] = "defeated_dragon",
		["GoblinKing"] = "defeated_goblinking",
		["SeekerQueen"] = "defeated_queen",
		["Fader"] = "defeated_fader"
	};

	internal static IEnumerable<string> AllVanillaKeys => BossKeys.Values;

	internal static bool TryGetBossKey(string prefab, out string vanillaKey)
	{
		return BossKeys.TryGetValue(prefab, out vanillaKey);
	}

	private static void Prefix(Character __instance)
	{
		if (!(__instance == null) && __instance.IsBoss())
		{
			string prefabName = Utils.GetPrefabName(__instance.gameObject);
			if (BossKeys.ContainsKey(prefabName))
			{
				MultiplayerNetwork.ReportCreatureDeath(prefabName, __instance.transform.position, boss: true);
			}
		}
	}
}
