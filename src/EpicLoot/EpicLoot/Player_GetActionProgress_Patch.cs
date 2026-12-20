using System;
using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(Player), "GetActionProgress", new Type[]
{
	typeof(string),
	typeof(float)
}, new ArgumentType[]
{
	ArgumentType.Out,
	ArgumentType.Out
})]
public static class Player_GetActionProgress_Patch
{
	public static void Postfix(Player __instance, ref string name)
	{
		if (__instance.m_actionQueue.Count > 0)
		{
			Player.MinorActionData minorActionData = __instance.m_actionQueue[0];
			if (minorActionData.m_type != Player.MinorActionData.ActionType.Reload && minorActionData.m_duration > 0.5f)
			{
				name = ((minorActionData.m_type == Player.MinorActionData.ActionType.Unequip) ? ("$hud_unequipping " + minorActionData.m_item.GetDecoratedName()) : ("$hud_equipping " + minorActionData.m_item.GetDecoratedName()));
			}
		}
	}
}
