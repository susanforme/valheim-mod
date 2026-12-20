using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using ServerSync;
using UnityEngine;

namespace ValheimCommon;

// Keep removed entries so that changing worlds or toggling a group can restore
// the original objects. Other mods may also have their own removal rules.
[HarmonyPatch]
public static class ContentRules
{
    private static readonly Dictionary<string, List<Func<bool>>> Items = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, List<Func<bool>>> Pieces = new(StringComparer.Ordinal);
    private static readonly Dictionary<PieceTable, List<GameObject>> HiddenPieces = new();
    // CopyOtherDB shares the list between instances. Keep its hidden entries
    // through the handoff, without retaining recipe lists from previous worlds.
    private static readonly ConditionalWeakTable<List<Recipe>, List<Recipe>> HiddenRecipes = new();
    private static ObjectDB database;

    public static void Register(ConfigSync sync, Func<bool> enabled, IEnumerable<string> items = null, IEnumerable<string> pieces = null)
    {
        bool Available() => (sync.IsSourceOfTruth || sync.InitialSyncDone) && enabled();
        Add(Items, items);
        Add(Pieces, pieces);

        void Add(Dictionary<string, List<Func<bool>>> rules, IEnumerable<string> names)
        {
            if (names == null) return;
            foreach (var name in names)
            {
                if (!rules.TryGetValue(name, out var predicates)) rules[name] = predicates = new();
                predicates.Add(Available);
            }
        }
    }

    public static bool IsItemDisabled(string name) =>
        name != null && Items.TryGetValue(name, out var rules) && rules.Any(rule => !rule());

    private static bool IsPieceDisabled(GameObject prefab) =>
        Pieces.TryGetValue(Utils.GetPrefabName(prefab), out var rules) && rules.Any(rule => !rule());

    [HarmonyPostfix, HarmonyPatch(typeof(ObjectDB), "Awake")]
    [HarmonyAfter("org.bepinex.helpers.PieceManager", "org.bepinex.helpers.ItemManager")]
    private static void ValheimCommon_OnAwake(ObjectDB __instance) => Apply(__instance);

    [HarmonyPostfix, HarmonyPatch(typeof(ObjectDB), "CopyOtherDB")]
    [HarmonyAfter("org.bepinex.helpers.PieceManager", "org.bepinex.helpers.ItemManager")]
    private static void ValheimCommon_OnCopy(ObjectDB __instance) => Apply(__instance);

    public static void Refresh() => Apply(database);

    private static void Apply(ObjectDB db)
    {
        if (!db) return;
        database = db;
        Filter(db.m_recipes, HiddenRecipes.GetOrCreateValue(db.m_recipes),
            r => r.m_item && IsItemDisabled(Utils.GetPrefabName(r.m_item.gameObject)));
        var tables = new HashSet<PieceTable>();
        foreach (var item in db.m_items)
        {
            if (!item) continue;
            var table = item.GetComponent<ItemDrop>()?.m_itemData?.m_shared?.m_buildPieces;
            if (table && tables.Add(table))
            {
                if (!HiddenPieces.TryGetValue(table, out var hidden)) HiddenPieces[table] = hidden = new();
                Filter(table.m_pieces, hidden, IsPieceDisabled);
            }
        }
        foreach (var table in HiddenPieces.Keys.Where(t => !t).ToList()) HiddenPieces.Remove(table);
    }

    private static void Filter<T>(List<T> entries, List<T> hidden, Func<T, bool> disabled) where T : UnityEngine.Object
    {
        for (int i = hidden.Count - 1; i >= 0; i--)
        {
            var entry = hidden[i];
            if (entry && disabled(entry)) continue;
            if (entry && !entries.Contains(entry)) entries.Add(entry);
            hidden.RemoveAt(i);
        }
        entries.RemoveAll(entry =>
        {
            if (!entry || !disabled(entry)) return false;
            if (!hidden.Contains(entry)) hidden.Add(entry);
            return true;
        });
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Trader), "GetAvailableItems")]
    private static void FilterTrader(List<Trader.TradeItem> __result) =>
        __result?.RemoveAll(item => item?.m_prefab && IsItemDisabled(Utils.GetPrefabName(item.m_prefab.gameObject)));

    [HarmonyPostfix, HarmonyPatch(typeof(CharacterDrop), "GenerateDropList")]
    private static void FilterDrops(List<KeyValuePair<GameObject, int>> __result) =>
        __result?.RemoveAll(drop => drop.Key && IsItemDisabled(Utils.GetPrefabName(drop.Key)));
}
