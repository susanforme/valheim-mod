// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class PickableRegrow
{
	private static readonly AccessTools.FieldRef<Pickable, ZNetView> _nview = AccessTools.FieldRefAccess<Pickable, ZNetView>("m_nview");

	internal static float Scale
	{
		get
		{
			if (AllInOnePlugin.PickableRegrowPercent == null)
			{
				return 1f;
			}
			return Mathf.Clamp(AllInOnePlugin.PickableRegrowPercent.Value, 10f, 300f) / 100f;
		}
	}

	internal static bool ShowTime
	{
		get
		{
			if (AllInOnePlugin.ShowRegrowTime != null)
			{
				return AllInOnePlugin.ShowRegrowTime.Value;
			}
			return false;
		}
	}

	internal static string Remaining(Pickable p)
	{
		if (p == null || p.m_respawnTimeMinutes <= 0f || !p.GetPicked() || p.GetEnabled != 1)
		{
			return null;
		}
		if (ZNet.instance == null)
		{
			return null;
		}
		ZNetView zNetView = _nview(p);
		if (zNetView == null || !zNetView.IsValid())
		{
			return null;
		}
		long num = zNetView.GetZDO().GetLong(ZDOVars.s_pickedTime, 0L);
		if (num <= 1)
		{
			return null;
		}
		double totalMinutes = (ZNet.instance.GetTime() - new DateTime(num)).TotalMinutes;
		double num2 = (double)(p.m_respawnTimeMinutes * Scale) - totalMinutes;
		if (num2 <= 0.0)
		{
			return Loc.T("regrows_soon", "Grows back soon");
		}
		int num3 = Mathf.CeilToInt((float)num2);
		if (num3 < 60)
		{
			return Loc.F("regrows_in_min", "Grows back in {0} min", num3);
		}
		return Loc.F("regrows_in_hm", "Grows back in {0} h {1} min", num3 / 60, num3 % 60);
	}
}

[HarmonyPatch(typeof(Pickable), "ShouldRespawn")]
internal static class Patch_Pickable_ShouldRespawn
{
	private static void Prefix(Pickable __instance, out float __state)
	{
		__state = __instance.m_respawnTimeMinutes;
		float scale = PickableRegrow.Scale;
		if (Mathf.Abs(scale - 1f) > 0.001f)
		{
			__instance.m_respawnTimeMinutes *= scale;
		}
	}

	private static void Finalizer(Pickable __instance, float __state)
	{
		__instance.m_respawnTimeMinutes = __state;
	}
}

[HarmonyPatch(typeof(Pickable), "GetHoverText")]
internal static class Patch_Pickable_GetHoverText_Regrow
{
	private static void Postfix(Pickable __instance, ref string __result)
	{
		if (PickableRegrow.ShowTime && string.IsNullOrEmpty(__result) && Localization.instance != null)
		{
			string text = PickableRegrow.Remaining(__instance);
			if (text != null)
			{
				__result = Localization.instance.Localize(__instance.GetHoverName()) + "\n" + text;
			}
		}
	}
}
