using System.Collections.Generic;
using System.Linq;
using Jotunn.Entities;

namespace VNEI.Logic;

public abstract class FileWriterController : ConsoleCommand
{
	public override string Help => Loc.T("FileWriterController.Export_indexed_items");

	protected static List<Item> GetItems()
	{
		return (from tuple in Indexing.GetActiveItems()
			where tuple.Value.IsKnown && (!Plugin.useBlacklist.Value || !tuple.Value.isOnBlacklist)
			select tuple.Value).ToList();
	}
}
