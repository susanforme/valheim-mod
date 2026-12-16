using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Roots;

internal static class RootsAliases
{
	[HarmonyPatch(typeof(ObjectDB), "GetItemPrefab", new Type[] { typeof(int) })]
	internal static class ItemPatch
	{
		private static void Postfix(ObjectDB __instance, int hash, ref GameObject __result)
		{
			if (!(__result != null))
			{
				string text = NewNameFor(hash);
				if (text != null)
				{
					__result = __instance.GetItemPrefab(text.GetStableHashCode());
				}
			}
		}
	}

	[HarmonyPatch(typeof(ZNetScene), "GetPrefab", new Type[] { typeof(int) })]
	internal static class PrefabPatch
	{
		private static void Postfix(ZNetScene __instance, int hash, ref GameObject __result)
		{
			if (!(__result != null))
			{
				string text = NewNameFor(hash);
				if (text != null)
				{
					__result = __instance.GetPrefab(text.GetStableHashCode());
				}
			}
		}
	}

	private static readonly Dictionary<int, string> Map = new Dictionary<int, string>();

	private static int builtFrom = -1;

	internal static string NewNameFor(int hash)
	{
		int num = ((ObjectDB.instance != null) ? ObjectDB.instance.m_items.Count : 0) + ((ZNetScene.instance != null) ? ZNetScene.instance.m_prefabs.Count : 0);
		if (num != builtFrom)
		{
			builtFrom = num;
			Map.Clear();
			if (ObjectDB.instance != null)
			{
				foreach (GameObject item in ObjectDB.instance.m_items)
				{
					Add(item);
				}
			}
			if (ZNetScene.instance != null)
			{
				foreach (GameObject prefab in ZNetScene.instance.m_prefabs)
				{
					Add(prefab);
				}
			}
		}
		if (!Map.TryGetValue(hash, out var value))
		{
			return null;
		}
		return value;
	}

	private static void Add(GameObject prefab)
	{
		if (!(prefab == null) && RootsModule.Recorded.Contains(prefab.name))
		{
			string text = prefab.name.Substring(3);
			Map[("RNR_" + text).GetStableHashCode()] = prefab.name;
			Map[("IT_RNR_" + text).GetStableHashCode()] = prefab.name;
		}
	}
}
