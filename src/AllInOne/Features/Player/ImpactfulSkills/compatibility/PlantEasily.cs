using System;
using System.Reflection;
using HarmonyLib;
using ImpactfulSkills.modules.Multiplant;

namespace ImpactfulSkills.compatibility;

internal static class PlantEasily
{
	internal static class API
	{
		private static Type apiType = AccessTools.TypeByName("PlantEasily.GhostLimitAPI");

		private static MethodInfo register = apiType.GetMethod("RegisterGhostLimitProvider", BindingFlags.Static | BindingFlags.Public);

		public static bool IsAvailable => apiType != null;

		internal static void RegisterPlantEasilyLimit()
		{
			register.Invoke(null, new object[2]
			{
				"ImpactfulSkills.modules.Multiplant.PlantGrid",
				(Func<int>)(() => PlantGrid.MaxToPlantAtOnce())
			});
		}
	}
}
