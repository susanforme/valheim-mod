// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class CookingSpeed
{
	private static readonly Dictionary<CookingStation, float[]> Base = new Dictionary<CookingStation, float[]>();

	internal static void Reset()
	{
		foreach (var pair in Base)
		{
			if (!pair.Key || pair.Key.m_conversion == null || pair.Key.m_conversion.Count != pair.Value.Length) continue;
			for (int i = 0; i < pair.Value.Length; i++)
				if (pair.Key.m_conversion[i] != null) pair.Key.m_conversion[i].m_cookTime = pair.Value[i];
		}
		Base.Clear();
	}

	internal static void Apply(CookingStation c)
	{
		if (c == null || c.m_conversion == null)
		{
			return;
		}
		if (!Base.TryGetValue(c, out var value) || value.Length != c.m_conversion.Count)
		{
			value = new float[c.m_conversion.Count];
			for (int i = 0; i < value.Length; i++)
			{
				value[i] = ((c.m_conversion[i] != null) ? c.m_conversion[i].m_cookTime : 0f);
			}
			Base[c] = value;
			if (Base.Count > 64)
			{
				List<CookingStation> list = new List<CookingStation>();
				foreach (CookingStation key in Base.Keys)
				{
					if (key == null)
					{
						list.Add(key);
					}
				}
				foreach (CookingStation item in list)
				{
					Base.Remove(item);
				}
			}
		}
		float speed = Production.Speed;
		for (int j = 0; j < value.Length; j++)
		{
			if (c.m_conversion[j] != null)
			{
				c.m_conversion[j].m_cookTime = value[j] / speed;
			}
		}
	}
}

[HarmonyPatch(typeof(CookingStation), "Awake")]
internal static class Patch_CookingStation_Awake_Speed
{
	private static void Postfix(CookingStation __instance)
	{
		CookingSpeed.Apply(__instance);
	}
}

[HarmonyPatch(typeof(CookingStation), "UpdateCooking")]
internal static class Patch_CookingStation_UpdateCooking_Speed
{
	private static void Prefix(CookingStation __instance)
	{
		CookingSpeed.Apply(__instance);
	}
}

[HarmonyPatch(typeof(CookingStation), "UpdateCooking")]
internal static class Patch_CookingStation_UpdateCooking_Auto
{
	private static AccessTools.FieldRef<CookingStation, ZNetView> _nview;

	private static MethodInfo _isFireLit;

	private static void Postfix(CookingStation __instance, bool __runOriginal)
	{
		if (__runOriginal) Production.Schedule(__instance, Production.AutoLoad || Production.AutoDeposit || Production.AutoFuel,
			Supply, Stations.CookingStationPatch.Supply);
	}

	private static void Supply(CookingStation __instance)
	{
		if ((AllInOnePlugin.AutoCooking != null && !AllInOnePlugin.AutoCooking.Value) || (!Production.AutoDeposit && !Production.AutoLoad && !Production.AutoFuel) || __instance.m_slots == null || __instance.m_slots.Length == 0)
		{
			return;
		}
		if (_nview == null)
		{
			_nview = AccessTools.FieldRefAccess<CookingStation, ZNetView>("m_nview");
			_isFireLit = AccessTools.Method(typeof(CookingStation), "IsFireLit");
		}
		ZNetView zNetView = _nview(__instance);
		if (!(zNetView == null) && zNetView.IsValid() && zNetView.IsOwner())
		{
			ZDO zDO = zNetView.GetZDO();
			Vector3 position = __instance.transform.position;
			bool recordCrafter = __instance.m_recordCrafter;
			ProductionContainers sources = null;
			bool flag = Production.AutoDeposit && !recordCrafter && AutomationRules.Allows(__instance, AutomationAction.Output);
			if (flag)
			{
				TakeDone(__instance, zNetView, zDO, Player.IsPlayerInRange(position, 3f));
			}
			if (Production.AutoLoad && !recordCrafter && AutomationRules.Allows(__instance, AutomationAction.Input) && (flag || !__instance.m_canOvercookItems))
			{
				Load(__instance, zNetView, zDO, ref sources);
			}
			if (Production.AutoFuel && AutomationRules.Allows(__instance, AutomationAction.Fuel))
			{
				Refuel(__instance, zDO, ref sources);
			}
		}
	}

