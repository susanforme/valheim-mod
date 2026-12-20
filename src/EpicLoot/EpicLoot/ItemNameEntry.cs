using System;
using System.Collections.Generic;

namespace EpicLoot;

[Serializable]
public class ItemNameEntry
{
	public string Name = "";

	public List<ItemDrop.ItemData.ItemType> Types = new List<ItemDrop.ItemData.ItemType>();

	public List<Skills.SkillType> Skills = new List<Skills.SkillType>();

	public List<string> MagicEffects = new List<string>();
}
