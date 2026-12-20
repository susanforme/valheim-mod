using EpicLoot.CraftingV2;

namespace EpicLoot.ShardStones;

public static class ShardStoneConversions
{
	private const string NamePrefix = "ShardStone";

	private const string UpgradePrefix = "ShardStoneUpgrade";

	private const string ConvertPrefix = "ShardStoneConvert";

	public static MaterialConversionsConfig Config;

	public static void Initialize(MaterialConversionsConfig config)
	{
		Config = config ?? new MaterialConversionsConfig();
		Normalize();
		Merge();
	}

	public static MaterialConversionsConfig GetCFG()
	{
		return Config;
	}

	public static void Merge()
	{
		MaterialConversionsConfig config = MaterialConversions.Config;
		if (config == null || Config?.MaterialConversions == null)
		{
			return;
		}
		config.MaterialConversions.RemoveAll(IsShardStoneRecipe);
		config.MaterialConversions.AddRange(Config.MaterialConversions);
		MaterialConversions.Conversions.Clear();
		foreach (MaterialConversion materialConversion in config.MaterialConversions)
		{
			MaterialConversions.Conversions.Add(materialConversion.Type, materialConversion);
		}
	}

	private static void Normalize()
	{
		Config.MaterialConversions.RemoveAll((MaterialConversion x) => x != null && x.Name != null && x.Name.StartsWith("ShardStoneConvert"));
		foreach (MaterialConversion materialConversion in Config.MaterialConversions)
		{
			if (materialConversion != null && materialConversion.Name != null && materialConversion.Name.StartsWith("ShardStoneUpgrade") && materialConversion.Type == MaterialConversionType.Upgrade)
			{
				materialConversion.Type = MaterialConversionType.ShardUpgrade;
			}
		}
	}

	public static bool IsShardStoneRecipe(MaterialConversion conversion)
	{
		if (conversion != null && conversion.Name != null)
		{
			return conversion.Name.StartsWith("ShardStone");
		}
		return false;
	}
}
