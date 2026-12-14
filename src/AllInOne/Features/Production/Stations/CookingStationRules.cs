// Device-specific processing adapted from LazyVikings. See Modules.md.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Stations;

internal static class CookingStationPatch
{
	internal static void Supply(CookingStation __instance)
	{
		if (!AllInOne.Settings.StationRules) return;
		if (__instance == null || __instance.m_nview == null || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner())
		{
			return;
		}
		Stopwatch gameObjectStopwatch = DeviceSupply.GetGameObjectStopwatch(__instance.gameObject);
		if (gameObjectStopwatch.IsRunning && gameObjectStopwatch.ElapsedMilliseconds < 1000)
		{
			return;
		}
		gameObjectStopwatch.Restart();
		float value = 0f;
		bool flag = false;
		bool flag2 = false;
		bool flag3 = false;
		switch (__instance.m_name)
		{
		case "$piece_cookingstation":
			if (DeviceRules._enableCookingStation.Value == Toggle.Off)
			{
				return;
			}
			value = DeviceRules._cookingStationRadius.Value;
			flag = DeviceRules._cookingStationIgnorePrivateAreaCheck.Value == Toggle.On;
			flag2 = DeviceRules._cookingStationAutomation.Value == Automation.Both || DeviceRules._cookingStationAutomation.Value == Automation.Fuel;
			flag3 = DeviceRules._cookingStationAutomation.Value == Automation.Both || DeviceRules._cookingStationAutomation.Value == Automation.Deposit;
			break;
		case "$piece_cookingstation_iron":
			if (DeviceRules._enableIronCookingStation.Value == Toggle.Off)
			{
				return;
			}
			value = DeviceRules._ironCookingStationIronRadius.Value;
			flag = DeviceRules._ironCookingStationIgnorePrivateAreaCheck.Value == Toggle.On;
			flag2 = DeviceRules._ironCookingStationIronAutomation.Value == Automation.Both || DeviceRules._ironCookingStationIronAutomation.Value == Automation.Fuel;
			flag3 = DeviceRules._ironCookingStationIronAutomation.Value == Automation.Both || DeviceRules._ironCookingStationIronAutomation.Value == Automation.Deposit;
			break;
		case "$piece_oven":
			if (DeviceRules._enableStoneOven.Value == Toggle.Off)
			{
				return;
			}
			value = DeviceRules._stoneOvenRadius.Value;
			flag = DeviceRules._stoneOvenIgnorePrivateAreaCheck.Value == Toggle.On;
			flag2 = DeviceRules._stoneOvenAutomation.Value == Automation.Both || DeviceRules._stoneOvenAutomation.Value == Automation.Fuel;
			flag3 = DeviceRules._stoneOvenAutomation.Value == Automation.Both || DeviceRules._stoneOvenAutomation.Value == Automation.Deposit;
			break;
		}
		int num = __instance.GetFreeSlot();
		int num2 = __instance.m_maxFuel - (int)Math.Ceiling(__instance.GetFuel());
		AllInOne.ProductionContainers sources = null;
		if (flag2)
		{
			if (__instance.m_useFuel && __instance.m_fuelItem && num2 > 0)
			{
				sources = DeviceSupply.GetNearbyContainers(__instance.gameObject, value, !flag);
				if (DeviceSupply.TakeFuel(sources, __instance.m_fuelItem)) __instance.m_nview.InvokeRPC("RPC_AddFuel");
			}
			if (num != -1 && !__instance.m_recordCrafter)
			{
				sources ??= DeviceSupply.GetNearbyContainers(__instance.gameObject, value, !flag);
				foreach (var box in sources.Boxes)
				foreach (var recipe in __instance.m_conversion)
				{
					if (recipe == null || !recipe.m_from || __instance.GetFreeSlot() < 0) continue;
					if (!sources.TryTake(box, recipe.m_from.m_itemData.m_shared.m_name, DeviceSupply.Reserve, out var cheated)) continue;
					__instance.m_nview.InvokeRPC("RPC_AddItem", recipe.m_from.gameObject.name, cheated);
					return;
				}
			}
		}
		if (!flag3 || __instance.m_recordCrafter)
		{
			return;
		}
		for (int k = 0; k < __instance.m_slots.Length; k++)
		{
			__instance.GetSlot(k, out var itemName, out var _, out var _, out var cheated);
			if (itemName != "" && __instance.IsItemDone(itemName))
			{
				GameObject output = ObjectDB.instance.GetItemPrefab(itemName);
				sources ??= DeviceSupply.GetNearbyContainers(__instance.gameObject, value, !flag);
				if (output && sources.TryStore(output.GetComponent<ItemDrop>(), 1,
					DeviceRules._mustHave.Value == Toggle.On, cheated))
				{
					__instance.SetSlot(k, "", 0f, CookingStation.Status.NotDone, cheated, 0L);
					__instance.m_nview.InvokeRPC(ZNetView.Everybody, "RPC_SetSlotVisual", k, "");
					__instance.m_pickEffector.Create(__instance.transform.position, __instance.transform.rotation);
				}
				else __instance.m_nview.InvokeRPC("RPC_RemoveDoneItem", __instance.m_slots[k].position, 1);
				break;
			}
		}
	}
}
