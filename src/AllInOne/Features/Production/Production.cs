// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne;

internal static class Production
{
	private sealed class SmelterBase
	{
		internal float Sec;

		internal int MaxOre;

		internal int MaxFuel;
	}

	private static readonly Dictionary<Smelter, SmelterBase> Smelters = new Dictionary<Smelter, SmelterBase>();

	private static readonly Dictionary<Fermenter, float> Fermenters = new Dictionary<Fermenter, float>();

	private static readonly Dictionary<Beehive, KeyValuePair<float, int>> Hives = new Dictionary<Beehive, KeyValuePair<float, int>>();

	private static float _lastPrune;

	private static readonly List<Container> _chests = new List<Container>();

	private const float PreferWait = 10f;

	private const float OpenWait = 300f;

	private static readonly Dictionary<Container, float> OpenSince = new Dictionary<Container, float>();

	private static readonly Dictionary<string, ZDOID> LastChest = new Dictionary<string, ZDOID>();

	internal static float Speed
	{
		get
		{
			if (AllInOnePlugin.ProductionSpeed == null)
			{
				return 1f;
			}
			return Mathf.Max(1f, AllInOnePlugin.ProductionSpeed.Value);
		}
	}

	internal static float Capacity
	{
		get
		{
			if (AllInOnePlugin.ProductionCapacity == null)
			{
				return 1f;
			}
			return Mathf.Max(1f, AllInOnePlugin.ProductionCapacity.Value);
		}
	}

	internal static bool AutoDeposit
	{
		get
		{
			if (AllInOnePlugin.AutoDeposit != null)
			{
				return !Settings.PerStation.Value && AllInOnePlugin.AutoDeposit.Value;
			}
			return false;
		}
	}

	internal static bool AutoFuel
	{
		get
		{
			if (AllInOnePlugin.AutoFuel != null)
			{
				return !Settings.PerStation.Value && AllInOnePlugin.AutoFuel.Value;
			}
			return false;
		}
	}

	internal static bool AutoLoad
	{
		get
		{
			if (AllInOnePlugin.AutoLoadInputs != null)
			{
				return !Settings.PerStation.Value && AllInOnePlugin.AutoLoadInputs.Value;
			}
			return false;
		}
	}

	internal static int Reserve
	{
		get
		{
			if (AllInOnePlugin.InputReserve == null)
			{
				return 0;
			}
			return Mathf.Max(0, AllInOnePlugin.InputReserve.Value);
		}
	}

	internal static bool AutoFuelSmelters
	{
		get
		{
			if (AllInOnePlugin.AutoFuelSmelters != null)
			{
				return !Settings.PerStation.Value && AllInOnePlugin.AutoFuelSmelters.Value;
			}
			return false;
		}
	}

	internal static float Range
	{
		get
		{
			if (AllInOnePlugin.ProductionChestRange == null)
			{
				return 10f;
			}
			return Mathf.Max(1f, AllInOnePlugin.ProductionChestRange.Value);
		}
	}

	internal static void Apply(Smelter s)
	{
		if (!(s == null))
		{
			if (!Smelters.TryGetValue(s, out var value))
			{
				value = new SmelterBase
				{
					Sec = s.m_secPerProduct,
					MaxOre = s.m_maxOre,
					MaxFuel = s.m_maxFuel
				};
				Smelters[s] = value;
				Prune();
			}
			s.m_secPerProduct = value.Sec / Speed;
			s.m_maxOre = ((value.MaxOre > 0) ? Mathf.RoundToInt((float)value.MaxOre * Capacity) : value.MaxOre);
			s.m_maxFuel = ((value.MaxFuel > 0) ? Mathf.RoundToInt((float)value.MaxFuel * Capacity) : value.MaxFuel);
		}
	}

	internal static void Apply(Fermenter f)
	{
		if (!(f == null))
		{
			if (!Fermenters.TryGetValue(f, out var value))
			{
				value = f.m_fermentationDuration;
				Fermenters[f] = value;
				Prune();
			}
			f.m_fermentationDuration = value / Speed;
		}
	}

