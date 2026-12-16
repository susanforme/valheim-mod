using System;
using System.Collections.Generic;
using HypnoCode.Crafting;
using UnityEngine;

namespace ImmersiveTrader.Weapons;

internal static class WeaponSets
{
	internal const string Paws = "IT_RimeclawPaws";

	internal const string Storm = "IT_BjornStormchain";

	internal const int MinReputation = 2;

	internal const int MountainsTier = 3;

	internal const int PlainsTier = 4;

	internal static void Start(GameObject host)
	{
		try
		{
			ItemKit.Declare("IT_RimeclawPaws", ItemRole.Loot);
			ItemKit.Declare("IT_BjornStormchain", ItemRole.Loot);
			WinterClaws.Start(host);
			BjornStaff.Start();
		}
		catch (Exception ex)
		{
			Plugin.Log.LogError("The weapons failed to start: " + ex);
		}
	}

	private static void Missing(string what, string prefab)
	{
		string text = what + ": the item '" + prefab + "' of its cost does not exist; the recipe is left out.";
		if (ZNetScene.instance != null)
		{
			Plugin.Log.LogWarning(text);
		}
		else
		{
			Plugin.Log.LogDebug(text + " (the main menu's database: made again when a world is entered)");
		}
	}

	private static RecipeDef Make(ObjectDB db, string prefab, int tier, params (string item, int amount)[] cost)
	{
		ItemDrop itemDrop = Item(prefab);
		if (itemDrop == null)
		{
			return null;
		}
		List<KeyValuePair<ItemDrop, int>> list = new List<KeyValuePair<ItemDrop, int>>();
		for (int i = 0; i < cost.Length; i++)
		{
			(string item, int amount) tuple = cost[i];
			string item = tuple.item;
			int item2 = tuple.amount;
			ItemDrop itemDrop2 = Item(item);
			if (itemDrop2 == null)
			{
				Missing(prefab, item);
				return null;
			}
			list.Add(new KeyValuePair<ItemDrop, int>(itemDrop2, item2));
		}
		return new RecipeDef
		{
			Key = "Weapon_" + prefab,
			Result = itemDrop,
			Costs = list.ToArray(),
			Known = true,
			MinLevel = 2,
			Allowed = (Player player) => TraderTable.ArmorBiomeAllowed(player, tier)
		};
		ItemDrop Item(string name)
		{
			return db.GetItemPrefab(name)?.GetComponent<ItemDrop>();
		}
	}

	internal static IEnumerable<RecipeDef> All(ObjectDB db)
	{
		RecipeDef recipeDef = Make(db, "IT_RimeclawPaws", 3, ("Silver", 20), ("WolfHairBundle", 20), ("Crystal", 10), ("FreezeGland", 3));
		if (recipeDef != null)
		{
			yield return recipeDef;
		}
		RecipeDef recipeDef2 = Make(db, "IT_BjornStormchain", 4, ("BlackMetal", 20), ("TrophyBjornUndead", 1), ("UndeadBjornRibcage", 3), ("Chain", 5));
		if (recipeDef2 != null)
		{
			yield return recipeDef2;
		}
	}
}
