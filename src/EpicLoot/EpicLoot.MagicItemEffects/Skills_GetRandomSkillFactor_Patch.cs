using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Skills), "GetRandomSkillFactor")]
public static class Skills_GetRandomSkillFactor_Patch
{
	public static bool Prefix(Skills __instance, ref float __result, Skills.SkillType skillType)
	{
		__instance.GetRandomSkillRange(out var min, out var max, skillType);
		__result = Mathf.Lerp(min, max, Random.value);
		return false;
	}
}
