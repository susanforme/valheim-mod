using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using BepInEx;
using UnityEngine;
using VNEI.Logic.Compatibility;

namespace VNEI.Logic;

public static class Indexing
{
	private static IndexBatch pending;
	private static bool complete;

	internal static bool InProgress => pending != null;

	private static int currentKnownCount;

	private static bool currentShowOnlyKnown;

	private static Dictionary<string, Item> Items { get; } = new Dictionary<string, Item>();

	private static Dictionary<string, Item> ItemsByPreLocalizedName { get; } = new Dictionary<string, Item>();

	private static Dictionary<string, Item> ItemsByLocalizedName { get; } = new Dictionary<string, Item>();

	public static event Action<GameObject> OnIndexingItems;

	public static event Action<GameObject> OnDisableItems;

	public static event Action AfterDisableItems;

	public static event Action<Recipe> OnIndexingRecipes;

	public static event Action<GameObject> OnIndexingItemRecipes;

	public static event Action AfterIndexingItems;

	public static event Action AfterIndexingRecipes;

	public static event Action IndexFinished;

	public static event Action AfterUpdateKnownItems;

	internal static void Reset()
	{
		pending?.Dispose();
		pending = null;
		complete = false;
		Items.Clear();
		ItemsByPreLocalizedName.Clear();
		ItemsByLocalizedName.Clear();
		RecipeInfo.Recipes.Clear();
		ModNames.Reset();
		currentKnownCount = -1;
	}

	// Preserve synchronous completion for external callers of the original VNEI API.
	public static void IndexAll() => Advance(long.MaxValue);

	internal static bool IndexFrame() => Advance(Stopwatch.GetTimestamp() + Stopwatch.Frequency / 1000);

	private static bool Advance(long deadline)
	{
		if (complete) return true;
		if (!ZNetScene.instance)
		{
			Log.LogWarning("Cannot index: ZNetScene.instance is null");
			return false;
		}
		pending ??= new IndexBatch(Build());
		if (!pending.Advance(deadline)) return false;
		pending.Dispose();
		pending = null;
		complete = true;
		try
		{
			IndexFinished?.Invoke();
		}
		catch (Exception data)
		{
			Log.LogError(data);
		}
		return true;
	}

	private static IEnumerable<byte> Build()
	{
		Log.LogInfo("Index items and recipes");
		ModNames.IndexModNames();
		yield return 0;
		Dictionary<string, PieceTable> pieceTables = new Dictionary<string, PieceTable>();
		List<GameObject> prefabs = GetPrefabs();
		foreach (var step in IndexItems(prefabs, pieceTables)) yield return step;
		foreach (var step in DisableItems(prefabs)) yield return step;
		foreach (var step in IndexRecipes()) yield return step;
		foreach (var step in IndexItemRecipes(prefabs, pieceTables)) yield return step;
		foreach (RecipeInfo recipe in RecipeInfo.Recipes)
		{
			recipe.CalculateIsOnBlacklist();
			recipe.CalculateWidth();
			yield return 0;
		}
		FavouritesSave.Load();
		Log.LogInfo($"Loaded {GetActiveItems().Count()} items and {RecipeInfo.Recipes.Count} recipes");
	}

	private static List<GameObject> GetPrefabs()
	{
		HashSet<GameObject> first = new HashSet<GameObject>(ZNetScene.instance.m_prefabs);
		HashSet<GameObject> second = new HashSet<GameObject>(ZNetScene.instance.m_namedPrefabs.Values);
		List<GameObject> list = first.Union(second).ToList();
		list.RemoveAll((GameObject prefab) => !prefab);
		return list;
	}

