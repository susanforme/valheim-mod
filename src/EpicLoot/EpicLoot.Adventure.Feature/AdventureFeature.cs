using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace EpicLoot.Adventure.Feature;

public abstract class AdventureFeature
{
	public abstract int RefreshInterval { get; }

	public int GetSecondsUntilRefresh()
	{
		return GetSecondsUntilIntervalRefresh(RefreshInterval);
	}

	public int GetCurrentInterval()
	{
		return GetCurrentInterval(RefreshInterval);
	}

	public System.Random GetRandom()
	{
		return GetRandom(0);
	}

	public System.Random GetRandom(int stream)
	{
		return GetRandomForInterval(GetCurrentInterval(), RefreshInterval, stream);
	}

	public virtual void OnZNetStart()
	{
	}

	public virtual void OnZNetDestroyed()
	{
	}

	public virtual void OnWorldSave()
	{
	}

	protected static int GetSecondsUntilIntervalRefresh(int intervalDays)
	{
		if (ZNet.m_world == null || EnvMan.instance == null)
		{
			return -1;
		}
		int currentDay = EnvMan.instance.GetCurrentDay();
		return (int)(((float)(GetNextMultiple(currentDay, intervalDays) - currentDay) - EnvMan.instance.m_smoothDayFraction) * (float)EnvMan.instance.m_dayLengthSec);
	}

	protected static int GetNextMultiple(int n, int multiple)
	{
		if (multiple == 0)
		{
			return 0;
		}
		return (n / multiple + 1) * multiple;
	}

	protected static int GetCurrentInterval(int intervalDays)
	{
		if (intervalDays == 0)
		{
			return 0;
		}
		return EnvMan.instance.GetCurrentDay() / intervalDays;
	}

	private static int GetSeedForInterval(int currentInterval, int intervalDays)
	{
		int num = ZNet.m_world?.m_seed ?? 0;
		if (Player.m_localPlayer == null)
		{
			return 0;
		}
		int num2 = (int)Player.m_localPlayer.GetPlayerID();
		return num + num2 + currentInterval * 1000 + intervalDays * 100;
	}

	protected static System.Random GetRandomForInterval(int currentInterval, int intervalDays, int stream = 0)
	{
		return new System.Random(GetSeedForInterval(currentInterval, intervalDays) + stream * 7919);
	}

	public static ItemDrop CreateItemDrop(string prefabName)
	{
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(prefabName);
		if (itemPrefab == null)
		{
			return null;
		}
		ItemDrop component = itemPrefab.GetComponent<ItemDrop>();
		if (component == null)
		{
			return null;
		}
		bool forceDisableInit = ZNetView.m_forceDisableInit;
		try
		{
			ZNetView.m_forceDisableInit = true;
			return UnityEngine.Object.Instantiate(component);
		}
		finally
		{
			ZNetView.m_forceDisableInit = forceDisableInit;
		}
	}

	public static List<SecretStashItemInfo> CollectItems(List<SecretStashItemConfig> itemList)
	{
		return CollectItems(itemList, (SecretStashItemConfig x) => x.Item, (ItemDrop.ItemData x) => true);
	}

	protected static List<SecretStashItemInfo> CollectItems(List<SecretStashItemConfig> itemList, Func<SecretStashItemConfig, string> itemIdPredicate, Func<ItemDrop.ItemData, bool> itemOkayToAddPredicate)
	{
		List<SecretStashItemInfo> list = new List<SecretStashItemInfo>();
		foreach (SecretStashItemConfig item in itemList)
		{
			string text = itemIdPredicate(item);
			ItemDrop itemDrop = CreateItemDrop(text);
			if (itemDrop == null)
			{
				EpicLoot.LogWarning($"[AdventureData] Could not find item type (gated={text} orig={item}) in ObjectDB!");
				continue;
			}
			ItemDrop.ItemData itemData = itemDrop.m_itemData;
			if (itemOkayToAddPredicate(itemData))
			{
				list.Add(new SecretStashItemInfo(text, itemData, item.GetCost()));
			}
			ZNetScene.instance.Destroy(itemDrop.gameObject);
		}
		return list;
	}

	protected static void RollOnListNTimes<T>(System.Random random, List<T> list, int n, out List<T> results)
	{
		results = new List<T>();
		RollOnListNTimesUnique(random, list, n, results);
	}

	protected static void RollOnListNTimesUnique<T>(System.Random random, List<T> list, int n, List<T> results)
	{
		HashSet<int> hashSet = new HashSet<int>();
		if (n > list.Count)
		{
			for (int i = 0; i < list.Count; i++)
			{
				T item = list[i];
				results.Add(item);
				hashSet.Add(i);
			}
			return;
		}
		int num = 0;
		while (num < n)
		{
			int num2 = random.Next(0, list.Count);
			if (!hashSet.Contains(num2))
			{
				T item2 = list[num2];
				results.Add(item2);
				hashSet.Add(num2);
				num++;
			}
		}
	}

	protected static T RollOnList<T>(System.Random random, List<T> list)
	{
		int index = random.Next(0, list.Count);
		return list[index];
	}

	protected static List<SecretStashItemInfo> SortListByRarity(List<SecretStashItemInfo> list)
	{
		return list.OrderBy((SecretStashItemInfo x) => x.Rarity).ToList();
	}
}
