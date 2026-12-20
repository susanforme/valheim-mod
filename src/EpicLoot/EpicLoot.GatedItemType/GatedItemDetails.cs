using System.Collections.Generic;

namespace EpicLoot.GatedItemType;

public class GatedItemDetails
{
	public List<string> RequiredBosses { get; set; }

	public string Type { get; set; }

	public bool Enchantable { get; set; }

	public bool Socketable { get; set; } = true;
}