	internal static void Apply(Beehive h)
	{
		if (!(h == null))
		{
			if (!Hives.TryGetValue(h, out var value))
			{
				value = new KeyValuePair<float, int>(h.m_secPerUnit, h.m_maxHoney);
				Hives[h] = value;
				Prune();
			}
			h.m_secPerUnit = value.Key / Speed;
			h.m_maxHoney = Mathf.RoundToInt((float)value.Value * Capacity);
		}
	}

	private static void Prune()
	{
		if (Time.time - _lastPrune < 30f)
		{
			return;
		}
		_lastPrune = Time.time;
		List<Smelter> list = new List<Smelter>();
		foreach (Smelter key in Smelters.Keys)
		{
			if (key == null)
			{
				list.Add(key);
			}
		}
		foreach (Smelter item in list)
		{
			Smelters.Remove(item);
		}
		List<Fermenter> list2 = new List<Fermenter>();
		foreach (Fermenter key2 in Fermenters.Keys)
		{
			if (key2 == null)
			{
				list2.Add(key2);
			}
		}
		foreach (Fermenter item2 in list2)
		{
			Fermenters.Remove(item2);
		}
		List<Beehive> list3 = new List<Beehive>();
		foreach (Beehive key3 in Hives.Keys)
		{
			if (key3 == null)
			{
				list3.Add(key3);
			}
		}
		foreach (Beehive item3 in list3)
		{
			Hives.Remove(item3);
		}
	}

	private static List<Container> Chests(Vector3 pos, string itemName, bool withOpen = false)
	{
		_chests.Clear();
		List<Container> list = (withOpen ? ContainerScanner.GetNearbyWithOpen(pos, Range) : ContainerScanner.GetNearby(pos, Range, force: true));
		for (int i = 0; i < list.Count; i++)
		{
			Container container = list[i];
			if (!(container == null))
			{
				ZNetView nView = ContainerScanner.GetNView(container);
				if (!(nView == null) && nView.IsValid())
				{
					_chests.Add(container);
				}
			}
		}
		_chests.Sort(delegate(Container a, Container b)
		{
			bool flag = itemName != null && a.GetInventory().HaveItem(itemName);
			bool flag2 = itemName != null && b.GetInventory().HaveItem(itemName);
			if (flag != flag2)
			{
				if (!flag)
				{
					return 1;
				}
				return -1;
			}
			float sqrMagnitude = (a.transform.position - pos).sqrMagnitude;
			float sqrMagnitude2 = (b.transform.position - pos).sqrMagnitude;
			return sqrMagnitude.CompareTo(sqrMagnitude2);
		});
		return _chests;
	}

	private static bool WaitForOpen(Container c)
	{
		if (!ContainerScanner.IsOpen(c))
		{
			OpenSince.Remove(c);
			return false;
		}
		if (!OpenSince.TryGetValue(c, out var value))
		{
			if (OpenSince.Count > 64)
			{
				OpenSince.Clear();
			}
			OpenSince[c] = Time.time;
			return true;
		}
		return Time.time - value < 300f;
	}

	internal static int Deposit(GameObject prefab, int amount, Vector3 pos, int unit = 1)
	{
		bool waiting;
		return Deposit(prefab, amount, pos, out waiting, unit);
	}

