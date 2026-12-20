using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace EpicLoot;

[Serializable]
public class CreatureSorterConfig
{
	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public Dictionary<string, float> HealthRatios;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public bool? SkipPassive;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public List<string> ExcludeFactions;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public List<string> ExcludeNames;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public List<string> VariantSuffixes;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public Dictionary<string, string> FactionBiomes;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public bool? ScanLocations;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public Dictionary<string, CreatureClassExtras> ClassExtras;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public Dictionary<string, CreatureOverride> Overrides;
}
