using System.Collections.Generic;
using System.Linq;
using BepInEx;
using Jotunn.Utils;

namespace ImpactfulSkills.compatibility;

internal static class Modcheck
{
	public static bool IsSNEAKerEnabled;

	public static bool IsMagicPluginEnabled;

	public static bool IsCrystalMagicalEnabled;

	public static bool IsZenBeehiveEnabled;

	public static bool IsReforgedPotentialEnabled;

	public static bool IsStarLevelSystemEnabled;

	public static bool IsSkillsReworkedEnabled;

	public static bool IsPlantEasilyEnabled;

	public static bool IsGathilFarmGridEnabled;

	public static bool IsVentureFarmGridEnabled;

	public static bool IsXeioMassFarmingEnabled;

	public static bool IsComfyMassFarmingEnabled;

	internal static void CheckModCompat()
	{
		try
		{
			Dictionary<string, BaseUnityPlugin> plugins = BepInExUtils.GetPlugins();
			if (plugins != null)
			{
				if (Enumerable.Contains(plugins.Keys, "blacks7ar.SNEAKer"))
				{
					IsSNEAKerEnabled = true;
				}
				if (Enumerable.Contains(plugins.Keys, "blacks7ar.MagicPlugin"))
				{
					IsMagicPluginEnabled = true;
				}
				if (Enumerable.Contains(plugins.Keys, "dev.crystal.magical"))
				{
					IsCrystalMagicalEnabled = true;
				}
				if (Enumerable.Contains(plugins.Keys, "ZenDragon.ZenBeehive"))
				{
					IsZenBeehiveEnabled = true;
				}
				if (Enumerable.Contains(plugins.Keys, "akuichi.ReforgedPotential"))
				{
					IsReforgedPotentialEnabled = true;
				}
				if (Enumerable.Contains(plugins.Keys, "MidnightsFX.StarLevelSystem"))
				{
					IsStarLevelSystemEnabled = true;
				}
				if (Enumerable.Contains(plugins.Keys, "M2Valheim.SkillsReworked"))
				{
					IsSkillsReworkedEnabled = true;
				}
				if (Enumerable.Contains(plugins.Keys, "advize.PlantEasily"))
				{
					IsPlantEasilyEnabled = true;
				}
				if (Enumerable.Contains(plugins.Keys, "fr.galathil.FarmGrid"))
				{
					IsGathilFarmGridEnabled = true;
				}
				if (Enumerable.Contains(plugins.Keys, "com.orianaventure.mod.VentureFarmGrid"))
				{
					IsVentureFarmGridEnabled = true;
				}
				if (Enumerable.Contains(plugins.Keys, "xeio.MassFarming"))
				{
					IsXeioMassFarmingEnabled = true;
				}
				if (Enumerable.Contains(plugins.Keys, "EardwulfDoesMods.Comfy.MassFarming"))
				{
					IsComfyMassFarmingEnabled = true;
				}
			}
		}
		catch
		{
			Logger.LogWarning("Unable to check mod compatibility. Ensure that Bepinex can load.");
		}
	}

	internal static bool OtherFarmingGridModPresent()
	{
		if (IsPlantEasilyEnabled || IsGathilFarmGridEnabled || IsVentureFarmGridEnabled || IsXeioMassFarmingEnabled || IsComfyMassFarmingEnabled)
		{
			return true;
		}
		return false;
	}
}
