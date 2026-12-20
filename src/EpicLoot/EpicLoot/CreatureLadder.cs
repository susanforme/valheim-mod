using System;
using Newtonsoft.Json;

namespace EpicLoot;

[Serializable]
public class CreatureLadder
{
	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public float? ReferenceHealth;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public string Weak;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public string Normal;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public string Strong;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public string Elite;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public string Boss;

	public string Get(CreatureClass creatureClass)
	{
		return creatureClass switch
		{
			CreatureClass.Weak => Weak,
			CreatureClass.Normal => Normal,
			CreatureClass.Strong => Strong,
			CreatureClass.Elite => Elite,
			CreatureClass.Boss => Boss,
			_ => null,
		};
	}

	public string TemplateFor(CreatureClass creatureClass)
	{
		string text = Get(creatureClass);
		if (!string.IsNullOrEmpty(text))
		{
			return text;
		}
		return Normal;
	}
}
