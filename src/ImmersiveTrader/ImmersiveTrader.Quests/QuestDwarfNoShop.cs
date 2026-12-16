using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestDwarfNoShop
{
	private static readonly HashSet<int> told = new HashSet<int>();

	internal static void Blocked(Trader trader, string what)
	{
		try
		{
			if (!(trader == null) && told.Add(trader.GetInstanceID()))
			{
				string text = WorldCheck.PluginOf(trader.GetType());
				WorldCheck.Finding("a " + ((text != null) ? ("Trader from " + text) : "Trader component that is not ours") + " tried to " + what + " on the quest's dwarf: it was stopped, his [E] stays the quest's" + ((text == null) ? WorldCheck.PatchedBy((typeof(Character), "Awake"), (typeof(Humanoid), "Awake"), (typeof(MonsterAI), "Awake")) : ""));
			}
		}
		catch (Exception)
		{
		}
	}

	internal static bool Is(Component c)
	{
		try
		{
			ZNetView zNetView = ((c != null) ? c.GetComponentInParent<ZNetView>() : null);
			ZDO zDO = ((zNetView != null) ? zNetView.GetZDO() : null);
			return zDO != null && !string.IsNullOrEmpty(zDO.GetString("it_dwarf"));
		}
		catch (Exception)
		{
			return false;
		}
	}
}
