using System.Collections.Generic;
using EpicLoot.Config;
using UnityEngine;

namespace EpicLoot;

public static class EliteRunestoneTables
{
	private static readonly (string Template, string[] Runestones)[] EliteTiers = new (string, string[])[7]
	{
		("Tier3EliteMob", new string[1] { "RunestoneMagic" }),
		("Tier4EliteMob", new string[1] { "RunestoneRare" }),
		("Tier5EliteMob", new string[1] { "RunestoneEpic" }),
		("Tier6EliteMob", new string[1] { "RunestoneLegendary" }),
		("Tier7EliteMob", new string[1] { "RunestoneLegendary" }),
		("Tier8EliteMob", new string[1] { "RunestoneMythic" }),
		("Tier9EliteMob", new string[2] { "RunestoneMythic", "RunestoneAncient" })
	};

	private static readonly List<LootTable> Added = new List<LootTable>();

	internal static bool IsEliteRunestoneTable(LootTable table)
	{
		if (table != null)
		{
			return Added.Contains(table);
		}
		return false;
	}

	internal static void OnLootTablesLoaded()
	{
		Added.Clear();
		AddTables();
	}

	public static void Refresh()
	{
		LootRoller.RemoveLootTables(Added);
		Added.Clear();
		AddTables();
	}

	private static void AddTables()
	{
		if (ELConfig.EliteRunestoneDrops == null || !ELConfig.EliteRunestoneDrops.Value)
		{
			return;
		}
		float num = Mathf.Clamp01(ELConfig.EliteRunestoneDropChance.Value);
		if (num <= 0f)
		{
			return;
		}
		(string, string[])[] eliteTiers = EliteTiers;
		for (int i = 0; i < eliteTiers.Length; i++)
		{
			var (text, runestones) = eliteTiers[i];
			if (LootRoller.LootTables.ContainsKey(text))
			{
				LootTable lootTable = BuildTable(text, runestones, num);
				LootRoller.AddLootTable(lootTable);
				Added.Add(lootTable);
			}
		}
		EpicLoot.Log($"Elite Runestone Drops: {Added.Count} elite tables drop runestones at {num:P0}.");
	}

	private static LootTable BuildTable(string template, string[] runestones, float chance)
	{
		LootDrop[] array = new LootDrop[runestones.Length];
		for (int i = 0; i < runestones.Length; i++)
		{
			array[i] = new LootDrop
			{
				Item = runestones[i],
				Weight = 1f
			};
		}
		LootTable lootTable = LootTable.Simple(template, new float[2][]
		{
			new float[2]
			{
				0f,
				(1f - chance) * 100f
			},
			new float[2]
			{
				1f,
				chance * 100f
			}
		}, array);
		lootTable.StarScaling = new LootScaling
		{
			DropChance = 0f,
			BonusDrops = 0f,
			RarityShift = 0f
		};
		return lootTable;
	}
}
