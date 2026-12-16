using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using HypnoCode;
using HypnoCode.Crafting;
using HypnoCode.Dungeons;
using ImmersiveTrader.Armor;
using ImmersiveTrader.Chains;
using ImmersiveTrader.Components;
using ImmersiveTrader.Depots;
using ImmersiveTrader.Models;
using ImmersiveTrader.Mounts;
using ImmersiveTrader.Weapons;
using TMPro;
using UnityEngine;

namespace ImmersiveTrader;

internal static class TraderTable
{
	[HarmonyPatch(typeof(Localization), "SetupLanguage")]
	internal static class LanguagePatch
	{
		private static void Postfix(Localization __instance)
		{
			AddWords(__instance);
		}
	}

	[HarmonyPatch(typeof(Player), "HaveRequirements", new Type[]
	{
		typeof(Recipe),
		typeof(bool),
		typeof(int),
		typeof(int)
	})]
	internal static class ShipRequirementsPatch
	{
		private static void Postfix(Player __instance, Recipe recipe, bool discover, int qualityLevel, ref bool __result)
		{
			if (!(!__result | discover) && IsShipRecipe(recipe) && !__instance.NoCostCheat())
			{
				ShipUpgrade shipUpgrade = ShipUpgrades.Find(recipe.m_item.gameObject.name);
				if (shipUpgrade != null && ShipDenial(__instance, shipUpgrade, qualityLevel) != null)
				{
					__result = false;
				}
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "UpdateRecipe")]
	internal static class ShipDescriptionPatch
	{
		private static void Postfix(InventoryGui __instance, InventoryGui.RecipeDataPair ___m_selectedRecipe)
		{
			try
			{
				Player localPlayer = Player.m_localPlayer;
				if (localPlayer == null || __instance.m_recipeDecription == null)
				{
					return;
				}
				Recipe recipe = ___m_selectedRecipe.Recipe;
				ItemDrop.ItemData itemData = ___m_selectedRecipe.ItemData;
				if (recipe == null || !IsShipRecipe(recipe))
				{
					return;
				}
				ShipUpgrade shipUpgrade = ShipUpgrades.Find(recipe.m_item.gameObject.name);
				if (!(shipUpgrade == null))
				{
					string text = ShipDenial(localPlayer, shipUpgrade, (itemData == null) ? 1 : (itemData.m_quality + 1));
					if (text != null)
					{
						TMP_Text recipeDecription = __instance.m_recipeDecription;
						recipeDecription.text = recipeDecription.text + "\n\n<color=#ff6a5a>" + text + "</color>";
					}
				}
			}
			catch (Exception ex)
			{
				LogLimit.Warn(Plugin.Log, "ship.description", "The ship upgrade's note could not be added: " + ex.Message);
			}
		}
	}

	internal const string StationName = "$it_traders_bench";

	private static readonly MethodInfo? AddWord = AccessTools.Method(typeof(Localization), "AddWord", new Type[2]
	{
		typeof(string),
		typeof(string)
	});

	internal const int MinReputation = 2;

	internal const int ShardsPerCore = 5;

	internal const int ShardsPerBrokenCore = 3;

	internal const int DecorationsReputation = 4;

	private static readonly Dictionary<string, string> TrophyOf = new Dictionary<string, string>
	{
		["Meadows"] = "TD_TrophyCryptWarden",
		["BlackForest"] = "TD_TrophyWarrior",
		["Swamp"] = "TD_TrophyMire",
		["Mountains"] = "TD_TrophyFrostGuardian"
	};

	internal const int UtilitiesPage = 4;

	internal const int ForgeUse = 2;

	private static readonly Dictionary<int, string> TraderOfStation = new Dictionary<int, string>();

	internal static void AddWords(Localization? localization)
	{
		if (localization == null)
		{
			return;
		}
		if (AddWord == null)
		{
			Plugin.Log.LogWarning("The game's Localization.AddWord was not found: the Traders bench shows its token.");
			return;
		}
		try
		{
			AddWord.Invoke(localization, new object[2]
			{
				"$it_traders_bench".TrimStart('$'),
				Tr.T("Traders bench")
			});
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("The Traders bench's name could not be put into the game's words: " + ex.Message);
		}
	}

