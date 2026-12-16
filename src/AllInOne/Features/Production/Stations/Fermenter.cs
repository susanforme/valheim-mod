// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch(typeof(Fermenter), "Awake")]
internal static class Patch_Fermenter_Awake_Production
{
	private static void Postfix(Fermenter __instance)
	{
		Production.Apply(__instance);
	}
}

[HarmonyPatch(typeof(Fermenter), "SlowUpdate")]
internal static class Patch_Fermenter_SlowUpdate_Production
{
	private static AccessTools.FieldRef<Fermenter, ZNetView> _nview;

	private static MethodInfo _status;

	private static MethodInfo _conversion;

	private static AccessTools.FieldRef<Fermenter, bool> _hasRoof;

	private static AccessTools.FieldRef<Fermenter, bool> _exposed;

	private static readonly Dictionary<Fermenter, float> _nextLoad = new Dictionary<Fermenter, float>();

	internal static void Reset() => _nextLoad.Clear();

	private static void Prefix(Fermenter __instance)
	{
		Production.Apply(__instance);
	}

	private static void Postfix(Fermenter __instance, bool __runOriginal)
	{
		if (__runOriginal) Production.Schedule(__instance, Production.AutoLoad || Production.AutoDeposit,
			Supply, Stations.FermenterPatch.Supply);
	}

	private static void Supply(Fermenter __instance)
	{
		bool flag = Production.AutoDeposit && AutomationRules.Allows(__instance, AutomationAction.Output);
		bool flag2 = Production.AutoLoad && AutomationRules.Allows(__instance, AutomationAction.Input);
		if (!flag && !flag2)
		{
			return;
		}
		if (_nview == null)
		{
			_nview = AccessTools.FieldRefAccess<Fermenter, ZNetView>("m_nview");
			_hasRoof = AccessTools.FieldRefAccess<Fermenter, bool>("m_hasRoof");
			_exposed = AccessTools.FieldRefAccess<Fermenter, bool>("m_exposed");
			_status = AccessTools.Method(typeof(Fermenter), "GetStatus");
			_conversion = AccessTools.Method(typeof(Fermenter), "GetItemConversion", new Type[1] { typeof(int) });
		}
		if (_status == null || _conversion == null)
		{
			return;
		}
		ZNetView zNetView = _nview(__instance);
		if (!(zNetView == null) && zNetView.IsValid() && zNetView.IsOwner())
		{
			if (flag && Convert.ToInt32(_status.Invoke(__instance, null)) == 3)
			{
				Tap(__instance, zNetView.GetZDO());
			}
			if (flag2 && zNetView.GetZDO().GetInt(ZDOVars.s_content) == 0)
			{
				Load(__instance, zNetView.GetZDO());
			}
		}
	}

	private static void Load(Fermenter f, ZDO zdo)
	{
		if (f.m_conversion == null || _hasRoof == null || _exposed == null || !_hasRoof(f) || _exposed(f) || (_nextLoad.TryGetValue(f, out var value) && Time.time < value))
		{
			return;
		}
		_nextLoad[f] = Time.time + 10f;
		if (_nextLoad.Count > 64)
		{
			List<Fermenter> list = new List<Fermenter>();
			foreach (Fermenter key in _nextLoad.Keys)
			{
				if (key == null)
				{
					list.Add(key);
				}
			}
			foreach (Fermenter item in list)
			{
				_nextLoad.Remove(item);
			}
		}
		Vector3 position = f.transform.position;
		var sources = Production.Inputs(f);
		foreach (Fermenter.ItemConversion item2 in f.m_conversion)
		{
			if (item2 != null && !(item2.m_from == null) && sources.TryTake(item2.m_from.m_itemData.m_shared.m_name, Production.Reserve, out bool cheated))
			{
				zdo.Set(ZDOVars.s_content, item2.m_from.gameObject.name.GetStableHashCode());
				zdo.Set(ZDOVars.s_startTime, ZNet.instance.GetTime().Ticks);
				zdo.Set(ZDOVars.s_cheatedQueued, cheated);
				_nextLoad.Remove(f);
				f.m_addedEffects.Create(position, f.transform.rotation);
				break;
			}
		}
	}

	private static void Tap(Fermenter __instance, ZDO zdo)
	{
		int num = zdo.GetInt(ZDOVars.s_content);
		if (!(_conversion.Invoke(__instance, new object[1] { num }) is Fermenter.ItemConversion itemConversion) || itemConversion.m_to == null || itemConversion.m_producedItems <= 0)
		{
			return;
		}
		bool cheated = ProductionContainers.OutputCheated(zdo, zdo.GetBool(ZDOVars.s_cheatedQueued));
		int num2 = Production.Deposit(itemConversion.m_to.gameObject, itemConversion.m_producedItems, __instance, out _, cheated: cheated);
		if (num2 > 0)
		{
			for (int i = num2; i < itemConversion.m_producedItems; i++)
			{
				Vector3 position = __instance.m_outputPoint.position + Vector3.up * 0.3f;
				var drop = UnityEngine.Object.Instantiate(itemConversion.m_to, position, Quaternion.identity);
				ItemDrop.OnCreateNew(drop, cheated);
			}
			__instance.m_tapEffects.Create(__instance.transform.position, __instance.transform.rotation);
			zdo.Set(ZDOVars.s_content, 0);
			zdo.Set(ZDOVars.s_startTime, 0L);
			zdo.Set(ZDOVars.s_cheatedQueued, value: false);
		}
	}
}