	internal static int Deposit(GameObject prefab, int amount, Vector3 pos, out bool waiting, int unit = 1)
	{
		waiting = false;
		if (!AutoDeposit || prefab == null || amount <= 0 || unit <= 0)
		{
			return 0;
		}
		ItemDrop component = prefab.GetComponent<ItemDrop>();
		if (component == null)
		{
			return 0;
		}
		ItemDrop.ItemData itemData = component.m_itemData.Clone();
		itemData.m_worldLevel = (byte)Game.m_worldLevel;
		int num = Mathf.Max(1, component.m_itemData.m_shared.m_maxStackSize);
		int num2 = amount;
		string key = LastKey(pos, component.m_itemData.m_shared.m_name);
		List<Container> list = Chests(pos, component.m_itemData.m_shared.m_name, withOpen: true);
		bool flag = PutLastFirst(list, key);
		for (int i = 0; i < list.Count; i++)
		{
			if (num2 <= 0)
			{
				break;
			}
			if (!list[i].GetInventory().CanAddItem(itemData, 1))
			{
				continue;
			}
			if (WaitForOpen(list[i]))
			{
				waiting = true;
				break;
			}
			if (ContainerScanner.IsOpen(list[i]))
			{
				continue;
			}
			bool flag2 = (i == 0 && flag) || list[i].GetInventory().HaveItem(component.m_itemData.m_shared.m_name);
			if (!ChestHandoff.Acquire(list[i]))
			{
				if (flag2 && ChestHandoff.BusyFor(list[i]) < 10f)
				{
					waiting = true;
					break;
				}
				continue;
			}
			Inventory inventory = list[i].GetInventory();
			bool flag3 = false;
			while (num2 > 0)
			{
				int stackSize = (int)Math.Min(num, ExactCapacity(inventory, itemData));
				int num3 = FeaturePolicy.DepositChunk(num2, stackSize, unit);
				while (num3 > 0 && !inventory.CanAddItem(itemData, num3))
				{
					num3 -= unit;
				}
				if (num3 <= 0 || !inventory.AddItem(prefab, num3))
				{
					break;
				}
				num2 -= num3;
				flag3 = true;
			}
			if (flag3)
			{
				ContainerScanner.Save(list[i]);
				Remember(key, list[i]);
			}
		}
		return amount - num2;
	}

	private static long ExactCapacity(Inventory inv, ItemDrop.ItemData item)
	{
		long num = (long)Mathf.Max(0, inv.GetWidth() * inv.GetHeight() - inv.GetAllItems().Count) * (long)item.m_shared.m_maxStackSize;
		foreach (ItemDrop.ItemData allItem in inv.GetAllItems())
		{
			if (allItem.m_shared.m_name == item.m_shared.m_name && allItem.m_quality == item.m_quality && allItem.m_worldLevel == item.m_worldLevel)
			{
				num += Mathf.Max(0, allItem.m_shared.m_maxStackSize - allItem.m_stack);
			}
		}
		return num;
	}

	private static string LastKey(Vector3 pos, string itemName)
	{
		return Mathf.RoundToInt(pos.x * 2f) + "," + Mathf.RoundToInt(pos.y * 2f) + "," + Mathf.RoundToInt(pos.z * 2f) + ":" + itemName;
	}

	private static bool PutLastFirst(List<Container> chests, string key)
	{
		if (!LastChest.TryGetValue(key, out var value))
		{
			return false;
		}
		for (int i = 0; i < chests.Count; i++)
		{
			ZNetView nView = ContainerScanner.GetNView(chests[i]);
			if (!(nView == null) && nView.IsValid() && !(nView.GetZDO().m_uid != value))
			{
				if (i > 0)
				{
					Container item = chests[i];
					chests.RemoveAt(i);
					chests.Insert(0, item);
				}
				return true;
			}
		}
		return false;
	}

	private static void Remember(string key, Container chest)
	{
		ZNetView nView = ContainerScanner.GetNView(chest);
		if (!(nView == null) && nView.IsValid())
		{
			if (LastChest.Count > 512)
			{
				LastChest.Clear();
			}
			LastChest[key] = nView.GetZDO().m_uid;
		}
	}

	internal static int CountNearby(string itemName, Vector3 pos)
	{
		int num = 0;
		List<Container> list = Chests(pos, itemName);
		for (int i = 0; i < list.Count; i++)
		{
			num += list[i].GetInventory().CountItems(itemName);
		}
		return num;
	}

	internal static bool TakeOne(string itemName, Vector3 pos)
	{
		if (string.IsNullOrEmpty(itemName))
		{
			return false;
		}
		List<Container> list = Chests(pos, itemName);
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i].GetInventory().HaveItem(itemName) && ChestHandoff.Acquire(list[i]))
			{
				Inventory inventory = list[i].GetInventory();
				ItemDrop.ItemData item = inventory.GetItem(itemName);
				if (item != null && inventory.RemoveItem(item, 1))
				{
					ContainerScanner.Save(list[i]);
					return true;
				}
			}
		}
		return false;
	}
}
