using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace EpicLoot;

[Serializable]
public class LootConfig
{
	public MagicEffectsCountConfig MagicEffectsCount;

	public SocketCountsConfig SocketCounts;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public LootScaling DefaultStarScaling;

	public LootItemSet[] ItemSets;

	public LootTable[] LootTables;

	public List<string> RestrictedItems = new List<string>();

	[JsonExtensionData]
	public IDictionary<string, JToken> ExtraData;

	public LootConfig ShallowCopy()
	{
		return (LootConfig)MemberwiseClone();
	}
}
