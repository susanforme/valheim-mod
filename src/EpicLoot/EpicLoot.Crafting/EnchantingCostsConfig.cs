using System;
using System.Collections.Generic;

namespace EpicLoot.Crafting;

[Serializable]
public class EnchantingCostsConfig
{
	public DisenchantCostsConfig DisenchantCosts = new DisenchantCostsConfig();

	public List<DisenchantProductsConfig> DisenchantProducts = new List<DisenchantProductsConfig>();

	public List<EnchantCostConfig> EnchantCosts = new List<EnchantCostConfig>();

	public List<AugmentCostConfig> AugmentCosts = new List<AugmentCostConfig>();

	public List<ItemAmountConfig> ReAugmentCosts = new List<ItemAmountConfig>();

	public List<RuneCostConfig> RuneExtractCosts = new List<RuneCostConfig>();

	public List<RuneCostConfig> RuneEtchCosts = new List<RuneCostConfig>();

	public List<RuneCostConfig> RuneSetExtractCosts = new List<RuneCostConfig>();

	public List<RuneCostConfig> RuneSetEtchCosts = new List<RuneCostConfig>();

	public Dictionary<string, IdentifyTypeConfig> IdentifyTypes = new Dictionary<string, IdentifyTypeConfig>();

	public Dictionary<string, IdentifyCostConfig> IdentifyCosts = new Dictionary<string, IdentifyCostConfig>();
}
