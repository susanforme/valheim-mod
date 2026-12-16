using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.ItemKit;

[HarmonyPatch]
internal static class GenderSwitch
{
	[HarmonyPatch(typeof(VisEquipment), "AttachArmor")]
	[HarmonyPostfix]
	private static void Postfix(VisEquipment __instance, List<GameObject> __result)
	{
		if (__instance == null || __result == null)
		{
			return;
		}
		string text = ((__instance.GetModelIndex() == 0) ? "female" : "male");
		foreach (GameObject item in __result)
		{
			if (item == null)
			{
				continue;
			}
			for (int i = 0; i < item.transform.childCount; i++)
			{
				GameObject gameObject = item.transform.GetChild(i).gameObject;
				if (gameObject.name == text)
				{
					gameObject.SetActive(value: false);
				}
			}
		}
	}
}
