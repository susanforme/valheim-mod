namespace Vapok.ItemManager;

internal enum CraftingTable
{
	[AllInOne.LocalizedDescription("extensions.enum.CraftingTable.Disabled")]
	Disabled,
	[AllInOne.LocalizedDescription("extensions.enum.CraftingTable.Inventory")]
	Inventory,
	[InternalName("piece_workbench")]
	[AllInOne.LocalizedDescription("extensions.enum.CraftingTable.Workbench")]
	Workbench,
	[InternalName("piece_cauldron")]
	[AllInOne.LocalizedDescription("extensions.enum.CraftingTable.Cauldron")]
	Cauldron,
	[InternalName("forge")]
	[AllInOne.LocalizedDescription("extensions.enum.CraftingTable.Forge")]
	Forge,
	[InternalName("piece_artisanstation")]
	[AllInOne.LocalizedDescription("extensions.enum.CraftingTable.ArtisanTable")]
	ArtisanTable,
	[InternalName("piece_stonecutter")]
	[AllInOne.LocalizedDescription("extensions.enum.CraftingTable.StoneCutter")]
	StoneCutter,
	[InternalName("piece_magetable")]
	[AllInOne.LocalizedDescription("extensions.enum.CraftingTable.MageTable")]
	MageTable,
	[InternalName("blackforge")]
	[AllInOne.LocalizedDescription("extensions.enum.CraftingTable.BlackForge")]
	BlackForge,
	[InternalName("piece_preptable")]
	[AllInOne.LocalizedDescription("extensions.enum.CraftingTable.FoodPreparationTable")]
	FoodPreparationTable,
	[InternalName("piece_MeadCauldron")]
	[AllInOne.LocalizedDescription("extensions.enum.CraftingTable.MeadKetill")]
	MeadKetill,
	[AllInOne.LocalizedDescription("extensions.enum.CraftingTable.Custom")]
	Custom
}
