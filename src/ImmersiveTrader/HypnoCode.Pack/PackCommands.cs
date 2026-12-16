using System.Linq;
using UnityEngine;

namespace HypnoCode.Pack;

internal static class PackCommands
{
	internal static string Help => "testdung juki <" + string.Join("|", PackKind.All.Select((PackKind k) => k.Key).ToArray()) + "> - a pack animal as an item in the backpack (right click it, or its hotbar key, to summon; the bar over the boss power: return, follow, stop, equipment, mount)";

	internal static string Run(Player player, string[] args)
	{
		PackKind packKind = ((args.Length > 2) ? PackKind.Find(args[2].ToLowerInvariant()) : null);
		if (packKind == null)
		{
			return PackText.T("$td_juki_usage", Help);
		}
		GameObject gameObject = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(packKind.Item) : null);
		if (gameObject == null)
		{
			return PackText.T("$td_juki_noitem", packKind.Item);
		}
		if (!player.GetInventory().AddItem(gameObject, 1))
		{
			return PackText.T("$td_juki_noroom");
		}
		return PackText.T("$td_juki_added", packKind.Item);
	}
}
