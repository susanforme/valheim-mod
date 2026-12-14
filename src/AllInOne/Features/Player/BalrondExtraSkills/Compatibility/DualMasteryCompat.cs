using System;

namespace BalrondExtraSkills.Compatibility;

internal static class DualMasteryCompat
{
	internal const string PluginGuid = "balrond.astafaraios.BalrondDualMastery";

	internal const int SkillId = 874298;

	internal const string DisplayName = "Dual Mastery";

	internal static readonly Skills.SkillType SkillType = (Skills.SkillType)874298;

	internal static bool IsActive => ModPresenceCompat.IsDualMasteryActive;

	internal static void EnsureSkillVisible(Skills skills)
	{
		if (!IsActive || skills == null)
		{
			return;
		}
		try
		{
			skills.GetSkill(SkillType);
		}
		catch (Exception ex)
		{
			if (BesRuntime.Settings != null && BesRuntime.Settings.LogCompatibility.Value && BesRuntime.Log != null)
			{
				BesRuntime.Log.LogWarning("[BES/DualMastery] Could not seed Dual Mastery skill for provider discovery: " + ex.GetBaseException().Message);
			}
		}
	}
}
