using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaScrolls
{
	private const string Prefix = "ImmersiveTrader_EnhancementScroll_";

	private static readonly string[] Ids = new string[25]
	{
		"embers", "frost", "storm", "venom", "spirit", "lumberjack", "miner", "burden", "vitality", "endurance",
		"focus", "craftsman", "wanderer", "pathfinder", "hunter", "rested", "ward_slash", "ward_pierce", "ward_blunt", "ward_fire",
		"ward_frost", "ward_lightning", "ward_poison", "ward_spirit", "ward_fall"
	};

	internal static string Draw()
	{
		List<string> list = new List<string>();
		string[] ids = Ids;
		foreach (string text in ids)
		{
			if (ObjectDB.instance != null && ObjectDB.instance.GetItemPrefab("ImmersiveTrader_EnhancementScroll_" + text) != null)
			{
				list.Add("ImmersiveTrader_EnhancementScroll_" + text);
			}
		}
		if (list.Count == 0)
		{
			SeaLog.Limited("sea.loot.scroll", "loot: the game has no scroll of Immersive Trader.");
			return null;
		}
		return list[Random.Range(0, list.Count)];
	}
}
