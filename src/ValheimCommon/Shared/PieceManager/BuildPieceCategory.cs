using JetBrains.Annotations;

namespace ValheimCommon.PieceManager;

[PublicAPI]
public enum BuildPieceCategory
{
	Misc = 0,
	Crafting = 1,
	BuildingWorkbench = 2,
	BuildingStonecutter = 3,
	Furniture = 4,
	DeepNorth = 5,
	Feasts = 6,
	Food = 7,
	Meads = 8,
	All = 100,
	Custom = 99
}
