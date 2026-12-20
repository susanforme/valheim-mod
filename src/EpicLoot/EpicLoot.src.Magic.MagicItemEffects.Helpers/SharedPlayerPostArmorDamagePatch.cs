using System;
using EpicLoot.Magic.MagicItemEffects;
using EpicLoot.MagicItemEffects.Shards;
using HarmonyLib;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

[HarmonyPatch(typeof(Player), "DamageArmorDurability")]
internal static class SharedPlayerPostArmorDamagePatch
{
	[HarmonyPostfix]
	private static void Postfix(Player __instance, HitData hit)
	{
		try
		{
			PostfixBody(__instance, hit);
		}
		catch (Exception e)
		{
			DispatchGuard.Report("DamageArmorDurability postfix", e);
		}
	}

	private static void PostfixBody(Player __instance, HitData hit)
	{
		if (hit != null && !(__instance != Player.m_localPlayer) && !SharedCharacterRpcDamagePatch.IsSelfInflicted(__instance, hit, hit.GetAttacker()))
		{
			EitrShield.ModifyIncoming(__instance, hit);
			Coinplated.ModifyIncoming(__instance, hit);
			AutoMeads.OnIncomingHit(__instance, hit);
		}
	}
}
