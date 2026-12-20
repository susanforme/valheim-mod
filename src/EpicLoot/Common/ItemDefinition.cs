using System.Collections.Generic;
using BepInEx.Configuration;

namespace Common;

public class ItemDefinition
{
	public string Name { get; set; }

	public string DisplayName { get; set; }

	public ItemCategory Category { get; set; }

	public string Prefab { get; set; }

	public string Icon { get; set; }

	public string CraftedAt { get; set; }

	public bool Craftable { get; set; } = true;

	public int ReqStationlevel { get; set; }

	public int CraftAmount { get; set; }

	public Dictionary<ItemStat, ItemStatConfig> ModifableStats { get; set; } = new Dictionary<ItemStat, ItemStatConfig>();

	public Dictionary<HitData.DamageType, HitCustomDamageMod> DamageMods { get; set; }

	public RecipeDefinition Recipe { get; set; }

	public ConfigEntry<string> CraftedAtCfg { get; set; }

	public ConfigEntry<bool> CraftableCfg { get; set; }

	public ConfigEntry<int> StationLVLCfg { get; set; }

	public ConfigEntry<int> CraftAmountCfg { get; set; }
}
