using HarmonyLib;

namespace HypnoCode.Dungeons;

[HarmonyPatch(typeof(MonsterAI), "UpdateAI")]
internal static class SkillsAiPatch
{
	private static bool Prefix(MonsterAI __instance, ref bool __result)
	{
		foreach (CreatureSkills item in CreatureSkills.Active)
		{
			if (!(item == null) && item.Scripted && !(item.gameObject != __instance.gameObject))
			{
				__result = true;
				return false;
			}
		}
		return true;
	}
}
