using System;
using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(MonsterAI), "UpdateAI")]
internal static class QuestDwarfNoAiPatch
{
	private static bool Prefix(MonsterAI __instance, ref bool __result)
	{
		try
		{
			if (QuestDwarfFlag.Is(__instance))
			{
				__result = false;
				return false;
			}
		}
		catch (Exception)
		{
		}
		return true;
	}
}
