using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Armor;

[HarmonyPatch(typeof(VisEquipment), "AttachArmor")]
internal static class FrostboundWarlordSkinQuality
{
	[HarmonyPostfix]
	private static void Postfix(VisEquipment __instance, int itemHash, List<GameObject> __result)
	{
		if (__instance == null || __instance.m_bodyModel == null || __result == null || ObjectDB.instance == null)
		{
			return;
		}
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(itemHash);
		if (itemPrefab == null || !itemPrefab.name.StartsWith("IT_FrostboundWarlord", StringComparison.Ordinal))
		{
			return;
		}
		foreach (GameObject item in __result)
		{
			if (!(item == null))
			{
				SkinnedMeshRenderer[] componentsInChildren = item.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					componentsInChildren[i].quality = __instance.m_bodyModel.quality;
				}
				FrostboundArticulation.Attach(__instance.m_bodyModel, item);
			}
		}
	}
}
