using JetBrains.Annotations;

namespace ValheimCommon.PieceManager;

[PublicAPI]
public enum BuildPieceCategory
{
	[ValheimCommon.LocalizedDescription("vc_option_misc")]
	Misc = 0,
	[ValheimCommon.LocalizedDescription("vc_option_crafting")]
	Crafting = 1,
	[ValheimCommon.LocalizedDescription("vc_option_buildingworkbench")]
	BuildingWorkbench = 2,
	[ValheimCommon.LocalizedDescription("vc_option_buildingstonecutter")]
	BuildingStonecutter = 3,
	[ValheimCommon.LocalizedDescription("vc_option_furniture")]
	Furniture = 4,
	[ValheimCommon.LocalizedDescription("vc_option_deepnorth")]
	DeepNorth = 5,
	[ValheimCommon.LocalizedDescription("vc_option_feasts")]
	Feasts = 6,
	[ValheimCommon.LocalizedDescription("vc_option_food")]
	Food = 7,
	[ValheimCommon.LocalizedDescription("vc_option_meads")]
	Meads = 8,
	[ValheimCommon.LocalizedDescription("vc_option_all")]
	All = 100,
	[ValheimCommon.LocalizedDescription("vc_option_custom")]
	Custom = 99
}
