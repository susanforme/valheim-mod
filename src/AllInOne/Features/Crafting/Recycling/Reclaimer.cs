// Adapted from Azumatt Recycle_N_Reclaim 1.4.5. See Modules.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace AllInOne.Reclaim;

internal static class Reclaimer
{
	internal static bool ProtectedSlot(ItemDrop.ItemData item) =>
		global::ExtraSlots.API.IsReady() && global::ExtraSlots.ExtraSlots.recycle_N_ReclaimExcludeExtraSlots.Value
		&& global::ExtraSlots.API.IsItemInSlot(item) && Player.m_localPlayer != null
		&& Player.m_localPlayer.GetInventory().ContainsItem(item);

	private class Result
	{
		public int Amount { get; set; }

		public bool InitialRecipeHadZero { get; set; }

		public void Deconstruct(out int amount, out bool initialRecipeHadZero)
		{
			amount = Amount;
			initialRecipeHadZero = InitialRecipeHadZero;
		}
	}

	public static void RecycleInventoryForAllRecipes(Inventory inventory, string containerName, Player player)
	{
		List<ItemDrop.ItemData> list = new List<ItemDrop.ItemData>();
		list.AddRange(inventory.GetAllItems().Where(item => !ProtectedSlot(item)));
		List<RecyclingAnalysisContext> list2 = new List<RecyclingAnalysisContext>();
		for (int i = 0; i < list.Count; i++)
		{
			ItemDrop.ItemData itemData = list[i];
			RecyclingAnalysisContext recyclingAnalysisContext = new RecyclingAnalysisContext(itemData);
			list2.Add(recyclingAnalysisContext);
			if (itemData?.m_dropPrefab == null || !inventory.ContainsItem(itemData)) continue;
			string prefabName = global::Utils.GetPrefabName(itemData.m_dropPrefab);
			ReclaimModule.Log.LogDebug("containerName: " + containerName + ", prefabName: " + prefabName);
			if (!GroupUtils.IsPrefabExcludedInContainer(containerName, prefabName) && !GroupUtils.IsPrefabExcludedInReclaiming(prefabName))
			{
				RecycleOneItemInInventory(recyclingAnalysisContext, inventory, player);
			}
			if (recyclingAnalysisContext.ShouldErrorDumpAnalysis || ReclaimModule.Log.DebugEnabled)
			{
				recyclingAnalysisContext.Dump();
			}
		}
		StringBuilder stringBuilder = new StringBuilder();
		foreach (RecyclingAnalysisContext item in list2.Where((RecyclingAnalysisContext analysis) => analysis.RecyclingImpediments.Count > 0))
		{
			stringBuilder.AppendLine(ReclaimModule.Localize("$allinone_reclaim_could_not_recycle", ReclaimModule.Localize(item.Item.m_shared.m_name), item.RecyclingImpediments.Count.ToString()));
			foreach (string recyclingImpediment in item.RecyclingImpediments)
			{
				stringBuilder.AppendLine(recyclingImpediment);
			}
		}
		if (stringBuilder.Length != 0 && !ReclaimModule.NotifyOnSalvagingImpediments.Value.IsOff())
		{
			MessageHud.instance.ShowMessage(MessageHud.MessageType.Center, stringBuilder.ToString());
		}
	}

	public static List<RecyclingAnalysisContext> GetRecyclingAnalysisForInventory(Inventory inventory, Player player)
	{
		List<ItemDrop.ItemData> list = new List<ItemDrop.ItemData>();
		list.AddRange(inventory.GetAllItems().Where(item => !ProtectedSlot(item)));
		List<RecyclingAnalysisContext> list2 = new List<RecyclingAnalysisContext>();
		for (int i = 0; i < list.Count; i++)
		{
			RecyclingAnalysisContext recyclingAnalysisContext = new RecyclingAnalysisContext(list[i]);
			list2.Add(recyclingAnalysisContext);
			TryAnalyzeOneItem(recyclingAnalysisContext, inventory, player);
		}
		return list2;
	}

