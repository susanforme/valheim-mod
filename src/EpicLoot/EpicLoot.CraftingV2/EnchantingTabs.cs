using System;

namespace EpicLoot.CraftingV2;

[Flags]
public enum EnchantingTabs : uint
{
	None = 0u,
	Sacrifice = 1u,
	ConvertMaterials = 2u,
	Enchant = 4u,
	Augment = 8u,
	Disenchant = 0x10u,
	Upgrade = 0x40u,
	Rune = 0x80u,
	Storage = 0x100u
}
