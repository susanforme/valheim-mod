using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using HypnoCode.Dungeons;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaItems
{
	internal static readonly List<GameObject> Prefabs = new List<GameObject>();

	private static readonly MethodInfo Memberwise = AccessTools.Method(typeof(object), "MemberwiseClone");

	internal static GameObject Weapon(ZNetScene scene, GameObject storage, Dictionary<int, GameObject> named, string source, string name, Action<ItemDrop.ItemData.SharedData> edit)
	{
		GameObject prefab = scene.GetPrefab(Host.ItemId(source));
		if (prefab == null || prefab.GetComponent<ItemDrop>() == null)
		{
			SeaLog.Warn("the item " + source + " is not in the game; " + name + " is not made.");
			return null;
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, storage.transform, worldPositionStays: false);
		gameObject.name = name;
		ItemDrop component = gameObject.GetComponent<ItemDrop>();
		ItemDrop component2 = prefab.GetComponent<ItemDrop>();
		component.m_itemData = component2.m_itemData.Clone();
		ItemDrop.ItemData.SharedData sharedData = (ItemDrop.ItemData.SharedData)Memberwise.Invoke(component2.m_itemData.m_shared, null);
		sharedData.m_attack = sharedData.m_attack.Clone();
		sharedData.m_secondaryAttack = ((sharedData.m_secondaryAttack != null) ? sharedData.m_secondaryAttack.Clone() : null);
		edit(sharedData);
		component.m_itemData.m_shared = sharedData;
		component.m_itemData.m_dropPrefab = gameObject;
		named[name.GetStableHashCode()] = gameObject;
		if (!scene.m_prefabs.Contains(gameObject))
		{
			scene.m_prefabs.Add(gameObject);
		}
		Prefabs.Add(gameObject);
		return gameObject;
	}

	internal static void AddToDatabase(ObjectDB db)
	{
		if (db == null || db.m_items == null)
		{
			return;
		}
		bool flag = false;
		foreach (GameObject prefab in Prefabs)
		{
			if (prefab != null && !db.m_items.Contains(prefab))
			{
				db.m_items.Add(prefab);
				flag = true;
			}
		}
		if (!flag)
		{
			return;
		}
		try
		{
			AccessTools.Method(typeof(ObjectDB), "UpdateRegisters").Invoke(db, null);
		}
		catch (Exception ex)
		{
			SeaLog.Error("ObjectDB.UpdateRegisters failed: " + ex.Message);
		}
	}

	internal static void Release()
	{
		ObjectDB instance = ObjectDB.instance;
		if (instance != null && instance.m_items != null)
		{
			foreach (GameObject prefab in Prefabs)
			{
				instance.m_items.Remove(prefab);
			}
		}
		Prefabs.Clear();
	}
}
