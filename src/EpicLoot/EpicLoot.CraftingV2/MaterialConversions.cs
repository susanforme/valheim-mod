using System;
using System.Linq;
using Common;
using EpicLoot.ShardStones;

namespace EpicLoot.CraftingV2;

public static class MaterialConversions
{
	public static MaterialConversionsConfig Config;

	public static MultiValueDictionary<MaterialConversionType, MaterialConversion> Conversions = new MultiValueDictionary<MaterialConversionType, MaterialConversion>();

	public static event Action OnSetupMaterialConversions;

	public static void Initialize(MaterialConversionsConfig config)
	{
		if (config == null)
		{
			EpicLoot.LogWarning("MaterialConversions.Initialize called with a null config; keeping the currently loaded conversions.");
			return;
		}
		Config = config;
		OnSetupMaterialConversions?.Invoke();
		Conversions.Clear();
		foreach (MaterialConversion materialConversion in Config.MaterialConversions)
		{
			Conversions.Add(materialConversion.Type, materialConversion);
		}
	}

	public static MaterialConversionsConfig GetCFG()
	{
		return new MaterialConversionsConfig
		{
			MaterialConversions = Config.MaterialConversions.Where((MaterialConversion x) => !ShardStoneConversions.IsShardStoneRecipe(x)).ToList()
		};
	}
}
