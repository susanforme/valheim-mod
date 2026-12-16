using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using HypnoCode.Crafting;
using HypnoCode.Pack;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Mounts;

internal static class MountsPart
{
	private sealed class Def
	{
		internal string Key = "";

		internal string Trophy = "";

		internal string Core = "";

		internal string Saddle = "";

		internal int Tier;

		internal int TrophyAmount;

		internal string? Meat;

		internal string Donor = "";
	}

	[HarmonyPatch(typeof(ZNetScene), "Awake")]
	internal static class RegisterPatch
	{
		private static void Postfix(ZNetScene __instance)
		{
			try
			{
				if (storage == null)
				{
					storage = new GameObject("IT_MountParts");
					storage.SetActive(value: false);
					UnityEngine.Object.DontDestroyOnLoad(storage);
				}
				PackPrefabs.Register(__instance, storage);
			}
			catch (Exception ex)
			{
				Plugin.Log.LogError("The pack animals were not registered: " + ex);
			}
		}
	}

	[HarmonyPatch(typeof(ZNetScene), "OnDestroy")]
	internal static class UnregisterPatch
	{
		private static void Prefix()
		{
			PackPrefabs.Release();
		}
	}

	private static GameObject? storage;

	internal const int MinReputation = 3;

	internal const int Trophies = 3;

	internal const int BoarTrophies = 5;

	internal const int Food = 5;

	internal const int Cores = 2;

	private static readonly Def[] All = new Def[6]
	{
		new Def
		{
			Key = "boar",
			Tier = 0,
			Trophy = "TrophyBoar",
			TrophyAmount = 5,
			Meat = "RawMeat",
			Core = "IT_MeadowsCore",
			Donor = "Boar"
		},
		new Def
		{
			Key = "wolf",
			Tier = 3,
			Trophy = "TrophyWolf",
			TrophyAmount = 3,
			Meat = "RawMeat",
			Core = "IT_MountainsCore",
			Donor = "Wolf"
		},
		new Def
		{
			Key = "lox",
			Tier = 4,
			Trophy = "TrophyLox",
			TrophyAmount = 3,
			Core = "IT_PlainsCore",
			Donor = "Lox"
		},
		new Def
		{
			Key = "lox_siodlo",
			Tier = 4,
			Trophy = "TrophyLox",
			TrophyAmount = 3,
			Core = "IT_PlainsCore",
			Saddle = "SaddleLox",
			Donor = "Lox"
		},
		new Def
		{
			Key = "asksvin",
			Tier = 6,
			Trophy = "TrophyAsksvin",
			TrophyAmount = 3,
			Core = "IT_AshlandsCore",
			Donor = "Asksvin"
		},
		new Def
		{
			Key = "asksvin_siodlo",
			Tier = 6,
			Trophy = "TrophyAsksvin",
			TrophyAmount = 3,
			Core = "IT_AshlandsCore",
			Saddle = "SaddleAsksvin",
			Donor = "Asksvin"
		}
	};

	private static readonly Dictionary<string, string> Eaten = new Dictionary<string, string>();

	internal static void Start(Plugin plugin)
	{
		PackManager.Bind(plugin.Config);
		plugin.gameObject.AddComponent<PackManager>();
		PrefabManager.OnVanillaPrefabsAvailable += PackItems.Register;
	}

	internal static bool IsRecipe(Recipe recipe)
	{
		if (recipe != null && recipe.m_item != null)
		{
			return PackKind.All.Any((PackKind kind) => kind.Item == recipe.m_item.gameObject.name);
		}
		return false;
	}

	private static string? EatenBy(string donor)
	{
		if (Eaten.TryGetValue(donor, out string value))
		{
			return value;
		}
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(donor) : null);
		if ((object)gameObject == null)
		{
			gameObject = PrefabManager.Instance.GetPrefab(donor);
		}
		MonsterAI monsterAI = ((gameObject != null) ? gameObject.GetComponent<MonsterAI>() : null);
		ItemDrop itemDrop = ((!(monsterAI != null)) ? null : monsterAI.m_consumeItems?.FirstOrDefault((ItemDrop item) => item != null));
		if (itemDrop == null)
		{
			return null;
		}
		Eaten[donor] = itemDrop.gameObject.name;
		Plugin.Log.LogInfo("Mounts: the " + donor + " is fed with " + itemDrop.gameObject.name + " (the first of the game's own list).");
		return itemDrop.gameObject.name;
	}

	internal static IEnumerable<RecipeDef> Recipes(ObjectDB db)
	{
		Def[] all = All;
		foreach (Def def in all)
		{
			PackKind packKind = PackKind.Find(def.Key);
			ItemDrop itemDrop = ((packKind != null) ? Item(packKind.Item) : null);
			string? prefab = def.Meat ?? EatenBy(def.Donor);
			ItemDrop itemDrop2 = Item(def.Trophy);
			ItemDrop itemDrop3 = Item(prefab);
			ItemDrop itemDrop4 = Item(def.Core);
			ItemDrop itemDrop5 = ((def.Saddle.Length > 0) ? Item(def.Saddle) : null);
			if (!(itemDrop == null) && !(itemDrop2 == null) && !(itemDrop3 == null) && !(itemDrop4 == null) && (def.Saddle.Length <= 0 || !(itemDrop5 == null)))
			{
				List<KeyValuePair<ItemDrop, int>> list = new List<KeyValuePair<ItemDrop, int>>
				{
					new KeyValuePair<ItemDrop, int>(itemDrop2, def.TrophyAmount),
					new KeyValuePair<ItemDrop, int>(itemDrop3, 5),
					new KeyValuePair<ItemDrop, int>(itemDrop4, 2)
				};
				if (itemDrop5 != null)
				{
					list.Add(new KeyValuePair<ItemDrop, int>(itemDrop5, 1));
				}
				int tier = def.Tier;
				yield return new RecipeDef
				{
					Key = "Mount_" + def.Key,
					Result = itemDrop,
					Costs = list.ToArray(),
					Known = true,
					MinLevel = 3,
					Allowed = (Player player) => TraderTable.BiomeAtLeast(player, tier)
				};
			}
		}
		ItemDrop? Item(string? text)
		{
			if (text != null)
			{
				return db.GetItemPrefab(text)?.GetComponent<ItemDrop>();
			}
			return null;
		}
	}
}
