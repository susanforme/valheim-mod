// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class SapSpeed
{
	private static readonly Dictionary<SapCollector, float> Base = new Dictionary<SapCollector, float>();

	internal static void Reset()
	{
		foreach (var pair in Base)
			if (pair.Key) pair.Key.m_secPerUnit = pair.Value;
		Base.Clear();
	}

	internal static void Apply(SapCollector s)
	{
		if (s == null)
		{
			return;
		}
		if (!Base.TryGetValue(s, out var value))
		{
			value = s.m_secPerUnit;
			Base[s] = value;
			if (Base.Count > 256)
			{
				List<SapCollector> list = new List<SapCollector>();
				foreach (SapCollector key in Base.Keys)
				{
					if (key == null)
					{
						list.Add(key);
					}
				}
				foreach (SapCollector item in list)
				{
					Base.Remove(item);
				}
			}
		}
		s.m_secPerUnit = value / Production.Speed;
	}
}

[HarmonyPatch(typeof(SapCollector), "UpdateTick")]
internal static class Patch_SapCollector_UpdateTick_Speed
{
	private static void Prefix(SapCollector __instance)
	{
		SapSpeed.Apply(__instance);
	}
}

[HarmonyPatch(typeof(SapCollector), "UpdateTick")]
internal static class Patch_SapCollector_UpdateTick_Deposit
{
	private static AccessTools.FieldRef<SapCollector, ZNetView> _nview;

	private static void Postfix(SapCollector __instance, bool __runOriginal)
	{
		if (__runOriginal) Production.Schedule(__instance, Production.AutoDeposit,
			Collect, Stations.SapCollectorPatch.Collect);
	}

	private static void Collect(SapCollector __instance)
	{
		if (!Production.AutoDeposit || !AutomationRules.Allows(__instance, AutomationAction.Output) || __instance.m_spawnItem == null)
		{
			return;
		}
		if (_nview == null)
		{
			_nview = AccessTools.FieldRefAccess<SapCollector, ZNetView>("m_nview");
		}
		ZNetView zNetView = _nview(__instance);
		if (zNetView == null || !zNetView.IsValid() || !zNetView.IsOwner())
		{
			return;
		}
		ZDO zDO = zNetView.GetZDO();
		int num = zDO.GetInt(ZDOVars.s_level);
		if (num <= 0)
		{
			return;
		}
		int num2 = ((!(Game.instance != null)) ? 1 : Game.instance.ScaleDrops(__instance.m_spawnItem.m_itemData, 1));
		if (num2 > 0)
		{
			int num3 = Production.Deposit(__instance.m_spawnItem.gameObject, num * num2, __instance, num2);
			int num4 = Mathf.Min(num, num3 / num2);
			if (num4 > 0)
			{
				zDO.Set(ZDOVars.s_level, num - num4);
				zNetView.InvokeRPC(ZNetView.Everybody, "RPC_UpdateEffects");
			}
		}
	}
}
