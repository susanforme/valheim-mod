// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using HarmonyLib;

namespace AllInOne;

internal static class InfoTooltips
{
	internal static bool Crops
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

	internal static bool Stations => StationTimers.Enabled;

	internal static bool Tames
	{
		get
		{
			if (AllInOnePlugin.ShowTameInfo != null)
			{
				return AllInOnePlugin.ShowTameInfo.Value;
			}
			return false;
		}
	}

	internal static bool Chests
	{
		get
		{
			if (AllInOnePlugin.ShowChestSlots != null)
			{
				return AllInOnePlugin.ShowChestSlots.Value;
			}
			return false;
		}
	}

	internal static double Now()
	{
		if (!(ZNet.instance != null))
		{
			return 0.0;
		}
		return ZNet.instance.GetTimeSeconds();
	}

	internal static double SecondsSince(long ticks)
	{
		if (ZNet.instance == null || ticks <= 0)
		{
			return 0.0;
		}
		return Math.Max(0.0, (ZNet.instance.GetTime() - new DateTime(ticks)).TotalSeconds);
	}
}

[HarmonyPatch(typeof(Plant), "GetHoverText")]
internal static class Patch_Plant_GetHoverText_Time
{
	private static readonly Func<Plant, float> _growTime = AccessTools.MethodDelegate<Func<Plant, float>>(AccessTools.Method(typeof(Plant), "GetGrowTime"));

	private static readonly Func<Plant, double> _sincePlanted = AccessTools.MethodDelegate<Func<Plant, double>>(AccessTools.Method(typeof(Plant), "TimeSincePlanted"));

	private static readonly AccessTools.FieldRef<Plant, ZNetView> _nview = AccessTools.FieldRefAccess<Plant, ZNetView>("m_nview");

	private static void Postfix(Plant __instance, ref string __result)
	{
		if (InfoTooltips.Crops && !(__instance == null) && !(ZNet.instance == null) && !string.IsNullOrEmpty(__result) && __instance.GetStatus() == Plant.Status.Healthy)
		{
			ZNetView zNetView = _nview(__instance);
			if (!(zNetView == null) && zNetView.IsValid())
			{
				double num = (double)_growTime(__instance) - _sincePlanted(__instance);
				__result = __result + "\n" + ((num <= 0.0) ? Loc.T("grows_soon", "Grows soon") : Loc.F("grows_in", "Grows in {0}", StationTimers.Format(num)));
			}
		}
	}
}

[HarmonyPatch(typeof(CookingStation), "HoverText")]
internal static class Patch_CookingStation_HoverText_Time
{
	private static readonly AccessTools.FieldRef<CookingStation, ZNetView> _nview = AccessTools.FieldRefAccess<CookingStation, ZNetView>("m_nview");

	private static readonly Func<CookingStation, bool> _fireLit = AccessTools.MethodDelegate<Func<CookingStation, bool>>(AccessTools.Method(typeof(CookingStation), "IsFireLit"));

	private static readonly Func<CookingStation, float> _fuel = AccessTools.MethodDelegate<Func<CookingStation, float>>(AccessTools.Method(typeof(CookingStation), "GetFuel"));

	private static readonly Func<CookingStation, string, CookingStation.ItemConversion> _conversion = AccessTools.MethodDelegate<Func<CookingStation, string, CookingStation.ItemConversion>>(AccessTools.Method(typeof(CookingStation), "GetItemConversion", new Type[1] { typeof(string) }));

	private static void Postfix(CookingStation __instance, ref string __result)
	{
		if (!InfoTooltips.Stations || __instance == null || __instance.m_slots == null)
		{
			return;
		}
		ZNetView zNetView = _nview(__instance);
		if (zNetView == null || !zNetView.IsValid() || ((!__instance.m_requireFire || !_fireLit(__instance)) && (!__instance.m_useFuel || !(_fuel(__instance) > 0f))))
		{
			return;
		}
		ZDO zDO = zNetView.GetZDO();
		double num = double.MaxValue;
		double num2 = double.MaxValue;
		for (int i = 0; i < __instance.m_slots.Length; i++)
		{
			string text = zDO.GetString("slot" + i);
			if (string.IsNullOrEmpty(text))
			{
				continue;
			}
			CookingStation.ItemConversion itemConversion = _conversion(__instance, text);
			if (itemConversion == null)
			{
				continue;
			}
			float num3 = zDO.GetFloat("slot" + i);
			switch (zDO.GetInt("slotstatus" + i))
			{
			case 0:
				num = Math.Min(num, itemConversion.m_cookTime - num3);
				break;
			case 1:
				if (__instance.m_canOvercookItems)
				{
					num2 = Math.Min(num2, itemConversion.m_cookTime * 2f - num3);
				}
				break;
			}
		}
		if (num < double.MaxValue)
		{
			__result = __result + "\n" + Loc.F("time_done_in", "Done in {0}", StationTimers.Format(num));
		}
		if (num2 < double.MaxValue)
		{
			__result = __result + "\n" + Loc.F("time_burns_in", "Burns in {0}", StationTimers.Format(num2));
		}
	}
}

[HarmonyPatch(typeof(SapCollector), "GetHoverText")]
internal static class Patch_SapCollector_GetHoverText_Time
{
	private static readonly AccessTools.FieldRef<SapCollector, ZNetView> _nview = AccessTools.FieldRefAccess<SapCollector, ZNetView>("m_nview");

	private static readonly AccessTools.FieldRef<SapCollector, ResourceRoot> _root = AccessTools.FieldRefAccess<SapCollector, ResourceRoot>("m_root");

