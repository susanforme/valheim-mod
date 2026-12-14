using HarmonyLib;

namespace AllInOne.SkillFeatures;

public static class PlantBiome
{
	public struct GrowLimits
	{
		internal bool Applied;

		internal Heightmap.Biome Biome;

		internal bool TolerateHeat;

		internal bool TolerateCold;
	}

	[HarmonyPatch(typeof(Plant), "UpdateHealth")]
	public static class PlantsGrowInAnyBiome
	{
		private static void Prefix(Plant __instance, out GrowLimits __state)
		{
			__state = default(GrowLimits);
			if (IsBiomeUnrestricted(__instance))
			{
				__state = new GrowLimits
				{
					Applied = true,
					Biome = __instance.m_biome,
					TolerateHeat = __instance.m_tolerateHeat,
					TolerateCold = __instance.m_tolerateCold
				};
				__instance.m_biome = Heightmap.Biome.All;
				__instance.m_tolerateHeat = true;
				__instance.m_tolerateCold = true;
			}
		}

		private static void Postfix(Plant __instance, GrowLimits __state)
		{
			if (__state.Applied)
			{
				__instance.m_biome = __state.Biome;
				__instance.m_tolerateHeat = __state.TolerateHeat;
				__instance.m_tolerateCold = __state.TolerateCold;
			}
		}
	}

	internal const string BiomeFreeFlag = "IS_ANYBIOME_PLANT";

	private static bool IsBiomeUnrestricted(Plant plant)
	{
		if (!AllInOne.Settings.Ready || !PerkConfig.EnableFarmingBiomeUnrestricted.Value)
		{
			return false;
		}
		if (plant.m_nview == null || !plant.m_nview.IsValid())
		{
			return false;
		}
		ZDO zDO = plant.m_nview.GetZDO();
		if (zDO == null)
		{
			return false;
		}
		if (AllInOne.Upgrade46.Flag(plant.m_nview, AllInOne.SaveKeys.SkillPlant, BiomeFreeFlag))
		{
			return true;
		}
		if (!plant.m_nview.IsOwner() || Player.m_localPlayer == null || Player.m_localPlayer.GetSkillLevel(Skills.SkillType.Farming) < (float)PerkConfig.FarmingBiomeUnrestrictedLevel.Value)
		{
			return false;
		}
		if (plant.m_nview.IsOwner())
		{
			zDO.Set(AllInOne.SaveKeys.SkillPlant, value: true);
		}
		return true;
	}
}
