using System;
using System.Linq;
using UnityEngine;

namespace ImmersiveTrader.Commands;

internal static class RelicCommands
{
	internal static void Run(string[] args, Terminal context)
	{
		if (args.Length < 2 || args[1].Equals("list", StringComparison.OrdinalIgnoreCase))
		{
			foreach (RelicDefinition item in RelicCatalog.All)
			{
				context.AddString($"{item.Prefab}: {item.Name}, stack {RelicItems.MaxStack(item)}, registered={RelicItems.IsRegistered(item)}");
			}
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer)
		{
			context.AddString("Enter a world with a player first.");
			return;
		}
		bool flag = args[1].Equals("all", StringComparison.OrdinalIgnoreCase);
		RelicDefinition[] array = (flag ? RelicCatalog.All.ToArray() : new RelicDefinition[1] { RelicCatalog.Find(args[1]) });
		if (array.Any((RelicDefinition x) => x == null))
		{
			context.AddString("Unknown relic. Use: it spawn relic");
			return;
		}
		int result = 1;
		if (args.Length > 3 || (flag && args.Length != 2) || (args.Length == 3 && (!int.TryParse(args[2], out result) || result < 1 || result > RelicItems.MaxStack(array[0]))))
		{
			context.AddString("Usage: it spawn relic all | it spawn relic <id or prefab> [count up to the item's stack limit]");
			return;
		}
		int num = 0;
		RelicDefinition[] array2 = array;
		foreach (RelicDefinition relicDefinition in array2)
		{
			GameObject gameObject = ObjectDB.instance?.GetItemPrefab(relicDefinition.Prefab);
			if (!gameObject || !RelicItems.IsRegistered(relicDefinition))
			{
				context.AddString("Not registered: " + relicDefinition.Prefab);
				continue;
			}
			Inventory inventory = localPlayer.GetInventory();
			if (!inventory.CanAddItem(gameObject, result))
			{
				context.AddString("Not enough space for " + relicDefinition.Name);
			}
			else if (inventory.AddItem(gameObject, result))
			{
				num++;
			}
		}
		context.AddString($"Given {num}/{array.Length} relic types, {result} of each.");
	}
}