	private static void Postfix(SapCollector __instance, ref string __result)
	{
		if (!InfoTooltips.Stations || __instance == null || __instance.m_secPerUnit <= 0f)
		{
			return;
		}
		SapSpeed.Apply(__instance);
		ZNetView zNetView = _nview(__instance);
		ResourceRoot resourceRoot = _root(__instance);
		if (!(zNetView == null) && zNetView.IsValid() && !(resourceRoot == null) && resourceRoot.CanDrain(1f) && PrivateArea.CheckAccess(__instance.transform.position, 0f, flash: false))
		{
			ZDO zDO = zNetView.GetZDO();
			int num = __instance.m_maxLevel - zDO.GetInt(ZDOVars.s_level);
			if (num > 0)
			{
				double num2 = (double)zDO.GetFloat(ZDOVars.s_product) + InfoTooltips.SecondsSince(zDO.GetLong(ZDOVars.s_lastTime, 0L));
				double num3 = Math.Max(0.0, (double)__instance.m_secPerUnit - num2);
				double full = num3 + (double)(num - 1) * (double)__instance.m_secPerUnit;
				__result = __result + "\n" + StationTimers.HoneyLine(num3, full, num);
			}
		}
	}
}

[HarmonyPatch(typeof(Tameable), "GetHoverText")]
internal static class Patch_Tameable_GetHoverText_Info
{
	private static readonly AccessTools.FieldRef<Tameable, ZNetView> _nview = AccessTools.FieldRefAccess<Tameable, ZNetView>("m_nview");

	private static readonly Func<Tameable, int> _tameness = AccessTools.MethodDelegate<Func<Tameable, int>>(AccessTools.Method(typeof(Tameable), "GetTameness"));

	private static readonly Func<Tameable, float> _remaining = AccessTools.MethodDelegate<Func<Tameable, float>>(AccessTools.Method(typeof(Tameable), "GetRemainingTime"));

	private static void Postfix(Tameable __instance, ref string __result)
	{
		if (!InfoTooltips.Tames || __instance == null || ZNet.instance == null || string.IsNullOrEmpty(__result))
		{
			return;
		}
		ZNetView zNetView = _nview(__instance);
		if (zNetView == null || !zNetView.IsValid())
		{
			return;
		}
		ZDO zDO = zNetView.GetZDO();
		bool flag = __instance.IsTamed();
		if (!flag && _tameness(__instance) <= 0)
		{
			return;
		}
		long num = zDO.GetLong(ZDOVars.s_tameLastFeeding, 0L);
		double num2 = ((num > 0) ? ((double)__instance.m_fedDuration - InfoTooltips.SecondsSince(num)) : (-1.0));
		if (num2 > 0.0)
		{
			__result = __result + "\n" + Loc.F("tame_fed_for", "Full for {0}", StationTimers.Format(num2));
		}
		if (!flag && num2 > 0.0)
		{
			__result = __result + "\n" + Loc.F("tame_tamed_in", "Tamed in {0}", StationTimers.Format(_remaining(__instance)));
		}
		Growup component = __instance.GetComponent<Growup>();
		BaseAI component2 = __instance.GetComponent<BaseAI>();
		if (component != null && component2 != null)
		{
			double num3 = (double)component.m_growTime - component2.GetTimeSinceSpawned().TotalSeconds;
			if (num3 > 0.0)
			{
				__result = __result + "\n" + Loc.F("tame_grows_up_in", "Grows up in {0}", StationTimers.Format(num3));
			}
		}
	}
}

[HarmonyPatch(typeof(EggGrow), "GetHoverText")]
internal static class Patch_EggGrow_GetHoverText_Time
{
	private static readonly AccessTools.FieldRef<EggGrow, ZNetView> _nview = AccessTools.FieldRefAccess<EggGrow, ZNetView>("m_nview");

	private static void Postfix(EggGrow __instance, ref string __result)
	{
		if (!InfoTooltips.Tames || __instance == null || ZNet.instance == null || string.IsNullOrEmpty(__result))
		{
			return;
		}
		ZNetView zNetView = _nview(__instance);
		if (zNetView == null || !zNetView.IsValid())
		{
			return;
		}
		float num = zNetView.GetZDO().GetFloat(ZDOVars.s_growStart);
		if (!(num <= 0f))
		{
			double num2 = (double)(num + __instance.m_growTime) - InfoTooltips.Now();
			if (!(num2 <= 0.0))
			{
				__result = __result + "\n" + Loc.F("egg_hatches_in", "Hatches in {0}", StationTimers.Format(num2));
			}
		}
	}
}

[HarmonyPatch(typeof(Container), "GetHoverText")]
internal static class Patch_Container_GetHoverText_Slots
{
	private static void Postfix(Container __instance, ref string __result)
	{
		if (!InfoTooltips.Chests || __instance == null || string.IsNullOrEmpty(__result) || (__instance.m_checkGuardStone && !PrivateArea.CheckAccess(__instance.transform.position, 0f, flash: false)))
		{
			return;
		}
		Inventory inventory = __instance.GetInventory();
		if (inventory != null)
		{
			int num = inventory.GetWidth() * inventory.GetHeight();
			if (num > 0)
			{
				string text = " [" + inventory.GetAllItems().Count + "/" + num + "]";
				int num2 = __result.IndexOf('\n');
				__result = ((num2 < 0) ? (__result + text) : (__result.Substring(0, num2) + text + __result.Substring(num2)));
			}
		}
	}
}
