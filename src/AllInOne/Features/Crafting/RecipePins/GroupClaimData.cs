// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using System.Collections.Generic;

namespace AllInOne.RecipePins;

internal class GroupClaimData
{
	public string GroupName;

	public List<string> MemberRecipeKeys = new List<string>();

	public Dictionary<string, int> MemberCounts = new Dictionary<string, int>();
}
