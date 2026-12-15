using System;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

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
			if (Settings.Ready && PerkConfig.EnableBlocking.Value && Player.m_localPlayer != null &&
				(PerkConfig.LinearRewards.Value || Player.m_localPlayer.GetSkillLevel(Skills.SkillType.Blocking) >= PerkConfig.BlockPowerRequiredLevel.Value))
			{
				float num = __result / (1f + skillFactor * 0.5f);
				__result = Mathf.Max(__result, num + num * SkillCaps.BonusFactor(skillFactor, PerkConfig.BlockingBonusesPastLevel100) * PerkConfig.BlockPowerFactor.Value);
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
				CountingCharges = Settings.Ready && PerkConfig.EnableBlocking.Value;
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
			if (Settings.Ready && PerkConfig.EnableBlocking.Value && __result && (PerkConfig.EnableParryStaminaGain.Value || !__state))
			{
				float skillLevel = Player.m_localPlayer.GetSkillLevel(Skills.SkillType.Blocking);
				if (StaminaCharged > 0f && skillLevel > 0f && (PerkConfig.LinearRewards.Value || skillLevel >= PerkConfig.BlockStaminaGainRequiredLevel.Value))
				{
					float num = SkillCaps.BonusLevel(skillLevel, PerkConfig.BlockingBonusesPastLevel100) / 100f * PerkConfig.BlockStaminaGainFactor.Value * StaminaCharged;
					if (Logger.DebugEnabled) Logger.LogDebug($"Blocking returning stamina {num}, block cost: {StaminaCharged}");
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
