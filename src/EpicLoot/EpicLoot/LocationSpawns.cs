using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace EpicLoot;

[Serializable]
public class LocationSpawns
{
	public string Name;

	public string Source;

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public bool Unreadable;

	public List<SpawnedPrefab> Spawns;
}
