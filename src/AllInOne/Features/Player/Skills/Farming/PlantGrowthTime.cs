using System;
using HarmonyLib;
using Jotunn.Managers;

namespace AllInOne.SkillFeatures;

public static class PlantGrowthTime
{
	[HarmonyPatch(typeof(Plant), "GetHoverText")]
	public static class ShowGrowthTimeOnHover
	{
		private static void Postfix(Plant __instance, ref string __result)
		{
			if (!string.IsNullOrEmpty(__result) && ShouldShow(__instance))
			{
				__result = __result + "\n" + RemainingText((double)__instance.GetGrowTime() - __instance.TimeSincePlanted());
			}
		}
	}

	internal static bool ShouldShow(Plant plant)
	{
		if (!Settings.Ready || !plant || !PerkConfig.EnableFarmingGrowthTimeDisplay.Value)
		{
			return false;
		}
		if (plant.GetStatus() != Plant.Status.Healthy)
		{
			return false;
		}
		if (plant.m_nview == null || !plant.m_nview.IsValid() || ZNet.instance == null)
		{
			return false;
		}
		if (Player.m_localPlayer != null)
		{
			return Player.m_localPlayer.GetSkillLevel(Skills.SkillType.Farming) >= (float)PerkConfig.FarmingGrowthTimeDisplayLevel.Value;
		}
		return false;
	}

	private static string RemainingText(double secondsLeft)
	{
		if (secondsLeft <= 0.0)
		{
			return Loc.GameText("$farming_grows_soon");
		}
		int num = (int)Math.Ceiling(secondsLeft / 60.0);
		string newValue = ((num >= 60) ? Loc.GameText("$farming_time_hours").Replace("{0}", (num / 60).ToString()).Replace("{1}", (num % 60).ToString()) : Loc.GameText("$farming_time_minutes").Replace("{0}", num.ToString()));
		return Loc.GameText("$farming_grows_in").Replace("{0}", newValue);
	}
}
