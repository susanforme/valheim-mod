using System.Runtime.CompilerServices;
using UnityEngine;

namespace ValheimCommon.Performance;

// Only share the name during one Unity frame. Do not retain destroyed prefabs,
// equipment lists or calculated bonuses across player or world changes.
internal static class EquipmentNames
{
    private sealed class Entry
    {
        internal int Frame;
        internal string Name;
    }

    private static readonly ConditionalWeakTable<GameObject, Entry> Names = new();

    internal static string Read(GameObject prefab)
    {
        if (!Names.TryGetValue(prefab, out var entry))
            entry = Names.GetValue(prefab, static _ => new Entry());
        int frame = Time.frameCount;
        if (entry.Name == null || entry.Frame != frame)
        {
            entry.Name = prefab.name;
            entry.Frame = frame;
        }
        return entry.Name;
    }
}
