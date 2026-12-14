using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VNEI.Logic;

public class RecipeInfo
{
	public Dictionary<Amount, List<Part>> Ingredients { get; private set; } = new Dictionary<Amount, List<Part>>();

	public Dictionary<Amount, List<Part>> Results { get; private set; } = new Dictionary<Amount, List<Part>>();

	public List<Part> Stations { get; private set; } = new List<Part>();

	public bool IsOnBlacklist { get; private set; }

	public static List<RecipeInfo> Recipes { get; private set; } = new List<RecipeInfo>();

	public bool IsSelfKnown { get; private set; }

	public float Width { get; private set; }

	public IEnumerable<Item> GetStationItems()
	{
		if (Stations.Count >= 1)
		{
			return new Item[1] { Stations[0].item ?? Plugin.Instance.noStation };
		}
		return new Item[1] { Plugin.Instance.noStation };
	}

	public void UpdateKnown()
	{
		IsSelfKnown = CalcSelfKnown();
	}

	private static bool AnySelfKnown(Dictionary<Amount, List<Part>> list)
	{
		return list.Where((KeyValuePair<Amount, List<Part>> pair) => pair.Key.max != 0 && pair.Value != null).Any((KeyValuePair<Amount, List<Part>> pair) => pair.Value.Any((Part part) => part.item.IsSelfKnown));
	}

	private static bool AllSelfKnown(Dictionary<Amount, List<Part>> list)
	{
		return list.Where((KeyValuePair<Amount, List<Part>> pair) => pair.Key.max != 0 && pair.Value != null).All((KeyValuePair<Amount, List<Part>> pair) => pair.Value.All((Part part) => part.item.IsSelfKnown));
	}

	private bool CalcSelfKnown()
	{
		if (!Plugin.ShowOnlyKnown)
		{
			return true;
		}
		if (Stations.Any((Part s) => !s.item.IsSelfKnown))
		{
			return false;
		}
		if (AllSelfKnown(Ingredients))
		{
			return true;
		}
		if (AllSelfKnown(Results))
		{
			return true;
		}
		return false;
	}

	public void AddIngredient(string name, Amount groupAmount, Amount count, int quality)
	{
		Item item = Indexing.GetItem(name);
		if (item != null)
		{
			if (!Ingredients.ContainsKey(groupAmount))
			{
				Ingredients.Add(groupAmount, new List<Part>());
			}
			Ingredients[groupAmount].Add(new Part(item, count, quality));
		}
	}

	public void AddIngredient<T>(T target, Amount groupAmount, Amount count, int quality, string context) where T : UnityEngine.Object
	{
		if ((bool)target)
		{
			AddIngredient(target.name, groupAmount, count, quality);
		}
		else
		{
			Log.LogDebug($"cannot add ingredient to '{context}', item is null (uses amount {count})");
		}
	}

	public void AddResult(string name, Amount groupAmount, Amount count, int quality)
	{
		Item item = Indexing.GetItem(name);
		if (item != null)
		{
			if (!Results.ContainsKey(groupAmount))
			{
				Results.Add(groupAmount, new List<Part>());
			}
			Results[groupAmount].Add(new Part(item, count, quality));
		}
	}

	public void AddResult<T>(T target, Amount groupAmount, Amount count, int quality, string context) where T : UnityEngine.Object
	{
		if ((bool)target)
		{
			AddResult(target.name, groupAmount, count, quality);
		}
		else
		{
			Log.LogDebug($"cannot add result to '{context}', item is null (uses amount {count})");
		}
	}

	public void AddStation(Item item, int level)
	{
		if (item != null)
		{
			Stations.Add(new Part(item, new Amount(1), level));
		}
	}

	public void AddStation(string name, int level)
	{
		AddStation(Indexing.GetItem(name), level);
	}

	public void AddStation<T>(T target, int level) where T : UnityEngine.Object
	{
		if (target != null)
		{
			AddStation(target.name, level);
		}
		else
		{
			Log.LogDebug("cannot set station: is null");
		}
	}

	public void CalculateIsOnBlacklist()
	{
		if (Ingredients.SelectMany((KeyValuePair<Amount, List<Part>> i) => i.Value).Any((Part i) => i.item.isOnBlacklist))
		{
			IsOnBlacklist = true;
		}
		else if (Results.SelectMany((KeyValuePair<Amount, List<Part>> i) => i.Value).Any((Part i) => i.item.isOnBlacklist))
		{
			IsOnBlacklist = true;
		}
	}

