using System.Collections.Generic;
using JetBrains.Annotations;

namespace ValheimCommon.PieceManager;

[PublicAPI]
public class CraftingStationList
{
	public readonly List<CraftingStationConfig> Stations = new List<CraftingStationConfig>();
	public void Set(CraftingTable table)
	{
		Stations.Add(new CraftingStationConfig
		{
			Table = table
		});
	}

	public void Set(string customTable)
	{
		Stations.Add(new CraftingStationConfig
		{
			Table = CraftingTable.Custom,
			custom = customTable
		});
	}
}