	internal static void Define()
	{
		Stations.Log = Plugin.Log;
		StationDef stationDef = new StationDef();
		stationDef.Name = "$it_traders_bench";
		stationDef.Icon = () => TraderWorkbench.Icon;
		stationDef.RecipePrefix = "IT_Table_";
		stationDef.Refusal = Refusal;
		stationDef.HoverNote = Note;
		stationDef.Recipes = Recipes;
		stationDef.LevelOf = StationLevel;
		stationDef.ExtraTab = () => Tr.T("Ship upgrade").ToUpperInvariant();
		stationDef.ExtraWindow = ShipAddons.Window;
		stationDef.ExtraTabPage = 2;
		stationDef.DefaultPage = 3;
		stationDef.Pages = new Page[5]
		{
			new Page
			{
				Topic = () => Tr.T("Armors"),
				Text = () => "",
				Icon = ArmorIcon,
				AsIs = true,
				Has = Page.IsArmor
			},
			new Page
			{
				Topic = () => Tr.T("Decorations"),
				Text = () => "",
				Icon = DecorIcon,
				AsIs = true,
				Has = IsDecorationRecipe
			},
			new Page
			{
				Topic = () => Tr.T("Ship upgrades"),
				Text = () => "",
				Icon = ShipIcon,
				AsIs = true,
				Has = IsShipPageRecipe
			},
			new Page
			{
				Topic = () => Tr.T("Cores"),
				Text = () => "",
				Icon = CoreIcon,
				AsIs = true,
				Has = (Recipe r) => !Page.IsArmor(r) && !IsDecorationRecipe(r) && !IsShipPageRecipe(r) && !IsUtilityRecipe(r)
			},
			new Page
			{
				Topic = () => Tr.T("Utilities"),
				Text = () => "",
				Icon = UtilityIcon,
				AsIs = true,
				Has = IsUtilityRecipe
			}
		};
		Stations.Register(stationDef);
	}

	private static bool IsDecorationRecipe(Recipe recipe)
	{
		if (!Carvings.IsScrollRecipe(recipe))
		{
			return Banners.IsScrollRecipe(recipe);
		}
		return true;
	}

	private static bool IsUtilityRecipe(Recipe recipe)
	{
		if (!TrophyChains.IsRecipe(recipe) && !Depot.IsRecipe(recipe))
		{
			return MountsPart.IsRecipe(recipe);
		}
		return true;
	}

	internal static void Attach(GameObject copy)
	{
		AddWords(Localization.instance);
		Stations.Attach(copy, "$it_traders_bench");
		CraftingStation component = copy.GetComponent<CraftingStation>();
		if (component != null)
		{
			component.m_useAnimation = 2;
		}
	}

	private static Sprite? ArmorIcon()
	{
		return EmbeddedAssets.LoadSprite("IT.QuestIcons.table_tab_armor.png", "IT_TableTabArmor", TextureWrapMode.Clamp, "Missing icon for the table's Armor tab.", missingIsError: true, mipmaps: false, FilterMode.Bilinear);
	}

	private static Sprite? DecorIcon()
	{
		return EmbeddedAssets.LoadSprite("IT.QuestIcons.table_tab_decor.png", "IT_TableTabDecor", TextureWrapMode.Clamp, "Missing icon for the table's Decorations tab.", missingIsError: true, mipmaps: false, FilterMode.Bilinear);
	}

	private static Sprite? ShipIcon()
	{
		return EmbeddedAssets.LoadSprite("ImmersiveTrader.Assets.TabContracts.png", "IT_TableTabShip", TextureWrapMode.Clamp, "Missing icon for the table's Ship tab.", missingIsError: true, mipmaps: false, FilterMode.Bilinear);
	}

	internal static Sprite? DecorationsIcon()
	{
		return DecorIcon();
	}