	private static IEnumerable<byte> IndexItems(List<GameObject> prefabs, Dictionary<string, PieceTable> pieceTables)
	{
		AddItem(new Item("vnei_any_item", "$vnei_any_item", string.Empty, null, ItemType.Undefined, null));
		AddItem(new Item("vnei_unknown_item", "$vnei_unknown_item", string.Empty, null, ItemType.Undefined, null));
		AddItem(new Item("vnei_all_stations", "$vnei_all_stations", "", null, ItemType.Undefined, null));
		AddItem(new Item("vnei_hand_station", "$vnei_hand_station", "", Plugin.Instance.inventoryIcon, ItemType.Undefined, null));
		AddItem(new Item("vnei_no_station", "$vnei_no_station", "", null, ItemType.Undefined, null));
		Plugin.Instance.allStations = GetItem("vnei_all_stations");
		Plugin.Instance.handStation = GetItem("vnei_hand_station");
		Plugin.Instance.noStation = GetItem("vnei_no_station");
		DisableItem("vnei_any_item", "is not an item");
		DisableItem("vnei_unknown_item", "is not an item");
		DisableItem("vnei_all_stations", "is not an item");
		DisableItem("vnei_hand_station", "is not an item");
		DisableItem("vnei_no_station", "is not an item");
		foreach (GameObject prefab in prefabs)
		{
			yield return 0;
			if (!prefab) continue;
			string name = prefab.name;
			string text = string.Empty;
			if (prefab.TryGetComponent<HoverText>(out var component))
			{
				text = component.m_text;
			}
			if (string.IsNullOrEmpty(text) && prefab.TryGetComponent<CraftingStation>(out var component2))
			{
				text = component2.m_name;
			}
			if (name.StartsWith("TreasureChest"))
			{
				TryAddItem(prefab, (Piece i) => i.m_name, text, ItemType.Piece, (Piece i) => i.m_description, (Piece i) => i.m_icon);
			}
			if (prefab.TryGetComponent<ItemDrop>(out var component3))
			{
				ItemDrop.ItemData itemData = component3.m_itemData;
				Sprite icon = null;
				if (itemData?.m_shared == null) continue;
				if (itemData.m_shared.m_icons?.Length > 0)
				{
					icon = itemData.GetIcon();
				}
				if (itemData.m_shared.m_damageModifiers == null)
				{
					itemData.m_shared.m_damageModifiers = new List<HitData.DamageModPair>();
				}
				ItemType itemType = ItemTypeHelper.GetItemType(itemData);
				ItemDrop.ItemData.SharedData shared = itemData.m_shared;
				Item item = new Item(name, shared.m_name, shared.m_description, icon, itemType, prefab, shared.m_maxQuality);
				item.itemDropType = itemData.m_shared.m_itemType;
				AddItem(item);
				if ((bool)itemData.m_shared.m_buildPieces)
				{
					pieceTables[CleanupName(name)] = itemData.m_shared.m_buildPieces;
				}
			}
			TryAddItem(prefab, (Character i) => i.m_name, text, ItemType.Creature);
			TryAddItem(prefab, (MineRock i) => i.m_name, text, ItemType.Undefined);
			TryAddItem(prefab, (MineRock5 i) => i.m_name, text, ItemType.Undefined);
			TryAddItem(prefab, (DropOnDestroyed i) => string.Empty, text, ItemType.Undefined);
			TryAddItem(prefab, (Pickable i) => string.Empty, text, ItemType.Undefined);
			TryAddItem(prefab, (SpawnArea i) => string.Empty, text, ItemType.Creature);
			TryAddItem(prefab, (Destructible i) => string.Empty, text, ItemType.Undefined);
			TryAddItem(prefab, (TreeBase i) => string.Empty, text, ItemType.Undefined);
			TryAddItem(prefab, (Trader i) => i.m_name, text, ItemType.Undefined);
			try
			{
				Indexing.OnIndexingItems?.Invoke(prefab);
			}
			catch (Exception data)
			{
				Log.LogError(data);
			}
		}
		foreach (PieceTable value in pieceTables.Values)
		{
			if (!value) continue;
			foreach (GameObject piece in value.m_pieces.ToArray())
			{
				yield return 0;
				if (!piece) continue;
				TryAddItem(piece, (Piece i) => i.m_name, piece.name, ItemType.Piece, (Piece i) => i.m_description, (Piece i) => i.m_icon);
				try
				{
					Indexing.OnIndexingItems?.Invoke(piece);
				}
				catch (Exception data2)
				{
					Log.LogError(data2);
				}
			}
		}
		try
		{
			Indexing.AfterIndexingItems?.Invoke();
		}
		catch (Exception data3)
		{
			Log.LogError(data3);
		}
	}

