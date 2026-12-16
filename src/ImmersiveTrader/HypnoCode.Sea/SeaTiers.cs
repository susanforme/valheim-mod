using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaTiers
{
	internal const string OpenKey = "defeated_eikthyr";

	internal static readonly TierDef[] Rows = new TierDef[7]
	{
		new TierDef
		{
			Tier = 1,
			Key = "",
			Biome = "Meadows",
			Gear = "leather",
			Fish = new string[0],
			Hp = 0f,
			Dmg = 0f,
			Coin = 0f,
			CoinMin = 50,
			CoinMax = 100,
			HasKit = true
		},
		new TierDef
		{
			Tier = 2,
			Key = "defeated_eikthyr",
			Biome = "Black Forest",
			Gear = "bronze",
			Fish = new string[0],
			Hp = 0f,
			Dmg = 0f,
			Coin = 0f,
			CoinMin = 100,
			CoinMax = 150,
			HasKit = true,
			Wave = new string[1] { "Serpent" },
			ShipsMax = 1,
			Speed = 0.9f,
			Ram = 0.8f,
			Storm = 0.6f,
			Hull = "karve",
			Spoils = new string[2] { "Tin:5:12", "Copper:3:8" }
		},
		new TierDef
		{
			Tier = 3,
			Key = "defeated_gdking",
			Biome = "Swamp",
			Gear = "iron",
			Fish = new string[1] { "Fish5" },
			Hp = 1f,
			Dmg = 1f,
			Coin = 1f,
			CoinMin = 150,
			CoinMax = 200,
			HasKit = true,
			Wave = new string[2] { "Serpent", "IT_SeaDragon" },
			ShipsMax = 2,
			Speed = 0.95f,
			Ram = 1f,
			Storm = 0.8f,
			Hull = "karve",
			Spoils = new string[2] { "IronScrap:6:14", "Chain:1:3" }
		},
		new TierDef
		{
			Tier = 4,
			Key = "defeated_bonemass",
			Biome = "Mountains",
			Gear = "silver and wolf",
			Fish = new string[1] { "Fish6" },
			Hp = 1.5f,
			Dmg = 1.4f,
			Coin = 1.6f,
			CoinMin = 200,
			CoinMax = 250,
			HasKit = true,
			Wave = new string[3] { "Serpent", "Serpent", "IT_SeaDragon" },
			ShipsMax = 2,
			Speed = 1f,
			Ram = 1.25f,
			Storm = 1f,
			Hull = "like",
			Spoils = new string[2] { "SilverOre:4:10", "FreezeGland:2:5" }
		},
		new TierDef
		{
			Tier = 5,
			Key = "defeated_dragon",
			Biome = "Plains",
			Gear = "black metal, padded",
			Fish = new string[0],
			Hp = 2f,
			Dmg = 1.9f,
			Coin = 2.4f,
			CoinMin = 250,
			CoinMax = 350,
			HasKit = true,
			Wave = new string[4] { "Serpent", "Serpent", "IT_SeaDragon", "IT_Bilewyrm" },
			ShipsMax = 3,
			Speed = 1.05f,
			Ram = 1.6f,
			Storm = 1.25f,
			Hull = "longship",
			Spoils = new string[2] { "BlackMetalScrap:6:14", "LinenThread:6:12" }
		},
		new TierDef
		{
			Tier = 6,
			Key = "defeated_goblinking",
			Biome = "Mistlands",
			Gear = "carapace and Eitr",
			Fish = new string[1] { "Fish7" },
			Hp = 2.6f,
			Dmg = 2.5f,
			Coin = 3.4f,
			CoinMin = 350,
			CoinMax = 450,
			HasKit = true,
			Wave = new string[5] { "Serpent", "Serpent", "IT_SeaDragon", "IT_SeaDragon", "IT_Bilewyrm" },
			ShipsMax = 3,
			Speed = 1.1f,
			Ram = 2.1f,
			Storm = 1.5f,
			Hull = "longship",
			Spoils = new string[2] { "Carapace:6:12", "Sap:4:8" }
		},
		new TierDef
		{
			Tier = 7,
			Key = "defeated_queen",
			Biome = "Ashlands",
			Gear = "flametal and Embla",
			Hp = 3.2f,
			Dmg = 3f,
			Coin = 4f,
			CoinMin = 450,
			CoinMax = 600,
			HasKit = true,
			Wave = new string[5] { "Serpent", "Serpent", "IT_SeaDragon", "IT_SeaDragon", "IT_Bilewyrm" },
			ShipsMax = 3,
			Speed = 1f,
			Ram = 2.3f,
			Storm = 1.5f,
			Hull = "drakkar",
			Spoils = new string[2] { "FlametalNew:3:8", "CharredBone:8:16" },
			Fish = new string[0]
		}
	};

	internal const int Max = 7;

	internal static readonly string[] StartFish = new string[4] { "Fish1", "Fish2", "Fish3", "Fish8" };

	internal static readonly string[] QueenFish = new string[2] { "Fish9", "Fish12" };

	internal static readonly string[] FaderFish = new string[1] { "Fish11" };

	internal static TierDef Of(int tier)
	{
		return Rows[Mathf.Clamp(tier, 1, 7) - 1];
	}

	internal static int KitTier(int tier)
	{
		for (int num = Mathf.Clamp(tier, 1, 7); num >= 1; num--)
		{
			if (Of(num).HasKit)
			{
				return num;
			}
		}
		return 1;
	}

	internal static List<string> OpenFish(Func<string, bool> beaten)
	{
		List<string> list = new List<string>(StartFish);
		TierDef[] rows = Rows;
		foreach (TierDef tierDef in rows)
		{
			if (tierDef.Key.Length > 0 && beaten(tierDef.Key))
			{
				list.AddRange(tierDef.Fish);
			}
		}
		if (beaten("defeated_queen"))
		{
			list.AddRange(QueenFish);
		}
		if (beaten("defeated_fader"))
		{
			list.AddRange(FaderFish);
		}
		return list;
	}
}
