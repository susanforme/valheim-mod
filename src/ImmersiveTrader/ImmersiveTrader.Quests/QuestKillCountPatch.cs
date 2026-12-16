using System.Collections.Generic;
using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Character), "OnDeath")]
internal static class QuestKillCountPatch
{
	private static HashSet<string> wanted;

	private static bool Wanted(string prefab)
	{
		if (wanted == null)
		{
			wanted = new HashSet<string>();
			foreach (QuestDef item in QuestCatalog.All)
			{
				foreach (ObjectiveDef objective in item.Objectives)
				{
					if (objective.Kind == ObjectiveKind.KillCount && !string.IsNullOrEmpty(objective.Creature))
					{
						wanted.Add(objective.Creature);
					}
					foreach (string anyKill in objective.AnyKills)
					{
						wanted.Add(anyKill);
					}
				}
			}
		}
		return wanted.Contains(prefab);
	}

	private static void Postfix(Character __instance, HitData ___m_lastHit)
	{
		if ((bool)__instance && !__instance.IsPlayer() && !__instance.IsTamed())
		{
			string prefabName = Utils.GetPrefabName(__instance.gameObject);
			if (Wanted(prefabName))
			{
				QuestAreaNet.Report("kill:" + prefabName, __instance.transform.position);
			}
			if (QuestTally.WantsKill(prefabName))
			{
				QuestAreaNet.Report("tally:" + prefabName + "|" + QuestTally.SkillOf(___m_lastHit), __instance.transform.position);
			}
		}
	}
}
