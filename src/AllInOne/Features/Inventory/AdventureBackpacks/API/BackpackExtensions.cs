namespace AdventureBackpacks.API;

public static class BackpackExtensions
{
	public static string ToBackpackId(this BackpackName backpack)
	{
		return backpack switch
		{
			BackpackName.Meadows => "backpack_meadows",
			BackpackName.BlackForest => "backpack_black_forest",
			BackpackName.Swamp => "backpack_swamp",
			BackpackName.Mountains => "backpack_mountains",
			BackpackName.Plains => "backpack_plains",
			BackpackName.Mistlands => "backpack_mistlands",
			BackpackName.Ashlands => "backpack_ashlands",
			BackpackName.DeepNorth => "backpack_deepnorth",
			_ => "backpack_meadows",
		};
	}
}
