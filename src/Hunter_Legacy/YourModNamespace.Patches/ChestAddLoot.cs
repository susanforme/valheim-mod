using System;
using HarmonyLib;
using UnityEngine;

namespace YourModNamespace.Patches;

[HarmonyPatch(typeof(Container), "AddDefaultItems")]
public static class ChestAddLoot
{
	private readonly struct ChestLootRule
	{
		public readonly string ChestPrefab;
		public readonly string ItemPrefab;
		public readonly float Chance;
		public readonly int Min;
		public readonly int Max;
		public ChestLootRule(string chestPrefab, string itemPrefab, float chance, int min, int max)
		{
			ChestPrefab = chestPrefab;
			ItemPrefab = itemPrefab;
			Chance = Mathf.Clamp01(chance);
			Min = Mathf.Max(1, min);
			Max = Mathf.Max(Min, max);
		}

		public bool MatchesChest(string prefabName)
		{
			return prefabName == ChestPrefab;
		}

		public bool RollChance()
		{
			return UnityEngine.Random.value <= Chance;
		}

		public int RollAmount()
		{
			return UnityEngine.Random.Range(Min, Max + 1);
		}
	}

	private static readonly ChestLootRule[] LootRules = new ChestLootRule[2]
	{
		new ChestLootRule("TreasureChest_charredfortress", "GemstoneCelestine_DO", 0.38f, 1, 2),
		new ChestLootRule("TreasureChest_charredfortress", "GemstoneCryolite_DO", 0.38f, 1, 2)
	};
	[HarmonyPostfix]
	private static void Postfix(Container __instance)
	{
		try
		{
			if (__instance == null || !__instance.IsOwner())
			{
				return;
			}
			Inventory inventory = __instance.GetInventory();
			if (inventory == null)
			{
				return;
			}
			string prefabName = Utils.GetPrefabName(__instance.gameObject);
			ChestLootRule[] lootRules = LootRules;
			for (int i = 0; i < lootRules.Length; i++)
			{
				ChestLootRule chestLootRule = lootRules[i];
				if (chestLootRule.MatchesChest(prefabName) && chestLootRule.RollChance() && !(ZNetScene.instance == null))
				{
					GameObject prefab = ZNetScene.instance.GetPrefab(chestLootRule.ItemPrefab);
					if (prefab == null)
					{
						Debug.LogWarning("[ChestAddLoot] Item prefab not found: " + chestLootRule.ItemPrefab);
					}
					else
					{
						inventory.AddItem(prefab, chestLootRule.RollAmount());
					}
				}
			}
		}
		catch (Exception arg)
		{
			Debug.LogError($"[ChestAddLoot] Error while adding chest loot:\n{arg}");
		}
	}
}
