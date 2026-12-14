// Adapted from PlantEverything 1.21.4 by Advize. See Modules.md for provenance.
using HarmonyLib;

namespace AllInOne.Flora;

[HarmonyPatch]
internal static class PlantPatches
{
	[HarmonyPatch(typeof(Plant), "HaveRoof")]
	private static class PlantHaveRoof
	{
		private static bool Prefix(Plant __instance, ref bool __result)
		{
			if (!Settings.Ready) return true;
			if ((StaticMembers.config.EnableCropOverrides && !StaticMembers.config.CropRequireSunlight && __instance.m_name.StartsWith("$piece_sapling")) || (StaticMembers.config.PlaceAnywhere && PluginUtils.IsModdedPrefabOrSapling(__instance.m_name)))
			{
				return __result = false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Plant), "HaveGrowSpace")]
	private static class PlantHaveGrowSpace
	{
		private static bool Prefix(Plant __instance, ref bool __result)
		{
			if (!Settings.Ready) return true;
			if ((StaticMembers.config.EnableCropOverrides && !StaticMembers.config.CropRequireGrowthSpace && __instance.m_name.StartsWith("$piece_sapling")) || (StaticMembers.config.PlaceAnywhere && PluginUtils.IsModdedPrefabOrSapling(__instance.m_name)))
			{
				__result = true;
				return false;
			}
			return true;
		}
	}
}
