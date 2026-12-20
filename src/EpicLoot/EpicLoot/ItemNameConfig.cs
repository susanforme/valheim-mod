using System;
using System.Collections.Generic;

namespace EpicLoot;

[Serializable]
public class ItemNameConfig
{
	public RareItemNameConfig Rare;

	public EpicItemNameConfig Epic;

	public List<ItemNameEntry> Legendary;

	public List<ItemNameEntry> Mythic;

	public List<ItemNameEntry> Ancient;
}
