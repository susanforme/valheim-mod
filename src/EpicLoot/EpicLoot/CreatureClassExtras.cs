using System;
using Newtonsoft.Json;

namespace EpicLoot;

[Serializable]
public class CreatureClassExtras
{
	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public float? StarMultiplier;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public LootModifiers Modifiers;
}
