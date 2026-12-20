using System.Collections.Generic;

namespace EpicLoot.ShardStones;

public class ShardEffectDefinition
{
	public string EffectType;

	public Dictionary<ItemRarity, float> ValuesPerRarity = new Dictionary<ItemRarity, float>();

	public Dictionary<string, float> Config = new Dictionary<string, float>();
}
