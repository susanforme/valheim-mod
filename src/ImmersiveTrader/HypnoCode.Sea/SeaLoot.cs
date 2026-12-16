using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaLoot
{
	private static readonly int[][] Coins = new int[6][]
	{
		new int[2] { 5, 30 },
		new int[2] { 20, 60 },
		new int[2] { 40, 90 },
		new int[2] { 60, 120 },
		new int[2] { 80, 160 },
		new int[2] { 100, 200 }
	};

	private static readonly string[][] Valuables = new string[6][]
	{
		new string[1] { "Amber" },
		new string[2] { "Amber", "AmberPearl" },
		new string[4] { "Amber", "AmberPearl", "Ruby", "SilverNecklace" },
		new string[4] { "Amber", "AmberPearl", "Ruby", "SilverNecklace" },
		new string[4] { "Amber", "AmberPearl", "Ruby", "SilverNecklace" },
		new string[4] { "Amber", "AmberPearl", "Ruby", "SilverNecklace" }
	};

	private static readonly int[][] Amounts = new int[6][]
	{
		new int[2] { 1, 2 },
		new int[2] { 1, 3 },
		new int[2] { 1, 3 },
		new int[2] { 1, 3 },
		new int[2] { 2, 3 },
		new int[2] { 2, 3 }
	};

	private static readonly string[][] Shards = new string[7][]
	{
		new string[2] { "defeated_eikthyr", "IT_MeadowsShard" },
		new string[2] { "defeated_gdking", "IT_BlackForestShard" },
		new string[2] { "defeated_bonemass", "IT_SwampShard" },
		new string[2] { "defeated_dragon", "IT_MountainsShard" },
		new string[2] { "defeated_goblinking", "IT_PlainsShard" },
		new string[2] { "defeated_queen", "IT_MistlandsShard" },
		new string[2] { "defeated_fader", "IT_AshlandsShard" }
	};

	internal static string Fill(Inventory inventory, int tier)
	{
		int num = Mathf.Clamp(tier, 1, Coins.Length) - 1;
		StringBuilder stringBuilder = new StringBuilder();
		Put(inventory, stringBuilder, "Coins", Random.Range(Coins[num][0], Coins[num][1] + 1));
		string text = Valuables[num][Random.Range(0, Valuables[num].Length)];
		Put(inventory, stringBuilder, text, (text == "SilverNecklace") ? 1 : Random.Range(Amounts[num][0], Amounts[num][1] + 1));
		if (Random.value < 0.5f)
		{
			Put(inventory, stringBuilder, "IT_FishBile", Random.Range(1, 3));
		}
		if (Random.value < 0.8f)
		{
			int num2 = 0;
			for (int num3 = Shards.Length - 1; num3 > 0; num3--)
			{
				if (SeaProgress.Has(Shards[num3][0]))
				{
					num2 = num3;
					break;
				}
			}
			List<string> list = new List<string>();
			for (int i = 0; i <= num2; i++)
			{
				if (ObjectDB.instance.GetItemPrefab(Shards[i][1]) != null)
				{
					list.Add(Shards[i][1]);
				}
			}
			if (list.Count > 0)
			{
				Put(inventory, stringBuilder, list[Random.Range(0, list.Count)], (Random.value < 0.8f) ? 1 : 2);
			}
			else
			{
				SeaLog.Limited("sea.loot.shard", "loot: the game has no shard of Immersive Trader: none in the crate.");
			}
		}
		else
		{
			string text2 = SeaScrolls.Draw();
			if (text2 != null)
			{
				Put(inventory, stringBuilder, text2, 1);
			}
		}
		return stringBuilder.ToString().Trim();
	}

	private static void Put(Inventory inventory, StringBuilder text, string prefab, int amount)
	{
		GameObject gameObject = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(prefab) : null);
		ItemDrop itemDrop = ((gameObject != null) ? gameObject.GetComponent<ItemDrop>() : null);
		if (!(itemDrop == null))
		{
			ItemDrop.ItemData itemData = itemDrop.m_itemData.Clone();
			itemData.m_dropPrefab = gameObject;
			itemData.m_stack = Mathf.Min(amount, itemData.m_shared.m_maxStackSize);
			if (inventory.AddItem(itemData))
			{
				text.Append(prefab).Append(" x").Append(itemData.m_stack)
					.Append(' ');
			}
		}
	}
}
