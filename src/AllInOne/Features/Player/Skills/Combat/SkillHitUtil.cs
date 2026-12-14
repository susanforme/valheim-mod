using UnityEngine;

namespace AllInOne.SkillFeatures;

internal static class SkillHitUtil
{
	internal static float GetPlayerSkillLevel(HitData hit, Skills.SkillType expectedSkill)
	{
		if (hit == null)
		{
			return 0f;
		}
		float skillLevel = hit.m_skillLevel;
		if (hit.m_skill == expectedSkill && !float.IsNaN(skillLevel) && !float.IsInfinity(skillLevel) && !Mathf.Approximately(skillLevel, 0f))
		{
			return Mathf.Clamp(skillLevel, -100f, 100f);
		}
		Character attacker = hit.GetAttacker();
		Player player = attacker as Player;
		if (player == null)
		{
			return 0f;
		}
		return SkillRuntime.GetLevel(player, expectedSkill);
	}
}
