using System;
using System.Collections.Generic;
using AllInOne.Logistics;
using UnityEngine;

namespace AllInOne;

// Display data only. Opening the graph must not claim a container, transfer
// ownership, change inventory or run any producer.
internal static class LineCatalog
{
    internal sealed class Entry
    {
        internal ZDOID Id;
        internal ZDO Record;
        internal string Name, Type;
        internal Sprite Icon;
        internal Container Box;
        internal bool Paused, Available;
        internal float Distance;
        internal bool Current => Record != null && Record.IsValid() && Record.m_uid == Id &&
            (ReferenceEquals(Box, null) || Box && Box.m_nview && Box.m_nview.IsValid() && Box.m_nview.GetZDO() == Record);
    }

    internal static readonly List<Entry> Entries = new();
    private static readonly Dictionary<ZDOID, Entry> Index = new();
    private static readonly Dictionary<int, (string Type, Sprite Icon)> Types = new();
    private static readonly List<ZDOID> Stale = new();
    private static readonly HashSet<ZDOID> Visible = new();

    internal static Entry Find(ZDOID id) => Index.TryGetValue(id, out var entry) && entry.Current ? entry : null;

    internal static void Clear()
    {
        Index.Clear();
        Types.Clear();
        Entries.Clear();
        Visible.Clear();
        Stale.Clear();
    }

    internal static bool Scan()
    {
        var player = Player.m_localPlayer;
        if (!player || !ZNetScene.instance) { Clear(); return false; }
        var origin = player.transform.position;
        var area = BaseDetection.At(origin);
        if (!area.Inside) { Clear(); return false; }
        Entries.Clear();
        Visible.Clear();
        Types.Clear();
        foreach (var node in LineDispatch.Loaded)
        {
            var z = node.Record;
            if (z == null || !area.Contains(z.GetPosition()) || z.GetLong(ZDOVars.s_creator) == 0 ||
                !PrivateArea.CheckAccess(z.GetPosition(), 0f, false)) continue;
            bool available = PreviewRules.Supported(node.Station);
            // Keep legacy members addressable in their diagram for removal.
            if (available || LineGraph.At(z.m_uid).Count != 0) Add(z, null, origin, available);
        }
        foreach (var box in LogisticsModule.BaseBoxes(area, player))
        {
            if (!ProductionContainers.PlayerBuilt(box)) continue;
            Add(box.m_nview.GetZDO(), box, origin);
        }
        foreach (var id in Index.Keys) if (!Visible.Contains(id)) Stale.Add(id);
        foreach (var id in Stale) Index.Remove(id);
        Stale.Clear();
        Entries.Sort(static (a, b) =>
        {
            int byDistance = a.Distance.CompareTo(b.Distance);
            return byDistance != 0 ? byDistance : a.Id.CompareTo(b.Id);
        });
        return true;
    }

    private static void Add(ZDO z, Container box, Vector3 origin, bool available = true)
    {
        if (!Visible.Add(z.m_uid)) return;
        if (!Index.TryGetValue(z.m_uid, out var entry) || entry.Record != z || entry.Box != box)
            Index[z.m_uid] = entry = new Entry { Record = z, Id = z.m_uid, Box = box };
        entry.Available = available;
        Populate(entry, origin);
        Entries.Add(entry);
    }

    internal static Entry Hovered(ZDO z)
    {
        if (!Player.m_localPlayer || !PreviewRules.Supported(LinePorts.Station(z))) return null;
        var entry = new Entry { Id = z.m_uid, Record = z, Available = true };
        Populate(entry, Player.m_localPlayer.transform.position);
        return entry;
    }

    private static void Populate(Entry entry, Vector3 origin)
    {
        var z = entry.Record;
        int hash = z.GetPrefab();
        if (!Types.TryGetValue(hash, out var type))
        {
            var prefab = ZNetScene.instance.GetPrefab(hash);
            var piece = prefab ? prefab.GetComponent<Piece>() : null;
            if (!piece && entry.Box) piece = entry.Box.GetComponentInParent<Piece>();
            type = (Loc.GameText(entry.Box ? entry.Box.m_name : piece ? piece.m_name : ""), piece ? piece.m_icon : null);
            Types.Add(hash, type);
        }
        entry.Icon = type.Icon;
        entry.Type = type.Type;
        entry.Name = PieceLabel.Format(type.Type, entry.Box ? PieceLabel.BoxName(z) : PieceLabel.StationName(z));
        entry.Distance = Vector3.Distance(origin, z.GetPosition());
        entry.Paused = !entry.Available || (entry.Box ? LineGraph.Paused(z.m_uid) : StationState.Paused(z));
    }

