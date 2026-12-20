using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace EpicLoot;

[Serializable]
public class LootTable
{
	public string Object;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public string RefObject;

	[Obsolete("Flat loot tables are deprecated; use LeveledLoot. LootTableMigration converts these on load.")]
	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public float[][] Drops;

	[Obsolete("Flat loot tables are deprecated; use LeveledLoot. LootTableMigration converts these on load.")]
	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public LootDrop[] Loot;

	public List<LeveledLootDef> LeveledLoot = new List<LeveledLootDef>();

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public LootScaling StarScaling;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public LootModifiers Modifiers;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public float? StarMultiplier;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public bool? Auto;

	[JsonExtensionData]
	public IDictionary<string, JToken> ExtraData;

	public bool ShouldSerializeLeveledLoot()
	{
		if (LeveledLoot != null)
		{
			return LeveledLoot.Count > 0;
		}
		return false;
	}

	public static LootTable Simple(string objectName, float[][] drops, LootDrop[] loot)
	{
		return new LootTable
		{
			Object = objectName,
			LeveledLoot = new List<LeveledLootDef>
			{
				new LeveledLootDef
				{
					Level = 1,
					Drops = drops,
					Loot = loot
				}
			}
		};
	}
}