	public RecipeInfo()
	{
		Recipes.Add(this);
	}

	public RecipeInfo(Recipe recipe, int quality)
		: this()
	{
		if (recipe.GetRequiredStation(quality) != null)
		{
			AddStation(recipe.GetRequiredStation(quality), recipe.GetRequiredStationLevel(quality));
		}
		else
		{
			AddStation(Plugin.Instance.handStation, 1);
		}
		AddResult(recipe.m_item, Amount.One, new Amount(recipe.m_amount), quality, recipe.name);
		if (quality > 1)
		{
			AddIngredient(recipe.m_item, Amount.One, Amount.One, quality - 1, recipe.name);
		}
		Piece.Requirement[] resources = recipe.m_resources;
		foreach (Piece.Requirement requirement in resources)
		{
			Amount amount = new Amount(requirement.GetAmount(quality));
			if (!Amount.IsSameMinMax(amount, Amount.Zero))
			{
				AddIngredient(requirement.m_resItem, Amount.One, amount, 1, recipe.name);
			}
		}
	}

	public RecipeInfo(Smelter.ItemConversion conversion, Smelter smelter)
		: this()
	{
		AddStation(smelter, 1);
		AddIngredient(conversion.m_from, Amount.One, Amount.One, 1, smelter.name);
		if ((bool)smelter.m_fuelItem)
		{
			AddIngredient(smelter.m_fuelItem, Amount.One, new Amount(smelter.m_fuelPerProduct), 1, smelter.name);
		}
		AddResult(conversion.m_to, Amount.One, Amount.One, 1, smelter.name);
	}

	public RecipeInfo(Fermenter.ItemConversion conversion, Fermenter fermenter)
		: this()
	{
		AddStation(fermenter, 1);
		AddIngredient(conversion.m_from, Amount.One, Amount.One, 1, fermenter.name);
		AddResult(conversion.m_to, Amount.One, new Amount(conversion.m_producedItems), 1, fermenter.name);
	}

	public RecipeInfo(CookingStation.ItemConversion conversion, CookingStation cookingStation)
		: this()
	{
		AddStation(cookingStation, 1);
		AddIngredient(conversion.m_from, Amount.One, Amount.One, 1, cookingStation.name);
		AddResult(conversion.m_to, Amount.One, Amount.One, 1, cookingStation.name);
	}

	public RecipeInfo(Incinerator incinerator)
		: this()
	{
		AddStation(incinerator, 1);
		AddResult(incinerator.m_defaultResult, Amount.One, Amount.One, 1, incinerator.name);
		AddIngredient("vnei_any_item", Amount.One, new Amount(incinerator.m_defaultCost), 1);
	}

	public RecipeInfo(Incinerator.IncineratorConversion conversion, Incinerator incinerator)
		: this()
	{
		AddStation(incinerator, 1);
		AddResult(conversion.m_result, Amount.One, new Amount(conversion.m_resultAmount), 1, incinerator.name);
		foreach (Incinerator.Requirement requirement in conversion.m_requirements)
		{
			AddIngredient(requirement.m_resItem, Amount.One, new Amount(requirement.m_amount), 1, incinerator.name);
		}
	}

	public RecipeInfo(Incinerator.IncineratorConversion conversion, Incinerator.Requirement requirement, Incinerator incinerator)
		: this()
	{
		AddStation(incinerator, 1);
		AddResult(conversion.m_result, Amount.One, new Amount(conversion.m_resultAmount), 1, incinerator.name);
		AddIngredient(requirement.m_resItem, Amount.One, new Amount(requirement.m_amount), 1, incinerator.name);
	}

	public RecipeInfo(CharacterDrop characterDrop)
		: this()
	{
		Character component = characterDrop.GetComponent<Character>();
		AddIngredient(component, Amount.One, Amount.One, 1, component.name);
		foreach (CharacterDrop.Drop drop in characterDrop.m_drops)
		{
			AddResult(count: new Amount(drop.m_amountMin, drop.m_amountMax, drop.m_chance), target: drop.m_prefab, groupAmount: Amount.One, quality: 1, context: component.name);
		}
	}