	private static void RecycleOneItemInInventory(RecyclingAnalysisContext analysisContext, Inventory inventory, Player player)
	{
		if (TryAnalyzeOneItem(analysisContext, inventory, player) && analysisContext.RecyclingImpediments.Count <= 0)
		{
			DoInventoryChanges(analysisContext, inventory, player);
		}
	}

	public static bool TryAnalyzeOneItem(RecyclingAnalysisContext analysisContext, Inventory inventory, Player player, bool fromContainer = false)
	{
		if (ProtectedSlot(analysisContext.Item) || analysisContext.Item?.m_dropPrefab == null || !TryFindRecipeForItem(analysisContext, player) || analysisContext.Recipe.m_amount < 1)
		{
			return false;
		}
		AnalyzeCraftingStationRequirements(analysisContext, player);
		AnalyzeMaterialYieldForItem(analysisContext);
		AnalyzeInventoryHasEnoughEmptySlots(analysisContext, inventory);
		AnalyzeItemDisplayImpediments(analysisContext, inventory, player);
		return true;
	}

	private static void AnalyzeCraftingStationRequirements(RecyclingAnalysisContext analysisContext, Player player)
	{
		if (ReclaimModule.RequireExactCraftingStationForRecycling.Value.IsOff())
		{
			return;
		}
		CraftingStation craftingStation = analysisContext.Recipe.m_craftingStation;
		if (!(craftingStation == null))
		{
			CraftingStation currentCraftingStation = Player.m_localPlayer.GetCurrentCraftingStation();
			ItemDrop.ItemData item = analysisContext.Item;
			if (currentCraftingStation == null || currentCraftingStation.m_name != craftingStation.m_name || currentCraftingStation.GetLevel() < analysisContext.Item.m_quality)
			{
				analysisContext.RecyclingImpediments.Add(ReclaimModule.Localize("$allinone_reclaim_recipe_requires", ReclaimModule.Localize(craftingStation.m_name), item.m_quality.ToString()));
			}
		}
	}

	private static void AnalyzeItemDisplayImpediments(RecyclingAnalysisContext analysisContext, Inventory inventory, Player player)
	{
		if (player.GetInventory() == inventory)
		{
			if (analysisContext.Item.m_equipped && ReclaimModule.HideEquippedItemsInRecyclingTab.Value.IsOn())
			{
				analysisContext.DisplayImpediments.Add(ReclaimModule.Localize("$allinone_reclaim_item_equipped"));
			}
			if (analysisContext.Item.m_gridPos.y == 0 && ReclaimModule.IgnoreItemsOnHotbar.Value.IsOn())
			{
				analysisContext.DisplayImpediments.Add(ReclaimModule.Localize("$allinone_reclaim_item_on_hotbar"));
			}
			if (analysisContext.Recipe.m_craftingStation?.m_name != null && ReclaimModule.StationFilterEnabled.Value.IsOn() && ReclaimModule.StationFilterList.Contains(global::Utils.GetPrefabName(analysisContext.Recipe.m_craftingStation.transform.root.gameObject)))
			{
				analysisContext.DisplayImpediments.Add(ReclaimModule.Localize("$allinone_reclaim_item_from_station", ReclaimModule.Localize(analysisContext.Recipe.m_craftingStation.m_name)));
			}
		}
	}

