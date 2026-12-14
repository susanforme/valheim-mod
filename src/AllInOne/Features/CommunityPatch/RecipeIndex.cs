using System;
using System.Collections.Generic;
using HarmonyLib;

namespace AllInOne.CommunityPatch;

// Main thread only. Keep duplicate recipes in database order, never cache player eligibility.
internal static class RecipeIndex
{
	private static readonly AccessTools.FieldRef<List<Recipe>, int> Revision = ListVersion<Recipe>.Read;
	private static List<Recipe> source;
	private static int revision;
	private static Dictionary<string, List<Recipe>> outputs, names, ingredients;
	private static readonly List<Recipe> Empty = new();

	internal static void Clear()
	{
		source = null;
		outputs = names = ingredients = null;
	}

	internal static void ResourcesChanged() => ingredients = null;

	private static void Observe(List<Recipe> list)
	{
		int current = Revision == null || list == null ? 0 : Revision(list);
		if (Revision != null && list == source && revision == current) return;
		Clear();
		source = list;
		revision = current;
	}

	private static void Add(Dictionary<string, List<Recipe>> map, string key, Recipe recipe)
	{
		if (key == null) return;
		if (!map.TryGetValue(key, out var group)) map.Add(key, group = new List<Recipe>(1));
		group.Add(recipe);
	}

	private static List<Recipe> Lookup(Dictionary<string, List<Recipe>> map, string key) =>
		key != null && map.TryGetValue(key, out var matches) ? matches : Empty;

	internal static string Product(Recipe recipe) =>
		recipe && recipe.m_item ? recipe.m_item.m_itemData?.m_shared?.m_name : null;

	internal static List<Recipe> Output(ObjectDB db, string key)
	{
		Observe(db?.m_recipes);
		if (source == null) return Empty;
		if (outputs == null)
		{
			var map = new Dictionary<string, List<Recipe>>(source.Count, StringComparer.Ordinal);
			foreach (var recipe in source) Add(map, Product(recipe), recipe);
			outputs = map;
		}
		return Lookup(outputs, key);
	}

	internal static List<Recipe> Named(ObjectDB db, string key)
	{
		Observe(db?.m_recipes);
		if (source == null) return Empty;
		if (names == null)
		{
			var map = new Dictionary<string, List<Recipe>>(source.Count, StringComparer.Ordinal);
			foreach (var recipe in source)
				if (recipe) Add(map, recipe.name, recipe);
			names = map;
		}
		return Lookup(names, key);
	}

	internal static List<Recipe> Using(ObjectDB db, string key)
	{
		Observe(db?.m_recipes);
		if (source == null) return Empty;
		if (ingredients == null)
		{
			var map = new Dictionary<string, List<Recipe>>(StringComparer.Ordinal);
			foreach (var recipe in source)
			{
				if (!recipe || recipe.m_resources == null) continue;
				foreach (var cost in recipe.m_resources)
					if (cost?.m_resItem) Add(map, cost.m_resItem.m_itemData?.m_shared?.m_name, recipe);
			}
			ingredients = map;
		}
		return Lookup(ingredients, key);
	}

	// During mass registration avoid rebuilding the entire index per recipe added.
	internal static bool Stable(ObjectDB db)
	{
		if (Revision == null || db.m_recipes == null) return false;
		if (source == db.m_recipes && revision == Revision(source)) return true;
		Observe(db.m_recipes);
		return false;
	}
}

[HarmonyPatch(typeof(ObjectDB), nameof(ObjectDB.UpdateRegisters))]
internal static class RefreshRecipes
{
	private static void Prefix(ObjectDB __instance)
	{
		if (Rules.Items.Active()) __instance.m_items?.RemoveAll(obj => !obj || !obj.GetComponent<ItemDrop>());
	}

	private static void Postfix() => Database.Clear();
}
