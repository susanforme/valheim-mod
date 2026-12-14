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
	private static AccessTools.FieldRef<Smelter, ZNetView> _nview;

	private static MethodInfo _queueOre;

	private static void Prefix(Smelter __instance)
	{
		Production.Apply(__instance);
	}

	private static void Postfix(Smelter __instance)
	{
		if (_nview == null)
		{
			_nview = AccessTools.FieldRefAccess<Smelter, ZNetView>("m_nview");
		}
		ZNetView zNetView = _nview(__instance);
		if (zNetView == null || !zNetView.IsValid() || !zNetView.IsOwner())
		{
			return;
		}
		ZDO zDO = zNetView.GetZDO();
		SmelterHold.Flush(__instance, zDO);
		if (Production.AutoLoad && AutomationRules.Allows(__instance, AutomationAction.Input))
		{
			LoadInputs(__instance, zDO);
		}
		if (Production.AutoLoad && AutomationRules.Allows(__instance, AutomationAction.Fuel))
		{
			LoadFuelOnly(__instance, zDO);
		}
		if (Production.AutoFuelSmelters && AutomationRules.Allows(__instance, AutomationAction.Fuel) && __instance.m_maxFuel > 0 && !(__instance.m_fuelItem == null) && zDO.GetInt(ZDOVars.s_queued) > 0)
		{
			float num = zDO.GetFloat(ZDOVars.s_fuel);
			string name = __instance.m_fuelItem.m_itemData.m_shared.m_name;
			Vector3 position = __instance.transform.position;
			int num2 = ((AllInOnePlugin.FuelReserve != null) ? Mathf.Max(0, AllInOnePlugin.FuelReserve.Value) : 0);
			int num3 = ((num2 > 0) ? Production.CountNearby(name, position) : int.MaxValue);
			int num4 = 0;
			while (num + 1f <= (float)__instance.m_maxFuel && num4 < 10 && num3 > num2 && Production.TakeOne(name, position))
			{
				num += 1f;
				num4++;
				num3--;
			}
			if (num4 > 0)
			{
				zDO.Set(ZDOVars.s_fuel, num);
			}
		}
	}

	private static void LoadFuelOnly(Smelter s, ZDO zdo)
	{
		if (s.m_maxOre != 0 || s.m_maxFuel <= 0 || s.m_fuelItem == null)
		{
			return;
		}
		float num = zdo.GetFloat(ZDOVars.s_fuel);
		if (!(num + 1f > (float)s.m_maxFuel))
		{
			string name = s.m_fuelItem.m_itemData.m_shared.m_name;
			Vector3 position = s.transform.position;
			int reserve = Production.Reserve;
			int num2 = Production.CountNearby(name, position);
			int num3 = 0;
			while (num + 1f <= (float)s.m_maxFuel && num3 < 10 && num2 > reserve && Production.TakeOne(name, position))
			{
				num += 1f;
				num3++;
				num2--;
			}
			if (num3 > 0)
			{
				zdo.Set(ZDOVars.s_fuel, num);
				s.m_fuelAddedEffects.Create(position, s.transform.rotation, s.transform);
			}
		}
	}

	private static void LoadInputs(Smelter s, ZDO zdo)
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
		foreach (Smelter.ItemConversion item in s.m_conversion)
		{
			if (item == null || item.m_from == null)
			{
				continue;
			}
			string name = item.m_from.gameObject.name;
			if (!StationFeed.IsRareWoodPrefab(name))
			{
				string name2 = item.m_from.m_itemData.m_shared.m_name;
				int num3 = Production.CountNearby(name2, position);
				while (num < s.m_maxOre && num2 < 10 && num3 > reserve && Production.TakeOne(name2, position))
				{
					_queueOre.Invoke(s, new object[2] { name, false });
					num++;
					num3--;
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
