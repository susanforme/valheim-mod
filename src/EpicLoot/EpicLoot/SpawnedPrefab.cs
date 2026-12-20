using System;
using Newtonsoft.Json;

namespace EpicLoot;

[Serializable]
public class SpawnedPrefab
{
	public string Prefab;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public string Creature;
}
