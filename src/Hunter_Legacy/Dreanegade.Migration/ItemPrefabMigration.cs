using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Dreanegade.Migration;

public static class ItemPrefabMigration
{
	private readonly struct Migration
	{
		internal readonly string NewPrefab;
		internal readonly float Ratio;
		internal Migration(string newPrefab, float ratio)
		{
			NewPrefab = newPrefab;
			Ratio = ratio;
		}
	}

	[HarmonyPatch(typeof(ZDOMan), "Load")]
	private static class ZDOMan_Load_Patch
	{
		private static void Postfix()
		{
			try
			{
				MigrateWorldZDOs();
			}
			catch (Exception arg)
			{
				LogError($"World migration error: {arg}");
			}
		}
	}

	[HarmonyPatch]
	private static class Inventory_Load_Patch
	{
		private static IEnumerable<MethodBase> TargetMethods()
		{
			yield return AccessTools.DeclaredMethod(typeof(Inventory), "Load", new Type[1] { typeof(ZPackage) });
			yield return AccessTools.DeclaredMethod(typeof(Inventory), "Load", new Type[2]
			{
				typeof(ZPackage),
				typeof(bool)
			});
		}

		private static void Postfix(Inventory __instance)
		{
			try
			{
				ReplaceInInventory(__instance, LoadingContainerInventories.Contains(__instance));
			}
			catch (Exception arg)
			{
				LogError($"Inventory migration error: {arg}");
			}
		}
	}

	[HarmonyPatch(typeof(Container), "Load")]
	private static class Container_Load_Patch
	{
		private static readonly FieldInfo InventoryField = AccessTools.Field(typeof(Container), "m_inventory");
		private static readonly MethodInfo IsOwnerMethod = AccessTools.Method(typeof(Container), "IsOwner");
		private static readonly MethodInfo SaveMethod = AccessTools.Method(typeof(Container), "Save");
		private static void Prefix(Container __instance)
		{
			if (!(__instance == null) && !(InventoryField == null) && InventoryField.GetValue(__instance) is Inventory item)
			{
				LoadingContainerInventories.Add(item);
			}
		}

		private static void Postfix(Container __instance)
		{
			if (__instance == null || InventoryField == null)
			{
				return;
			}
			try
			{
				if (!(InventoryField.GetValue(__instance) is Inventory item))
				{
					return;
				}
				LoadingContainerInventories.Remove(item);
				if (PendingContainerSaves.Remove(item))
				{
					if (IsOwnerMethod == null || SaveMethod == null || !(bool)IsOwnerMethod.Invoke(__instance, null))
					{
						Log("Container: migration applied locally; waiting for owner-side persistence");
						return;
					}
					SaveMethod.Invoke(__instance, null);
					Log("Container: migrated inventory saved to ZDO");
				}
			}
			catch (Exception arg)
			{
				LogError($"Container save after migration failed: {arg}");
			}
		}
	}

	[HarmonyPatch(typeof(Player), "Awake")]
	private static class Player_Awake_Patch
	{
		private static void Postfix(Player __instance)
		{
			try
			{
				ReplaceInInventory(__instance.GetInventory());
			}
			catch (Exception arg)
			{
				LogError($"Player inventory migration error: {arg}");
			}
		}
	}

	private const bool EnableMigration = true;
	private const bool DebugLogs = true;
	private static readonly Dictionary<string, Migration> PrefabMigrations = new Dictionary<string, Migration>
	{
		{
			"SlingshotMeadows_DO",
			new Migration("SlingshotWood_DO", 1f)
		},
		{
			"SlingshotBlackforest_DO",
			new Migration("SlingshotCorewood_DO", 1f)
		},
		{
			"SlingshotSwamp_DO",
			new Migration("SlingshotElderbark_DO", 1f)
		},
		{
			"SlingshotPlains_DO",
			new Migration("SlingshotBlackmetal_DO", 1f)
		},
		{
			"SlingshotAshlands_DO",
			new Migration("SlingshotFlametal_DO", 1f)
		},
		{
			"OffhandCrossbowBlackforest_DO",
			new Migration("OffhandCrossbowBronze_DO", 1f)
		},
		{
			"OffhandCrossbowMountain_DO",
			new Migration("OffhandCrossbowSilver_DO", 1f)
		},
		{
			"OffhandCrossbowMistlands_DO",
			new Migration("OffhandCrossbowRepeating_DO", 1f)
		},
		{
			"OffhandCrossbowAshlands_DO",
			new Migration("OffhandCrossbowDualshot_DO", 1f)
		}
	};
	private static readonly Dictionary<int, KeyValuePair<string, Migration>> WorldMigrations = BuildWorldMigrations();
	private static readonly HashSet<Inventory> PendingContainerSaves = new HashSet<Inventory>();
	private static readonly HashSet<Inventory> LoadingContainerInventories = new HashSet<Inventory>();
	private static Dictionary<int, KeyValuePair<string, Migration>> BuildWorldMigrations()
	{
		Dictionary<int, KeyValuePair<string, Migration>> dictionary = new Dictionary<int, KeyValuePair<string, Migration>>();
		foreach (KeyValuePair<string, Migration> prefabMigration in PrefabMigrations)
		{
			dictionary[prefabMigration.Key.GetStableHashCode()] = prefabMigration;
		}
		return dictionary;
	}

