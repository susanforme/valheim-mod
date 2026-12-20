using System.Collections.Generic;

namespace EpicLoot.ShardStones;

public class ShardDefinition
{
	public ShardCategory Category;

	public List<ItemRarity> Rarities = new List<ItemRarity>();

	public ShardEffectDefinition UniformEffect;

	public Dictionary<ShardSlotCategory, ShardEffectDefinition> TypeEffects = new Dictionary<ShardSlotCategory, ShardEffectDefinition>();
}
