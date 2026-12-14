// Adapted from shudnal My Little UI 1.2.35. See Modules.md.
using System;
using System.Reflection;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Display;

[HarmonyPatch]
public static class Advize_StumpsRegrow_Compat
{
	internal const string GUID = "advize.StumpsRegrow";

	private static ConfigEntry<float> stumpGrowthTime;

	private static bool initialized;

	private static bool hasGrowthTime;

	public static MethodBase target;

	private static double GetTimeSincePlanted(ZNetView nview)
	{
		return (ZNet.instance.GetTime() - new DateTime(nview.GetZDO().GetLong(ZDOVars.s_plantTime, 0L))).TotalSeconds;
	}

	private static float GetGrowTime()
	{
		return (stumpGrowthTime != null) ? Mathf.Max(stumpGrowthTime.Value, 1f) : 1f;
	}

	private static void Postfix(object __instance, ref string __result)
	{
		if (!global::AllInOne.Display.DisplayModule.Enabled || __instance == null || !global::AllInOne.Display.DisplayModule.hoverStumpGrowerEnabled.Value || global::AllInOne.Display.DisplayModule.hoverStumpGrower.Value == global::AllInOne.Display.DisplayModule.StationHover.Vanilla || string.IsNullOrWhiteSpace(__result))
		{
			return;
		}
		if (!initialized)
		{
			initialized = true;
			hasGrowthTime = Chainloader.PluginInfos.TryGetValue("advize.StumpsRegrow", out var value) && value.Instance.Config.TryGetEntry("General", "StumpGrowthTime", out stumpGrowthTime);
		}
		if (!hasGrowthTime)
		{
			return;
		}
		ZNetView zNetView = (__instance as MonoBehaviour)?.GetComponent<ZNetView>();
		if (!(zNetView == null) && zNetView.IsValid())
		{
			if (global::AllInOne.Display.DisplayModule.hoverStumpGrower.Value == global::AllInOne.Display.DisplayModule.StationHover.Percentage)
			{
				__result += $"\n{GetTimeSincePlanted(zNetView) / (double)GetGrowTime():P0}";
			}
			else if (global::AllInOne.Display.DisplayModule.hoverStumpGrower.Value == global::AllInOne.Display.DisplayModule.StationHover.Bar)
			{
				__result = __result + "\n" + global::AllInOne.Display.DisplayModule.FromPercent(GetTimeSincePlanted(zNetView) / (double)GetGrowTime());
			}
			else if (global::AllInOne.Display.DisplayModule.hoverStumpGrower.Value == global::AllInOne.Display.DisplayModule.StationHover.MinutesSeconds)
			{
				__result = __result + "\n" + global::AllInOne.Display.DisplayModule.FromSeconds((double)GetGrowTime() - GetTimeSincePlanted(zNetView));
			}
		}
	}

	public static bool Prepare(MethodBase original)
	{
		if (!Chainloader.PluginInfos.TryGetValue("advize.StumpsRegrow", out var value))
		{
			return false;
		}
		if ((object)target == null)
		{
			target = AccessTools.Method(value.Instance.GetType().Assembly.GetType("Advize_StumpsRegrow.StumpGrower"), "GetHoverText");
		}
		if (target == null)
		{
			return false;
		}
		if (original == null)
		{
			global::AllInOne.Display.DisplayModule.LogInfo("Advize_StumpsRegrow.StumpGrower:GetHoverText method is patched to show configurable hover");
		}
		return true;
	}

	public static MethodBase TargetMethod()
	{
		return target;
	}
}