	private static Sprite? UtilityIcon()
	{
		return EmbeddedAssets.LoadSprite("IT.QuestIcons.table_tab_utility.png", "IT_TableTabUtility", TextureWrapMode.Clamp, "Missing icon for the table's Utilities tab.", missingIsError: true, mipmaps: false, FilterMode.Bilinear);
	}

	private static Sprite? CoreIcon()
	{
		return EmbeddedAssets.LoadSprite("IT.QuestIcons.table_tab_core.png", "IT_TableTabCore", TextureWrapMode.Clamp, "Missing icon for the table's Core tab.", missingIsError: true, mipmaps: false, FilterMode.Bilinear);
	}

	private static string TraderOf(CraftingStation station)
	{
		TraderCampBlueprint traderCampBlueprint = station.GetComponentInParent<TraderCampBlueprint>() ?? TraderCampBlueprint.Nearest(station.transform.position, 80f);
		if (!(traderCampBlueprint != null))
		{
			return string.Empty;
		}
		return traderCampBlueprint.TraderId;
	}

	internal static string TraderHere(Player player)
	{
		CraftingStation craftingStation = ((player != null) ? player.GetCurrentCraftingStation() : null);
		if (!(craftingStation != null) || !(craftingStation.m_name == "$it_traders_bench"))
		{
			return string.Empty;
		}
		return TraderOf(craftingStation);
	}

	private static string NameOf(string trader)
	{
		return TraderRegistry.Traders.FirstOrDefault((TraderDefinition t) => t.Id == trader)?.Name ?? trader;
	}

	private static int LevelWith(Player player, string trader, out bool known)
	{
		known = ZNet.instance == null || ZNet.instance.IsServer() || MultiplayerNetwork.TryGetCachedReputation(player, trader, out var _);
		return TraderReputation.GetLevel(player, trader);
	}

	private static string? Refusal(CraftingStation station, Player player)
	{
		string text = TraderOf(station);
		if (text.Length == 0)
		{
			return null;
		}
		int num = LevelWith(player, text, out var known);
		if (known && num >= 2)
		{
			return null;
		}
		if (!known)
		{
			return Tr.F("Checking your standing with {0}. Try again in a moment.", NameOf(text));
		}
		return Tr.F("{0} does not let you use the bench yet. It needs reputation level {1}.", NameOf(text), 2);
	}

	private static string? Note(CraftingStation station)
	{
		string text = TraderOf(station);
		if (text.Length == 0 || Player.m_localPlayer == null)
		{
			return null;
		}
		int num = LevelWith(Player.m_localPlayer, text, out var known);
		if (!known || num >= 2)
		{
			return null;
		}
		return Tr.F("Needs reputation level {0} with {1}.", 2, NameOf(text));
	}

	private static bool DecorationsAllowed(Player player)
	{
		CraftingStation currentCraftingStation = player.GetCurrentCraftingStation();
		if (currentCraftingStation == null)
		{
			return false;
		}
		string text = TraderOf(currentCraftingStation);
		if (text.Length == 0)
		{
			return true;
		}
		int num = LevelWith(player, text, out var known);
		if (known)
		{
			return num >= 4;
		}
		return false;
	}

