using System;
using System.Collections.Generic;
using System.Linq;

namespace DreadRifts.Core;

public static class ArenaShop
{
	public static readonly string[] Products = new string[3] { "weapon", "armor", "fortress" };
	public static readonly string[] Currencies = new string[13]
	{
		"Coins", "Wood", "Stone", "Coal", "Resin", "LeatherScraps", "DeerHide", "TrollHide", "Copper", "Iron",
		"Silver", "BlackMetal", "FlametalNew"
	};
	public static readonly int[] Values = new int[13]
	{
		1, 1, 1, 2, 2, 3, 4, 10, 8, 10,
		15, 15, 25
	};
	public static int Price(string product)
	{
		switch (product)
		{
		default:
			return 0;
		case "weapon":
		case "armor":
			return 300;
		case "fortress":
			return 2000;
		}
	}

	public static int Value(string resource)
	{
		int num = Array.IndexOf(Currencies, resource);
		if (num >= 0)
		{
			return Values[num];
		}
		return 0;
	}

	public static void Credit(RunState run, long player, string id, string product, ItemPayload item)
	{
		if (!run.ShopReceipts.Any((ShopReceipt x) => x.Id == id))
		{
			run.Rewards.Add(new PersonalReward
			{
				Id = "shop:" + id,
				PlayerId = player,
				Stage = run.Stage,
				EquipmentRewardVersion = 1,
				DifficultyRecorded = true,
				Difficulty = run.Difficulty,
				Items = new List<BankEntry>
				{
					new BankEntry
					{
						Id = "shop:" + id,
						DepositedBy = player,
						Item = item.Copy()
					}
				}
			});
			run.ShopReceipts.Add(new ShopReceipt
			{
				Id = id,
				Player = player,
				Product = product
			});
		}
	}
}
