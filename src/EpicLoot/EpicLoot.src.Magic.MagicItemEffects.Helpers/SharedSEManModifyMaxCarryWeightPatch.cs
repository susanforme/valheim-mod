using System;
using EpicLoot.MagicItemEffects;
using EpicLoot.MagicItemEffects.Shards;
using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

[HarmonyPatch(typeof(SEMan), "ModifyMaxCarryWeight")]
internal static class SharedSEManModifyMaxCarryWeightPatch
{
	[HarmonyPostfix]
	[UsedImplicitly]
	private static void Postfix(SEMan __instance, float baseLimit, ref float limit)
	{
		try
		{
			ModifyLimit(__instance, baseLimit, ref limit);
		}
		catch (Exception e)
		{
			DispatchGuard.Report("ModifyMaxCarryWeight postfix", e);
		}
	}

	private static void ModifyLimit(SEMan __instance, float baseLimit, ref float limit)
	{
		if (__instance.m_character is Player player)
		{
			AddCarryWeight.ModifyMaxCarryWeight(player, ref limit);
			if (!(player != Player.m_localPlayer))
			{
				NightCarryWeight.ModifyMaxCarryWeight(player, baseLimit, ref limit);
				GainMaxCarryWeightFromRested.ModifyMaxCarryWeight(player, __instance, ref limit);
				CarryWeightForMovementPenalty.ModifyMaxCarryWeight(player, baseLimit, ref limit);
				GiantsBlood.ModifyMaxCarryWeight(player, baseLimit, ref limit);
				TravelLight.ModifyMaxCarryWeight(player, ref limit);
			}
		}
	}
}
