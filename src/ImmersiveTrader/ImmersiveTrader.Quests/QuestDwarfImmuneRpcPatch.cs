using System;
using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Character), "RPC_Damage")]
internal static class QuestDwarfImmuneRpcPatch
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