	internal static void DoInventoryChanges(RecyclingAnalysisContext context, Inventory inventory, Player player, bool recordUndo = false)
	{
		if (ProtectedSlot(context.Item) || !ReclaimModule.CanWrite(inventory) || !inventory.ContainsItem(context.Item) ||
			context.RecyclingImpediments.Count > 0 || context.Recipe == null) return;
		var current = context.Item;
		if (!context.Snapshot.Matches(current.m_stack, current.m_quality, current.m_variant)) return;
		if (recordUndo)
		{
			// Revalidate station, item exclusions and live rules after the UI timer.
			var fresh = new RecyclingAnalysisContext(current);
			if (!ReclaimModule.TabActive || !TryAnalyzeOneItem(fresh, inventory, player) ||
				fresh.DisplayImpediments.Count != 0 || fresh.RecyclingImpediments.Count != 0 ||
				fresh.Recipe != context.Recipe || GroupUtils.IsPrefabExcludedInReclaiming(current.m_dropPrefab.name)) return;
			context = fresh;
		}
		bool credit = ReclaimModule.ApplyCraftedBy.Value.IsOn();
		bool committed = InventoryTransaction.Apply(inventory, () =>
		{
			if (!inventory.RemoveItem(context.Item))
			{
				context.RecyclingImpediments.Add(ReclaimModule.Localize("$allinone_reclaim_inventory_couldnt_remove",
					ReclaimModule.Localize(context.Item.m_shared.m_name)));
				return false;
			}
			foreach (var entry in context.Entries)
			{
				if (entry.Amount <= 0) continue;
				if (inventory.AddItem(entry.Prefab.name, entry.Amount, entry.mQuality, entry.mVariant,
					credit ? player.GetPlayerID() : 0L, credit ? player.GetPlayerName() : "", cheated: false) != null) continue;
				context.RecyclingImpediments.Add(ReclaimModule.Localize("$allinone_reclaim_inventory_couldnt_add",
					ReclaimModule.Localize(entry.Prefab.name)));
				return false;
			}
			return true;
		});
		if (!committed)
		{
			context.ShouldErrorDumpAnalysis = true;
			context.Dump();
			return;
		}
		if (context.Item.m_equipped)
		{
			player.RemoveEquipAction(context.Item);
			player.UnequipItem(context.Item, triggerEquipEffects: false);
		}
		if (recordUndo) RecycleUndoManager.Record(context.Item, context.Entries);
	}

	private static bool TryFindRecipeForItem(RecyclingAnalysisContext analysisContext, Player player)
	{
		ItemDrop.ItemData item = analysisContext.Item;
		string product = item.m_shared.m_name;
		Recipe best = null;
		foreach (Recipe recipe in CommunityPatch.RecipeIndex.Output(ObjectDB.instance, product))
		{
			// All candidates share the same unlock key. Keep the first on ties.
			if (recipe && MaterialBudget.Refundable(recipe.m_enabled, recipe.m_requireOnlyOneIngredient) &&
				CommunityPatch.RecipeIndex.Product(recipe) == product && (!best || recipe.m_amount < best.m_amount))
				best = recipe;
		}
		if (!best)
		{
			ReclaimModule.Log.LogDebug("Could not find a recipe for " + item.m_shared.m_name);
			analysisContext.DisplayImpediments.Add(ReclaimModule.Localize("$allinone_reclaim_couldnt_find_recipe", ReclaimModule.Localize(item.m_shared.m_name)));
			analysisContext.Recipe = null;
			return false;
		}
		analysisContext.Recipe = best;
		if (!player.IsRecipeKnown(analysisContext.Recipe.m_item.m_itemData.m_shared.m_name) && ReclaimModule.AllowRecyclingUnknownRecipes.Value.IsOff())
		{
			string item2 = ReclaimModule.Localize("$allinone_reclaim_recipe_not_known", ReclaimModule.Localize(item.m_shared.m_name));
			analysisContext.RecyclingImpediments.Add(item2);
		}
		return true;
	}

	private static void AnalyzeInventoryHasEnoughEmptySlots(RecyclingAnalysisContext analysisContext, Inventory inventory)
	{
		Dictionary<(string, float), int> dictionary = new Dictionary<(string, float), int>();
		int emptySlots = inventory.GetEmptySlots();
		int num = emptySlots;
		int num2 = 0;
		foreach (RecyclingAnalysisContext.ReclaimingYieldEntry entry in analysisContext.Entries)
		{
			if (entry.Amount != 0 || !entry.InitialRecipeHadZero)
			{
				ItemDrop.ItemData itemData = entry.Prefab.GetComponent<ItemDrop>().m_itemData;
				(string, int) tuple = (itemData.m_shared.m_name, itemData.m_worldLevel);
				int maxStackSize = itemData.m_shared.m_maxStackSize;
				int num3 = inventory.FindFreeStackSpace(itemData.m_shared.m_name, itemData.m_worldLevel);
				(string, int) tuple2 = tuple;
				dictionary.TryGetValue((tuple2.Item1, tuple2.Item2), out var value);
				int num4 = Math.Max(0, num3 - value);
				int num5 = Math.Max(0, entry.Amount - num4);
				if (num5 > 0)
				{
					int num6 = (int)Math.Ceiling((double)num5 / (double)maxStackSize);
					num2 += num6;
					num -= num6;
					tuple2 = tuple;
					dictionary[(tuple2.Item1, tuple2.Item2)] = value + num4;
				}
				else
				{
					tuple2 = tuple;
					dictionary[(tuple2.Item1, tuple2.Item2)] = value + entry.Amount;
				}
				if (num < 0)
				{
					string item = ReclaimModule.Localize("$allinone_reclaim_not_enough_slots", num2.ToString(), emptySlots.ToString());
					analysisContext.RecyclingImpediments.Add(item);
					break;
				}
			}
		}
	}

