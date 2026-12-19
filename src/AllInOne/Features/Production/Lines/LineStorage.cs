using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using UnityEngine;

namespace AllInOne;

// ZDO.Load assigns new sequential IDs to saved objects. On disk the old IDs
// are file-local keys only. Resolve each by its player-built piece's address.
// A missing or ambiguous match must never bind to a different nearby piece.
internal static class LineStorage
{
    private readonly record struct Address(int Prefab, long Creator, Vector3 Position)
    {
        internal Address(ZDO z) : this(z.GetPrefab(), z.GetLong(ZDOVars.s_creator), z.GetPosition()) { }
    }

    private static string PathFor(long world) =>
        Path.Combine(Paths.ConfigPath, AllInOnePlugin.PluginName, "Production", world + ".bin");

    internal static void Save(long world, IReadOnlyList<LinePlan> plans)
    {
        var data = new ZPackage();
        data.Write(SaveKeys.ProductionLines);
        data.Write(world);
        data.Write(plans.Count);
        foreach (var plan in plans)
        {
            plan.Write(data);
            foreach (var id in plan.Addresses)
            {
                var z = ZDOMan.instance.GetZDO(id);
                if (z == null || !z.IsValid()) throw new InvalidDataException("Missing production line member");
                data.Write(z.GetPrefab());
                data.Write(z.GetLong(ZDOVars.s_creator));
                data.Write(z.GetPosition());
            }
        }
        var path = PathFor(world);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var pending = path + ".new";
        File.WriteAllBytes(pending, data.GetArray());
        if (File.Exists(path)) File.Replace(pending, path, path + ".bak");
        else File.Move(pending, path);
    }

    internal static List<LinePlan> Load(long world)
    {
        var plans = new List<LinePlan>();
        var path = PathFor(world);
        ZPackage data;
        try
        {
            // File.Exists also returns false on access errors. Do not let a
            // temporarily unreadable file release protected chest routes.
            if (new FileInfo(path).Length > 3 * 1024 * 1024) throw new InvalidDataException("Oversized production line file");
            data = new ZPackage(File.ReadAllBytes(path));
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            if (File.Exists(path + ".bak")) throw new InvalidDataException("Production line file missing, backup available");
            return plans;
        }
        if (data.ReadString() != SaveKeys.ProductionLines || data.ReadLong() != world)
            throw new InvalidDataException("Invalid production line file");
        int count = data.ReadInt();
        if (count is < 0 or > LineNetwork.MaxPlans) throw new InvalidDataException("Invalid production line count");
        var unique = new HashSet<long>();
        var addresses = new Dictionary<ZDOID, Address>();
        var sectors = new HashSet<Vector2s>();
        for (int i = 0; i < count; ++i)
        {
            var plan = LinePlan.Read(data);
            if (plan == null || !unique.Add(plan.Id) || plan.Revision < 1)
                throw new InvalidDataException("Invalid production line");
            plans.Add(plan);
            foreach (var id in plan.Addresses)
            {
                var address = new Address(data.ReadInt(), data.ReadLong(), data.ReadVector3());
                if (addresses.TryGetValue(id, out var other) && other != address)
                    throw new InvalidDataException("Conflicting production line member");
                addresses[id] = address;
                sectors.Add(ZoneSystem.GetZone(address.Position));
            }
        }
        if (data.GetPos() != data.Size()) throw new InvalidDataException("Unexpected production line data");

        // Query each occupied sector just once, including sectors without a live client.
        var pieces = new Dictionary<Address, ZDOID>();
        var objects = new List<ZDO>();
        var seen = new HashSet<ZoneSystem.SectorIndex>();
        foreach (var sector in sectors)
        {
            objects.Clear();
            WorldSectors.Fill(sector, 0, objects, seen);
            foreach (var z in objects)
            {
                if (!z.IsValid() || z.GetLong(ZDOVars.s_creator) == 0) continue;
                var key = new Address(z);
                pieces[key] = pieces.ContainsKey(key) ? default : z.m_uid;
            }
        }
        var ids = new Dictionary<ZDOID, ZDOID>();
        foreach (var pair in addresses)
            if (pieces.TryGetValue(pair.Value, out var id) && id != default) ids.Add(pair.Key, id);
        if (ids.Count < addresses.Count)
            AllInOnePlugin.Log.LogWarning($"Ignoring {addresses.Count - ids.Count} missing or ambiguous production line members");
        foreach (var plan in plans)
        {
            if (!plan.Empty)
            {
                RemoveMissing(plan, id => !ids.ContainsKey(id));
                // A destroyed last member is not a workbench anchor.
                if (plan.Empty) { plan.Anchor = default; continue; }
            }
            else if (!ids.ContainsKey(plan.Anchor)) { plan.Anchor = default; continue; }
            plan.Anchor = ids[plan.Anchor];
            plan.Nodes = plan.Nodes.ConvertAll(id => ids[id]);
            plan.Links = plan.Links.ConvertAll(edge => new LineLink(ids[edge.From], ids[edge.To]));
            foreach (var box in plan.Boxes) box.Id = ids[box.Id];
            if (!plan.Valid()) throw new InvalidDataException("Ambiguous production line");
        }
        plans.RemoveAll(p => p.Anchor == default);
        return plans;
    }

    internal static void RemoveMissing(LinePlan plan, Predicate<ZDOID> missing)
    {
        plan.Nodes.RemoveAll(missing);
        plan.Links.RemoveAll(edge => missing(edge.From) || missing(edge.To));
        plan.Boxes.RemoveAll(box => missing(box.Id));
        if (missing(plan.Anchor) && plan.Nodes.Count > 0) plan.Anchor = plan.Nodes[0];
    }
}
