using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Skills), "GetRandomSkillRange")]
public static class Skills_GetRandomSkillRange_Patch
{
	public static bool Prefix(Skills __instance, out float min, out float max, Skills.SkillType skillType)
	{
		float num = Mathf.LerpUnclamped(0.4f, 1f, __instance.GetSkillFactor(skillType));
		min = Mathf.Max(0f, num - 0.15f);
		max = num + 0.15f;
		return false;
	}
}
