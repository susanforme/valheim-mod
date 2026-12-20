using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch]
public static class DoubleJump
{
	[HarmonyPatch(typeof(Character), "UpdateGroundContact")]
	public static class Character_UpdateGroundContact_Patch
	{
		public static void Postfix(Character __instance)
		{
			if (MultiJumpCombo != 0 && __instance == Player.m_localPlayer && __instance.IsOnGround())
			{
				MultiJumpCombo = 0;
			}
		}
	}

	[HarmonyPatch(typeof(Character), "Jump")]
	public static class Character_Jump_Patch
	{
		public static bool Prefix(Character __instance)
		{
			if (Earthshaker.IsDiving(__instance))
			{
				return false;
			}
			if (Player.m_localPlayer == null || __instance != Player.m_localPlayer)
			{
				return true;
			}
			if (__instance.IsOnGround())
			{
				MultiJumpCombo = 0;
				return true;
			}
			if (WantsGrapplePull(__instance))
			{
				return true;
			}
			float totalActiveMagicEffectValue = Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.DoubleJump);
			if ((float)(MultiJumpCombo + 1) > totalActiveMagicEffectValue)
			{
				return false;
			}
			if (MultiJump(__instance))
			{
				MultiJumpCombo++;
			}
			return false;
		}
	}

	public static int MultiJumpCombo;

	private static bool WantsGrapplePull(Character character)
	{
		GrapplingPoint localGrappler = GrapplingPoint.m_localGrappler;
		if (localGrappler != null)
		{
			return Vector3.Distance(localGrappler.transform.position, character.transform.position) > localGrappler.m_jumpPullMaxDist;
		}
		return false;
	}

	public static bool MultiJump(Character player)
	{
		if (player.IsEncumbered() || player.InDodge() || player.IsKnockedBack() || player.IsStaggering())
		{
			return false;
		}
		if (!HaveJumpStamina(player))
		{
			Hud.instance.StaminaBarEmptyFlash();
			return false;
		}
		float speed = player.m_speed;
		player.m_seman.ApplyStatusEffectSpeedMods(ref speed, player.m_currentVel);
		float num = 0f;
		Skills skills = player.GetSkills();
		if (skills != null)
		{
			num = skills.GetSkillFactor(Skills.SkillType.Jump);
			player.RaiseSkill(Skills.SkillType.Jump);
		}
		Vector3 jump = player.m_body.linearVelocity;
		float num2 = 1f + num * 0.4f;
		float num3 = player.m_jumpForce * num2;
		jump.y = 0f;
		jump += Vector3.up * num3;
		player.m_seman.ApplyStatusEffectJumpMods(ref jump);
		if (!(jump.x <= 0f) || !(jump.y <= 0f) || !(jump.z <= 0f))
		{
			player.ForceJump(jump);
			return true;
		}
		return false;
	}

	private static bool HaveJumpStamina(Character character)
	{
		float jumpStaminaUsage = character.m_jumpStaminaUsage;
		float staminaUse = jumpStaminaUsage - jumpStaminaUsage * character.GetEquipmentMovementModifier() + jumpStaminaUsage * character.GetEquipmentJumpStaminaModifier();
		character.m_seman.ModifyJumpStaminaUsage(staminaUse, ref staminaUse);
		staminaUse *= Game.m_moveStaminaRate * Game.m_staminaRate;
		if (!(staminaUse <= 0f))
		{
			return character.HaveStamina(staminaUse);
		}
		return true;
	}
}
