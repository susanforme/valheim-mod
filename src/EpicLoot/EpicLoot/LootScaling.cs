using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;

namespace EpicLoot;

[Serializable]
public class LootScaling
{
	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public float? DropChance;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public float? BonusDrops;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public float? RarityShift;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public float? RarityFalloff;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	[JsonConverter(typeof(StringEnumConverter))]
	public ItemRarity? MaxRarity;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public int? MaxDrops;

	[JsonExtensionData]
	public IDictionary<string, JToken> ExtraData;
}
