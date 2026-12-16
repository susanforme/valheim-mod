using HarmonyLib;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(SEMan), "ModifyAttackStaminaUsage")]
internal static class EnhancementAttackStaminaPatch
{
	private static void Postfix(SEMan __instance, float baseStaminaUse, ref float staminaUse)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.GetSEMan() != __instance)
		{
			return;
		}
		ItemDrop.ItemData currentWeapon = localPlayer.GetCurrentWeapon();
		if (currentWeapon != null)
		{
			Skills.SkillType skillType = currentWeapon.m_shared.m_skillType;
			if (EnhancementStatusRegistry.Has(localPlayer, "hunter") && skillType == Skills.SkillType.Bows)
			{
				staminaUse -= baseStaminaUse * 0.1f;
			}
			if (EnhancementStatusRegistry.Has(localPlayer, "endurance") && IsMelee(skillType))
			{
				staminaUse -= baseStaminaUse * 0.1f;
			}
		}
	}

	private static bool IsMelee(Skills.SkillType skill)
	{
		if (skill != Skills.SkillType.Axes && skill != Skills.SkillType.Clubs && skill != Skills.SkillType.Knives && skill != Skills.SkillType.Polearms && skill != Skills.SkillType.Swords && skill != Skills.SkillType.Unarmed)
		{
			return skill == Skills.SkillType.Spears;
		}
		return true;
	}
}
