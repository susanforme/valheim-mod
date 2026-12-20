using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace EpicLoot;

[Serializable]
public class LootModifiers
{
	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public float? DropRate;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public float? BonusDrops;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public float? RarityShift;

	[JsonExtensionData]
	public IDictionary<string, JToken> ExtraData;
}
