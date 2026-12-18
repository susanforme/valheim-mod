// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch(typeof(Smelter), "Awake")]
internal static class Patch_Smelter_Awake_Production
{
	private static void Postfix(Smelter __instance)
	{
		Production.Apply(__instance);
	}
}

[HarmonyPatch(typeof(Smelter), "UpdateSmelter")]
internal static class Patch_Smelter_UpdateSmelter_Production
{
	private static MethodInfo _queueOre;

	private static void Prefix(Smelter __instance)
	{
		Production.Apply(__instance);
	}

	private static void Postfix(Smelter __instance, bool __runOriginal)
	{
		if (__runOriginal) Production.Schedule(__instance, true,
			Supply, Stations.SmelterPatch.Supply);
	}

	private static void Supply(Smelter station)
	{
		var view = station.m_nview;
		if (!Settings.Ready || !view || !view.IsValid() || !view.IsOwner()) return;
		var state = view.GetZDO();
		SmelterHold.Flush(station, state);
		ProductionContainers sources = null;
		if (Production.AutoLoad && AutomationRules.Allows(station, AutomationAction.Input))
			LoadInputs(station, state, ref sources);

		if (station.m_maxFuel <= 0 || !station.m_fuelItem || !AutomationRules.Allows(station, AutomationAction.Fuel)) return;
		bool fuelOnly = Production.AutoLoad && station.m_maxOre == 0;
		if (!fuelOnly && !(Production.AutoFuelSmelters && state.GetInt(ZDOVars.s_queued) > 0)) return;
		float fuel = state.GetFloat(ZDOVars.s_fuel);
		if (fuel + 1f > station.m_maxFuel) return;
		string name = station.m_fuelItem.m_itemData.m_shared.m_name;
		int reserve = fuelOnly ? Production.Reserve : Production.FuelReserve;
		sources ??= Production.Inputs(station);
		int added = 0;
		while (fuel + 1f <= station.m_maxFuel && added < 10 && sources.TryTake(name, reserve, out _))
		{
			fuel++;
			added++;
		}
		if (added == 0) return;
		state.Set(ZDOVars.s_fuel, fuel);
		if (fuelOnly) station.m_fuelAddedEffects.Create(station.transform.position, station.transform.rotation, station.transform);
	}

	private static void LoadInputs(Smelter s, ZDO zdo, ref ProductionContainers sources)
	{
		if (s.m_maxOre <= 0 || s.m_conversion == null)
		{
			return;
		}
		if (_queueOre == null)
		{
			_queueOre = AccessTools.Method(typeof(Smelter), "QueueOre", new Type[2]
			{
				typeof(string),
				typeof(bool)
			});
		}
		if (_queueOre == null)
		{
			return;
		}
		int num = zdo.GetInt(ZDOVars.s_queued);
		if (num >= s.m_maxOre)
		{
			return;
		}
		Vector3 position = s.transform.position;
		int reserve = Production.Reserve;
		int num2 = 0;
		var selected = zdo.GetString(SaveKeys.StationInput);
		foreach (Smelter.ItemConversion item in s.m_conversion)
		{
			if (item == null || item.m_from == null)
			{
				continue;
			}
			string name = item.m_from.gameObject.name;
			if ((string.IsNullOrEmpty(selected) || selected == name) && !StationFeed.IsRareWoodPrefab(name))
			{
				string name2 = item.m_from.m_itemData.m_shared.m_name;
				sources ??= Production.Inputs(s);
				while (num < s.m_maxOre && num2 < 10 && sources.TryTake(name2, reserve, out bool cheated))
				{
					_queueOre.Invoke(s, new object[2] { name, cheated });
					num++;
					num2++;
				}
				if (num >= s.m_maxOre || num2 >= 10)
				{
					break;
				}
			}
		}
		if (num2 > 0)
		{
			s.m_oreAddedEffects.Create(position, s.transform.rotation);
		}
	}
}