	private static void AnalyzeMaterialYieldForItem(RecyclingAnalysisContext analysisContext)
	{
		ItemDrop.ItemData item = analysisContext.Item;
		float recyclingRate = GroupUtils.GetRecycleRateOverride((item.m_dropPrefab != null) ? global::Utils.GetPrefabName(item.m_dropPrefab.name) : "") ?? ReclaimModule.RecyclingRate.Value;
		Recipe recipe = analysisContext.Recipe;
		double amountToCraftedRecipeAmountPercentage = (double)item.m_stack / (double)recipe.m_amount;
		Piece.Requirement[] resources = recipe.m_resources;
		foreach (Piece.Requirement requirement in resources)
		{
			if (requirement.m_resItem == null)
			{
				continue;
			}
			ItemDrop.ItemData itemData = requirement.m_resItem.m_itemData;
			if (itemData?.m_shared == null)
			{
				continue;
			}
			GameObject gameObject = Disposal.FindItemPrefab(itemData);
			if (gameObject == null)
			{
				ReclaimModule.Log.LogWarning("Could not find a prefab for " + item.m_shared.m_name + "! Won't be able to spawn items. You might want to report this!");
				analysisContext.RecyclingImpediments.Add(ReclaimModule.Localize("$allinone_reclaim_coundnt_find_item", ReclaimModule.Localize(item.m_shared.m_name), item.m_shared.m_name));
				continue;
			}
			var (num2, flag2) = CalculateFinalAmount(item, requirement, amountToCraftedRecipeAmountPercentage, recyclingRate);
			if (!GroupUtils.IsPrefabExcludedInReclaiming(global::Utils.GetPrefabName(gameObject)))
			{
				analysisContext.Entries.Add(new RecyclingAnalysisContext.ReclaimingYieldEntry(gameObject, itemData, num2, itemData.m_quality, itemData.m_variant, flag2));
			}
			if (ReclaimModule.PreventZeroResourceYields.Value.IsOn() && num2 == 0 && !flag2)
			{
				analysisContext.RecyclingImpediments.Add(ReclaimModule.Localize("$allinone_reclaim_recylce_yield_none", ReclaimModule.Localize(requirement.m_resItem.m_itemData.m_shared.m_name)));
			}
		}
		if (!ReclaimModule.returnEnchantedResourcesReclaiming.Value.IsOff() && (!ReclaimModule.HasEpicLoot || CheckEpicLoot(analysisContext)) && Jewels.IsLoaded())
		{
			CheckJewelCrafting(analysisContext);
		}
	}