	public RecipeInfo(GameObject prefab, Piece piece, Item crafter)
		: this()
	{
		Stations.Add(new Part(crafter, new Amount(1), 1));
		if ((bool)piece.m_craftingStation)
		{
			AddStation(piece.m_craftingStation, 1);
		}
		Piece.Requirement[] resources = piece.m_resources;
		foreach (Piece.Requirement requirement in resources)
		{
			AddIngredient(requirement.m_resItem, Amount.One, new Amount(requirement.m_amount), 1, prefab.name);
		}
		if (piece.TryGetComponent<Plant>(out var component))
		{
			GameObject[] grownPrefabs = component.m_grownPrefabs;
			if (grownPrefabs != null && grownPrefabs.Length >= 1)
			{
				GameObject[] grownPrefabs2 = component.m_grownPrefabs;
				foreach (GameObject target in grownPrefabs2)
				{
					AddResult(target, Amount.One, new Amount(1, 1f / (float)component.m_grownPrefabs.Length), 1, prefab.name);
				}
				Indexing.DisableItem(prefab.name, "Plant has grownPrefabs");
				return;
			}
		}
		AddResult(prefab, Amount.One, Amount.One, 1, prefab.name);
	}

	public RecipeInfo(GameObject prefab, Pickable pickable)
		: this()
	{
		AddIngredient(prefab, Amount.One, Amount.One, 1, prefab.name);
		AddResult(pickable.m_itemPrefab, Amount.One, new Amount(pickable.m_amount), 1, pickable.name);
		if (pickable.m_extraDrops != null && pickable.m_extraDrops.m_drops.Count > 0)
		{
			AddDropTable(prefab, pickable.m_extraDrops);
		}
		CombineGroupAmounts(Results);
	}

	public RecipeInfo(GameObject from, DropTable dropTable)
		: this()
	{
		AddIngredient(from, Amount.One, Amount.One, 1, from.name);
		AddDropTable(from, dropTable);
		if (dropTable.m_drops != null && dropTable.m_drops.Count == 0)
		{
			Indexing.DisableItem(from.name, "No drops in DropTable");
		}
	}

	public RecipeInfo(SpawnArea spawnArea)
		: this()
	{
		AddIngredient(spawnArea, Amount.One, Amount.One, 1, spawnArea.name);
		foreach (SpawnArea.SpawnData prefab in spawnArea.m_prefabs)
		{
			AddResult(prefab.m_prefab, Amount.One, new Amount(1, 1f / (float)spawnArea.m_prefabs.Count), 1, spawnArea.name);
		}
	}

	public RecipeInfo(Destructible spawnArea)
		: this()
	{
		AddIngredient(spawnArea, Amount.One, Amount.One, 1, spawnArea.name);
		AddResult(spawnArea.m_spawnWhenDestroyed, Amount.One, Amount.One, 1, spawnArea.name);
	}

	private void AddTreeLog(GameObject logPrefab, int depth, string name, int treeCount)
	{
		TreeLog component;
		if (depth > 50)
		{
			Log.LogWarning("TreeLog is recursively " + name);
		}
		else if ((bool)logPrefab && logPrefab.TryGetComponent<TreeLog>(out component))
		{
			if (component.m_subLogPoints != null)
			{
				AddTreeLog(component.m_subLogPrefab, depth + 1, name, component.m_subLogPoints.Length);
			}
			AddDropTable(component.gameObject, component.m_dropWhenDestroyed, treeCount);
			Indexing.DisableItem(component.gameObject.name, name);
		}
	}

	public RecipeInfo(TreeBase treeBase)
		: this()
	{
		AddIngredient(treeBase, Amount.One, Amount.One, 1, treeBase.name);
		AddTreeLog(treeBase.m_logPrefab, 0, treeBase.name, 1);
		AddDropTable(treeBase.gameObject, treeBase.m_dropWhenDestroyed);
		if ((bool)treeBase.m_stubPrefab && treeBase.m_stubPrefab.TryGetComponent<DropOnDestroyed>(out var component))
		{
			AddDropTable(treeBase.gameObject, component.m_dropWhenDestroyed);
			Indexing.DisableItem(treeBase.m_stubPrefab.name, treeBase.gameObject.name);
		}
	}

	public RecipeInfo(Trader trader, Trader.TradeItem tradeItem)
		: this()
	{
		AddStation(trader, 1);
		AddIngredient(StoreGui.instance.m_coinPrefab, Amount.One, new Amount(tradeItem.m_price), 1, trader.name);
		AddResult(tradeItem.m_prefab, Amount.One, new Amount(tradeItem.m_stack), 1, trader.name);
	}

