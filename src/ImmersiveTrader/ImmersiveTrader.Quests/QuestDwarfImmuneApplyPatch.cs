using System;
using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Character), "ApplyDamage")]
internal static class QuestDwarfImmuneApplyPatch
{
	private static bool Prefix(Character __instance)
	{
		try
		{
			if (QuestDwarfFlag.Is(__instance))
			{
				return false;
			}
		}
		catch (Exception)
		{
		}
		return true;
	}
}
