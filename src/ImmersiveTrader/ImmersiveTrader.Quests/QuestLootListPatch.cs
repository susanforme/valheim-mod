using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(CharacterDrop), "GenerateDropList")]
internal static class QuestLootListPatch
{
	private static void Postfix(CharacterDrop __instance, ref List<KeyValuePair<GameObject, int>> __result)
	{
		try
		{
			if (__result == null || !__instance)
			{
				return;
			}
			if (QuestLoot.Dropless(__instance.gameObject))
			{
				__result.Clear();
			}
			else if (!(QuestLoot.TagOf(__instance.gameObject) != "midka_q5_ectoplasm") && !(Utils.GetPrefabName(__instance.gameObject) != "Ghost"))
			{
				GameObject gameObject = (ZNetScene.instance ? ZNetScene.instance.GetPrefab("Ectoplasm") : null);
				if ((bool)gameObject)
				{
					__result.Clear();
					__result.Add(new KeyValuePair<GameObject, int>(gameObject, 1));
				}
			}
		}
		catch (Exception)
		{
		}
	}
}
