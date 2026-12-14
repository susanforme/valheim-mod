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

internal static class BeehivePatch
{
	internal static void Collect(Beehive __instance)
	{
		if (!AllInOne.Settings.StationRules || DeviceRules._enableBeehive.Value == Toggle.Off ||
			!__instance.m_nview || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner()) return;
		int level = __instance.GetHoneyLevel();
		if (level <= 0) return;
		var boxes = DeviceSupply.GetNearbyContainers(__instance.gameObject, DeviceRules._beehiveRadius.Value);
		if (boxes.TryStore(__instance.m_honeyItem, 1, DeviceRules._mustHave.Value == Toggle.On))
		{
			__instance.m_nview.GetZDO().Set(ZDOVars.s_level, level - 1);
			__instance.m_spawnEffect.Create(__instance.m_spawnPoint.position, Quaternion.identity);
		}
		else __instance.m_nview.InvokeRPC("RPC_Extract");
	}
}
