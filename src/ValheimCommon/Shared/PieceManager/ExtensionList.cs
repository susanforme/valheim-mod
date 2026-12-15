using System.Collections.Generic;
using JetBrains.Annotations;

namespace ValheimCommon.PieceManager;

[PublicAPI]
public class ExtensionList
{
	public readonly List<ExtensionConfig> ExtensionStations = new List<ExtensionConfig>();
	public void Set(CraftingTable table, int maxStationDistance = 5)
	{
		ExtensionStations.Add(new ExtensionConfig
		{
			Table = table,
			maxStationDistance = maxStationDistance
		});
	}

	public void Set(string customTable, int maxStationDistance = 5)
	{
		ExtensionStations.Add(new ExtensionConfig
		{
			Table = CraftingTable.Custom,
			custom = customTable,
			maxStationDistance = maxStationDistance
		});
	}
}
