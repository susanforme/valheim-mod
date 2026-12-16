using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using Vapok.Common.Abstractions;
using Vapok.Common.Managers;

namespace Vapok.Common.Tools;

internal static partial class BoneReorder
{
	private static bool applied;

	private static ILogIt? _log;

	public static void ApplyOnEquipmentChanged(Harmony harmony)
	{
		if (!AllInOne.Settings.Dedicated && !applied)
		{
			_log = LogManager.Log;
			harmony.PatchAll(typeof(BoneReorder));
			applied = true;
		}
	}

	public static bool IsReorderingEnabled()
	{
		return applied;
	}

	[HarmonyPatch(typeof(VisEquipment), "SetLegEquipped")]
	[HarmonyPostfix]
	private static void VisEquipmentOnSetLegEquiped(VisEquipment __instance, int hash, ref bool __result)
	{
		if (__result && __instance.m_legItemInstances != null)
		{
			ReorderBones(__instance, hash, __instance.m_legItemInstances);
		}
	}

	[HarmonyPatch(typeof(VisEquipment), "SetHelmetEquipped")]
	[HarmonyPostfix]
	private static void VisEquipmentOnSetHelmetEquiped(VisEquipment __instance, int hash, int hairHash, ref bool __result)
	{
		if (__result && __instance.m_helmetItemInstance != null)
		{
			ReorderBones(__instance, hash, new List<GameObject> { __instance.m_helmetItemInstance });
		}
	}

	[HarmonyPatch(typeof(VisEquipment), "SetChestEquipped")]
	[HarmonyPostfix]
	private static void VisEquipmentOnSetChestEquiped(VisEquipment __instance, int hash, ref bool __result)
	{
		if (__result && __instance.m_chestItemInstances != null)
		{
			ReorderBones(__instance, hash, __instance.m_chestItemInstances);
		}
	}

	[HarmonyPatch(typeof(VisEquipment), "SetShoulderEquipped")]
	[HarmonyPostfix]
	private static void VisEquipmentOnSetShoulderEquiped(VisEquipment __instance, int hash, int variant, ref bool __result)
	{
		if (__result && __instance.m_shoulderItemInstances != null)
		{
			ReorderBones(__instance, hash, __instance.m_shoulderItemInstances);
		}
	}

	[HarmonyPatch(typeof(VisEquipment), "SetUtilityEquipped")]
	[HarmonyPostfix]
	private static void VisEquipmentOnSetUtilityEquiped(VisEquipment __instance, int hash, ref bool __result)
	{
		if (__result && __instance.m_utilityItemInstances != null)
		{
			ReorderBones(__instance, hash, __instance.m_utilityItemInstances);
		}
	}

	private static void ReorderBones(VisEquipment visEquipment, int itemPrefabHash, List<GameObject> instancesToFix)
	{
		if (AllInOne.Settings.Dedicated || !(visEquipment != null) || !(ObjectDB.instance != null))
		{
			return;
		}
		try
		{
			Transform transform = visEquipment.transform.Find("Visual/Armature/Hips");
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(itemPrefabHash);
			if (!transform || !itemPrefab)
			{
				_log?.Debug($"Prefab missing components. Skipping {itemPrefab} {transform}");
				return;
			}
			ReorderSkins(itemPrefab.transform, instancesToFix, transform);
		}
		catch (Exception arg)
		{
			_log?.Debug($"Exception caught while reordering bones: {arg}");
		}
	}
}
