using JetBrains.Annotations;

namespace ValheimCommon.PieceManager;

[PublicAPI]
public class BuildingPieceCategory
{
	public BuildPieceCategory Category;
	public string custom = "";
	public void Set(BuildPieceCategory category)
	{
		Category = category;
	}

	public void Set(string customCategory)
	{
		Category = BuildPieceCategory.Custom;
		custom = customCategory;
	}
}
