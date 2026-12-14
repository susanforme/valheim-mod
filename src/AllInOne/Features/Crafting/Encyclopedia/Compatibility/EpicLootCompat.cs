using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Bootstrap;

namespace VNEI.Logic.Compatibility;

// Resolve optional Epic Loot data lazily so AllInOne can load without EpicLoot.dll.
public static class EpicLootCompat
{
	public static void Init()
	{
		if (Chainloader.PluginInfos.ContainsKey("randyknapp.mods.epicloot"))
			Indexing.AfterIndexingRecipes += IndexConversions;
	}

	private static object Read(object source, string name)
	{
		if (source == null) return null;
		var type = source as Type ?? source.GetType();
		const BindingFlags flags = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
		return type.GetField(name, flags)?.GetValue(source) ?? type.GetProperty(name, flags)?.GetValue(source);
	}

	private static IEnumerable<(string, int)> Requirements(object list)
	{
		if (list is not IEnumerable values) yield break;
		foreach (var item in values)
			if (Read(item, "Item") is string name && Read(item, "Amount") is int amount)
				yield return (name, amount);
	}

	private static void Add(IEnumerable<(string, int)> inputs, IEnumerable<(string, int)> outputs)
	{
		var from = inputs.ToList();
		var to = outputs.ToList();
		if (from.Count > 0 && to.Count > 0)
			Indexing.AddRecipeToItems(new RecipeInfo(Amount.One, from, Amount.One, to, "piece_enchantingtable"));
	}

	private static void IndexConversions()
	{
		var conversions = Type.GetType("EpicLoot.CraftingV2.MaterialConversions, EpicLoot");
		if (Read(conversions, "Conversions") is IDictionary groups)
			foreach (IEnumerable group in groups.Values)
				foreach (var conversion in group)
					if (Read(conversion, "Product") is string product && Read(conversion, "Amount") is int amount)
						Add(Requirements(Read(conversion, "Resources")), new[] { (product, amount) });

		var config = Read(Type.GetType("EpicLoot.Crafting.EnchantCostsHelper, EpicLoot"), "Config");
		if (Read(config, "DisenchantProducts") is not IEnumerable sacrifices) return;
		foreach (var sacrifice in sacrifices)
			if (Read(sacrifice, "ItemNames") is IEnumerable<string> items)
				foreach (string name in items)
					Add(new[] { (name, 1) }, Requirements(Read(sacrifice, "Products")));
	}
}