	public RecipeInfo(Growup growup)
		: this()
	{
		AddIngredient(growup.gameObject, Amount.One, Amount.One, 1, "growup base ");
		AddResult(growup.m_grownPrefab, Amount.One, Amount.One, 1, "growup result");
	}

	public RecipeInfo(Amount ingredientAmount, IEnumerable<(string, int)> ingredients, Amount resultAmount, IEnumerable<(string, int)> results, string station, int ingredientQuality = 1, int resultQuality = 1, int stationLevel = 1)
		: this()
	{
		foreach (var ingredient in ingredients)
		{
			AddIngredient(ingredient.Item1, ingredientAmount, new Amount(ingredient.Item2), ingredientQuality);
		}
		foreach (var result in results)
		{
			AddResult(result.Item1, resultAmount, new Amount(result.Item2), resultQuality);
		}
		AddStation(station, stationLevel);
	}

	private void AddDropTable(GameObject from, DropTable dropTable, int groupMultiplier = 1)
	{
		if (dropTable == null)
		{
			return;
		}
		Amount groupAmount = new Amount(dropTable.m_dropMin * groupMultiplier, dropTable.m_dropMax * groupMultiplier, dropTable.m_dropChance);
		float num = dropTable.m_drops.Sum((DropTable.DropData i) => i.m_weight);
		foreach (DropTable.DropData drop in dropTable.m_drops)
		{
			float chance = ((num == 0f) ? 1f : (drop.m_weight / num));
			AddResult(drop.m_item, groupAmount, new Amount(drop.m_stackMin, drop.m_stackMax, chance), 1, from ? from.name : "unknown");
		}
	}

	public bool IngredientsAndResultSame()
	{
		return Ingredients.SequenceEqual(Results);
	}

	public void CalculateWidth()
	{
		float num = 0f;
		num += (float)Mathf.Max(1, Stations.Count) * 50f;
		foreach (KeyValuePair<Amount, List<Part>> ingredient in Ingredients)
		{
			if (Ingredients.Count > 1 || ingredient.Key.min != 1 || ingredient.Key.max != 1 || Math.Abs(ingredient.Key.chance - 1f) > 0.01f)
			{
				num += 50f;
			}
			num += (float)ingredient.Value.Count * 50f;
		}
		foreach (KeyValuePair<Amount, List<Part>> result in Results)
		{
			if (Results.Count > 1 || result.Key.min != 1 || result.Key.max != 1 || Math.Abs(result.Key.chance - 1f) > 0.01f)
			{
				num += 50f;
			}
			num += (float)result.Value.Count * 50f;
		}
		Width = num;
	}

	private void CombineGroupAmounts(Dictionary<Amount, List<Part>> groups)
	{
		if (groups.Keys.Count > 1 && !groups.Keys.Any((Amount i) => Math.Abs(i.chance - groups.Keys.First().chance) > 0.001f) && groups.Values.Count > 1 && !groups.Values.Any((List<Part> i) => !i.SequenceEqual(groups.Values.First())))
		{
			Amount key = new Amount(groups.Keys.Sum((Amount i) => i.min), groups.Keys.Sum((Amount i) => i.max), groups.Keys.First().chance);
			List<Part> value = groups.Values.First();
			groups.Clear();
			groups.Add(key, value);
		}
	}

	public bool IsUpgrade(out Item item)
	{
		List<Part> list = (from i in Ingredients.Values.SelectMany((List<Part> i) => i)
			where i.item.maxQuality > 1
			select i).ToList();
		List<Part> list2 = (from i in Results.Values.SelectMany((List<Part> i) => i)
			where i.item.maxQuality > 1
			select i).ToList();
		if (list.Count != 1 || list2.Count != 1)
		{
			item = null;
			return false;
		}
		Part part = list[0];
		Part part2 = list2[0];
		item = part.item;
		return part.item == part2.item && part.quality < part2.quality;
	}

	public override string ToString()
	{
		return string.Join(", ", Ingredients.SelectMany((KeyValuePair<Amount, List<Part>> parts) => parts.Value.Select((Part part) => parts.Key.ToString() + " " + part.item.GetPrimaryName()))) + " -> " + string.Join(", ", Results.SelectMany((KeyValuePair<Amount, List<Part>> parts) => parts.Value.Select((Part part) => parts.Key.ToString() + " " + part.item.GetPrimaryName()))) + " @ " + string.Join(", ", Stations.Select((Part s) => s.item.GetPrimaryName()));
	}
}
