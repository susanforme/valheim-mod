using System.Linq;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader;

internal static class ShardReward
{
	internal static string PrefabOf(string biome)
	{
		return "IT_" + biome.Replace(" ", "") + "Shard";
	}

	internal static void Give(Player player, string traderId, string what)
	{
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == traderId);
		if (player == null || traderDefinition == null || traderDefinition.IsLegendary)
		{
			return;
		}
		string text = PrefabOf(traderDefinition.Biome);
		GameObject gameObject = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(text) : null);
		if (gameObject == null)
		{
			Plugin.Log.LogWarning("Shard reward: the item " + text + " is not in the game.");
			return;
		}
		if (!player.GetInventory().AddItem(gameObject, 1))
		{
			Object.Instantiate(gameObject, player.transform.position + player.transform.forward + Vector3.up, Quaternion.identity);
		}
		Plugin.Log.LogDebug("Shard reward: 1 " + text + " for " + what + " at " + traderId + ".");
	}
}
