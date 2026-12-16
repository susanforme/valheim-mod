using System.Collections.Generic;
using HarmonyLib;
using Newtonsoft.Json.Linq;

namespace ImmersiveTrader.Armor;

[HarmonyPatch(typeof(Localization), nameof(Localization.SetupLanguage))]
internal static class ArmorWords
{
	// These prefabs outlive the language that was active when ObjectDB built
	// them. Keep the same item key on the host and every joining client.
	private static readonly Dictionary<string, string> Gear = new();

	internal static void Attach(ItemDrop.ItemData.SharedData shared, string id, string name, string description)
	{
		string key = "item_" + id.ToLowerInvariant();
		shared.m_name = "$" + key;
		shared.m_description = shared.m_name + "_description";
		Gear[key] = name;
		Gear[key + "_description"] = description;
		Localization loc = Localization.instance;
		if (loc == null) return;
		loc.AddWord(key, Tr.T(name));
		loc.AddWord(key + "_description", Tr.T(description));
	}

	private static void Postfix(Localization __instance, string language)
	{
		bool chinese = ValheimCommon.Language.IsChinese(language);
		foreach (var entry in Gear)
			__instance.AddWord(entry.Key, Tr.Text(entry.Value, chinese));
	}

	internal static void AddProfile(Localization loc, string language, JObject profile)
	{
		if (loc == null || profile == null) return;
		bool chinese = ValheimCommon.Language.IsChinese(language);
		foreach (JObject item in (JArray)profile["pieces"])
		{
			string key = "item_" + ((string)item["id"]).ToLowerInvariant();
			var source = item["text"]?["English"] ?? item;
			loc.AddWord(key, Tr.Text((string)source["name"], chinese));
			loc.AddWord(key + "_description", Tr.Text((string)source["description"], chinese));
		}
		if (profile["setBonus"]?["effect"] is JObject effect)
		{
			string key = "se_" + ((string)effect["id"]).ToLowerInvariant();
			loc.AddWord(key, Tr.Text((string)effect["name"], chinese));
			loc.AddWord(key + "_tooltip", Tr.Text((string)effect["tooltip"], chinese));
		}
	}
}
