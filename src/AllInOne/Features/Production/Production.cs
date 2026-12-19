// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne;

internal static partial class Production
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

	private const float OpenWait = 300f;

	private static readonly Dictionary<Container, float> OpenSince = new Dictionary<Container, float>();

	private static readonly Dictionary<(ZDOID Station, string Item), ZDOID> LastChest = new();

	internal static void BindDevices() => Stations.DeviceRules.Bind();

	internal static bool IsServerPatch(Type type) => type.Namespace == typeof(Stations.DeviceRules).Namespace ||
		type == typeof(LineDispatch) || type == typeof(StationGroundWear) ||
		type == typeof(Patch_CookingStation_Awake_Speed) ||
		type == typeof(Patch_CookingStation_UpdateCooking_Speed) || type == typeof(Patch_CookingStation_UpdateCooking_Auto) ||
		type == typeof(Patch_Beehive_Awake_Production) || type == typeof(Patch_Beehive_UpdateBees_Production) ||
		type == typeof(Patch_Smelter_Awake_Production) || type == typeof(Patch_Smelter_UpdateSmelter_Production) ||
		type == typeof(Patch_Fireplace_Awake_Infinite) || type == typeof(Patch_Fireplace_UpdateFireplace_Infinite) ||
		type == typeof(Patch_Fireplace_UpdateFireplace_AutoFuel) || type == typeof(Patch_Fermenter_Awake_Production) ||
		type == typeof(Patch_Fermenter_SlowUpdate_Production) || type == typeof(Patch_SapCollector_UpdateTick_Speed) ||
		type == typeof(Patch_SapCollector_UpdateTick_Deposit) || type == typeof(Patch_Smelter_DropAllItems_Hold) ||
		type == typeof(Patch_Smelter_Spawn_Deposit);

	internal static void ResetSession()
	{
		StationGround.Reset();
		StationToggle.Reset();
		LineDispatch.Reset();
		LineNetwork.Reset();
		LineWindow.Close();
		WorksAutomation.ResetSession();
		OpenSince.Clear();
		LastChest.Clear();
		Stations.DeviceSupply.ResetCooldowns();
		InfiniteFire.ResetSession();
		// StopAll can run before scene destruction. Restore still-live instances so
		// another world never records a multiplied rate as its original value.
		foreach (var pair in Smelters)
		{
			if (!pair.Key) continue;
			pair.Key.m_secPerProduct = pair.Value.Sec;
			pair.Key.m_maxOre = pair.Value.MaxOre;
			pair.Key.m_maxFuel = pair.Value.MaxFuel;
		}
		foreach (var pair in Fermenters)
			if (pair.Key) pair.Key.m_fermentationDuration = pair.Value;
		foreach (var pair in Hives)
		{
			if (!pair.Key) continue;
			pair.Key.m_secPerUnit = pair.Value.Key;
			pair.Key.m_maxHoney = pair.Value.Value;
		}
		Smelters.Clear();
		Fermenters.Clear();
		Hives.Clear();
		_lastPrune = 0;
		CookingSpeed.Reset();
		SapSpeed.Reset();
		Patch_Fermenter_SlowUpdate_Production.Reset();
	}

	internal static float Speed
	{
		get
		{
			if (!Settings.Ready || AllInOnePlugin.ProductionSpeed == null)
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
			if (!Settings.Ready || AllInOnePlugin.ProductionCapacity == null)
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
			if (Settings.Ready && AllInOnePlugin.AutoDeposit != null)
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
			if (Settings.Ready && AllInOnePlugin.AutoFuel != null)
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
			if (Settings.Ready && AllInOnePlugin.AutoLoadInputs != null)
			{
				return !Settings.PerStation.Value && AllInOnePlugin.AutoLoadInputs.Value;
			}
			return false;
		}
	}

	internal static int FuelReserve => Mathf.Max(0, AllInOnePlugin.FuelReserve.Value);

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
			if (Settings.Ready && AllInOnePlugin.AutoFuelSmelters != null)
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
			return ResourceRules.ProductionRange(AllInOnePlugin.ProductionChestRange.Value);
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

	internal static ProductionContainers Inputs(Component station) =>
		ProductionContainers.Nearby(station.gameObject, Range, checkWard: true);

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
		return Time.time - value < OpenWait;
	}

	internal static int Deposit(GameObject prefab, int amount, Component station, int unit = 1)
	{
		bool waiting;
		return Deposit(prefab, amount, station, out waiting, unit);
	}

	internal static int Deposit(GameObject prefab, int amount, Component station, out bool waiting, int unit = 1, bool cheated = false)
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
		itemData.m_dropPrefab = prefab;
		itemData.m_cheated |= cheated;
		int limit = Mathf.Max(1, itemData.m_shared.m_maxStackSize);
		int num2 = amount;
		var view = station.GetComponent<ZNetView>();
		if (!view || !view.IsValid() || !view.IsOwner()) return 0;
		if (LineDispatch.Enqueue(view.GetZDO(), component, amount, itemData.m_cheated)) return amount;
		var key = (view.GetZDO().m_uid, itemData.m_shared.m_name);
		var sources = ProductionContainers.Nearby(station.gameObject, Range, checkWard: true, includeOpen: true);
		var list = sources.Boxes;
		// Preserve the last receiver first, then matching chests in distance order.
		int priority = PutLastFirst(list, key) ? 0 : 1;
		for (int pass = priority; pass <= 2; pass++)
		for (int i = 0; i < list.Count; i++)
		{
			if (num2 <= 0)
			{
				break;
			}
			if (priority == 0 && (i == 0) != (pass == 0)) continue;
			if (pass != 0 && list[i].GetInventory().HaveItem(itemData.m_shared.m_name) != (pass == 1)) continue;
			if (!sources.CanStore(list[i]) || !list[i].GetInventory().CanAddItem(itemData, 1))
			{
				continue;
			}
			if (WaitForOpen(list[i]))
			{
				waiting = true;
				return amount - num2;
			}
			var chest = list[i];
			if (!MultiUser.DrawerRules.Accepts(chest, itemData)) continue;
			int before = num2;
			while (num2 > 0)
			{
				int capacity = MultiUser.ChestOrder.Capacity(chest.GetInventory(), itemData, MultiUser.ChestOrder.Any);
				int chunk = FeaturePolicy.DepositChunk(num2, Math.Min(limit, capacity), unit);
				if (chunk <= 0 || !sources.TryStore(chest, itemData, chunk)) break;
				num2 -= chunk;
			}
			if (num2 < before) Remember(key, chest);
		}
		return amount - num2;
	}

	private static bool PutLastFirst(List<Container> chests, (ZDOID Station, string Item) key)
	{
		if (!LastChest.TryGetValue(key, out var id)) return false;
		for (int i = 0; i < chests.Count; i++)
		{
			var chest = chests[i];
			if (chest.m_nview.GetZDO().m_uid != id) continue;
			if (i > 0)
			{
				chests.RemoveAt(i);
				chests.Insert(0, chest);
			}
			return true;
		}
		return false;
	}

	private static void Remember((ZDOID Station, string Item) key, Container chest)
	{
		if (!chest || !chest.m_nview || !chest.m_nview.IsValid()) return;
		if (LastChest.Count > 512) LastChest.Clear();
		LastChest[key] = chest.m_nview.GetZDO().m_uid;
	}
}
