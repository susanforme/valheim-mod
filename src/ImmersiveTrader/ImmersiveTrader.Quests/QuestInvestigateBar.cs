using System;
using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Player), "GetActionProgress", new Type[]
{
	typeof(string),
	typeof(float),
	typeof(Player.MinorActionData)
}, new ArgumentType[]
{
	ArgumentType.Out,
	ArgumentType.Out,
	ArgumentType.Out
})]
internal static class QuestInvestigateBar
{
	private static readonly Player.MinorActionData Bar = new Player.MinorActionData
	{
		m_duration = 2f
	};

	private static void Postfix(Player __instance, ref string name, ref float progress, ref Player.MinorActionData data)
	{
		if (!(__instance != Player.m_localPlayer) && string.IsNullOrEmpty(name) && QuestInvestigate.Running(out var progress2))
		{
			name = Tr.T("Investigating");
			progress = progress2;
			Bar.m_duration = QuestInvestigate.RunningDuration;
			data = Bar;
		}
	}
}
