using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EpicLoot.Config;
using EpicLoot.Magic.MagicItemEffects.Helpers;
using Newtonsoft.Json.Linq;

namespace EpicLoot.QuickConfig;

internal static class EffectConfigTables
{
	private sealed class FileTypes
	{
		internal string Path;

		internal DateTime Written;

		internal long Length;

		internal HashSet<string> Types = new HashSet<string>(StringComparer.Ordinal);
	}

	private static FileTypes overhaulCache;

	private static FileTypes shardCache;

	internal static EffectConfigsValue Read()
	{
		Dictionary<string, MagicItemEffectDefinition> allDefinitions = MagicItemEffectDefinitions.AllDefinitions;
		if (allDefinitions == null || allDefinitions.Count == 0)
		{
			return null;
		}
		HashSet<string> hashSet = OverhaulTypes();
		HashSet<string> hashSet2 = ShardTypesWithConfig();
		EffectConfigsValue effectConfigsValue = new EffectConfigsValue();
		foreach (MagicItemEffectDefinition value in allDefinitions.Values)
		{
			if (value?.Config == null || value.Config.Count == 0 || string.IsNullOrEmpty(value.Type) || effectConfigsValue.Effects.ContainsKey(value.Type))
			{
				continue;
			}
			EffectConfigSet effectConfigSet = new EffectConfigSet
			{
				Type = value.Type,
				DisplayName = DisplayName(value),
				Source = (hashSet2.Contains(value.Type) ? EffectSource.Shard : ((!hashSet.Contains(value.Type)) ? EffectSource.ReadOnly : EffectSource.Overhaul)),
				OpenKeys = (value.Type == MagicEffectType.Riches)
			};
			foreach (KeyValuePair<string, float> item in value.Config)
			{
				effectConfigSet.Entries.Add(new EffectConfigEntry
				{
					Key = item.Key,
					Value = item.Value
				});
			}
			effectConfigsValue.Order.Add(value.Type);
			effectConfigsValue.Effects[value.Type] = effectConfigSet;
		}
		return effectConfigsValue;
	}

	internal static EffectConfigsValue Shipped(EffectConfigsValue current, ShippedDefaults shipped)
	{
		EffectConfigsValue effectConfigsValue = current.Clone();
		JObject jObject = shipped.Root("magiceffects.json");
		JObject jObject2 = shipped.Root("shardstones.json");
		foreach (EffectConfigSet set in effectConfigsValue.Effects.Values)
		{
			Dictionary<string, float> dictionary = null;
			if (set.Source == EffectSource.Overhaul && jObject != null)
			{
				dictionary = (JsonConfigEdits.FindEffect(jObject, set.Type)?["Config"] as JObject)?.ToObject<Dictionary<string, float>>();
			}
			else if (set.Source == EffectSource.Shard && jObject2 != null)
			{
				JObject jObject3 = ShardSlotEntries(jObject2).FirstOrDefault((JObject slot) => (string?)slot["EffectType"] == set.Type && slot["Config"] is JObject);
				if (jObject3 != null)
				{
					dictionary = ShardEffectDefinitions.ConfigWith(set.Type, jObject3["Config"].ToObject<Dictionary<string, float>>());
				}
			}
			if (dictionary != null && dictionary.Count != 0)
			{
				set.Entries = dictionary.Select((KeyValuePair<string, float> pair) => new EffectConfigEntry
				{
					Key = pair.Key,
					Value = pair.Value
				}).ToList();
			}
		}
		return effectConfigsValue;
	}

	internal static string KeyLabel(string type, string key)
	{
		try
		{
			if (type != null && MagicItemEffectDefinitions.AllDefinitions.TryGetValue(type, out var value))
			{
				return value.GetConfigLabel(key ?? "");
			}
		}
		catch (Exception)
		{
		}
		return key ?? "";
	}

	private static string DisplayName(MagicItemEffectDefinition definition)
	{
		string text = (string.IsNullOrEmpty(definition.DisplayText) ? "" : QuickConfigureTool.L(definition.DisplayText));
		if (string.IsNullOrWhiteSpace(text) || text.StartsWith("[") || text == definition.Type)
		{
			return definition.Type;
		}
		return text + " (" + definition.Type + ")";
	}

	private static HashSet<string> OverhaulTypes()
	{
		return CachedTypes(ref overhaulCache, "magiceffects.json", (JObject root) =>
		{
			HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
			if (root["MagicItemEffects"] is JArray jArray)
			{
				foreach (JToken item in jArray)
				{
					if (item is JObject jObject && jObject["Type"] is JValue { Type: JTokenType.String } jValue)
					{
						hashSet.Add((string?)(JToken?)jValue);
					}
				}
			}
			return hashSet;
		});
	}

	private static HashSet<string> ShardTypesWithConfig()
	{
		return CachedTypes(ref shardCache, "shardstones.json", (JObject root) =>
		{
			HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
			foreach (JObject item in ShardSlotEntries(root))
			{
				if (item["Config"] is JObject && item["EffectType"] is JValue { Type: JTokenType.String } jValue)
				{
					hashSet.Add((string?)(JToken?)jValue);
				}
			}
			return hashSet;
		});
	}

	internal static IEnumerable<JObject> ShardSlotEntries(JObject root)
	{
		if (!(root["Shards"] is JObject jObject))
		{
			yield break;
		}
		foreach (JProperty item in jObject.Properties())
		{
			JToken value = item.Value;
			if (!(value is JObject definition))
			{
				continue;
			}
			if (definition["TypeEffects"] is JObject jObject2)
			{
				foreach (JProperty item2 in jObject2.Properties())
				{
					if (item2.Value is JObject jObject3)
					{
						yield return jObject3;
					}
				}
			}
			if (definition["UniformEffect"] is JObject jObject4)
			{
				yield return jObject4;
			}
		}
	}

	private static HashSet<string> CachedTypes(ref FileTypes cache, string fileName, Func<JObject, HashSet<string>> collect)
	{
		try
		{
			string text = Path.Combine(ELConfig.GetOverhaulDirectoryPath(), fileName);
			FileInfo fileInfo = new FileInfo(text);
			if (!fileInfo.Exists)
			{
				return new HashSet<string>(StringComparer.Ordinal);
			}
			if (cache != null && cache.Path == text && cache.Written == fileInfo.LastWriteTimeUtc && cache.Length == fileInfo.Length)
			{
				return cache.Types;
			}
			HashSet<string> hashSet = collect(JObject.Parse(File.ReadAllText(text)));
			cache = new FileTypes
			{
				Path = text,
				Written = fileInfo.LastWriteTimeUtc,
				Length = fileInfo.Length,
				Types = hashSet
			};
			return hashSet;
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarning("Quick Configure could not read " + fileName + " to classify effect configs: " + ex.Message);
			return new HashSet<string>(StringComparer.Ordinal);
		}
	}
}
