using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace EpicLoot;

[Serializable]
public class LeveledLootDef
{
	public int Level;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public float[][] Drops;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public LootDrop[] Loot;

	[JsonExtensionData]
	public IDictionary<string, JToken> ExtraData;
}