	private static void TakeDone(CookingStation c, ZNetView nview, ZDO zdo, bool someoneNear)
	{
		for (int i = 0; i < c.m_slots.Length; i++)
		{
			string text = zdo.GetString("slot" + i);
			if (!(text == "") && IsDone(c, text) && (!someoneNear || AboutToBurn(c, zdo, i, text)))
			{
				GameObject gameObject = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(text) : null);
				if (!(gameObject == null) && Production.Deposit(gameObject, 1, c, out _, cheated: zdo.GetBool(ZDOVars.s_cheatedQueued + i)) > 0)
				{
					Clear(zdo, i);
					nview.InvokeRPC(ZNetView.Everybody, "RPC_SetSlotVisual", i, "");
					c.m_pickEffector.Create(c.m_slots[i].position, Quaternion.identity);
				}
			}
		}
	}

	private static bool Burning(CookingStation c, ZDO zdo, ref ProductionContainers sources)
	{
		if (c.m_requireFire && _isFireLit != null && (bool)_isFireLit.Invoke(c, null))
		{
			return true;
		}
		if (!c.m_useFuel || c.m_fuelItem == null)
		{
			return false;
		}
		if (zdo.GetFloat(ZDOVars.s_fuel) > 0f)
		{
			return true;
		}
		if (Production.AutoFuel && AutomationRules.Allows(c, AutomationAction.Fuel))
		{
			sources ??= Production.Inputs(c);
			return sources.HasAtLeast(c.m_fuelItem.m_itemData.m_shared.m_name, Production.FuelReserve + 1);
		}
		return false;
	}

	private static void Load(CookingStation c, ZNetView nview, ZDO zdo, ref ProductionContainers sources)
	{
		if (c.m_conversion == null || c.m_conversion.Count == 0)
		{
			return;
		}
		int num = FreeSlot(c, zdo);
		if (num < 0 || !Burning(c, zdo, ref sources))
		{
			return;
		}
		foreach (CookingStation.ItemConversion item in c.m_conversion)
		{
			if (item == null || item.m_from == null)
			{
				continue;
			}
			string name = item.m_from.m_itemData.m_shared.m_name;
			string name2 = item.m_from.gameObject.name;
			int num2 = ((AllInOnePlugin.CookingReserve != null) ? Mathf.Max(0, AllInOnePlugin.CookingReserve.Value) : 0);
			sources ??= Production.Inputs(c);
			while (num >= 0 && sources.TryTake(name, num2, out bool cheated))
			{
				zdo.Set("slot" + num, name2);
				zdo.Set("slot" + num, 0f);
				zdo.Set("slotstatus" + num, 0);
				zdo.Set(ZDOVars.s_cheatedQueued + num, cheated);
				nview.InvokeRPC(ZNetView.Everybody, "RPC_SetSlotVisual", num, name2);
				c.m_addEffect.Create(c.m_slots[num].position, Quaternion.identity);
				num = FreeSlot(c, zdo);
			}
			if (num < 0)
			{
				break;
			}
		}
	}

	private static void Refuel(CookingStation c, ZDO zdo, ref ProductionContainers sources)
	{
		if (c.m_useFuel && !(c.m_fuelItem == null) && c.m_maxFuel > 0 && HaveRaw(c, zdo))
		{
			string name = c.m_fuelItem.m_itemData.m_shared.m_name;
			float num = zdo.GetFloat(ZDOVars.s_fuel);
			if (num + 1 > c.m_maxFuel) return;
			sources ??= Production.Inputs(c);
			int num2 = 0;
			while (num <= (float)(c.m_maxFuel - 1) && num2 < 10 && sources.TryTake(name, Production.FuelReserve, out _))
			{
				num += 1f;
				num2++;
			}
			if (num2 > 0)
			{
				zdo.Set(ZDOVars.s_fuel, num);
			}
		}
	}

	private static bool HaveRaw(CookingStation c, ZDO zdo)
	{
		for (int i = 0; i < c.m_slots.Length; i++)
		{
			string text = zdo.GetString("slot" + i);
			if (text != "" && !IsDone(c, text))
			{
				return true;
			}
		}
		return false;
	}

	private static bool AboutToBurn(CookingStation c, ZDO zdo, int slot, string name)
	{
		if (!c.m_canOvercookItems)
		{
			return false;
		}
		if (c.m_overCookedItem != null && name == c.m_overCookedItem.name)
		{
			return true;
		}
		float num = zdo.GetFloat("slot" + slot);
		foreach (CookingStation.ItemConversion item in c.m_conversion)
		{
			if (item != null && item.m_to != null && item.m_to.name == name)
			{
				return num >= item.m_cookTime * 1.5f;
			}
		}
		return false;
	}

	private static bool IsDone(CookingStation c, string name)
	{
		if (c.m_overCookedItem != null && name == c.m_overCookedItem.name)
		{
			return true;
		}
		if (c.m_conversion == null)
		{
			return false;
		}
		foreach (CookingStation.ItemConversion item in c.m_conversion)
		{
			if (item != null && item.m_to != null && item.m_to.name == name)
			{
				return true;
			}
		}
		return false;
	}

	private static int FreeSlot(CookingStation c, ZDO zdo)
	{
		for (int i = 0; i < c.m_slots.Length; i++)
		{
			if (zdo.GetString("slot" + i) == "")
			{
				return i;
			}
		}
		return -1;
	}

	private static void Clear(ZDO zdo, int i)
	{
		zdo.Set("slot" + i, "");
		zdo.Set("slot" + i, 0f);
		zdo.Set("slotstatus" + i, 0);
		zdo.Set(ZDOVars.s_cheatedQueued + i, value: false);
	}
}
