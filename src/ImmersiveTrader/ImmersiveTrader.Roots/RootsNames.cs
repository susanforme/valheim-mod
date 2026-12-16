using System;
using System.Collections.Generic;

namespace ImmersiveTrader.Roots;

internal static class RootsNames
{
	private static HashSet<string> names;

	private static HashSet<string> labels;

	private static readonly string[] Others = new string[10]
	{
		Tr.N("Mosquito Trap"),
		Tr.N("Rosemary Planter"),
		Tr.N("Potted Flytrap"),
		Tr.N("Oyster Mushroom Wall Planter"),
		Tr.N("Wicker Drying Rack"),
		Tr.N("Clay Smokehouse"),
		Tr.N("Clay Salt Pan"),
		Tr.N("Screw Press"),
		Tr.N("Sunflower"),
		Tr.N("Mugwort")
	};

	private static void Fill()
	{
		names = new HashSet<string>(Others);
		FoodDefinition[] all = FoodCatalog.All;
		foreach (FoodDefinition foodDefinition in all)
		{
			names.Add(foodDefinition.Name);
		}
		PlantItem[] items = PlantCatalog.Items;
		foreach (PlantItem plantItem in items)
		{
			names.Add(plantItem.Name);
		}
		string[] plantNames = PlantCatalog.PlantNames;
		foreach (string item in plantNames)
		{
			names.Add(item);
		}
		plantNames = GardenObjects.Names;
		foreach (string item2 in plantNames)
		{
			names.Add(item2);
		}
		plantNames = Rowan.Names;
		foreach (string item3 in plantNames)
		{
			names.Add(item3);
		}
		plantNames = Mushrooms.Names;
		foreach (string item4 in plantNames)
		{
			names.Add(item4);
		}
		plantNames = Meals.Names;
		foreach (string item5 in plantNames)
		{
			names.Add(item5);
		}
		labels = new HashSet<string> { "Poor", "Fine", "Best" };
	}

	internal static string Translate(string text)
	{
		if (string.IsNullOrEmpty(text) || Tr.Language == "English")
		{
			return text;
		}
		if (names == null)
		{
			Fill();
		}
		if (names.Contains(text))
		{
			return Tr.T(text);
		}
		int end = text.IndexOf('\n');
		if (end > 0)
		{
			string first = text.Substring(0, end).TrimEnd('\r');
			int suffix = first.IndexOf(" (", StringComparison.Ordinal);
			if (suffix < 0) suffix = first.IndexOf(" x", StringComparison.Ordinal);
			if (suffix < 0) suffix = first.IndexOf('[');
			string source = suffix > 0 ? first.Substring(0, suffix).TrimEnd() : first;
			if (names.Contains(source)) return Tr.T(source) + text.Substring(source.Length);
		}
		if (text.EndsWith("]"))
		{
			int num = text.LastIndexOf(" [");
			if (num > 0)
			{
				string text2 = text.Substring(num + 2, text.Length - num - 3);
				string text3 = text.Substring(0, num);
				if (labels.Contains(text2) && names.Contains(text3))
				{
					return Tr.T(text3) + " [" + Tr.T(text2) + "]";
				}
			}
		}
		return text;
	}
}
