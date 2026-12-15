using JetBrains.Annotations;

namespace ValheimCommon.ItemManager;

[PublicAPI]
public enum CraftingTable
{
	[ValheimCommon.LocalizedDescription("vc_option_disabled")]
	Disabled,
	[ValheimCommon.LocalizedDescription("vc_option_inventory")]
	Inventory,
	[InternalName("piece_workbench")]
	[ValheimCommon.LocalizedDescription("vc_option_workbench")]
	Workbench,
	[InternalName("piece_cauldron")]
	[ValheimCommon.LocalizedDescription("vc_option_cauldron")]
	Cauldron,
	[InternalName("piece_MeadCauldron")]
	[ValheimCommon.LocalizedDescription("vc_option_meadcauldron")]
	MeadCauldron,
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
	[InternalName("piece_preptable")]
	[ValheimCommon.LocalizedDescription("vc_option_preptable")]
	PrepTable,
	[InternalName("blackforge")]
	[ValheimCommon.LocalizedDescription("vc_option_blackforge")]
	BlackForge,
	[ValheimCommon.LocalizedDescription("vc_option_custom")]
	Custom
}
