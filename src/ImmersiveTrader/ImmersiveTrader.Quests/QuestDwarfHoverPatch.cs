using System;
using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Character), "GetHoverText")]
[HarmonyPriority(0)]
internal static class QuestDwarfHoverPatch
{
	private static void Postfix(Character __instance, ref string __result)
	{
		try
		{
			if (QuestDwarfFlag.Is(__instance))
			{
				QuestInteract componentInChildren = __instance.GetComponentInChildren<QuestInteract>();
				__result = ((componentInChildren != null) ? componentInChildren.GetHoverText() : "");
			}
		}
		catch (Exception)
		{
		}
	}
}
