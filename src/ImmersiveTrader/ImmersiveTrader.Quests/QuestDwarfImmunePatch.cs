using System;
using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Character), "Damage")]
internal static class QuestDwarfImmunePatch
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
