using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace EpicLoot;

[Serializable]
public class LootDrop
{
	public string Item;

	public float Weight = 1f;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public float? WeightPerStar;

	public float[] Rarity;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public Dictionary<ItemRarity, string> RarityItems;

	[JsonExtensionData]
	public IDictionary<string, JToken> ExtraData;
}
