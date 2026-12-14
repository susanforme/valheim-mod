namespace Vapok.ItemManager;

internal enum ConversionPiece
{
	[AllInOne.LocalizedDescription("extensions.enum.ConversionPiece.Disabled")]
	Disabled,
	[InternalName("smelter")]
	[AllInOne.LocalizedDescription("extensions.enum.ConversionPiece.Smelter")]
	Smelter,
	[InternalName("charcoal_kiln")]
	[AllInOne.LocalizedDescription("extensions.enum.ConversionPiece.CharcoalKiln")]
	CharcoalKiln,
	[InternalName("blastfurnace")]
	[AllInOne.LocalizedDescription("extensions.enum.ConversionPiece.BlastFurnace")]
	BlastFurnace,
	[InternalName("windmill")]
	[AllInOne.LocalizedDescription("extensions.enum.ConversionPiece.Windmill")]
	Windmill,
	[InternalName("piece_spinningwheel")]
	[AllInOne.LocalizedDescription("extensions.enum.ConversionPiece.SpinningWheel")]
	SpinningWheel,
	[InternalName("eitrrefinery")]
	[AllInOne.LocalizedDescription("extensions.enum.ConversionPiece.EitrRefinery")]
	EitrRefinery,
	[AllInOne.LocalizedDescription("extensions.enum.ConversionPiece.Custom")]
	Custom
}
