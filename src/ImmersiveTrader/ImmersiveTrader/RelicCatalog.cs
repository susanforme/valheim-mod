using System;
using System.Collections.Generic;
using System.Linq;

namespace ImmersiveTrader;

internal static class RelicCatalog
{
	internal const int DefaultTokenStack = 999;

	internal const int DefaultCoreStack = 20;

	internal const int DefaultShardStack = 50;

	internal static readonly IReadOnlyList<RelicDefinition> All = new RelicDefinition[15]
	{
		new RelicDefinition("SilverToken", Tr.N("Silver Token"), RelicKind.Token),
		new RelicDefinition("MeadowsCore", Tr.N("Meadows Core"), RelicKind.Core),
		new RelicDefinition("MeadowsShard", Tr.N("Meadows Shard"), RelicKind.Shard),
		new RelicDefinition("BlackForestCore", Tr.N("Black Forest Core"), RelicKind.Core),
		new RelicDefinition("BlackForestShard", Tr.N("Black Forest Shard"), RelicKind.Shard),
		new RelicDefinition("SwampCore", Tr.N("Swamp Core"), RelicKind.Core),
		new RelicDefinition("SwampShard", Tr.N("Swamp Shard"), RelicKind.Shard),
		new RelicDefinition("MountainsCore", Tr.N("Mountains Core"), RelicKind.Core),
		new RelicDefinition("MountainsShard", Tr.N("Mountains Shard"), RelicKind.Shard),
		new RelicDefinition("PlainsCore", Tr.N("Plains Core"), RelicKind.Core),
		new RelicDefinition("PlainsShard", Tr.N("Plains Shard"), RelicKind.Shard),
		new RelicDefinition("MistlandsCore", Tr.N("Mistlands Core"), RelicKind.Core),
		new RelicDefinition("MistlandsShard", Tr.N("Mistlands Shard"), RelicKind.Shard),
		new RelicDefinition("AshlandsCore", Tr.N("Ashlands Core"), RelicKind.Core),
		new RelicDefinition("AshlandsShard", Tr.N("Ashlands Shard"), RelicKind.Shard)
	};

	internal static RelicDefinition? Find(string id)
	{
		return All.FirstOrDefault((RelicDefinition x) => x.Id.Equals(id, StringComparison.OrdinalIgnoreCase) || x.Prefab.Equals(id, StringComparison.OrdinalIgnoreCase));
	}

	internal static int StackSize(RelicKind kind, int token, int core, int shard)
	{
		return Math.Max(1, Math.Min(999, kind switch
		{
			RelicKind.Token => token,
			RelicKind.Core => core,
			_ => shard,
		}));
	}

	internal static int ColorHex(RelicDefinition item)
	{
		return item.Id.Replace("Core", "").Replace("Shard", "") switch
		{
			"Meadows" => 4781358,
			"BlackForest" => 1496739,
			"Swamp" => 12114192,
			"Mountains" => 2146303,
			"Plains" => 16760352,
			"Mistlands" => 11155711,
			"Ashlands" => 16728090,
			_ => 16777215,
		};
	}
}
