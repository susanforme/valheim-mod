using JetBrains.Annotations;

namespace ValheimCommon.ItemManager;

[PublicAPI]
public enum ConversionPiece
{
	[ValheimCommon.LocalizedDescription("vc_option_disabled")]
	Disabled,
	[InternalName("smelter")]
	[ValheimCommon.LocalizedDescription("vc_option_smelter")]
	Smelter,
	[InternalName("charcoal_kiln")]
	[ValheimCommon.LocalizedDescription("vc_option_charcoalkiln")]
	CharcoalKiln,
	[InternalName("blastfurnace")]
	[ValheimCommon.LocalizedDescription("vc_option_blastfurnace")]
	BlastFurnace,
	[InternalName("windmill")]
	[ValheimCommon.LocalizedDescription("vc_option_windmill")]
	Windmill,
	[InternalName("piece_spinningwheel")]
	[ValheimCommon.LocalizedDescription("vc_option_spinningwheel")]
	SpinningWheel,
	[InternalName("eitrrefinery")]
	[ValheimCommon.LocalizedDescription("vc_option_eitrrefinery")]
	EitrRefinery,
	[ValheimCommon.LocalizedDescription("vc_option_custom")]
	Custom
}
