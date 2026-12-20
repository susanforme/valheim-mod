using System;
using System.Collections.Generic;
using System.Linq;
using EpicLoot;

// The live registry already resolves RefObject aliases. Prove a positive-weight
// level-one path from a concrete source, without invoking the world drop code.
internal sealed class LootPaths
{
    internal readonly Dictionary<string, string> Mobs = new();
    internal readonly Dictionary<string, string> Chests = new();

    internal LootPaths()
    {
        foreach (var source in LootRoller.LootTables)
        {
            var prefab = ZNetScene.instance.GetPrefab(source.Key);
            if (!prefab) continue;
            var paths = prefab.GetComponent<CharacterDrop>() ? Mobs :
                prefab.GetComponent<Container>() ? Chests : null;
            if (paths == null || LootRoller.GetCreatureOverride(source.Key)?.Modifiers?.DropRate <= 0) continue;
            foreach (var table in source.Value)
            {
                if (table.Modifiers?.DropRate <= 0) continue;
                var level = table.LeveledLoot?.FirstOrDefault(l => l.Level == 1);
                if (level?.Drops?.Any(d => d.Length >= 2 && d[0] > 0 && d[1] > 0) != true) continue;
                string path = source.Key == table.Object ? source.Key : source.Key + ">" + table.Object;
                Trace(level.Loot, path, paths, new HashSet<string>(), false);
            }
        }
    }

    private static void Trace(LootDrop[] entries, string path, Dictionary<string, string> paths,
        HashSet<string> stack, bool hasRarity)
    {
        if (entries == null || stack.Count >= 32) return;
        foreach (var entry in entries)
        {
            string name = entry?.Item;
            if (string.IsNullOrEmpty(name) || entry.Weight <= 0 || entry.RarityItems?.Count > 0 ||
                LootDenyList.IsDenied(name) || !stack.Add(name)) continue;
            bool magic = hasRarity || entry.Rarity?.Any(weight => weight > 0) == true;
            if (LootRoller.ItemSets.TryGetValue(name, out var set))
            {
                Trace(set.Loot, path + ">" + name, paths, stack, magic);
            }
            else
            {
                var parts = name.Split('.');
                if (parts.Length == 2 && LootRoller.LootTables.TryGetValue(parts[0], out var tables) &&
                    tables.Count > 0 && (parts[1] == "*" || parts[1] == "1"))
                {
                    var level = tables[0].LeveledLoot?.FirstOrDefault(l => l.Level == 1);
                    Trace(level?.Loot, path + ">" + name, paths, stack, magic);
                }
                else if (magic && !paths.ContainsKey(name))
                {
                    paths.Add(name, path + ">" + name);
                }
            }
            stack.Remove(name);
        }
    }
}
