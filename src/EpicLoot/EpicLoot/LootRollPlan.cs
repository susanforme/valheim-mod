namespace EpicLoot;

internal struct LootRollPlan
{
	public LeveledLootDef DropsAnchor;

	public LeveledLootDef LootAnchor;

	public float DropChanceAdd;

	public float DropRate;

	public float BonusDrops;

	public LootScalingContext Scaling;
}
