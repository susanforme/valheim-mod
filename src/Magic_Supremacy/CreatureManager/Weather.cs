using System;
using JetBrains.Annotations;

namespace CreatureManager;

[Flags]
[PublicAPI]
public enum Weather
{
	[InternalName("")]
	None = 0,
	[InternalName("Clear")]
	ClearSkies = 1,
	[InternalName("Heath clear")]
	MeadowsClearSkies = 4,
	[InternalName("LightRain")]
	LightRain = 8,
	[InternalName("Rain")]
	Rain = 0x10,
	[InternalName("ThunderStorm")]
	ThunderStorm = 0x20,
	[InternalName("nofogts")]
	ClearThunderStorm = 0x40,
	[InternalName("SwampRain")]
	SwampRain = 0x80,
	[InternalName("Darklands_dark")]
	MistlandsDark = 0x100,
	[InternalName("Ashrain")]
	AshlandsAshrain = 0x200,
	[InternalName("Snow")]
	MountainSnow = 0x400,
	[InternalName("SnowStorm")]
	MountainBlizzard = 0x800,
	[InternalName("DeepForest Mist")]
	BlackForestFog = 0x1000,
	[InternalName("Misty")]
	Fog = 0x2000,
	[InternalName("Twilight_Snow")]
	DeepNorthSnow = 0x4000,
	[InternalName("Twilight_SnowStorm")]
	DeepNorthSnowStorm = 0x8000,
	[InternalName("Twilight_Clear")]
	DeepNorthClear = 0x10000,
	[InternalName("Eikthyr")]
	EikthyrsThunderstorm = 0x20000,
	[InternalName("GDKing")]
	EldersHaze = 0x40000,
	[InternalName("Bonemass")]
	BonemassDownpour = 0x80000,
	[InternalName("Moder")]
	ModersVortex = 0x100000,
	[InternalName("GoblinKing")]
	YagluthsMagicBlizzard = 0x200000,
	[InternalName("Crypt")]
	Crypt = 0x400000,
	[InternalName("SunkenCrypt")]
	SunkenCrypt = 0x800000
}
