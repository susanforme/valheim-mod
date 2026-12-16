using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Roots;

[HarmonyPatch(typeof(Smelter), "TryGetItems")]
internal static class PanItemsPatch
{
	private static void Postfix(Smelter __instance, Switch __1, ref List<string> __2)
	{
		if (!PanMachine.Is(__instance) || __1 != __instance.m_addWoodSwitch || __2 == null)
		{
			return;
		}
		string[] panFuel = Processing.PanFuel;
		foreach (string name in panFuel)
		{
			GameObject gameObject = (ObjectDB.instance ? ObjectDB.instance.GetItemPrefab(name) : null);
			ItemDrop itemDrop = (gameObject ? gameObject.GetComponent<ItemDrop>() : null);
			if ((bool)itemDrop && !__2.Contains(itemDrop.m_itemData.m_shared.m_name))
			{
				__2.Add(itemDrop.m_itemData.m_shared.m_name);
			}
		}
	}
}
