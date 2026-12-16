using HarmonyLib;

namespace HypnoCode.Dummy;

[HarmonyPatch(typeof(Skills), "RaiseSkill")]
internal static class SkillPatch
{
	private static void Prefix(Skills __instance, ref float factor)
	{
		if (Training.Active && !Training.Paused && Player.m_localPlayer != null && (object)__instance == Player.m_localPlayer.GetSkills())
		{
			factor *= DummySettings.SkillBonus.Value;
			Training.Gains++;
		}
	}
}