	private static IEnumerable<byte> DisableItems(List<GameObject> prefabs)
	{
		foreach (GameObject prefab in prefabs)
		{
			yield return 0;
			if (!prefab) continue;
			if (prefab.TryGetComponent<Humanoid>(out var component2))
			{
				DisableArray(prefab, component2.m_defaultItems);
				DisableArray(prefab, component2.m_randomWeapon);
				DisableArray(prefab, component2.m_randomShield);
				DisableArray(prefab, component2.m_randomArmor);
				if (component2.m_randomSets != null)
				{
					Humanoid.ItemSet[] randomSets = component2.m_randomSets;
					for (int i = 0; i < randomSets.Length; i++)
					{
						DisableArray(prefab, randomSets[i]?.m_items);
					}
				}
				DisableEffectList(prefab, component2.m_hitEffects);
				DisableEffectList(prefab, component2.m_critHitEffects);
				DisableEffectList(prefab, component2.m_backstabHitEffects);
				DisableEffectList(prefab, component2.m_deathEffects);
				DisableEffectList(prefab, component2.m_waterEffects);
				DisableEffectList(prefab, component2.m_tarEffects);
				DisableEffectList(prefab, component2.m_slideEffects);
				DisableEffectList(prefab, component2.m_jumpEffects);
				DisableEffectList(prefab, component2.m_pickupEffects);
				DisableEffectList(prefab, component2.m_dropEffects);
				DisableEffectList(prefab, component2.m_consumeItemEffects);
				DisableEffectList(prefab, component2.m_equipEffects);
				DisableEffectList(prefab, component2.m_perfectBlockEffect);
			}
			try
			{
				Indexing.OnDisableItems?.Invoke(prefab);
			}
			catch (Exception data)
			{
				Log.LogError(data);
			}
		}
		try
		{
			Indexing.AfterDisableItems?.Invoke();
		}
		catch (Exception data2)
		{
			Log.LogError(data2);
		}
	}

	private static void DisableArray(GameObject from, GameObject[] array)
	{
		if (array == null)
		{
			return;
		}
		foreach (GameObject item in array.Where((GameObject i) => i))
		{
			ItemDrop component = item.GetComponent<ItemDrop>();
			if ((bool)component)
			{
				ItemDrop.ItemData itemData = component.m_itemData;
				if (itemData != null && itemData.m_shared?.m_icons?.Length > 0)
				{
					continue;
				}
			}
			DisableItem(item.name, "is defaultItem from " + from.name);
		}
	}

	private static void DisableEffectList(GameObject from, EffectList effectList)
	{
		if (effectList?.m_effectPrefabs == null)
		{
			return;
		}
		foreach (EffectList.EffectData item in effectList.m_effectPrefabs.Where((EffectList.EffectData i) => i != null && (bool)i.m_prefab))
		{
			DisableItem(item.m_prefab.name, "is defaultItem from " + from.name);
		}
	}

