using System;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;

namespace VNEI.Patches;

internal static class ModCompat
{
	internal static void Init(Harmony harmony)
	{
		if (!Chainloader.PluginInfos.ContainsKey("org.lafchi.plugins.valheim_recycle")) return;
		var type = Type.GetType("ValheimRecycle.ValheimRecycle, ValheimRecycle");
		var method = type == null ? null : AccessTools.Method(type, "GetOrCreateRecycleTab");
		if (method != null)
			harmony.Patch(method, postfix: new HarmonyMethod(typeof(ModCompat), nameof(PositionRecycleTab)));
	}

	private static void PositionRecycleTab(GameObject __result)
	{
		if (Plugin.Active && __result) __result.transform.SetSiblingIndex(2);
	}
}
