using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Bootstrap;
using EpicLoot;
using EpicLoot.GatedItemType;
using EpicLoot.Magic;
using UnityEngine;
using ItemType = ItemDrop.ItemData.ItemType;

// Installed only in the disposable server. No world objects or inventories are created.
[BepInPlugin("local.tests.epiclootprobe", "EpicLootProbe", "1.0.0")]
[BepInDependency("randyknapp.mods.epicloot", "0.16.1")]
public sealed class Probe : BaseUnityPlugin
{
    private static readonly HashSet<string> HugoFlametal = new(StringComparer.Ordinal)
    {
        "FlametalMaceHTD", "FlametalGreatMaceHTD", "FlametalAxeHTD",
        "FlametalGreatAxeHTD", "FlametalGreatSwordHTD"
    };

    private void Update()
    {
        // Epic Loot finishes its headless auto-add pass in ZoneSystem.SetupLocations.
        if (!ZNet.instance || !ZNet.instance.IsDedicated() || !ZNet.instance.IsServer() ||
            !ZoneSystem.instance || !ZoneSystem.instance.LocationsGenerated ||
            !ObjectDB.instance || !ZNetScene.instance || LootRoller.Config == null) return;

        enabled = false;
        var state = UnityEngine.Random.state;
        try
        {
            var names = File.ReadLines(Path.Combine(Paths.ConfigPath, "EpicLootProbe.txt"))
                .Select(s => s.Trim()).Where(s => s.Length > 0 && !s.StartsWith("#"))
                .Distinct(StringComparer.Ordinal).ToArray();
            if (names.Length == 0) throw new InvalidDataException("Empty prefab list");
            CheckEliteRunestones();
            var paths = new LootPaths();
            CheckTools(paths);
            var recipes = ObjectDB.instance.m_recipes.Where(r => r && r.m_enabled && r.m_item)
                .ToLookup(r => r.m_item);
            var expected = new HashSet<string>(names, StringComparer.Ordinal);
            int passed = 0, noRecipe = 0;
            foreach (string name in expected)
            {
                if (Check(name, paths, recipes, "EL_PROBE_ITEM", out bool exempt)) passed++;
                if (exempt) noRecipe++;
            }
            // Keep findings from other mods and vanilla separate from the explicit contract.
            try { ScanOthers(expected, paths, recipes); }
            catch (Exception ex) { Logger.LogInfo($"EL_PROBE_SCAN_ABORT {ex.GetType().Name} {ex.Message}"); }
            string summary = $"EL_PROBE_DONE total={expected.Count} passed={passed} failed={expected.Count - passed} noRecipe={noRecipe}";
            if (Chainloader.PluginInfos.TryGetValue("Dreanegade.Hunter_Legacy", out var hunter))
                StartCoroutine(CheckToggles(hunter.Instance, expected, summary));
            else Logger.LogInfo(summary);
        }
        catch (Exception ex)
        {
            Logger.LogInfo($"EL_PROBE_ABORT {ex.GetType().Name} {ex.Message}");
            Logger.LogInfo("EL_PROBE_DONE total=0 passed=0 failed=1 noRecipe=0");
        }
        finally
        {
            UnityEngine.Random.state = state;
        }
    }

    private void CheckEliteRunestones()
    {
        foreach (var tier in Enumerable.Range(3, 7))
        {
            var key = $"Tier{tier}EliteMob";
            var rune = LootRoller.LootTables[key].SelectMany(table => table.LeveledLoot)
                .Single(level => level.Loot?.Any(drop => drop.Item.StartsWith("Runestone", StringComparison.Ordinal)) == true);
            if (!rune.Drops.Any(row => row[0] > 0 && row[1] > 0))
                throw new InvalidDataException($"No runestone drop chance for {key}");
            var items = string.Join(",", rune.Loot.Select(drop => drop.Item));
            Logger.LogInfo($"EL_PROBE_RUNESTONE {key} items={items} weights={string.Join(",", rune.Drops.Select(row => row[1]))}");
        }
    }