	private static IEnumerable<byte> IndexRecipes()
	{
		if (!ObjectDB.instance)
		{
			Log.LogWarning("Cannot index recipes: ObjectDB.instance is null");
			yield break;
		}
		foreach (Recipe recipe in ObjectDB.instance.m_recipes.ToArray())
		{
			yield return 0;
			if (!recipe || !recipe.m_item || recipe.m_item.m_itemData?.m_shared == null) continue;
			bool flag = WackysDatabaseCompat.HasRecipeEnableOverride(recipe);
			if (!(recipe.m_enabled || flag))
			{
				continue;
			}
			for (int i = 1; i <= recipe.m_item.m_itemData.m_shared.m_maxQuality; i++)
			{
				if ((!flag || i != 1 || !WackysDatabaseCompat.CanBeUpgraded(recipe)) && (!flag || i <= 1 || !WackysDatabaseCompat.CanBeCrafted(recipe)))
				{
					AddRecipeToItems(new RecipeInfo(recipe, i));
				}
			}
			try
			{
				Indexing.OnIndexingRecipes?.Invoke(recipe);
			}
			catch (Exception data)
			{
				Log.LogError(data);
			}
		}
	}

	private static IEnumerable<byte> IndexItemRecipes(List<GameObject> prefabs, Dictionary<string, PieceTable> pieceTables)
	{
		foreach (GameObject prefab in prefabs)
		{
			yield return 0;
			if (!prefab) continue;
			TryAddRecipeToItemsForEach(prefab, (Smelter i) => i.m_conversion, (Smelter s, Smelter.ItemConversion i) => new RecipeInfo(i, s));
			TryAddRecipeToItemsForEach(prefab, (Fermenter i) => i.m_conversion, (Fermenter f, Fermenter.ItemConversion i) => new RecipeInfo(i, f));
			TryAddRecipeToItemsForEach(prefab, (CookingStation i) => i.m_conversion, (CookingStation c, CookingStation.ItemConversion i) => new RecipeInfo(i, c));
			if (prefab.TryGetComponent<Incinerator>(out var component))
			{
				AddRecipeToItems(new RecipeInfo(component));
				foreach (Incinerator.IncineratorConversion conversion in component.m_conversions)
				{
					if (conversion.m_requireOnlyOneIngredient)
					{
						foreach (Incinerator.Requirement requirement in conversion.m_requirements)
						{
							AddRecipeToItems(new RecipeInfo(conversion, requirement, component));
						}
					}
					else
					{
						AddRecipeToItems(new RecipeInfo(conversion, component));
					}
				}
			}
			TryAddRecipeToItems(prefab, (CharacterDrop i) => new RecipeInfo(i), (CharacterDrop i) => i.GetComponent<Character>());
			TryAddRecipeToItems(prefab, (Growup i) => new RecipeInfo(i));
			TryAddRecipeToItems(prefab, (MineRock i) => new RecipeInfo(prefab, i.m_dropItems));
			TryAddRecipeToItems(prefab, (MineRock5 i) => new RecipeInfo(prefab, i.m_dropItems));
			TryAddRecipeToItems(prefab, (DropOnDestroyed i) => new RecipeInfo(prefab, i.m_dropWhenDestroyed));
			prefab.TryGetComponent<Piece>(out var component2);
			if ((bool)component2 && prefab.TryGetComponent<Container>(out var component3) && component3.m_defaultItems?.m_drops?.Count > 0)
			{
				AddRecipeToItems(new RecipeInfo(component3.gameObject, component3.m_defaultItems));
			}
			TryAddRecipeToItems(prefab, (Pickable i) => new RecipeInfo(prefab, i));
			TryAddRecipeToItems(prefab, (SpawnArea i) => new RecipeInfo(i));
			if (prefab.TryGetComponent<Destructible>(out var component4))
			{
				if ((bool)component4.m_spawnWhenDestroyed && GetItem(component4.m_spawnWhenDestroyed.name) != null)
				{
					AddRecipeToItems(new RecipeInfo(component4));
				}
				else if (component4.enabled && !prefab.GetComponent<DropOnDestroyed>() && !prefab.GetComponent<Plant>())
				{
					DisableItem(prefab.name, "destructible.m_spawnWhenDestroyed is null or not indexed");
				}
			}
			TryAddRecipeToItems(prefab, (TreeBase i) => new RecipeInfo(i));
			TryAddRecipeToItemsForEach(prefab, (Trader i) => i.m_items, (Trader t, Trader.TradeItem i) => new RecipeInfo(t, i));
			try
			{
				Indexing.OnIndexingItemRecipes?.Invoke(prefab);
			}
			catch (Exception data)
			{
				Log.LogError(data);
			}
		}
		foreach (KeyValuePair<string, PieceTable> pieceTable in pieceTables)
		{
			if (!pieceTable.Value)
			{
				Log.LogDebug("IndexItemRecipes: pieceTable " + pieceTable.Key + " is null");
				continue;
			}
			foreach (GameObject piece in pieceTable.Value.m_pieces.ToArray())
			{
				yield return 0;
				Piece component5;
				if (!piece)
				{
					Log.LogDebug("IndexItemRecipes: prefab in pieceTables " + pieceTable.Key + " is null");
				}
				else if (piece.TryGetComponent<Piece>(out component5) && !component5.m_repairPiece)
				{
					AddRecipeToItems(new RecipeInfo(piece, component5, GetItem(pieceTable.Key)));
				}
			}
		}
		try
		{
			Indexing.AfterIndexingRecipes?.Invoke();
		}
		catch (Exception data2)
		{
			Log.LogError(data2);
		}
	}

