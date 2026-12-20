using System;
using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(Player), "AddKnownBiome", new Type[] { typeof(BiomeSector) })]
public static class Player_AddKnownBiome_RecordStableToken
{
	public static void Postfix(Player __instance, BiomeSector biome)
	{
		if (!(__instance == null) && biome != null)
		{
			__instance.m_knownBiome.Add(BiomeSector.GetBiomeName(biome.Biome));
		}
	}
}
