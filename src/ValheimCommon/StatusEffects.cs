using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace ValheimCommon;

[HarmonyPatch(typeof(ObjectDB), "Awake")]
public static class StatusEffects
{
    private static readonly Dictionary<string, AssetBundle> Sources = new(StringComparer.Ordinal);

    public static void Register(AssetBundle bundle, params string[] names)
    {
        foreach (var name in names) Sources[name] = bundle;
    }

    private static void Postfix(ObjectDB __instance)
    {
        if (__instance?.m_StatusEffects == null || Sources.Count == 0) return;
        var existing = new HashSet<int>(__instance.m_StatusEffects.Where(e => e).Select(e => e.name.GetStableHashCode()));
        StatusEffect[] loaded = null;
        foreach (var pair in Sources)
        {
            if (!existing.Add(pair.Key.GetStableHashCode())) continue;
            StatusEffect effect = null;
            try
            {
                if (pair.Value) effect = pair.Value.LoadAsset<StatusEffect>(pair.Key);
            }
            catch (Exception ex) { Debug.LogWarning($"[{pair.Key}] {ex.Message}"); }
            if (!effect)
            {
                loaded ??= Resources.FindObjectsOfTypeAll<StatusEffect>();
                effect = loaded.FirstOrDefault(e => e && string.Equals(e.name, pair.Key, StringComparison.OrdinalIgnoreCase));
            }
            if (effect) __instance.m_StatusEffects.Add(effect);
            else Debug.LogWarning($"[ValheimCommon] Missing status effect {pair.Key}");
        }
    }
}
