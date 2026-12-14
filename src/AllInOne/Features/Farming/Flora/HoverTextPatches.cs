// Adapted from PlantEverything 1.21.4 by Advize. See Modules.md for provenance.
using System;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Flora;

[HarmonyPatch]
internal static class HoverTextPatches
{
	private static Gradient _hoverGradient;

	private static Gradient HoverGradient => _hoverGradient ?? InitializeGradient();

	private static Gradient InitializeGradient()
	{
		_hoverGradient = new Gradient();
		_hoverGradient.SetKeys(new GradientColorKey[5]
		{
			new GradientColorKey(Color.red, 0f),
			new GradientColorKey(new Color(1f, 0.6470588f, 0f), 0.3f),
			new GradientColorKey(Color.yellow, 0.6f),
			new GradientColorKey(Color.green, 0.9f),
			new GradientColorKey(Color.cyan, 1f)
		}, Array.Empty<GradientAlphaKey>());
		return _hoverGradient;
	}

	[HarmonyPatch(typeof(Pickable), "GetHoverText")]
	private static void Postfix(Pickable __instance, ref string __result)
	{
		if (!Settings.Dedicated && Settings.Ready && StaticMembers.config.EnablePickableTimers && __instance.m_picked && !(__instance.m_respawnTimeMinutes <= 0f))
		{
			ZDO zDO = __instance.m_nview?.GetZDO();
			if (zDO != null)
			{
				long ticks = zDO.GetLong(ZDOVars.s_pickedTime, 0L);
				TimeSpan timeSpan = ZNet.instance.GetTime() - new DateTime(ticks);
				double secondsToRespawnPickable = GetSecondsToRespawnPickable(__instance) * PickableRegrow.Scale;
				string text = FormatTime(timeSpan.TotalSeconds / secondsToRespawnPickable, secondsToRespawnPickable - timeSpan.TotalSeconds);
				__result = Localization.instance.Localize(__instance.GetHoverName()) + "\n" + text;
			}
		}
	}

	[HarmonyPatch(typeof(Plant), "GetHoverText")]
	private static void Postfix(Plant __instance, ref string __result)
	{
		if (!Settings.Dedicated && Settings.Ready && StaticMembers.config.EnablePlantTimers && __instance.m_status == Plant.Status.Healthy && __instance.m_nview?.GetZDO() != null)
		{
			double secondsToGrowPlant = GetSecondsToGrowPlant(__instance);
			string text = FormatTime(__instance.TimeSincePlanted() / (double)__instance.GetGrowTime(), secondsToGrowPlant);
			__result = __result + "\n" + text;
		}
	}

	private static double GetSecondsToRespawnPickable(Pickable pickable)
	{
		if (SeasonsCompatibility.IsReady)
		{
			return SeasonsCompatibility.GetSecondsToRespawnPickable(pickable);
		}
		return pickable.m_respawnTimeMinutes * 60f;
	}

	private static double GetSecondsToGrowPlant(Plant plant)
	{
		if (SeasonsCompatibility.IsReady)
		{
			return SeasonsCompatibility.GetSecondsToGrowPlant(plant);
		}
		return (double)plant.GetGrowTime() - plant.TimeSincePlanted();
	}

	private static string FormatTime(double percent, double secondsToGrow)
	{
		float num = Mathf.Clamp01((float)percent);
		string text = ColorUtility.ToHtmlStringRGB(HoverGradient.Evaluate(num));
		if (StaticMembers.config.GrowthAsPercentage)
		{
			return $"(<color=#{text}>{num:P0}</color>)";
		}
		if (secondsToGrow <= 0.0)
		{
			return Localization.instance.Localize("<color=#" + text + ">$hud_ready</color>");
		}
		TimeSpan timeSpan = TimeSpan.FromSeconds(secondsToGrow);
		string text2 = ((timeSpan.Hours > 0) ? Loc.T("HoverTextPatches.h_m_s", timeSpan.Hours, timeSpan.Minutes, timeSpan.Seconds) : ((timeSpan.Minutes <= 0) ? $"{timeSpan.Seconds:D2}s" : Loc.T("HoverTextPatches.m_s", timeSpan.Minutes, timeSpan.Seconds)));
		return "(" + Localization.instance.Localize("$peGrowthTimeHoverPrefix") + " <color=#" + text + ">" + text2 + "</color>)";
	}
}
