using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace EpicLoot.General;

internal static class CoinPurse
{
	private const string CoinsPrefab = "Coins";

	public static List<ItemDrop.ItemData> GetCoinStacks(Player player)
	{
		if (player == null)
		{
			return new List<ItemDrop.ItemData>();
		}
		return (from item in player.GetInventory().GetAllItems()
			where item.m_dropPrefab != null && item.m_dropPrefab.name == "Coins"
			select item).ToList();
	}

	public static int GetTotalCoins(List<ItemDrop.ItemData> coinStacks)
	{
		return coinStacks?.Sum((ItemDrop.ItemData stack) => stack.m_stack) ?? 0;
	}

	public static int GetTotalCoins(Player player)
	{
		return GetTotalCoins(GetCoinStacks(player));
	}

	public static void Spend(Player player, List<ItemDrop.ItemData> coinStacks, int amount)
	{
		if (!(player == null) && amount > 0 && coinStacks != null && coinStacks.Count != 0)
		{
			player.GetInventory().RemoveItem(coinStacks[0].m_shared.m_name, amount, -1, worldLevelBased: false);
		}
	}

	public static void Refund(Player player, int amount)
	{
		if (!(player == null) && amount > 0 && player.GetInventory().AddItem("Coins", amount, 1, 0, 0L, string.Empty, cheated: false) == null)
		{
			GameObject gameObject = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab("Coins") : null);
			if (!(gameObject == null))
			{
				Object.Instantiate(gameObject, player.transform.position + player.transform.forward + player.transform.up, player.transform.rotation).GetComponent<ItemDrop>()?.SetStack(amount);
			}
		}
	}
}
