using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using EpicLoot.LegendarySystem;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace EpicLoot.Compatibility;

internal static class ItemFavoritesWishlist
{
	internal const string ProviderId = "epicloot";

	private static readonly Regex Placeholder = new Regex("\\{[^}]*\\}");

	internal static string GetSchema(string prefabName)
	{
		ItemDrop.ItemData item = Template(prefabName);
		if (item == null || !EpicLoot.CanBeMagicItem(item))
		{
			return "";
		}
		JArray options = new JArray(Rarities.All.Select((ItemRarity r) =>
		{
			object[] array = new object[2];
			int num = (int)r;
			array[0] = num.ToString(CultureInfo.InvariantCulture);
			array[1] = EpicLoot.GetRarityDisplayName(r);
			return new JArray(array);
		}));
		JArray jArray = new JArray(from u in UniqueLegendaryHelper.AllUniques.Values
			where u.Requirements == null || u.Requirements.AllowByItemType(item)
			orderby Localize(u.Name)
			select new JArray(u.ID, Localize(u.Name)));
		JArray jArray2 = new JArray(from s in UniqueLegendaryHelper.AllSets.Values
			orderby Localize(s.Name)
			select new JArray(s.ID, Localize(s.Name)));
		JArray options2 = new JArray(from d in MagicItemEffectDefinitions.AllDefinitions.Values
			where d.Requirements == null || d.Requirements.AllowByItemType(item)
			select new
			{
				Type = d.Type,
				Label = EffectLabel(d)
			} into e
			orderby e.Label
			select new JArray(e.Type, e.Label));
		JArray jArray3 = new JArray { Field("rarity", "$mod_epicloot_wishlist_rarity", "Minimum rarity", "enum", options) };
		if (jArray.Count > 0)
		{
			jArray3.Add(Field("legendary", "$mod_epicloot_wishlist_unique", "Unique item", "pick", jArray));
		}
		if (jArray2.Count > 0)
		{
			jArray3.Add(Field("set", "$mod_epicloot_wishlist_set", "Set", "pick", jArray2));
		}
		jArray3.Add(Field("effects", "$mod_epicloot_wishlist_effects", "Must have effects", "multi", options2));
		return new JObject
		{
			["title"] = "Epic Loot",
			["fields"] = jArray3
		}.ToString(Formatting.None);
	}

