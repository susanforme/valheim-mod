using System;

namespace AdventureBackpacks.API;

[Flags]
public enum BackpackBiomes : uint
{
	[AllInOne.LocalizedDescription("extensions.enum.BackpackBiomes.None")]
	None = 0u,
	[AllInOne.LocalizedDescription("extensions.enum.BackpackBiomes.Meadows")]
	Meadows = 1u,
	[AllInOne.LocalizedDescription("extensions.enum.BackpackBiomes.BlackForest")]
	BlackForest = 2u,
	[AllInOne.LocalizedDescription("extensions.enum.BackpackBiomes.Swamp")]
	Swamp = 4u,
	[AllInOne.LocalizedDescription("extensions.enum.BackpackBiomes.Mountains")]
	Mountains = 8u,
	[AllInOne.LocalizedDescription("extensions.enum.BackpackBiomes.Plains")]
	Plains = 0x10u,
	[AllInOne.LocalizedDescription("extensions.enum.BackpackBiomes.Mistlands")]
	Mistlands = 0x20u,
	[AllInOne.LocalizedDescription("extensions.enum.BackpackBiomes.Ashlands")]
	Ashlands = 0x40u,
	[AllInOne.LocalizedDescription("extensions.enum.BackpackBiomes.DeepNorth")]
	DeepNorth = 0x80u,
	[AllInOne.LocalizedDescription("extensions.enum.BackpackBiomes.EffectBiome1")]
	EffectBiome1 = 0x100000u,
	[AllInOne.LocalizedDescription("extensions.enum.BackpackBiomes.EffectBiome2")]
	EffectBiome2 = 0x200000u,
	[AllInOne.LocalizedDescription("extensions.enum.BackpackBiomes.EffectBiome3")]
	EffectBiome3 = 0x400000u,
	[AllInOne.LocalizedDescription("extensions.enum.BackpackBiomes.EffectBiome4")]
	EffectBiome4 = 0x800000u,
	[AllInOne.LocalizedDescription("extensions.enum.BackpackBiomes.EffectBiome5")]
	EffectBiome5 = 0x1000000u
}
