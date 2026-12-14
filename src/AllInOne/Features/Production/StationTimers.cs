// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class StationTimers
{
	internal static bool Enabled
	{
		get
		{
			if (AllInOnePlugin.ShowProductionTime != null)
			{
				return AllInOnePlugin.ShowProductionTime.Value;
			}
			return false;
		}
	}

	internal static string Format(double seconds)
	{
		int num = Mathf.Max(0, Mathf.CeilToInt((float)seconds));
		if (num >= 3600)
		{
			return $"{num / 3600}:{num / 60 % 60:00}:{num % 60:00}";
		}
		return $"{num / 60}:{num % 60:00}";
	}

	internal static string Line(double next, double all, int left)
	{
		if (left <= 1)
		{
			return Loc.F("time_done_in", "Done in {0}", Format(next));
		}
		return Loc.F("time_next_all", "Next in {0}, all in {1}", Format(next), Format(all));
	}

	internal static string HoneyLine(double next, double full, int missing)
	{
		if (missing <= 1)
		{
			return Loc.F("time_full_in", "Full in {0}", Format(next));
		}
		return Loc.F("time_next_full", "Next in {0}, full in {1}", Format(next), Format(full));
	}
}

[HarmonyPatch(typeof(Smelter), "OnHoverAddOre")]
internal static class Patch_Smelter_OnHoverAddOre_Time
{
	private static readonly AccessTools.FieldRef<Smelter, ZNetView> _nview = AccessTools.FieldRefAccess<Smelter, ZNetView>("m_nview");

	private static void Postfix(Smelter __instance, ref string __result)
	{
		if (!StationTimers.Enabled || __instance == null)
		{
			return;
		}
		ZNetView zNetView = _nview(__instance);
		if (zNetView == null || !zNetView.IsValid())
		{
			return;
		}
		ZDO zDO = zNetView.GetZDO();
		int num = zDO.GetInt(ZDOVars.s_queued);
		if (num > 0 && !(__instance.m_secPerProduct <= 0f) && __instance.IsActive())
		{
			float num2 = (__instance.m_windmill ? __instance.m_windmill.GetPowerOutput() : 1f);
			if (!(num2 <= 0.01f))
			{
				double num3 = __instance.m_secPerProduct / num2;
				double num4 = Math.Max(0.0, (__instance.m_secPerProduct - zDO.GetFloat(ZDOVars.s_bakeTimer)) / num2);
				double all = num4 + (double)(num - 1) * num3;
				__result = __result + "\n" + StationTimers.Line(num4, all, num);
			}
		}
	}
}

[HarmonyPatch(typeof(Fermenter), "GetHoverText")]
internal static class Patch_Fermenter_GetHoverText_Time
{
	private static readonly AccessTools.FieldRef<Fermenter, ZNetView> _nview = AccessTools.FieldRefAccess<Fermenter, ZNetView>("m_nview");

	private static readonly AccessTools.FieldRef<Fermenter, bool> _hasRoof = AccessTools.FieldRefAccess<Fermenter, bool>("m_hasRoof");

	private static readonly AccessTools.FieldRef<Fermenter, bool> _exposed = AccessTools.FieldRefAccess<Fermenter, bool>("m_exposed");

	private static void Postfix(Fermenter __instance, ref string __result)
	{
		if (!StationTimers.Enabled || __instance == null || ZNet.instance == null)
		{
			return;
		}
		ZNetView zNetView = _nview(__instance);
		if (zNetView == null || !zNetView.IsValid() || !_hasRoof(__instance) || _exposed(__instance) || !PrivateArea.CheckAccess(__instance.transform.position, 0f, flash: false))
		{
			return;
		}
		ZDO zDO = zNetView.GetZDO();
		if (string.IsNullOrEmpty(zDO.GetString(ZDOVars.s_content)))
		{
			return;
		}
		long num = zDO.GetLong(ZDOVars.s_startTime, 0L);
		if (num != 0L)
		{
			double num2 = (double)__instance.m_fermentationDuration - (ZNet.instance.GetTime() - new DateTime(num)).TotalSeconds;
			if (!(num2 <= 0.0))
			{
				__result = __result + "\n" + StationTimers.Line(num2, num2, 1);
			}
		}
	}
}

[HarmonyPatch(typeof(Beehive), "GetHoverText")]
internal static class Patch_Beehive_GetHoverText_Time
{
	private static readonly AccessTools.FieldRef<Beehive, ZNetView> _nview = AccessTools.FieldRefAccess<Beehive, ZNetView>("m_nview");

	private static readonly Func<Beehive, bool> _checkBiome = AccessTools.MethodDelegate<Func<Beehive, bool>>(AccessTools.Method(typeof(Beehive), "CheckBiome"));

	private static readonly Func<Beehive, bool> _haveFreeSpace = AccessTools.MethodDelegate<Func<Beehive, bool>>(AccessTools.Method(typeof(Beehive), "HaveFreeSpace"));

	private static void Postfix(Beehive __instance, ref string __result)
	{
		if (!StationTimers.Enabled || __instance == null || ZNet.instance == null)
		{
			return;
		}
		ZNetView zNetView = _nview(__instance);
		if (zNetView == null || !zNetView.IsValid() || __instance.m_secPerUnit <= 0f || !PrivateArea.CheckAccess(__instance.transform.position, 0f, flash: false))
		{
			return;
		}
		ZDO zDO = zNetView.GetZDO();
		int num = zDO.GetInt(ZDOVars.s_level);
		int num2 = __instance.m_maxHoney - num;
		if (num2 > 0 && _checkBiome(__instance) && _haveFreeSpace(__instance))
		{
			double num3 = zDO.GetFloat(ZDOVars.s_product);
			long num4 = zDO.GetLong(ZDOVars.s_lastTime, 0L);
			if (num4 > 0)
			{
				num3 += Math.Max(0.0, (ZNet.instance.GetTime() - new DateTime(num4)).TotalSeconds);
			}
			double num5 = Math.Max(0.0, (double)__instance.m_secPerUnit - num3);
			double full = num5 + (double)(num2 - 1) * (double)__instance.m_secPerUnit;
			__result = __result + "\n" + StationTimers.HoneyLine(num5, full, num2);
		}
	}
}
