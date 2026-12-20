using System;
using System.Collections.Generic;

namespace EpicLoot.LegendarySystem;

[Serializable]
public class LegendaryItemConfig
{
	public List<LegendaryInfo> LegendaryItems = new List<LegendaryInfo>();

	public List<LegendarySetInfo> LegendarySets = new List<LegendarySetInfo>();

	public List<LegendaryInfo> MythicItems = new List<LegendaryInfo>();

	public List<LegendarySetInfo> MythicSets = new List<LegendarySetInfo>();
}
