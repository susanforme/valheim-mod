using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Bootstrap;
using BepInEx.Logging;
using EpicLoot.GatedItemType;
using HarmonyLib;
using Newtonsoft.Json;
using UnityEngine;

namespace EpicLoot.Magic;

// One instance per server auto-add pass. Only registered player equipment from
// enabled packs can enter the native progression and loot tables.
[HarmonyPatch]
internal sealed class PackEquipment
{
	private readonly HashSet<string> managed = new(StringComparer.Ordinal);
	private readonly Dictionary<string, ItemDrop> registered = new(StringComparer.Ordinal);

	private sealed class Catalog
	{
		public Dictionary<string, string[]> EquipmentByMod { get; set; }
		public string[] CraftingComponents { get; set; }
		public HashSet<string> ManualOnly { get; set; }
		public Dictionary<string, string> LootOnly { get; set; }
		public Dictionary<string, string> MinimumBoss { get; set; }
		public Dictionary<string, string> Categories { get; set; }
		public Dictionary<string, string[]> Materials { get; set; }
	}

	private static readonly Catalog Rules = JsonConvert.DeserializeObject<Catalog>(
		EpicLoot.ReadEmbeddedResourceFile("EpicLoot.Equipment.json"));

	internal static bool ManualOnly(string name) => Rules.ManualOnly.Contains(name);

	internal static string Category(ItemDrop item) =>
		Rules.Categories.TryGetValue(item.name, out var type) ? type : null;

	internal static void AddMaterials(string boss, HashSet<string> materials, HashSet<string> configured)
	{
		// Even servers retaining an older itemsorter.json get defaults for new
		// materials. A material explicitly assigned on the server always wins.
		if (Rules.Materials.TryGetValue(boss, out var extra))
			materials.UnionWith(extra.Where(m => !configured.Contains(m)));
	}

	internal static string ApplyMinimum(string name, string boss, List<string> progression)
	{
		if (!Rules.MinimumBoss.TryGetValue(name, out var minimum)) return boss;
		int rank = progression.IndexOf(boss);
		int floor = progression.IndexOf(minimum);
		return floor >= 0 && rank > floor ? minimum : boss;
	}

	internal PackEquipment()
	{
		// Wizardry staff blanks are ingredients that look like finished weapons.
		managed.UnionWith(Rules.CraftingComponents);
		foreach (var pack in Rules.EquipmentByMod)
		{
			bool loaded = Chainloader.PluginInfos.ContainsKey(pack.Key);
			foreach (string name in pack.Value ?? Array.Empty<string>())
			{
				if (string.IsNullOrEmpty(name)) continue;
				managed.Add(name);
				if (!loaded || LootDenyList.IsDenied(name) || ValheimCommon.ContentRules.IsItemDisabled(name)) continue;
				var prefab = ObjectDB.instance.GetItemPrefab(name);
				if (!prefab || !prefab.TryGetComponent<ItemDrop>(out var item)) continue;
				var data = item.m_itemData;
				if (data?.m_shared?.m_icons?.Length > 0 && data.IsEquipable() &&
					EpicLoot.CanBeMagicItem(data) && !LootRoller.Config.RestrictedItems.Contains(name))
					registered[name] = item;
			}
		}
	}

	internal bool Manages(string prefab) => managed.Contains(prefab);

	internal void Collect(List<ItemDrop> equipment, HashSet<string> selfKilling,
		Dictionary<string, Recipe> recipes, Dictionary<string, string> exceptions)
	{
		// Replace generic matches with the pack's enabled, craftable equipment.
		equipment.RemoveAll(item => Manages(item.name));
		foreach (var pair in registered)
		{
			if (selfKilling.Contains(pair.Key)) continue;
			if (!exceptions.ContainsKey(pair.Key) && Rules.LootOnly.TryGetValue(pair.Key, out var boss))
				exceptions.Add(pair.Key, boss);
			if (!exceptions.ContainsKey(pair.Key) && (!recipes.TryGetValue(pair.Key, out var recipe) ||
				recipe.m_resources == null || recipe.m_resources.Any(r => r?.m_resItem == null))) continue;
			equipment.Add(pair.Value);
		}
	}

	internal bool KeepInSet(string name, List<string> categories, string boss,
		Dictionary<string, ItemTypeInfo> found, HashSet<string> seen)
	{
		if (categories == null || !Manages(name)) return true;
		if (seen.Contains(name)) return false;
		foreach (var category in categories)
			if (found.TryGetValue(category, out var info) && info.ItemsByBoss.TryGetValue(boss, out var items)
				&& items.Contains(name)) return true;
		return false;
	}

	// Rebuild after the source plugins have finished applying a group of
	// server settings. Connected clients receive the resulting tables via Jötunn.
	[HarmonyPostfix, HarmonyPatch(typeof(ValheimCommon.ContentRules), nameof(ValheimCommon.ContentRules.Refresh))]
	private static void EpicLoot_RefreshEquipment()
	{
		if (CreatureSorterRunner.OwnsLootConfig() && ZoneSystem.instance && ZoneSystem.instance.LocationsGenerated)
			EpicLoot.ScheduleEquipmentRefresh();
	}

	internal static void UpdateHugoRecipes(ManualLogSource logger)
	{
		// Hugo rebuilds requirements from these records when entering each world.
		// Change the source once, preserving the original costs and upgrade scaling.
		if (!Chainloader.PluginInfos.TryGetValue("htd.armory", out var plugin) ||
			plugin.Metadata.Version != new System.Version(8, 3, 7) || !plugin.Instance) return;
		var type = plugin.Instance.GetType();
		var recipes = type.GetField("myRecipeHelperList")?.GetValue(null) as System.Collections.IEnumerable;
		var helper = type.Assembly.GetType("ValheimHTDArmory.RecipeHelper");
		var getCosts = helper?.GetMethod("GetResourceElements");
		var resource = type.Assembly.GetType("ValheimHTDArmory.ResourceElement");
		var name = resource?.GetField("prefabItemName");
		var hash = resource?.GetField("prefabItemNameHash");
		if (recipes == null || getCosts == null || name == null || hash == null)
		{
			logger.LogError("Unsupported Hugos Armory recipe format. Expected 8.3.7.");
			return;
		}
		int count = 0;
		foreach (var recipe in recipes)
		foreach (var cost in (System.Collections.IEnumerable)getCosts.Invoke(recipe, null))
		{
			if (name.GetValue(cost) as string != "Flametal") continue;
			name.SetValue(cost, "FlametalNew");
			hash.SetValue(cost, "FlametalNew".GetStableHashCode());
			++count;
		}
		logger.LogInfo($"Updated {count} Hugos Armory flametal recipes.");
	}
}
