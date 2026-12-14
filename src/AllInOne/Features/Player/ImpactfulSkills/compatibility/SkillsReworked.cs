using System;
using System.Reflection;
using HarmonyLib;
using ImpactfulSkills.patches;
using Jotunn.Configs;

namespace ImpactfulSkills.compatibility;

internal static class SkillsReworked
{
	[HarmonyPatch]
	private static class ResolveSkillNames
	{
		private static bool Prepare(MethodBase original)
		{
			if (!Modcheck.IsSkillsReworkedEnabled)
			{
				return false;
			}
			bool flag = ResolveEntry() != null;
			if (original == null && !flag)
			{
				Logger.LogWarning("SkillsReworked is installed but SkillsReworked.Systems.Attributes.AttributeMappingService.ResolveEntry was not found, so this mod's skills can only be added to its attributes in the 'Name (id)' form its sr_skills command lists. This mod may need an update to match the installed SkillsReworked version.");
			}
			return flag;
		}

		private static MethodBase TargetMethod()
		{
			return ResolveEntry();
		}

		private static void Postfix(string entry, ref Skills.SkillType? __result)
		{
			if (!__result.HasValue)
			{
				SkillConfig skillConfig = ConsoleSkillNames.Find(entry?.Trim());
				if (skillConfig != null)
				{
					__result = skillConfig.UID;
				}
			}
		}
	}

	internal const string PluginGUID = "M2Valheim.SkillsReworked";

	private const string MappingType = "SkillsReworked.Systems.Attributes.AttributeMappingService";

	private const string ResolveMethod = "ResolveEntry";

	private static MethodBase ResolveEntry()
	{
		Type type = AccessTools.TypeByName("SkillsReworked.Systems.Attributes.AttributeMappingService");
		if (!(type != null))
		{
			return null;
		}
		return AccessTools.Method(type, "ResolveEntry", new Type[1] { typeof(string) });
	}
}
