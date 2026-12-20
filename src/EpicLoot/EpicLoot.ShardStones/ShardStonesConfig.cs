using System.Collections.Generic;

namespace EpicLoot.ShardStones;

public class ShardStonesConfig
{
	public Dictionary<ShardType, ShardDefinition> Shards = new Dictionary<ShardType, ShardDefinition>();

	public ShardGlobalConfig Global = new ShardGlobalConfig();
}