	private static void TryAddItem<T>(GameObject target, Func<T, string> getName, string fallbackLocalizedName, ItemType itemType, Func<T, string> getDescription = null, Func<T, Sprite> getIcon = null) where T : Component
	{
		if (!target.TryGetComponent<T>(out var component))
		{
			return;
		}
		try
		{
			string description = getDescription?.Invoke(component) ?? string.Empty;
			Sprite icon = getIcon?.Invoke(component);
			string text = getName(component);
			if (string.IsNullOrEmpty(text))
			{
				text = fallbackLocalizedName;
			}
			Item item = new Item(target.name, text, description, icon, itemType, target);
			AddItem(item);
		}
		catch (Exception ex)
		{
			Log.LogError(target.name + Environment.NewLine + ex?.ToString() + Environment.NewLine);
		}
	}

	private static void TryAddRecipeToItems<T>(GameObject target, Func<T, RecipeInfo> getRecipe, Func<T, bool> check = null) where T : Component
	{
		if (target.TryGetComponent<T>(out var component) && (check == null || check(component)))
		{
			RecipeInfo recipeInfo;
			try
			{
				recipeInfo = getRecipe(component);
			}
			catch (Exception ex)
			{
				Log.LogError(target.name + Environment.NewLine + ex?.ToString() + Environment.NewLine);
				return;
			}
			AddRecipeToItems(recipeInfo);
		}
	}

	private static void TryAddRecipeToItemsForEach<T1, T2>(GameObject target, Func<T1, List<T2>> getArray, Func<T1, T2, RecipeInfo> getRecipe) where T1 : Component
	{
		if (!target.TryGetComponent<T1>(out var component))
		{
			return;
		}
		var conversions = getArray(component);
		if (conversions == null) return;
		foreach (T2 item in conversions)
		{
			try
			{
				AddRecipeToItems(getRecipe(component, item));
			}
			catch (Exception ex)
			{
				Log.LogError(target.name + Environment.NewLine + ex?.ToString() + Environment.NewLine);
			}
		}
	}

	public static bool HasIndexed()
	{
		return complete;
	}

	public static void DisableItem(string name, string context)
	{
		Item item = GetItem(name);
		if (item != null)
		{
			item.isActive = false;
		}
	}

	public static void AddItem(Item item)
	{
		string key = CleanupName(item.internalName);
		if (!Items.ContainsKey(key))
		{
			Items[key] = item;
		}
		if (!string.IsNullOrEmpty(item.preLocalizeName) && (!ItemsByPreLocalizedName.TryGetValue(item.preLocalizeName, out var value) || IsSaplingItem(value)))
		{
			ItemsByPreLocalizedName[item.preLocalizeName] = item;
		}
		if (!string.IsNullOrEmpty(item.localizedName) && (!ItemsByLocalizedName.TryGetValue(item.localizedName, out var value2) || IsSaplingItem(value2)))
		{
			ItemsByLocalizedName[item.localizedName] = item;
		}
	}