	private static void Log(string message)
	{
		Debug.Log("[ItemPrefabMigration] " + message);
	}

	private static void LogError(string message)
	{
		Debug.LogError("[ItemPrefabMigration] " + message);
	}

	private static bool TryConvertAmount(int original, float ratio, out int converted)
	{
		converted = 0;
		if (original <= 0 || float.IsNaN(ratio) || float.IsInfinity(ratio) || ratio <= 0f)
		{
			return false;
		}
		double num = Math.Ceiling((double)original / (double)ratio);
		if (num < 1.0 || num > 2147483647.0)
		{
			return false;
		}
		converted = (int)num;
		return true;
	}

	private static void MigrateWorldZDOs()
	{
		if (ZDOMan.instance == null)
		{
			return;
		}
		int num = 0;
		foreach (ZDO value3 in ZDOMan.instance.m_objectsByID.Values)
		{
			if (value3 == null || !WorldMigrations.TryGetValue(value3.m_prefab, out var value))
			{
				continue;
			}
			string key = value.Key;
			Migration value2 = value.Value;
			try
			{
				ItemDrop.ItemData itemData = new ItemDrop.ItemData();
				ItemDrop.LoadFromZDO(itemData, value3);
				if (!TryConvertAmount(itemData.m_stack, value2.Ratio, out var converted))
				{
					LogError($"World: invalid stack/ratio for {key} (stack={itemData.m_stack}, ratio={value2.Ratio})");
					continue;
				}
				itemData.m_stack = converted;
				ItemDrop.SaveToZDO(itemData, value3);
				value3.m_prefab = value2.NewPrefab.GetStableHashCode();
				num++;
				Log($"World: {key} -> {value2.NewPrefab} x{converted}");
			}
			catch (Exception arg)
			{
				LogError($"World: failed to migrate {key}: {arg}");
			}
		}
		if (num > 0)
		{
			Log($"World migration complete: {num} objects");
		}
	}

	private static void ReplaceInInventory(Inventory inventory, bool trackContainerSave = false)
	{
		if (inventory == null || ObjectDB.instance == null)
		{
			return;
		}
		List<ItemDrop.ItemData> list = new List<ItemDrop.ItemData>(inventory.GetAllItems());
		bool flag = false;
		foreach (ItemDrop.ItemData item in list)
		{
			if (item?.m_dropPrefab == null || !PrefabMigrations.TryGetValue(item.m_dropPrefab.name, out var value))
			{
				continue;
			}
			string name = item.m_dropPrefab.name;
			try
			{
				GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(value.NewPrefab);
				ItemDrop itemDrop = ((itemPrefab != null) ? itemPrefab.GetComponent<ItemDrop>() : null);
				if (itemDrop == null)
				{
					LogError("Inventory: target prefab '" + value.NewPrefab + "' not found");
					continue;
				}
				if (!TryConvertAmount(item.m_stack, value.Ratio, out var converted))
				{
					LogError("Inventory: invalid stack/ratio for " + name);
					continue;
				}
				int maxStackSize = itemDrop.m_itemData.m_shared.m_maxStackSize;
				if (converted > maxStackSize)
				{
					LogError($"Inventory: skipping {name} x{item.m_stack}; converted stack {converted} exceeds {value.NewPrefab} max stack {maxStackSize}");
				}
				else
				{
					item.m_dropPrefab = itemPrefab;
					item.m_shared = itemDrop.m_itemData.m_shared;
					item.m_stack = converted;
					flag = true;
					Log(string.Format("{0}: {1} -> {2} x{3}", LoadingContainerInventories.Contains(inventory) ? "Container" : "Inventory", name, value.NewPrefab, converted));
				}
			}
			catch (Exception arg)
			{
				LogError($"Inventory: failed to migrate {name}: {arg}");
			}
		}
		if (flag)
		{
			if (trackContainerSave)
			{
				PendingContainerSaves.Add(inventory);
			}
			inventory.Changed();
		}
	}
}
