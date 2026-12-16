using System.Collections.Generic;
using HarmonyLib;

namespace HypnoCode.Dungeons;

internal static class WorldRecords
{
	private static readonly Dictionary<int, HashSet<ZDOID>> kinds = new Dictionary<int, HashSet<ZDOID>>();

	private static ZDOMan world;

	private static AccessTools.FieldRef<ZDOMan, Dictionary<ZDOID, ZDO>> everything;

	internal static void Saw(ZDO zdo, int prefab)
	{
		if (zdo != null && kinds.TryGetValue(prefab, out var value))
		{
			value.Add(zdo.m_uid);
		}
	}

	internal static List<ZDO> Of(params string[] prefabs)
	{
		List<ZDO> list = new List<ZDO>();
		ZDOMan instance = ZDOMan.instance;
		if (instance == null)
		{
			return list;
		}
		if (world != instance)
		{
			world = instance;
			kinds.Clear();
		}
		HashSet<int> hashSet = null;
		string[] array = prefabs;
		for (int i = 0; i < array.Length; i++)
		{
			int stableHashCode = array[i].GetStableHashCode();
			if (!kinds.ContainsKey(stableHashCode))
			{
				kinds[stableHashCode] = new HashSet<ZDOID>();
				(hashSet ?? (hashSet = new HashSet<int>())).Add(stableHashCode);
			}
		}
		if (hashSet != null)
		{
			if (everything == null)
			{
				everything = AccessTools.FieldRefAccess<ZDOMan, Dictionary<ZDOID, ZDO>>("m_objectsByID");
			}
			foreach (KeyValuePair<ZDOID, ZDO> item in everything(instance))
			{
				if (hashSet.Contains(item.Value.GetPrefab()))
				{
					kinds[item.Value.GetPrefab()].Add(item.Key);
				}
			}
		}
		array = prefabs;
		for (int i = 0; i < array.Length; i++)
		{
			int stableHashCode2 = array[i].GetStableHashCode();
			HashSet<ZDOID> hashSet2 = kinds[stableHashCode2];
			List<ZDOID> list2 = null;
			foreach (ZDOID item2 in hashSet2)
			{
				ZDO zDO = instance.GetZDO(item2);
				if (zDO != null && zDO.IsValid() && zDO.GetPrefab() == stableHashCode2)
				{
					list.Add(zDO);
				}
				else
				{
					(list2 ?? (list2 = new List<ZDOID>())).Add(item2);
				}
			}
			if (list2 == null)
			{
				continue;
			}
			foreach (ZDOID item3 in list2)
			{
				hashSet2.Remove(item3);
			}
		}
		return list;
	}
}
