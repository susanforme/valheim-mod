using System;
using System.Collections.Generic;
using System.Linq;

namespace DreadRifts.Runtime;

public static class InventoryCompatibility
{
	private static readonly List<Func<Player, IEnumerable<Inventory>>> providers = new List<Func<Player, IEnumerable<Inventory>>>();
	public static void Register(Func<Player, IEnumerable<Inventory>> provider)
	{
		if (provider == null)
		{
			throw new ArgumentNullException("provider");
		}
		if (!providers.Contains(provider))
		{
			providers.Add(provider);
		}
	}

	public static Inventory[] GetInventories(Player player)
	{
		if (!player)
		{
			throw new ArgumentNullException("player");
		}
		List<Inventory> list = new List<Inventory> { player.GetInventory() };
		foreach (Func<Player, IEnumerable<Inventory>> provider in providers)
		{
			IEnumerable<Inventory> enumerable = provider(player);
			if (enumerable != null)
			{
				list.AddRange(enumerable.Where((Inventory x) => x != null));
			}
		}
		return list.Distinct().ToArray();
	}
}
