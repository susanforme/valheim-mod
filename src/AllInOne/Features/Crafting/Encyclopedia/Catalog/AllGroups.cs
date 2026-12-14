using System.Collections.Generic;

namespace VNEI.Logic;

public class AllGroups
{
	public readonly Dictionary<string, List<string>> Groups;

	public AllGroups(Dictionary<string, List<string>> groups)
	{
		Groups = groups;
	}
}
