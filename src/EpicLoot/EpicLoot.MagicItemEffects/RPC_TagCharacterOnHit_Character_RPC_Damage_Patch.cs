namespace EpicLoot.MagicItemEffects;

public static class RPC_TagCharacterOnHit_Character_RPC_Damage_Patch
{
	public static void TagStaggerDuration(Character __instance, HitData hit, Character attacker)
	{
		if (!(__instance == null) && !(__instance.m_nview == null) && __instance.m_nview.IsValid() && !__instance.IsStaggering() && hit.m_skill != Skills.SkillType.Bows && hit.m_skill != Skills.SkillType.None)
		{
			float num = 1f;
			if (attacker is Player player && player == Player.m_localPlayer)
			{
				num += player.GetTotalActiveMagicEffectValue(MagicEffectType.ModifyStaggerDuration, 0.01f);
			}
			ModifyStaggerDuration.TagTarget(__instance, num);
		}
	}
}
