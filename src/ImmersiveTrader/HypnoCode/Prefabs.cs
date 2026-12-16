using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode;

internal static class Prefabs
{
	private static Dictionary<int, GameObject> Named(ZNetScene scene)
	{
		return (Dictionary<int, GameObject>)AccessTools.Field(typeof(ZNetScene), "m_namedPrefabs").GetValue(scene);
	}

	internal static void RegisterScene(ZNetScene scene, GameObject prefab)
	{
		Dictionary<int, GameObject> dictionary = Named(scene);
		int stableHashCode = prefab.name.GetStableHashCode();
		if (dictionary.ContainsKey(stableHashCode))
		{
			throw new InvalidOperationException("Prefab name collision: " + prefab.name);
		}
		dictionary.Add(stableHashCode, prefab);
		scene.m_prefabs.Add(prefab);
	}

	internal static void Replace(ZNetScene scene, GameObject prefab)
	{
		Named(scene)[prefab.name.GetStableHashCode()] = prefab;
		if (!scene.m_prefabs.Contains(prefab))
		{
			scene.m_prefabs.Add(prefab);
		}
	}

	internal static PieceTable Hammer(ZNetScene scene)
	{
		GameObject gameObject = ((scene != null) ? scene.GetPrefab("Hammer") : null);
		ItemDrop itemDrop = ((gameObject != null) ? gameObject.GetComponent<ItemDrop>() : null);
		if (!(itemDrop != null))
		{
			return null;
		}
		return itemDrop.m_itemData.m_shared.m_buildPieces;
	}

	internal static void AddToHammer(PieceTable table, GameObject prefab)
	{
		if (!(table == null) && !(prefab == null))
		{
			table.m_pieces.RemoveAll((GameObject p) => p == null || p.name == prefab.name);
			table.m_pieces.Add(prefab);
		}
	}
}
