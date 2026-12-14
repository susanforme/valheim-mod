// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;

namespace AllInOne;

[HarmonyPatch(typeof(Plant), "UpdateHealth")]
internal static class Patch_Plant_UpdateHealth_AnyBiome
{
	private static void Prefix(Plant __instance, out Heightmap.Biome? __state)
	{
		__state = null;
		if (!CropRules.AnyBiome) return;
		__state = __instance.m_biome;
		__instance.m_biome = Heightmap.Biome.All;
	}

	private static void Finalizer(Plant __instance, Heightmap.Biome? __state)
	{
		if (__state.HasValue && __instance) __instance.m_biome = __state.Value;
	}
}
