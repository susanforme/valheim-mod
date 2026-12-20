namespace EpicLoot.GatedItemType;

public enum GatedItemTypeMode
{
	Unlimited,
	BossKillUnlocksCurrentBiomeItems,
	BossKillUnlocksNextBiomeItems,
	PlayerMustKnowRecipe,
	PlayerMustHaveCraftedItem,
	CurrentBiomeGradualUnlock
}
