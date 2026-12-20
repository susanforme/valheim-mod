using System;
using System.Collections.Generic;

namespace EpicLoot;

[Serializable]
public class EpicItemNameConfig
{
	public List<ItemNameEntry> Adjectives = new List<ItemNameEntry>();

	public List<ItemNameEntry> Names = new List<ItemNameEntry>();
}
