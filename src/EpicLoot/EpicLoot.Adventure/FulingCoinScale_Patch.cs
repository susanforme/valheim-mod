using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.Adventure;

[HarmonyPatch(typeof(CharacterDrop), "GenerateDropList")]
public static class FulingCoinScale_Patch
{
	public static void Postfix(CharacterDrop __instance, ref List<KeyValuePair<GameObject, int>> __result)
	{
		if (CreatureLootGate.IsCancelled(__instance))
		{
			return;
		}
		for (int i = 0; i < __result.Count; i++)
		{
			KeyValuePair<GameObject, int> keyValuePair = __result[i];
			if (keyValuePair.Key.name == "Coins")
			{
				__result.RemoveAt(i);
				float f = (float)keyValuePair.Value * AdventureDataManager.Config.FulingCoinDropScale;
				__result.Insert(i, new KeyValuePair<GameObject, int>(keyValuePair.Key, Mathf.RoundToInt(f)));
			}
		}
	}
}
