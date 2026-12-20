using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class ModifySummonDamage
{
	[HarmonyPatch(typeof(Humanoid), "Start")]
	public static class SetupSummonDamagePatch
	{
		public static void Postfix(Humanoid __instance)
		{
			if (Player.m_localPlayer == null || ((Character)__instance).m_nview == null || !((Character)__instance).m_nview.IsValid() || !((Character)__instance).m_nview.IsOwner() || !IsMagicSummon(__instance))
			{
				return;
			}
			ZDO zDO = ((Character)__instance).m_nview.GetZDO();
			if (zDO.GetBool("el-mss") || zDO.GetFloat("el-msd") > 0f)
			{
				return;
			}
			zDO.Set("el-mss", value: true);
			if (Player.m_localPlayer.HasActiveMagicEffect(MagicEffectType.ModifySummonDamage, out var effectValue, 0.01f))
			{
				zDO.Set("el-msd", effectValue);
			}
			if (Player.m_localPlayer.HasActiveMagicEffect(MagicEffectType.ModifySummonHealth, out var effectValue2, 0.01f))
			{
				zDO.Set("el-msh", effectValue2);
				if (Mathf.Approximately(__instance.GetHealth(), __instance.GetMaxHealth()))
				{
					__instance.SetMaxHealth(__instance.GetMaxHealthBase() * (float)__instance.GetLevel());
				}
			}
		}
	}

	public const string ZdoKey = "el-msd";

	public const string HealthZdoKey = "el-msh";

	private const string StampedZdoKey = "el-mss";

	internal static bool IsMagicSummon(Character character)
	{
		if (character == null || character.IsPlayer() || !character.IsTamed())
		{
			return false;
		}
		Tameable component = character.GetComponent<Tameable>();
		if (component != null)
		{
			if (component.m_levelUpOwnerSkill != Skills.SkillType.BloodMagic)
			{
				return component.m_levelUpOwnerSkill == Skills.SkillType.ElementalMagic;
			}
			return true;
		}
		return false;
	}

	public static void ModifyOutgoingHit(HitData hit, Character attacker)
	{
		if (!(attacker == null) && !attacker.IsPlayer() && !(attacker.m_nview == null) && attacker.m_nview.IsValid())
		{
			float num = attacker.m_nview.GetZDO().GetFloat("el-msd");
			if (num > 0f)
			{
				hit.ApplyModifier(1f + num);
			}
		}
	}
}
