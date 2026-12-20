using System;
using System.Collections.Generic;

namespace EpicLoot.Biomes;

[Serializable]
public class BiomeEntryConfig
{
	public string Name;

	public int? ID;

	public int? Order;

	public List<string> BossDefeatedKeys = new List<string>();

	public int? UnlockKills;

	public string Color;

	public string DisplayName;
}
