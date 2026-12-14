using System;
using HarmonyLib;
using UnityEngine;

namespace ImpactfulSkills.patches;

public static class Blocking
{
	[HarmonyPatch(typeof(ItemDrop.ItemData), "GetBlockPower", new Type[]
	{
		typeof(int),
		typeof(float)
	})]
	internal class BlockPower_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(float skillFactor, ref float __result)
		{
			if (ValConfig.EnableBlocking.Value && !(Player.m_localPlayer == null) && Player.m_localPlayer.GetSkillLevel(Skills.SkillType.Blocking) >= (float)ValConfig.BlockPowerRequiredLevel.Value)
			{
				float num = __result / (1f + skillFactor * 0.5f);
				__result = Mathf.Max(__result, num + num * SkillCaps.BonusFactor(skillFactor, ValConfig.BlockingBonusesPastLevel100) * ValConfig.BlockPowerFactor.Value);
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), "BlockAttack")]
	internal class BlockStaminaGain_Patch
	{
		internal static bool CountingCharges;

		internal static float StaminaCharged;

		[HarmonyPrefix]
		private static void Prefix(Humanoid __instance, out bool __state)
		{
			__state = false;
			if (!(Player.m_localPlayer == null) && !(__instance != Player.m_localPlayer))
			{
				StaminaCharged = 0f;
				CountingCharges = ValConfig.EnableBlocking.Value;
				ItemDrop.ItemData currentBlocker = __instance.GetCurrentBlocker();
				__state = currentBlocker != null && currentBlocker.m_shared.m_timedBlockBonus > 1f && __instance.m_blockTimer != -1f && __instance.m_blockTimer < 0.25f;
			}
		}

		[HarmonyPostfix]
		private static void Postfix(Humanoid __instance, bool __result, bool __state)
		{
			if (Player.m_localPlayer == null || __instance != Player.m_localPlayer)
			{
				return;
			}
			CountingCharges = false;
			if (ValConfig.EnableBlocking.Value && __result && (ValConfig.EnableParryStaminaGain.Value || !__state))
			{
				float skillLevel = Player.m_localPlayer.GetSkillLevel(Skills.SkillType.Blocking);
				if (skillLevel >= (float)ValConfig.BlockStaminaGainRequiredLevel.Value && StaminaCharged > 0f)
				{
					float num = SkillCaps.BonusLevel(skillLevel, ValConfig.BlockingBonusesPastLevel100) / 100f * ValConfig.BlockStaminaGainFactor.Value * StaminaCharged;
					Logger.LogDebug($"Blocking returning stamina {num}, block cost: {StaminaCharged}");
					__instance.AddStamina(num);
				}
			}
		}

		[HarmonyFinalizer]
		private static void Finalizer(Humanoid __instance)
		{
			if (__instance == Player.m_localPlayer)
			{
				CountingCharges = false;
			}
		}
	}

	[HarmonyPatch(typeof(SEMan), "ModifyBlockStaminaUsage")]
	internal class CountBlockStaminaCharge
	{
		[HarmonyPostfix]
		[HarmonyPriority(0)]
		private static void Postfix(SEMan __instance, ref float staminaUse)
		{
			if (BlockStaminaGain_Patch.CountingCharges && !(__instance.m_character != Player.m_localPlayer) && !(staminaUse <= 0f))
			{
				BlockStaminaGain_Patch.StaminaCharged += Mathf.Min(staminaUse * Game.m_staminaRate, Player.m_localPlayer.GetStamina());
			}
		}
	}
}
