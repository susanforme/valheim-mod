using System;
using System.Collections.Generic;

namespace EpicLoot.Biomes;

public sealed class BiomeDefinition
{
	public string Name;

	public Heightmap.Biome Biome;

	public int Index;

	public IReadOnlyList<string> BossDefeatedKeys = Array.Empty<string>();

	public int UnlockKills;

	public string Color = "white";

	public string DisplayName;

	public bool IsVanilla;

	public bool IsLegacy;
}
