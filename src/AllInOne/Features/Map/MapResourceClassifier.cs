// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne;

internal static class MapResourceClassifier
{
	internal static string Find(GameObject prefab, Func<DropTable, string> select)
	{
		if (prefab == null)
		{
			return null;
		}
		Dictionary<int, GameObject> objects = new Dictionary<int, GameObject>();
		int instanceID = prefab.GetInstanceID();
		objects[instanceID] = prefab;
		return AutoPinPolicy.ResolveResource(instanceID, delegate(int id)
		{
			GameObject gameObject = objects[id];
			MineRock5 component = gameObject.GetComponent<MineRock5>();
			string text = ((component != null) ? select(component.m_dropItems) : null);
			MineRock component2 = gameObject.GetComponent<MineRock>();
			if (text == null && component2 != null)
			{
				text = select(component2.m_dropItems);
			}
			if (text == null && AutoPinPolicy.IsSimpleDeposit(gameObject.name))
			{
				DropOnDestroyed component3 = gameObject.GetComponent<DropOnDestroyed>();
				if (component3 != null && gameObject.GetComponent<Destructible>() != null)
				{
					text = select(component3.m_dropWhenDestroyed);
				}
			}
			return text;
		}, delegate(int id)
		{
			Destructible component = objects[id].GetComponent<Destructible>();
			if (component == null)
			{
				return (int[])null;
			}
			List<int> list = new List<int>(2);
			GameObject[] array = new GameObject[2] { component.m_spawnWhenDestroyed, component.m_spawnWhenDamaged };
			foreach (GameObject gameObject in array)
			{
				if (!(gameObject == null))
				{
					int instanceID2 = gameObject.GetInstanceID();
					objects[instanceID2] = gameObject;
					list.Add(instanceID2);
				}
			}
			return list.ToArray();
		});
	}
}
