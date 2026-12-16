using System;
using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(NpcTalk), "Update")]
internal static class QuestDwarfNoTalkPatch
{
	private static bool Prefix(NpcTalk __instance)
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