	private static bool CheckEpicLoot(RecyclingAnalysisContext analysisContext)
	{
		ItemDrop.ItemData item = analysisContext.Item;
		if (!item.IsMagicItem() || !item.TryGetRarity(out var rarity))
		{
			return true;
		}
		foreach (ItemAmount enchantCost in item.GetEnchantCosts(rarity))
		{
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(enchantCost.Item);
			ItemDrop.ItemData itemData = ((itemPrefab == null) ? null : itemPrefab.GetComponent<ItemDrop>()?.m_itemData);
			if (itemData != null)
			{
				Recipe recipe = ObjectDB.instance.GetRecipe(itemData);
				bool flag = Player.m_localPlayer.IsRecipeKnown(itemData.m_shared.m_name) || ReclaimModule.AllowRecyclingUnknownRecipes.Value.IsOn();
				if ((!Player.m_localPlayer.m_knownMaterial.Contains(itemData.m_shared.m_name) && !ReclaimModule.AllowRecyclingUnknownRecipes.Value.IsOn()) || (recipe != null && !flag))
				{
					string text = ReclaimModule.Localize(itemData.m_shared.m_name);
					analysisContext.RecyclingImpediments.Add(ReclaimModule.Localize("$allinone_reclaim_recipe_not_known", text ?? itemData.m_shared.m_name));
					return false;
				}
				if (!GroupUtils.IsPrefabExcludedInReclaiming(global::Utils.GetPrefabName(itemPrefab)))
				{
					analysisContext.Entries.Add(new RecyclingAnalysisContext.ReclaimingYieldEntry(itemPrefab, itemData, (recipe != null) ? recipe.m_amount : itemData.m_stack, itemData.m_quality, itemData.m_variant, initialRecipeHadZero: false));
				}
			}
		}
		return true;
	}

	private static void CheckJewelCrafting(RecyclingAnalysisContext recyclingAnalysisContext)
	{
		if (recyclingAnalysisContext?.Item == null)
		{
			return;
		}
		List<Jewels.GemInfo> gems = Jewels.GetGems(recyclingAnalysisContext.Item);
		if (gems == null || !gems.Any())
		{
			return;
		}
		foreach (KeyValuePair<ItemDrop, ItemDrop.ItemData> item4 in (from gem in gems
			where gem != null
			select ObjectDB.instance?.GetItemPrefab(gem.gemPrefab)?.GetComponent<ItemDrop>() into itemDrop
			where itemDrop != null
			select new KeyValuePair<ItemDrop, ItemDrop.ItemData>(itemDrop, itemDrop.m_itemData)))
		{
			Recipe recipe = ObjectDB.instance?.GetRecipe(item4.Value);
			bool flag = Player.m_localPlayer.IsRecipeKnown(item4.Value.m_shared.m_name) || ReclaimModule.AllowRecyclingUnknownRecipes.Value.IsOn();
			if ((!Player.m_localPlayer.m_knownMaterial.Contains(item4.Value.m_shared.m_name) && !ReclaimModule.AllowRecyclingUnknownRecipes.Value.IsOn()) || (!(recipe == null || flag) && !ReclaimModule.AllowRecyclingUnknownRecipes.Value.IsOn()))
			{
				string text = ReclaimModule.Localize(item4.Value.m_shared.m_name);
				string item = ReclaimModule.Localize("$allinone_reclaim_recipe_not_known", text ?? item4.Value.m_shared.m_name);
				recyclingAnalysisContext.RecyclingImpediments.Add(item);
				break;
			}
			if (!GroupUtils.IsPrefabExcludedInReclaiming(global::Utils.GetPrefabName(item4.Key.gameObject)))
			{
				if (recipe != null)
				{
					RecyclingAnalysisContext.ReclaimingYieldEntry item2 = new RecyclingAnalysisContext.ReclaimingYieldEntry(item4.Key.gameObject, item4.Value, recipe.m_amount, item4.Value.m_quality, item4.Value.m_variant, initialRecipeHadZero: false);
					recyclingAnalysisContext.Entries.Add(item2);
				}
				else if ((bool)item4.Key)
				{
					RecyclingAnalysisContext.ReclaimingYieldEntry item3 = new RecyclingAnalysisContext.ReclaimingYieldEntry(item4.Key.gameObject, item4.Value, 1, item4.Value.m_quality, item4.Value.m_variant, initialRecipeHadZero: false);
					recyclingAnalysisContext.Entries.Add(item3);
				}
			}
		}
	}

