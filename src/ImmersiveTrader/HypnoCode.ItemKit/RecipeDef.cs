using System.Collections.Generic;

namespace HypnoCode.ItemKit;

internal sealed class RecipeDef
{
	public bool Enabled = true;

	public string Station = "piece_workbench";

	public int Level = 1;

	public int Amount = 1;

	public List<RequirementDef> Items = new List<RequirementDef>();
}