	private static int StationLevel(CraftingStation station)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || station == null)
		{
			return 5;
		}
		int instanceID = station.GetInstanceID();
		if (!TraderOfStation.TryGetValue(instanceID, out string value))
		{
			value = TraderOf(station);
			if (value.Length > 0)
			{
				TraderOfStation[instanceID] = value;
			}
		}
		bool known;
		if (value.Length != 0)
		{
			return LevelWith(localPlayer, value, out known);
		}
		return 5;
	}

	internal static int StandingWith(Player player, string trader, out bool known)
	{
		return LevelWith(player, trader, out known);
	}

	internal static bool IsKitRecipe(Recipe recipe)
	{
		if (recipe != null && recipe.m_item != null)
		{
			return recipe.m_item.gameObject.name == "IT_ShipRepairKit";
		}
		return false;
	}

	internal static bool IsShipPageRecipe(Recipe recipe)
	{
		if (!IsShipRecipe(recipe))
		{
			return IsKitRecipe(recipe);
		}
		return true;
	}

	internal static bool IsShipRecipe(Recipe recipe)
	{
		if (recipe != null && recipe.m_item != null)
		{
			return ShipUpgrades.Find(recipe.m_item.gameObject.name) != null;
		}
		return false;
	}

	private static List<int> Tiers(IEnumerable<string> biomes)
	{
		return (from b in biomes
			select Array.IndexOf(ShipUpgrades.Biomes, b) into i
			where i >= 0
			select i).ToList();
	}

	internal static string? ShipDenial(Player player, ShipUpgrade upgrade, int level)
	{
		CraftingStation currentCraftingStation = player.GetCurrentCraftingStation();
		if (currentCraftingStation == null)
		{
			return null;
		}
		string trader = TraderOf(currentCraftingStation);
		if (trader.Length == 0)
		{
			return null;
		}
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition t) => t.Id == trader);
		List<string> list = ShipUpgrades.AllowedBiomes(upgrade, level);
		if (traderDefinition == null || traderDefinition.IsLegendary || !Tiers(list).Contains(traderDefinition.BiomeTier))
		{
			return Tr.F("Only the traders of {0} make this.", string.Join(", ", list.Select(ShipUpgrades.BiomeName)));
		}
		int num = LevelWith(player, trader, out var known);
		int num2 = ShipUpgrades.Reputation(upgrade.Part, level);
		if (!known)
		{
			return Tr.F("Checking your standing with {0}. Try again in a moment.", NameOf(trader));
		}
		if (num >= num2)
		{
			return null;
		}
		return Tr.F("Needs reputation level {0} with {1}.", num2, NameOf(trader));
	}

	internal static bool ShipAllowedHere(Player player, ShipUpgrade upgrade, int level)
	{
		CraftingStation currentCraftingStation = player.GetCurrentCraftingStation();
		if (currentCraftingStation == null)
		{
			return false;
		}
		string trader = TraderOf(currentCraftingStation);
		if (trader.Length == 0)
		{
			return true;
		}
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition t) => t.Id == trader);
		if (traderDefinition != null && !traderDefinition.IsLegendary)
		{
			return Tiers(ShipUpgrades.AllowedBiomes(upgrade, level)).Contains(traderDefinition.BiomeTier);
		}
		return false;
	}

	internal static string? ShipReputationLine(Player player, ShipUpgrade upgrade, int level, out bool met)
	{
		met = true;
		CraftingStation currentCraftingStation = player.GetCurrentCraftingStation();
		string text = ((currentCraftingStation != null) ? TraderOf(currentCraftingStation) : "");
		if (text.Length == 0)
		{
			return null;
		}
		int num = LevelWith(player, text, out var known);
		int num2 = ShipUpgrades.Reputation(upgrade.Part, level);
		met = known && num >= num2;
		return Tr.F("Needs reputation level {0} with {1}.", num2, NameOf(text));
	}

	private static bool ShipVisible(Player player, ShipUpgrade upgrade)
	{
		CraftingStation currentCraftingStation = player.GetCurrentCraftingStation();
		if (currentCraftingStation == null)
		{
			return false;
		}
		if (upgrade.Part == ShipPart.Lantern && (!(InventoryGui.instance != null) || !InventoryGui.instance.InUpradeTab()))
		{
			return false;
		}
		string trader = TraderOf(currentCraftingStation);
		if (trader.Length == 0)
		{
			return true;
		}
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition t) => t.Id == trader);
		if (traderDefinition == null || traderDefinition.IsLegendary)
		{
			return false;
		}
		return Tiers(ShipUpgrades.AllowedBiomes(upgrade, 1)).Contains(traderDefinition.BiomeTier);
	}

	private static IEnumerable<RecipeDef> ShipRecipes(ObjectDB db)
	{
		foreach (ShipUpgrade item5 in from x in ShipUpgrades.All()
			where x.Level == 1
			select x)
		{
			ItemDrop itemDrop = Item(item5.Prefab);
			if (itemDrop == null)
			{
				continue;
			}
			List<KeyValuePair<ItemDrop, int[]>> list = new List<KeyValuePair<ItemDrop, int[]>>();
			foreach (var item6 in ShipUpgrades.CostsFor(item5))
			{
				string item = item6.Prefab;
				int[] item2 = item6.Amounts;
				ItemDrop itemDrop2 = Item(item);
				if (itemDrop2 == null)
				{
					MissingCost("Ship upgrade " + item5.Prefab, item);
					list.Clear();
					break;
				}
				list.Add(new KeyValuePair<ItemDrop, int[]>(itemDrop2, item2));
			}
			if (list.Count != 0)
			{
				ShipUpgrade upgrade = item5;
				yield return new RecipeDef
				{
					Key = "Ship_" + item5.Id,
					Result = itemDrop,
					CostsByQuality = list.ToArray(),
					Known = true,
					MinLevel = ((item5.Part == ShipPart.Lantern) ? 1 : ShipUpgrades.Reputation(item5.Part, 1)),
					Allowed = (Player p) => ShipVisible(p, upgrade)
				};
			}
		}
		ItemDrop itemDrop3 = Item("IT_ShipRepairKit");
		List<KeyValuePair<ItemDrop, int>> list2 = new List<KeyValuePair<ItemDrop, int>>();
		(string, int)[] cost = ShipRepairKit.Cost;
		for (int num = 0; num < cost.Length; num++)
		{
			(string, int) tuple = cost[num];
			string item3 = tuple.Item1;
			int item4 = tuple.Item2;
			ItemDrop itemDrop4 = Item(item3);
			if (itemDrop4 == null)
			{
				MissingCost("Ship repair kit", item3);
				list2.Clear();
				break;
			}
			list2.Add(new KeyValuePair<ItemDrop, int>(itemDrop4, item4));
		}
		if (itemDrop3 != null && list2.Count > 0)
		{
			yield return new RecipeDef
			{
				Key = "Ship_kit",
				Result = itemDrop3,
				Costs = list2.ToArray(),
				Known = true,
				MinLevel = 2
			};
		}
		ItemDrop? Item(string prefab)
		{
			return db.GetItemPrefab(prefab)?.GetComponent<ItemDrop>();
		}
	}

	private static void MissingCost(string what, string prefab)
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

	internal static bool ArmorBiomeAllowed(Player player, int biomeTier)
	{
		CraftingStation currentCraftingStation = player.GetCurrentCraftingStation();
		if (currentCraftingStation == null)
		{
			return false;
		}
		string trader = TraderOf(currentCraftingStation);
		if (trader.Length == 0)
		{
			return true;
		}
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition t) => t.Id == trader);
		if (traderDefinition != null && !traderDefinition.IsLegendary)
		{
			return traderDefinition.BiomeTier == biomeTier;
		}
		return false;
	}

	internal static bool BiomeAtLeast(Player player, int biomeTier)
	{
		CraftingStation currentCraftingStation = player.GetCurrentCraftingStation();
		if (currentCraftingStation == null)
		{
			return false;
		}
		string trader = TraderOf(currentCraftingStation);
		if (trader.Length == 0)
		{
			return true;
		}
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition t) => t.Id == trader);
		if (traderDefinition != null && !traderDefinition.IsLegendary)
		{
			return traderDefinition.BiomeTier >= biomeTier;
		}
		return false;
	}

	private static IEnumerable<RecipeDef> Recipes(ObjectDB db)
	{
		foreach (RecipeDef item2 in ShipRecipes(db))
		{
			yield return item2;
		}
		foreach (RecipeDef item3 in ArmorRecipes.All(db))
		{
			yield return item3;
		}
		foreach (RecipeDef item4 in WeaponSets.All(db))
		{
			yield return item4;
		}
		foreach (RelicDefinition item5 in RelicCatalog.All.Where((RelicDefinition c) => c.Kind == RelicKind.Core))
		{
			string biome = item5.Id.Substring(0, item5.Id.Length - "Core".Length);
			ItemDrop result = Item(item5.Prefab);
			ItemDrop shard = Item("IT_" + biome + "Shard");
			if (result == null || shard == null)
			{
				continue;
			}
			yield return new RecipeDef
			{
				Key = biome + "_Shards",
				Result = result,
				Ingredient = shard,
				Amount = 5
			};
			yield return new RecipeDef
			{
				Key = biome + "_Break",
				Result = shard,
				Ingredient = result,
				Amount = 1,
				ResultAmount = 3,
				Silent = true
			};
			if (TrophyOf.TryGetValue(biome, out string value))
			{
				ItemDrop itemDrop = Item(Host.Id(value));
				if ((object)itemDrop != null)
				{
					yield return new RecipeDef
					{
						Key = biome + "_Trophy",
						Result = result,
						Ingredient = itemDrop,
						Amount = 1
					};
				}
			}
		}
		foreach (RecipeDef item6 in TrophyChains.Recipes(db))
		{
			yield return item6;
		}
		foreach (RecipeDef item7 in Depot.Recipes(db))
		{
			yield return item7;
		}
		foreach (RecipeDef item8 in MountsPart.Recipes(db))
		{
			yield return item8;
		}
		Banners.Kind[] kinds = Banners.Kinds;
		foreach (Banners.Kind kind in kinds)
		{
			ItemDrop itemDrop2 = Banners.Scroll(db, kind.Key);
			if ((object)itemDrop2 == null)
			{
				continue;
			}
			if (kind.Biome.Length > 0)
			{
				ItemDrop itemDrop3 = Item("IT_" + kind.Biome + "Core");
				if ((object)itemDrop3 != null)
				{
					int tier = kind.Tier;
					yield return new RecipeDef
					{
						Key = "Banner_" + kind.Key,
						Result = itemDrop2,
						Ingredient = itemDrop3,
						Amount = 1,
						Known = true,
						MinLevel = 3,
						Allowed = (Player p) => ArmorBiomeAllowed(p, tier)
					};
				}
				continue;
			}
			List<KeyValuePair<ItemDrop, int>> list = new List<KeyValuePair<ItemDrop, int>>();
			string[] array = new string[3] { "Meadows", "BlackForest", "Swamp" };
			foreach (string text in array)
			{
				ItemDrop itemDrop4 = Item("IT_" + text + "Shard");
				if ((object)itemDrop4 != null)
				{
					list.Add(new KeyValuePair<ItemDrop, int>(itemDrop4, 1));
				}
			}
			if (list.Count == 3)
			{
				yield return new RecipeDef
				{
					Key = "Banner_" + kind.Key,
					Result = itemDrop2,
					Costs = list.ToArray(),
					Known = true,
					MinLevel = 2
				};
			}
		}
		foreach (RelicDefinition item9 in RelicCatalog.All.Where((RelicDefinition c) => c.Kind == RelicKind.Core))
		{
			string biome = item9.Id.Substring(0, item9.Id.Length - "Core".Length);
			int tier2 = Array.IndexOf(ShipUpgrades.Biomes, biome.ToLowerInvariant());
			if (tier2 < 0)
			{
				continue;
			}
			ItemDrop shard = Item(item9.Prefab);
			if ((object)shard == null)
			{
				continue;
			}
			(string Key, string Name)[] kinds2 = Carvings.Kinds;
			for (int num = 0; num < kinds2.Length; num++)
			{
				string item = kinds2[num].Key;
				ItemDrop itemDrop5 = Carvings.Scroll(db, item);
				if ((object)itemDrop5 != null)
				{
					yield return new RecipeDef
					{
						Key = "Carving_" + item + "_" + biome,
						Result = itemDrop5,
						Ingredient = shard,
						Amount = 1,
						Known = true,
						MinLevel = 4,
						Allowed = (Player p) => DecorationsAllowed(p) && ArmorBiomeAllowed(p, tier2)
					};
				}
			}
		}
		ItemDrop? Item(string prefab)
		{
			return db.GetItemPrefab(prefab)?.GetComponent<ItemDrop>();
		}
	}
}
