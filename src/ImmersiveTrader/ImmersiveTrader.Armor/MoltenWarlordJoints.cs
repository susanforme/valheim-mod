using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Armor;

[HarmonyPatch(typeof(VisEquipment), "AttachArmor")]
internal static class MoltenWarlordJoints
{
	[HarmonyPostfix]
	private static void Postfix(VisEquipment __instance, int itemHash, List<GameObject> __result)
	{
		if (__instance == null || __instance.m_bodyModel == null || __result == null || ObjectDB.instance == null)
		{
			return;
		}
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(itemHash);
		if (itemPrefab == null || !itemPrefab.name.StartsWith("IT_MoltenWarlord", StringComparison.Ordinal))
		{
			return;
		}
		foreach (GameObject item in __result)
		{
			if (!(item == null))
			{
				MoltenArticulation.Attach(__instance.m_bodyModel, item);
			}
		}
	}
}
