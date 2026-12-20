using AllInOne.Logistics;
using System;
using System.Collections.Generic;
using AllInOne.InventoryFeatures.Recipes;

namespace AllInOne;

internal static partial class CraftFromContainers
{
	// A synchronous batch can reuse candidate identities, never quantities
	// or permission results. Source.Acquire/CanWrite still recheck every debit.
	private static Player batchActor;
	private static List<StockBox> batchBoxes;

	internal static void BeginPlantBatch(Player player)
	{
		batchActor = player;
		batchBoxes = null;
	}

	internal static void EndPlantBatch()
	{
		batchActor = null;
		batchBoxes = null;
	}

	private static List<StockBox> PlantBoxes(Player player)
	{
		if (batchActor != player) return MaterialBoxes(player.transform.position, use: MaterialUse.Plant);
		return batchBoxes ??= MaterialBoxes(player.transform.position, ordered: true, use: MaterialUse.Plant);
	}

	// The selected seedling and its seed-producing counterpart use different
	// ingredients. Resolve the live prefab recipe, including server cost edits.
	private static MaterialCosts PlantCosts(Piece.Requirement[] requirements)
	{
		var costs = new MaterialCosts();
		foreach (var req in requirements)
			if (req?.m_resItem && !req.m_upgraderResource)
				costs.Add(req.m_resItem.m_itemData.m_shared.m_name, req.GetAmount(0), 1);
		return costs;
	}

	internal static int PlantingLimit(Player player, Piece.Requirement[] requirements, int limit) =>
		PlantingLimit(player, requirements, limit, out _);

	// Cache only the read-only warehouse contribution. Player inventory,
	// outstanding credits and the live recipe can all change between frames.
	private static readonly Dictionary<string, (int Requested, int Available)> previewStock = new(StringComparer.Ordinal);
	private static (int Generation, int WorldLevel, bool Reserve) previewKey;

	internal static void ResetPlantPreview() => previewStock.Clear();

	internal static int PreviewPlantingLimit(Player player, Piece.Requirement[] requirements, int limit)
	{
		if (!BaseStock.Inside) return PlantingLimit(player, requirements, limit);
		var key = (BaseStock.Generation, Game.m_worldLevel, Reserve(true));
		if (previewKey != key)
		{
			ResetPlantPreview();
			previewKey = key;
		}
		return PlantingLimit(player, requirements, limit, out _, preview: true);
	}

	private static int PlantingLimit(Player player, Piece.Requirement[] requirements, int limit,
		out (string Name, int Need, int Have) missing, bool preview = false)
	{
		using var context = CraftingContext.Enter();
		List<StockBox> boxes = null;
		int Available(string name, int amount)
		{
			int have = player.GetInventory().CountItems(name) + ReservedPlants(requirements, name);
			int want = (int)Math.Min(int.MaxValue, (long)amount * limit);
			if (have >= want || !UsesContainers(player)) return have;
			int need = want - have;
			if (preview && previewStock.TryGetValue(name, out var stock) &&
				(stock.Requested >= need || stock.Available < stock.Requested))
				return have + Math.Min(need, stock.Available);
			int stored = Stored(boxes ??= PlantBoxes(player), name, need, building: true);
			if (preview) previewStock[name] = (need, stored);
			return have + stored;
		}

		missing = default;
		// Most crops have a single seed cost. Avoid allocating a dictionary
		// for every frame that the player holds a cultivator.
		if (requirements.Length == 1)
		{
			var req = requirements[0];
			if (!req?.m_resItem || req.m_upgraderResource) return limit;
			int amount = req.GetAmount(0);
			if (amount <= 0) return limit;
			string name = req.m_resItem.m_itemData.m_shared.m_name;
			int have = Available(name, amount);
			if (have < amount) missing = (name, amount, have);
			return Math.Min(limit, have / amount);
		}
		var costs = PlantCosts(requirements);
		if (costs.Invalid) return 0;
		foreach (var pair in costs.Items)
		{
			int amount = pair.Value.Amount;
			int have = Available(pair.Key, amount);
			limit = Math.Min(limit, have / amount);
			if (limit == 0)
			{
				missing = (pair.Key, amount, have);
				break;
			}
		}
		return limit;
	}

	private static bool PreparePlant(Player player, Piece.Requirement[] requirements, out MaterialPlan<Source> plan)
	{
		plan = new MaterialPlan<Source>(PlantCosts(requirements));
		// A fully funded personal placement does not depend on chest availability.
		if (plan.Prepare(new List<Source>(1) { new(player, player.GetInventory(), null) }, -1)) return true;
		return UsesContainers(player) && plan.Quote(Sources(player, true, MaterialUse.Plant), -1);
	}
}
