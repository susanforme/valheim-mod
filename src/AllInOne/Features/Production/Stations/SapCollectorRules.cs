// Device-specific processing adapted from LazyVikings. See Modules.md.
using UnityEngine;

namespace AllInOne.Stations;

internal static class SapCollectorPatch
{
	internal static void Collect(SapCollector __instance)
	{
		if (!__instance || !DeviceSupply.CanRun(__instance.m_nview) || DeviceRules._enableSapCollector.Value == Toggle.Off) return;
		int level = __instance.GetLevel();
		if (level <= 0) return;

		if (LineDispatch.Enqueue(__instance.m_nview.GetZDO(), __instance.m_spawnItem, 1, false) ||
			DeviceSupply.GetNearbyContainers(__instance.gameObject, DeviceRules._sapcollectorRadius.Value)
				.TryStore(__instance.m_spawnItem, 1, DeviceRules._mustHave.Value == Toggle.On))
		{
			__instance.m_nview.GetZDO().Set(ZDOVars.s_level, level - 1);
			__instance.m_spawnEffect.Create(__instance.m_spawnPoint.position, Quaternion.identity);
		}
		else __instance.m_nview.InvokeRPC("RPC_Extract");
	}
}
