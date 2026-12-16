using System.Collections.Generic;

namespace HypnoCode.ItemKit;

internal sealed class ItemFile
{
	public int Version = 1;

	public Provenance Provenance;

	public List<SetDef> Sets = new List<SetDef>();

	public List<ItemDef> Items = new List<ItemDef>();
}