    private void CheckTools(LootPaths paths)
    {
        var names = new List<string> { "Hammer", "Hoe", "Cultivator", "FishingRod", "Torch",
            "PickaxeAntler", "PickaxeBronze", "PickaxeIron", "PickaxeBlackMetal" };
        if (Chainloader.PluginInfos.ContainsKey("Therzie.Warfare"))
            names.AddRange(new[] { "PickaxeSilver_TW", "PickaxeFader_TW" });
        foreach (var name in names)
        {
            var prefab = ObjectDB.instance.GetItemPrefab(name);
            var data = prefab.GetComponent<ItemDrop>().m_itemData.Clone();
            data.m_dropPrefab = prefab;
            bool manual = EpicLoot.EpicLoot.CanBeMagicItem(data) &&
                API.TryMakeMagicItem(data, (int)ItemRarity.Magic, 0f, null) && data.GetMagicItem()?.Effects?.Count > 0;
            bool random = paths.Mobs.ContainsKey(name) || paths.Chests.ContainsKey(name) ||
                LootRoller.ItemSets.Values.Any(set => set.Loot.Any(d => d.Item == name)) ||
                LootRoller.ResolveLootDrop(new LootDrop { Item = name }) != null ||
                EpicLoot.Adventure.AdventureDataManager.Config.Gamble.GambleCosts.Any(entry => entry.Item == name) ||
                GatedItemTypeHelper.GetGatedItemNameFromItemOrType(name, GatedItemTypeMode.Unlimited) != null;
            Logger.LogInfo($"EL_PROBE_TOOL {name} manual={manual} random={random}");
        }
    }

    // Exercise a live server-side change. Never loaded outside the temporary world.
    private System.Collections.IEnumerator CheckToggles(BaseUnityPlugin hunter, HashSet<string> expected, string summary)
    {
        var slings = hunter.Config["Content - Weapons", "Enable Slingshots"];
        var bows = hunter.Config["Content - Weapons", "Enable Wrist Crossbows"];
        var names = expected.Where(n => n.StartsWith("Slingshot") || n.StartsWith("OffhandCrossbow")).ToList();
        foreach (bool on in new[] { false, true })
        {
            slings.SetSerializedValue(on ? "On" : "Off");
            bows.SetSerializedValue(on ? "On" : "Off");
            yield return new WaitForSecondsRealtime(2);
            var paths = new LootPaths();
            var recipes = new HashSet<string>(ObjectDB.instance.m_recipes
                .Where(r => r && r.m_enabled && r.m_item).Select(r => r.m_item.name));
            bool ok = names.Count == 9 && names.All(n => recipes.Contains(n) == on &&
                paths.Mobs.ContainsKey(n) == on && paths.Chests.ContainsKey(n) == on);
            Logger.LogInfo($"EL_PROBE_HUNTER enabled={on} count={names.Count} passed={ok}");
        }
        Logger.LogInfo(summary);
    }

    private void ScanOthers(HashSet<string> expected, LootPaths paths, ILookup<ItemDrop, Recipe> recipes)
    {
        var ignored = new HashSet<string>(GatedItemTypeHelper.GatedConfig.ItemInfo
            .Where(t => t?.IgnoredItems != null).SelectMany(t => t.IgnoredItems));
        var candidates = new Dictionary<string, List<string>>
        {
            ["weapons"] = new(), ["shields"] = new(), ["armor"] = new()
        };
        var seen = new HashSet<string>(expected, StringComparer.Ordinal);
        foreach (var prefab in ObjectDB.instance.m_items)
        {
            if (!prefab || !prefab.TryGetComponent<ItemDrop>(out var drop) || !recipes.Contains(drop) ||
                !seen.Add(prefab.name) || ignored.Contains(prefab.name) || LootDenyList.IsDenied(prefab.name)) continue;
            var data = drop.m_itemData;
            var shared = data?.m_shared;
            if (shared?.m_icons?.FirstOrDefault() == null || !data.IsEquipable() ||
                shared.m_maxStackSize != 1 || !string.IsNullOrEmpty(shared.m_dlc) ||
                shared.m_skillType == Skills.SkillType.Pickaxes || shared.m_animationState == ItemDrop.ItemData.AnimationState.FishingRod ||
                shared.m_attack?.m_attackKillsSelf == true || shared.m_secondaryAttack?.m_attackKillsSelf == true ||
                LootRoller.Config.RestrictedItems.Contains(prefab.name) ||
                LootRoller.Config.RestrictedItems.Contains(shared.m_name)) continue;
            string group = shared.m_itemType switch
            {
                ItemType.Helmet or ItemType.Chest or ItemType.Legs or ItemType.Shoulder => "armor",
                ItemType.Shield => "shields",
                ItemType.OneHandedWeapon or ItemType.TwoHandedWeapon or ItemType.TwoHandedWeaponLeft
                    or ItemType.Attach_Atgeir or ItemType.Bow => "weapons",
                _ => null
            };
            if (group != null) candidates[group].Add(prefab.name);
        }
        foreach (var group in candidates)
        {
            var misses = new List<string>();
            foreach (string name in group.Value.OrderBy(n => n, StringComparer.Ordinal))
                if (!Check(name, paths, recipes, "EL_PROBE_EXTRA", out _)) misses.Add(name);
            Logger.LogInfo($"EL_PROBE_SCAN group={group.Key} total={group.Value.Count} " +
                $"passed={group.Value.Count - misses.Count} failed={misses.Count} missing={string.Join(",", misses)}");
        }
    }