	private static bool IsSaplingItem(Item item)
	{
		return item.internalName.StartsWith("sapling_") || (item.prefab && item.prefab.GetComponent<Plant>());
	}

	public static void ItemObtainedInRecipe(string name, RecipeInfo recipeInfo)
	{
		Item item = GetItem(name);
		if (item != null)
		{
			item.result.Add(recipeInfo);
		}
		else
		{
			Log.LogDebug("cannot add recipe to obtaining, '" + CleanupName(name) + "' is not indexed");
		}
	}

	public static void ItemUsedInRecipe(string name, RecipeInfo recipeInfo)
	{
		Item item = GetItem(name);
		if (item != null)
		{
			item.ingredient.Add(recipeInfo);
		}
		else
		{
			Log.LogDebug("cannot add recipe to using, '" + CleanupName(name) + "' is not indexed");
		}
	}

	public static void AddRecipeToItems(RecipeInfo recipeInfo)
	{
		foreach (Part item in recipeInfo.Ingredients.SelectMany((KeyValuePair<Amount, List<Part>> i) => i.Value))
		{
			ItemUsedInRecipe(item.item.internalName, recipeInfo);
		}
		foreach (Part item2 in recipeInfo.Results.SelectMany((KeyValuePair<Amount, List<Part>> i) => i.Value))
		{
			ItemObtainedInRecipe(item2.item.internalName, recipeInfo);
		}
		foreach (Part station in recipeInfo.Stations)
		{
			ItemUsedInRecipe(station.item.internalName, recipeInfo);
		}
	}

	public static string CleanupName(string name)
	{
		return name.Replace("JVLmock_", "").ToLower();
	}

	[Obsolete]
	public static void SetModOfPrefab(string prefabName, BepInPlugin mod)
	{
		ModNames.SetModOfPrefab(prefabName, mod);
	}

	[Obsolete]
	public static BepInPlugin GetModByPrefabName(string name)
	{
		return ModNames.GetModByPrefabName(name);
	}

	public static IEnumerable<KeyValuePair<string, Item>> GetActiveItems()
	{
		return Items.Where((KeyValuePair<string, Item> i) => i.Value.isActive);
	}

	public static Item GetItem(string name)
	{
		if (Items.TryGetValue(CleanupName(name), out var value))
		{
			return value;
		}
		if (ItemsByPreLocalizedName.TryGetValue(name, out value))
		{
			return value;
		}
		if (ItemsByLocalizedName.TryGetValue(name, out value))
		{
			return value;
		}
		return null;
	}

	public static void UpdateKnown()
	{
		if (!complete || !Player.m_localPlayer)
		{
			return;
		}
		int num = Player.m_localPlayer.m_knownMaterial.Count + Player.m_localPlayer.m_knownRecipes.Count + Player.m_localPlayer.m_knownStations.Count + Player.m_localPlayer.m_knownTexts.Count + Player.m_localPlayer.m_knownBiome.Count;
		if (currentKnownCount == num && currentShowOnlyKnown == Plugin.ShowOnlyKnown)
		{
			return;
		}
		currentKnownCount = num;
		currentShowOnlyKnown = Plugin.ShowOnlyKnown;
		foreach (Item value in Items.Values)
		{
			value.UpdateSelfKnown();
		}
		foreach (RecipeInfo recipe in RecipeInfo.Recipes)
		{
			recipe.UpdateKnown();
		}
		foreach (Item value2 in Items.Values)
		{
			value2.UpdateKnown();
		}
		Indexing.AfterUpdateKnownItems?.Invoke();
	}
}