	private static Result CalculateFinalAmount(ItemDrop.ItemData itemData, Piece.Requirement resource, double amountToCraftedRecipeAmountPercentage, float recyclingRate)
	{
		Result result = new Result();
		int num = Disposal.SpentQualityLevels(resource, itemData).Select(resource.GetAmount).Sum();
		if (num == 0)
		{
			result.Amount = 0;
			result.InitialRecipeHadZero = true;
			return result;
		}
		double num2 = (double)num * amountToCraftedRecipeAmountPercentage;
		double num3 = Math.Floor(num2 * (double)recyclingRate);
		result.Amount = (int)num3;
		if (num3 < 1.0 && itemData.m_shared.m_maxStackSize == 1 && ReclaimModule.UnstackableItemsAlwaysReturnAtLeastOneResource.Value.IsOn())
		{
			result.Amount = 1;
		}
		if (ReclaimModule.Log.DebugEnabled)
		{
			ReclaimModule.Log.LogDebug("Calculations report.\n = = = " + resource.m_resItem.m_itemData.m_shared.m_name + " - " + $"REA:{resource.m_amount} APLS: {num} IQ:{itemData.m_quality} " + $"STK:{itemData.m_stack}({itemData.m_shared.m_maxStackSize}) SC:{num2} " + $"ATCRAP:{amountToCraftedRecipeAmountPercentage} A:{num}, " + $"RA:{num3} FA:{result.Amount}");
		}
		result.InitialRecipeHadZero = false;
		return result;
	}
}

internal class RecyclingAnalysisContext
{
	public readonly struct ReclaimingYieldEntry(GameObject prefab, ItemDrop.ItemData itemData, int amount, int mQuality, int mVariant, bool initialRecipeHadZero)
	{
		public readonly GameObject Prefab = prefab;

		public readonly ItemDrop.ItemData RecipeItemData = itemData;

		public readonly int Amount = amount;

		public readonly int mQuality = mQuality;

		public readonly int mVariant = mVariant;

		public readonly bool InitialRecipeHadZero = initialRecipeHadZero;
	}

	public ItemDrop.ItemData Item;
	internal readonly ReclaimSnapshot Snapshot;

	public Recipe Recipe { get; set; }

	public List<string> RecyclingImpediments { get; } = new List<string>();

	public List<string> DisplayImpediments { get; } = new List<string>();

	public List<ReclaimingYieldEntry> Entries { get; } = new List<ReclaimingYieldEntry>();

	public bool ShouldErrorDumpAnalysis { get; set; }

	public RecyclingAnalysisContext(ItemDrop.ItemData item)
	{
		Item = item;
		if (item != null) Snapshot = new(item.m_stack, item.m_quality, item.m_variant);
	}

	public void Dump()
	{
		if (ShouldErrorDumpAnalysis || ReclaimModule.Log.DebugEnabled)
		{
			var element = new
			{
				ItemName = Item.m_shared.m_name,
				ItemQuality = Item.m_quality,
				ItemStacks = Item.m_stack,
				ItemMaxStacks = Item.m_shared.m_maxStackSize,
				Impediments = RecyclingImpediments,
				UsedRecipe = Recipe != null ? GetRecipeObject() : null,
				Entries = Entries.Select((ReclaimingYieldEntry entry) => new
				{
					PrefabName = entry.Prefab.name,
					Amount = entry.Amount,
					Quality = entry.mQuality,
					Variant = entry.mVariant
				}).ToList()
			};
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.AppendLine("\n==== Dump of recycling analysis was requested ====");
			stringBuilder.AppendLine(ObjectDumper.Dump(element));
			stringBuilder.AppendLine("==== Dump ends here ====");
			if (ShouldErrorDumpAnalysis) ReclaimModule.Log.LogError(stringBuilder.ToString());
			else ReclaimModule.Log.LogDebug(stringBuilder.ToString());
		}
	}

	private object GetRecipeObject()
	{
		return new
		{
			ItemName = Recipe.m_item.m_itemData.m_shared.m_name,
			RecipeName = Recipe.name,
			RecipeCraftedAmount = Recipe.m_amount,
			Resources = Recipe.m_resources.Where(r => r?.m_resItem != null).Select((Piece.Requirement resource) => new
			{
				Name = resource.m_resItem.m_itemData.m_shared.m_name,
				Amount = resource.m_amount,
				AmountPerLevel = resource.m_amountPerLevel,
				Quality = resource.m_resItem.m_itemData.m_quality,
				Variant = resource.m_resItem.m_itemData.m_variant
			}).ToList()
		};
	}
}
