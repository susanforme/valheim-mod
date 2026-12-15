using System;
using JetBrains.Annotations;

namespace CreatureManager;

[Flags]
[PublicAPI]
public enum Weather
{
	[InternalName("")]
	[ValheimCommon.LocalizedDescription("vc_option_none")]
	None = 0,
	[InternalName("Clear")]
	[ValheimCommon.LocalizedDescription("ms_option_clearskies")]
	ClearSkies = 1,
	[InternalName("Heath clear")]
	[ValheimCommon.LocalizedDescription("ms_option_meadowsclearskies")]
	MeadowsClearSkies = 4,
	[InternalName("LightRain")]
	[ValheimCommon.LocalizedDescription("ms_option_lightrain")]
	LightRain = 8,
	[InternalName("Rain")]
	[ValheimCommon.LocalizedDescription("ms_option_rain")]
	Rain = 0x10,
	[InternalName("ThunderStorm")]
	[ValheimCommon.LocalizedDescription("ms_option_thunderstorm")]
	ThunderStorm = 0x20,
	[InternalName("nofogts")]
	[ValheimCommon.LocalizedDescription("ms_option_clearthunderstorm")]
	ClearThunderStorm = 0x40,
	[InternalName("SwampRain")]
	[ValheimCommon.LocalizedDescription("ms_option_swamprain")]
	SwampRain = 0x80,
	[InternalName("Darklands_dark")]
	[ValheimCommon.LocalizedDescription("ms_option_mistlandsdark")]
	MistlandsDark = 0x100,
	[InternalName("Ashrain")]
	[ValheimCommon.LocalizedDescription("ms_option_ashlandsashrain")]
	AshlandsAshrain = 0x200,
	[InternalName("Snow")]
	[ValheimCommon.LocalizedDescription("ms_option_mountainsnow")]
	MountainSnow = 0x400,
	[InternalName("SnowStorm")]
	[ValheimCommon.LocalizedDescription("ms_option_mountainblizzard")]
	MountainBlizzard = 0x800,
	[InternalName("DeepForest Mist")]
	[ValheimCommon.LocalizedDescription("ms_option_blackforestfog")]
	BlackForestFog = 0x1000,
	[InternalName("Misty")]
	[ValheimCommon.LocalizedDescription("ms_option_fog")]
	Fog = 0x2000,
	[InternalName("Twilight_Snow")]
	[ValheimCommon.LocalizedDescription("ms_option_deepnorthsnow")]
	DeepNorthSnow = 0x4000,
	[InternalName("Twilight_SnowStorm")]
	[ValheimCommon.LocalizedDescription("ms_option_deepnorthsnowstorm")]
	DeepNorthSnowStorm = 0x8000,
	[InternalName("Twilight_Clear")]
	[ValheimCommon.LocalizedDescription("ms_option_deepnorthclear")]
	DeepNorthClear = 0x10000,
	[InternalName("Eikthyr")]
	[ValheimCommon.LocalizedDescription("ms_option_eikthyrsthunderstorm")]
	EikthyrsThunderstorm = 0x20000,
	[InternalName("GDKing")]
	[ValheimCommon.LocalizedDescription("ms_option_eldershaze")]
	EldersHaze = 0x40000,
	[InternalName("Bonemass")]
	[ValheimCommon.LocalizedDescription("ms_option_bonemassdownpour")]
	BonemassDownpour = 0x80000,
	[InternalName("Moder")]
	[ValheimCommon.LocalizedDescription("ms_option_modersvortex")]
	ModersVortex = 0x100000,
	[InternalName("GoblinKing")]
	[ValheimCommon.LocalizedDescription("ms_option_yagluthsmagicblizzard")]
	YagluthsMagicBlizzard = 0x200000,
	[InternalName("Crypt")]
	[ValheimCommon.LocalizedDescription("ms_option_crypt")]
	Crypt = 0x400000,
	[InternalName("SunkenCrypt")]
	[ValheimCommon.LocalizedDescription("ms_option_sunkencrypt")]
	SunkenCrypt = 0x800000
}
