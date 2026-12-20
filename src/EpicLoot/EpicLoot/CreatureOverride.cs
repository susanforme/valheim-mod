using System;
using Newtonsoft.Json;

namespace EpicLoot;

[Serializable]
public class CreatureOverride
{
	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public string Biome;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public string Class;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public string Template;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public bool? Skip;
}
