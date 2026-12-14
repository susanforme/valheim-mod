using System;

namespace AllInOne.Logistics;

// Stable prefab IDs only. Unknown materials are kept distinct. A family is
// a placement preference, never permission to stack two different items.
internal static class StorageGroups
{
	internal static string Family(string prefab)
	{
		if (string.IsNullOrEmpty(prefab)) return null;
		if (prefab.EndsWith("Meat", StringComparison.Ordinal) || prefab is "NeckTail" or "NeckTailGrilled" or "SerpentMeatCooked")
			return "Meat";
		if (prefab.StartsWith("Mushroom", StringComparison.Ordinal)) return "Mushrooms";
		if (prefab.EndsWith("Seeds", StringComparison.Ordinal) || prefab.EndsWith("Seed", StringComparison.Ordinal)) return "Seeds";
		if (prefab.EndsWith("Ore", StringComparison.Ordinal) || prefab is "IronScrap" or "BlackMetalScrap") return "Ores";
		if (prefab.EndsWith("Hide", StringComparison.Ordinal) || prefab.EndsWith("Pelt", StringComparison.Ordinal)) return "Hides";
		return prefab switch
		{
			"Blueberries" or "Cloudberry" or "Raspberry" => "Berries",
			"Wood" or "FineWood" or "RoundLog" or "ElderBark" or "YggdrasilWood" or "Blackwood" => "Wood",
			"Copper" or "Tin" or "Bronze" or "Iron" or "Silver" or "BlackMetal" or "Flametal" => "Metals",
			"Carrot" or "Turnip" or "Onion" or "Barley" or "Flax" => "Crops",
			_ => null
		};
	}
}
