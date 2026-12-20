using System;
using EpicLoot.MagicItemEffects;
using EpicLoot.MagicItemEffects.Shards;
using HarmonyLib;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

[HarmonyPatch(typeof(Humanoid), "BlockAttack")]
internal static class SharedHumanoidBlockAttackPatch
{
	[HarmonyPrefix]
	private static void PreBlockPatch(Humanoid __instance)
	{
		try
		{
			KineticQuake.BeforeBlock(__instance);
			ShieldThrow.BeforeBlock(__instance);
		}
		catch (Exception e)
		{
			DispatchGuard.Report("BlockAttack prefix", e);
		}
	}

	[HarmonyPostfix]
	private static void PostBlockPatch(Humanoid __instance, Character attacker, HitData hit, bool __result)
	{
		try
		{
			PostBlock(__instance, attacker, hit, __result);
		}
		catch (Exception e)
		{
			DispatchGuard.Report("BlockAttack postfix", e);
		}
	}

	private static void PostBlock(Humanoid __instance, Character attacker, HitData hit, bool __result)
	{
		KineticQuake.AfterBlock(__instance, attacker, __result);
		ShieldThrow.AfterBlock();
		if (__result && !(Player.m_localPlayer == null) && !(__instance != Player.m_localPlayer))
		{
			IncomingPhysicalConversion.ModifyIncoming(__instance, hit, IsBlocked: true);
			GainOnBlockResource.GainOnBlock(__instance, IsBlocked: true);
			Warding.UseMoreStaminaOnBlock(hit);
			ElementalWarding.UseEitrOnBlock(hit);
			LuckyBlock.OnBlock(__instance, hit, attacker);
			ChanceToStaggerOnBlock.StaggerOnBlock(attacker);
		}
	}
}
