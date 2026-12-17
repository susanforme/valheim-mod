using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ValheimWorks;

// A dedicated server need not have instantiated a ward near a remote player.
internal static class WardRules
{
    private static readonly Action<ZDOMan, Vector2s, List<ZDO>, HashSet<ZoneSystem.SectorIndex>> Find =
        AccessTools.MethodDelegate<Action<ZDOMan, Vector2s, List<ZDO>, HashSet<ZoneSystem.SectorIndex>>>(
            AccessTools.Method(typeof(ZDOMan), "FindObjects", new[] { typeof(Vector2s), typeof(List<ZDO>), typeof(HashSet<ZoneSystem.SectorIndex>) }));
    private static readonly Dictionary<int, PrivateArea> wards = new();
    private static readonly List<ZDO> nearby = new();
    private static readonly HashSet<ZoneSystem.SectorIndex> seen = new();
    private static ZNetScene scene;
    private static readonly AccessTools.FieldRef<ZNetScene, Dictionary<int, GameObject>> Named =
        AccessTools.FieldRefAccess<ZNetScene, Dictionary<int, GameObject>>("m_namedPrefabs");
    private static int count;
    private static float radius;

    internal static void Reset()
    {
        scene = null;
        wards.Clear();
        nearby.Clear();
        seen.Clear();
    }

    internal static bool Allows(Vector3 point, long player)
    {
        var prefabs = Named(ZNetScene.instance);
        if (scene != ZNetScene.instance || count != prefabs.Count)
        {
            Reset();
            radius = 0;
            foreach (var entry in prefabs)
            {
                if (!entry.Value || !entry.Value.TryGetComponent(out PrivateArea area)) continue;
                wards[entry.Key] = area;
                radius = Mathf.Max(radius, area.m_radius);
            }
            count = prefabs.Count;
            scene = ZNetScene.instance;
        }
        if (wards.Count == 0) return true;
        var delta = new Vector3(radius, 0, radius);
        var min = ZoneSystem.GetZone(point - delta);
        var max = ZoneSystem.GetZone(point + delta);
        try
        {
            for (int x = min.x; x <= max.x; ++x)
                for (int y = min.y; y <= max.y; ++y)
                    Find(ZDOMan.instance, new Vector2s(x, y), nearby, seen);
            foreach (var z in nearby)
            {
                if (!wards.TryGetValue(z.GetPrefab(), out var area) ||
                    !z.GetBool(ZDOVars.s_enabled, area.m_enabledByDefault) || z.GetLong(ZDOVars.s_creator) == player) continue;
                var d = z.GetPosition() - point;
                if (d.x * d.x + d.z * d.z > area.m_radius * area.m_radius) continue;
                int n = Math.Min(1024, z.GetInt(ZDOVars.s_permitted));
                bool permitted = false;
                for (int i = 0; i < n; ++i)
                    if (z.GetLong("pu_id" + i) == player) { permitted = true; break; }
                if (!permitted) return false;
            }
            return true;
        }
        finally { nearby.Clear(); seen.Clear(); }
    }
}
