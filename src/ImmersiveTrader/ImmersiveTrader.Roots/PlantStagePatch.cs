using HarmonyLib;

namespace ImmersiveTrader.Roots;

[HarmonyPatch(typeof(Plant), "Start")]
internal static class PlantStagePatch
{
	private static void Postfix(Plant __instance)
	{
		RnrPlantVisuals component = __instance.GetComponent<RnrPlantVisuals>();
		if ((bool)component)
		{
			Bind(__instance, component);
		}
	}

	internal static void Bind(Plant plant, RnrPlantVisuals links)
	{
		AccessTools.Field(typeof(Plant), "m_healthy").SetValue(plant, links.Young);
		AccessTools.Field(typeof(Plant), "m_unhealthy").SetValue(plant, links.YoungUnhealthy);
		AccessTools.Field(typeof(Plant), "m_healthyGrown").SetValue(plant, links.Middle);
		AccessTools.Field(typeof(Plant), "m_unhealthyGrown").SetValue(plant, links.MiddleUnhealthy);
	}
}