    internal static bool Compatible(Entry from, Entry to)
    {
        if (from?.Current != true || to?.Current != true || from.Id == to.Id || from.Box && to.Box) return false;
        var source = from.Box ? null : LinePorts.Station(from.Record);
        var target = to.Box ? null : LinePorts.Station(to.Record);
        if (to.Box) return source && LinePorts.Allowed(source, AutomationAction.Output);
        if (from.Box) return target && (LinePorts.Allowed(target, AutomationAction.Input) ||
            LinePorts.Allowed(target, AutomationAction.Fuel));
        return source && target && LinePorts.Compatible(source, from.Record, target, to.Record);
    }

    internal static List<ItemDrop> Items(Entry box)
    {
        var items = new List<ItemDrop>();
        if (box?.Current != true || !box.Box || !LogisticsModule.Access(box.Box, Player.m_localPlayer)) return items;
        var seen = new HashSet<ItemDrop>();
        foreach (var item in box.Box.GetInventory().m_inventory)
            if (item.m_dropPrefab && item.m_dropPrefab.TryGetComponent(out ItemDrop drop) && seen.Add(drop) && StationRecipeMenu.Known(drop))
                items.Add(drop);
        return items;
    }

    internal static (Sprite First, Sprite Second, Sprite Third) Products(Entry from, Entry to, LineBox rule,
        Dictionary<ZDOID, List<ItemDrop>> inventory)
    {
        if (from?.Current != true || to?.Current != true || !from.Available || !to.Available) return default;
        var target = to.Box ? null : LinePorts.Station(to.Record);
        if (!from.Box)
        {
            var match = LinePorts.Match(LinePorts.Station(from.Record), from.Record, target, to.Record);
            return StationRecipeMenu.Known(match) ? (match.m_itemData.GetIcon(), null, null) : default;
        }
        if (rule?.Output != true || !target) return default;
        Sprite first = null, second = null, third = null;
        if (!inventory.TryGetValue(from.Id, out var items)) inventory[from.Id] = items = Items(from);
        bool Matches(ItemDrop item) => rule.Accepts(item.gameObject.name) &&
            LinePorts.Intake.Probe(target, to.Record, item, preview: true).Limit > 0;
        var fuel = target switch
        {
            Smelter s => s.m_fuelItem,
            CookingStation c when c.m_useFuel => c.m_fuelItem,
            Fireplace f => f.m_fuelItem,
            _ => null
        };
        if (fuel && items.Contains(fuel) && Matches(fuel)) first = fuel.m_itemData.GetIcon();
        foreach (var item in items)
        {
            if (item == fuel || !Matches(item)) continue;
            var icon = item.m_itemData.GetIcon();
            if (!first) first = icon;
            else if (!second) second = icon;
            else { third = icon; break; }
        }
        return (first, second, third);
    }

    internal static bool Toggle(Entry entry)
    {
        if (entry?.Current != true || entry.Box || LineGraph.Paused(entry.Id)) return false;
        StationToggle.Submit(entry.Record, StationState.Revision(entry.Record), null, null);
        return true;
    }

    private sealed class Prompt(string original, Action<string> submit) : TextReceiver
    {
        private readonly ZDOMan session = ZDOMan.instance;
        private readonly bool fromWindow = LineWindow.Open;
        public string GetText() => original;
        public void SetText(string text)
        {
            if (PeerSession.Current && session == ZDOMan.instance && fromWindow == LineWindow.Open)
                submit(text.Trim());
        }
    }

    internal static bool Rename(Entry entry)
    {
        if (entry?.Current != true || !TextInput.instance) return false;
        var record = entry.Record;
        if (entry.Box)
        {
            var box = BaseStock.Find(record.m_uid);
            if (!LogisticsModule.CanRename(box)) return false;
            var before = LogisticsModule.Label(record);
            TextInput.instance.RequestText(new Prompt(before, text =>
            {
                if (text != before && (!entry.Current || !LogisticsModule.RequestRename(box, before, text)))
                    Player.m_localPlayer?.Message(MessageHud.MessageType.Center, Loc.T("line.denied"));
            }), Loc.T("logistics.window.rename"), 32);
            return true;
        }
        return RenameStation(record);
    }

    internal static bool RenameStation(ZDO record)
    {
        if (!TextInput.instance || !LineSettings.Naming.Value || !LinePorts.Station(record)) return false;
        var id = record.m_uid;
        int revision = StationState.Revision(record), limit = LineSettings.Limit.Value;
        string target = record.GetString(SaveKeys.StationTarget);
        TextInput.instance.RequestText(new Prompt(record.GetString(SaveKeys.StationName), text =>
        {
            var edit = new LineEdit(text, target);
            if (!record.IsValid() || record.m_uid != id || !edit.Valid(record) || StationState.Revision(record) != revision)
                Player.m_localPlayer?.Message(MessageHud.MessageType.Center, Loc.T("line.denied"));
            else if (!edit.Matches(record)) StationToggle.Submit(record, revision, null, edit);
        }), Loc.T("line.name"), limit);
        return true;
    }
}