	internal static bool Matches(ItemDrop.ItemData item, string criteriaJson)
	{
		try
		{
			return MatchesUnchecked(item, criteriaJson);
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static bool MatchesUnchecked(ItemDrop.ItemData item, string criteriaJson)
	{
		JObject jObject = Parse(criteriaJson);
		if (jObject == null || item == null)
		{
			return false;
		}
		MagicItem magicItem = item.GetMagicItem();
		string text = Text(jObject["rarity"]);
		if (!string.IsNullOrEmpty(text) && (magicItem == null || !int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) || (int)magicItem.Rarity < result))
		{
			return false;
		}
		string text2 = Text(jObject["legendary"]);
		if (!string.IsNullOrEmpty(text2) && (magicItem == null || magicItem.LegendaryID != text2))
		{
			return false;
		}
		string text3 = Text(jObject["set"]);
		if (!string.IsNullOrEmpty(text3) && (magicItem == null || magicItem.SetID != text3))
		{
			return false;
		}
		foreach (string item2 in Strings(jObject["effects"]))
		{
			if (magicItem == null || !item.HasMagicEffect(item2))
			{
				return false;
			}
		}
		return true;
	}

	internal static string Describe(string criteriaJson)
	{
		try
		{
			return DescribeUnchecked(criteriaJson);
		}
		catch (Exception)
		{
			return "";
		}
	}

	private static string DescribeUnchecked(string criteriaJson)
	{
		JObject jObject = Parse(criteriaJson);
		if (jObject == null)
		{
			return "";
		}
		List<string> list = new List<string>();
		if (int.TryParse(Text(jObject["rarity"]), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) && Enum.IsDefined(typeof(ItemRarity), result))
		{
			ItemRarity itemRarity = (ItemRarity)result;
			list.Add((itemRarity == Rarities.Highest) ? EpicLoot.GetRarityDisplayName(itemRarity) : (EpicLoot.GetRarityDisplayName(itemRarity) + "+"));
		}
		string text = Text(jObject["legendary"]);
		if (!string.IsNullOrEmpty(text))
		{
			list.Add(UniqueLegendaryHelper.AllUniques.TryGetValue(text, out var value) ? Localize(value.Name) : text);
		}
		string text2 = Text(jObject["set"]);
		if (!string.IsNullOrEmpty(text2))
		{
			list.Add(UniqueLegendaryHelper.AllSets.TryGetValue(text2, out var value2) ? Localize(value2.Name) : text2);
		}
		List<string> list2 = Strings(jObject["effects"]).ToList();
		if (list2.Count > 0)
		{
			list.Add(string.Join(", ", list2.Select((string e) => (!MagicItemEffectDefinitions.AllDefinitions.TryGetValue(e, out var value3)) ? e : EffectLabel(value3))));
		}
		return string.Join("; ", list);
	}

	internal static string Suggest(ItemDrop.ItemData item)
	{
		if (item == null || !item.IsMagic(out var magicItem) || magicItem.IsUnidentified)
		{
			return "";
		}
		JObject jObject = new JObject { ["v"] = 1 };
		int rarity = (int)magicItem.Rarity;
		jObject["rarity"] = rarity.ToString(CultureInfo.InvariantCulture);
		JObject jObject2 = jObject;
		if (!string.IsNullOrEmpty(magicItem.LegendaryID))
		{
			jObject2["legendary"] = magicItem.LegendaryID;
		}
		else if (!string.IsNullOrEmpty(magicItem.SetID))
		{
			jObject2["set"] = magicItem.SetID;
		}
		return jObject2.ToString(Formatting.None);
	}

	internal static string DisplayName(ItemDrop.ItemData item)
	{
		if (item == null || !item.IsMagic())
		{
			return null;
		}
		return item.GetDecoratedName();
	}

	private static ItemDrop.ItemData Template(string prefabName)
	{
		GameObject gameObject = ((ObjectDB.instance != null && !string.IsNullOrEmpty(prefabName)) ? ObjectDB.instance.GetItemPrefab(prefabName) : null);
		ItemDrop itemDrop = ((gameObject != null) ? gameObject.GetComponent<ItemDrop>() : null);
		if (itemDrop == null)
		{
			return null;
		}
		ItemDrop.ItemData itemData = itemDrop.m_itemData.Clone();
		itemData.m_dropPrefab = gameObject;
		return itemData;
	}

	private static JObject Field(string key, string token, string english, string type, JArray options)
	{
		string text = Localize(token);
		JObject jObject = new JObject();
		jObject["key"] = key;
		jObject["label"] = ((string.IsNullOrEmpty(text) || text.Contains(token.TrimStart(new char[1] { '$' }))) ? english : text);
		jObject["type"] = type;
		jObject["options"] = options;
		return jObject;
	}

	private static string EffectLabel(MagicItemEffectDefinition definition)
	{
		string input = Localize(definition.DisplayText);
		input = Placeholder.Replace(input, "X").Trim();
		if (!string.IsNullOrEmpty(input))
		{
			return input;
		}
		return definition.Type;
	}

	private static string Localize(string text)
	{
		if (string.IsNullOrEmpty(text) || Localization.instance == null)
		{
			return text ?? "";
		}
		return Localization.instance.Localize(text);
	}

	private static JObject Parse(string json)
	{
		if (string.IsNullOrEmpty(json))
		{
			return null;
		}
		try
		{
			return JObject.Parse(json);
		}
		catch (JsonException)
		{
			return null;
		}
	}

	private static IEnumerable<string> Strings(JToken token)
	{
		if (token == null)
		{
			yield break;
		}
		if (token.Type == JTokenType.Array)
		{
			foreach (JToken item in (IEnumerable<JToken>)token)
			{
				string text = Text(item);
				if (!string.IsNullOrEmpty(text))
				{
					yield return text;
				}
			}
		}
		else
		{
			string text2 = Text(token);
			if (!string.IsNullOrEmpty(text2))
			{
				yield return text2;
			}
		}
	}

	private static string Text(JToken token)
	{
		if (token == null)
		{
			return null;
		}
		JTokenType type = token.Type;
		if ((uint)(type - 6) <= 3u)
		{
			return Convert.ToString(((JValue)token).Value, CultureInfo.InvariantCulture);
		}
		return null;
	}
}
