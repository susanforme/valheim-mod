using System;

namespace DreadRifts.Core;

public static class StageCatalog
{
	public static readonly StageDefinition[] Stages = new StageDefinition[8]
	{
		new StageDefinition("⟦dr_text_007⟧", "Meadows", "Eikthyr", "Eikthyrnir", new string[3] { "Neck", "Boar", "Greyling" }, new string[2] { "Greyling", "Boar" }, new string[4] { "LeatherScraps", "DeerHide", "Flint", "Resin" }),
		new StageDefinition("⟦dr_text_008⟧", "Black Forest", "gd_king", "GDKing", new string[3] { "Greydwarf", "Greydwarf_Shaman", "Skeleton" }, new string[2] { "Greydwarf_Elite", "Troll" }, new string[4] { "CopperOre", "TinOre", "SurtlingCore", "FineWood" }),
		new StageDefinition("⟦dr_text_009⟧", "Swamp", "Bonemass", "Bonemass", new string[4] { "Draugr", "Skeleton", "Blob", "Surtling" }, new string[2] { "Draugr_Elite", "Abomination" }, new string[4] { "IronScrap", "Guck", "Bloodbag", "Entrails" }),
		new StageDefinition("⟦dr_text_010⟧", "Mountains", "Dragon", "Dragonqueen", new string[3] { "Wolf", "Skeleton", "Fenring" }, new string[2] { "StoneGolem", "Fenring" }, new string[4] { "SilverOre", "WolfPelt", "FreezeGland", "Obsidian" }),
		new StageDefinition("⟦dr_text_011⟧", "Plains", "GoblinKing", "GoblinKing", new string[2] { "Goblin", "GoblinShaman" }, new string[2] { "GoblinBrute", "Goblin" }, new string[4] { "BlackMetalScrap", "Barley", "Flax", "LoxPelt" }),
		new StageDefinition("⟦dr_text_012⟧", "Mistlands", "SeekerQueen", "Mistlands_DvergrBossEntrance1", new string[2] { "Seeker", "Tick" }, new string[2] { "SeekerBrute", "Seeker" }, new string[4] { "Carapace", "Softtissue", "Sap", "BlackMarble" }),
		new StageDefinition("⟦dr_text_013⟧", "Ashlands", "Fader", "FaderLocation", new string[4] { "Charred_Melee", "Charred_Archer", "Charred_Twitcher", "Asksvin" }, new string[2] { "Morgen", "Charred_Melee" }, new string[4] { "FlametalOreNew", "CharredBone", "SulfurStone", "Blackwood" }),
		new StageDefinition("⟦dr_text_014⟧", "Deep North", "FrozenKing", "DN_Bossroom", new string[3] { "JotunWarrior", "JotunWitch", "Frysling" }, new string[2] { "JotunWarriorDualWield", "JotunWitch" }, new string[3] { "Frostwood", "FrozenFuel", "FrostCore" }, new string[3] { "FrozenKing", "FrozenKing_p2", "FrozenKing_p3" })
	};
	public static readonly string[] WorldDefeatKeys = new string[8] { "defeated_eikthyr", "defeated_gdking", "defeated_bonemass", "defeated_dragon", "defeated_goblinking", "defeated_queen", "defeated_fader", "defeated_frozenking_p3" };
	public static int Waves(int level)
	{
		if (level < 4 || level > 6)
		{
			if (level != 10)
			{
				if (level > 3)
				{
					return 3;
				}
				return 2;
			}
			return 3;
		}
		return level - 1;
	}

	public static float HealthFactor(Difficulty difficulty)
	{
		return difficulty switch
		{
			Difficulty.Infernal => 1.4f,
			Difficulty.Easy => 0.8f,
			_ => 1f,
		};
	}

	public static float DamageFactor(Difficulty difficulty)
	{
		return difficulty switch
		{
			Difficulty.Infernal => 1.2f,
			Difficulty.Easy => 0.75f,
			_ => 1f,
		};
	}

	public static float RewardFactor(Difficulty difficulty)
	{
		return difficulty switch
		{
			Difficulty.Infernal => 1.5f,
			Difficulty.Easy => 0.8f,
			_ => 1f,
		};
	}

	public static int EnemyBudget(int level, int players, Difficulty difficulty)
	{
		Expedition.Require(players > 0, "⟦dr_error_088⟧");
		Expedition.Objective(level);
		float num = difficulty switch
		{
			Difficulty.Infernal => 2f,
			Difficulty.Easy => 0.8f,
			_ => 1f,
		};
		int num2 = ((level == 10) ? 30 : (10 + 5 * (level - 1)));
		return Math.Max(1, (int)Math.Ceiling((double)((float)num2 * num) * (1.0 + 0.6 * (double)(players - 1))));
	}

	public static int[] EnemyLevels(int level, int count, int seed)
	{
		Expedition.Objective(level);
		int[] array = new int[10] { 0, 10, 25, 40, 50, 55, 55, 45, 30, 40 };
		int[] array2 = new int[10] { 0, 0, 0, 0, 5, 15, 25, 45, 65, 50 };
		int num = (int)Math.Ceiling((double)(count * (array[level - 1] + array2[level - 1])) / 100.0);
		int num2 = (int)Math.Ceiling((double)(count * array2[level - 1]) / 100.0);
		int[] array3 = new int[count];
		for (int i = 0; i < count; i++)
		{
			array3[i] = ((i < num2) ? 3 : ((i >= num) ? 1 : 2));
		}
		uint num3 = (uint)(seed | 1);
		for (int num4 = count - 1; num4 > 0; num4--)
		{
			num3 ^= num3 << 13;
			num3 ^= num3 >> 17;
			num3 ^= num3 << 5;
			int num5 = (int)(num3 % (uint)(num4 + 1));
			int num6 = array3[num4];
			array3[num4] = array3[num5];
			array3[num5] = num6;
		}
		return array3;
	}
}