    private bool Check(string name, LootPaths paths, ILookup<ItemDrop, Recipe> recipes, string prefix, out bool exempt)
    {
        exempt = false;
        try
        {
            return Inspect(name, paths, recipes, prefix, out exempt);
        }
        catch (Exception ex)
        {
            Logger.LogInfo($"{prefix} {name} FAIL {ex.GetType().Name} {ex.Message}");
            return false;
        }
    }

    private bool Inspect(string name, LootPaths paths, ILookup<ItemDrop, Recipe> recipes, string prefix, out bool exempt)
    {
        exempt = false;
        var prefab = ObjectDB.instance.GetItemPrefab(name);
        if (!prefab || !prefab.TryGetComponent<ItemDrop>(out var drop) || drop.m_itemData?.m_shared == null)
        {
            Logger.LogInfo($"{prefix} {name} FAIL objectdb=missing");
            return false;
        }
        bool network = ZNetScene.instance.GetPrefab(name) == prefab;
        var valid = recipes[drop].Where(r => r.m_resources != null &&
            r.m_resources.All(material => material?.m_resItem != null)).ToArray();
        bool recipe = valid.Length > 0;
        exempt = !recipes.Contains(drop) && (name is "BoneGreatMaceHTD" or "BoneGreatSwordHTD" ||
            AutoAddEnchantableItems.Config.UncraftableItemsAlwaysAllowed.Values.Any(items => items?.Contains(name) == true));
        string recipeStatus = recipe ? "enabled" : exempt ? "NO_RECIPE_EXPECTED" : "missing";

        var item = drop.m_itemData.Clone();
        item.m_dropPrefab = prefab;
        bool equip = item.IsEquipable();
        bool icon = item.m_shared.m_icons?.FirstOrDefault() != null;
        bool eligible = icon && EpicLoot.EpicLoot.CanBeMagicItem(item);
        bool enchanted = eligible && API.TryMakeMagicItem(item, (int)ItemRarity.Magic, 0f, null);
        var magic = enchanted ? item.GetMagicItem() : null;
        // The wilderness outline must use the same configurable palette as LootBeamManager.
        int rarity = -1;
        bool palette = magic != null && API.TryGetRarity(item, ref rarity) && rarity == (int)magic.Rarity &&
            ColorUtility.TryParseHtmlString(API.GetRarityColorByIndex(rarity), out var rim) &&
            rim == EpicLoot.EpicLoot.GetRarityColorARGB(magic.Rarity);
        var effects = magic?.Effects?.Where(e => !string.IsNullOrEmpty(e?.EffectType))
            .Select(e => e.EffectType).ToArray() ?? Array.Empty<string>();
        GatedItemTypeHelper.AllItemsWithDetails.TryGetValue(name, out var info);
        string gate = info?.RequiredBosses == null ? "" : string.Join(",", info.RequiredBosses);
        paths.Mobs.TryGetValue(name, out string mob);
        paths.Chests.TryGetValue(name, out string chest);
        bool ok = network && palette && (recipe || exempt) && equip && eligible && magic?.Rarity == ItemRarity.Magic &&
            effects.Length > 0 && !string.IsNullOrEmpty(info?.Type) && gate.Length > 0 && mob != null && chest != null;
        if (HugoFlametal.Contains(name))
        {
            bool material = recipe && valid.All(r => r.m_resources.Any(m => m.m_resItem.name == "FlametalNew") &&
                !r.m_resources.Any(m => m.m_resItem.name == "Flametal"));
            ok &= material && gate == "defeated_fader";
            Logger.LogInfo($"EL_PROBE_FLAMETAL {name} FlametalNew={material} gate={gate}");
        }
        Logger.LogInfo($"{prefix} {name} {(ok ? "PASS" : "FAIL")} objectdb=present network={network} " +
            $"recipe={recipeStatus} equip={equip} type={item.m_shared.m_itemType} icon={icon} eligible={eligible} " +
            $"rarity={magic?.Rarity} palette={palette} effects={string.Join(",", effects)} iteminfo={info?.Type} gate={gate} " +
            $"mob={mob ?? "missing"} chest={chest ?? "missing"}");
        return ok;
    }
}
