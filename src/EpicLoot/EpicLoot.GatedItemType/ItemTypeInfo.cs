using System;
using System.Collections.Generic;
using System.ComponentModel;
using Newtonsoft.Json;

namespace EpicLoot.GatedItemType;

[Serializable]
public class ItemTypeInfo
{
	public string Type;

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public bool Enchantable;

	[DefaultValue(true)]
	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public bool Socketable = true;

	public string Fallback;

	public string ItemFallback;

	[Obsolete]
	public List<string> Items = new List<string>();

	public List<string> IgnoredItems = new List<string>();

	public Dictionary<string, List<string>> ItemsByBoss = new Dictionary<string, List<string>>();
}
