using JetBrains.Annotations;

namespace ValheimCommon.PieceManager;

[PublicAPI]
public enum CraftingTable
{
	[ValheimCommon.LocalizedDescription("vc_option_none")]
	None,
	[InternalName("piece_workbench")]
	[ValheimCommon.LocalizedDescription("vc_option_workbench")]
	Workbench,
	[InternalName("piece_cauldron")]
	[ValheimCommon.LocalizedDescription("vc_option_cauldron")]
	Cauldron,
	[InternalName("forge")]
	[ValheimCommon.LocalizedDescription("vc_option_forge")]
	Forge,
	[InternalName("piece_artisanstation")]
	[ValheimCommon.LocalizedDescription("vc_option_artisantable")]
	ArtisanTable,
	[InternalName("piece_stonecutter")]
	[ValheimCommon.LocalizedDescription("vc_option_stonecutter")]
	StoneCutter,
	[InternalName("piece_magetable")]
	[ValheimCommon.LocalizedDescription("vc_option_magetable")]
	MageTable,
	[InternalName("blackforge")]
	[ValheimCommon.LocalizedDescription("vc_option_blackforge")]
	BlackForge,
	[InternalName("piece_preptable")]
	[ValheimCommon.LocalizedDescription("vc_option_foodpreparationtable")]
	FoodPreparationTable,
	[InternalName("piece_MeadCauldron")]
	[ValheimCommon.LocalizedDescription("vc_option_meadketill")]
	MeadKetill,
	[ValheimCommon.LocalizedDescription("vc_option_custom")]
	Custom
}
