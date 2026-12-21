using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static AllInOne.LineWindow;

namespace AllInOne;

// All graph coordinates use the inventory canvas units. Scale positions and
// sprites only. Text has its own readable size even at the smallest zoom.
internal sealed class LineCanvas : IDisposable
{
    internal readonly struct Node(ZDOID id, Sprite icon, string name, bool paused, int prefab,
        string typeName = null, string status = null)
    {
        internal readonly ZDOID Id = id;
        internal readonly Sprite Icon = icon;
        internal readonly string Name = name, TypeName = typeName, Status = status;
        internal readonly bool Paused = paused;
        internal readonly int Prefab = prefab;
    }

    internal readonly struct Edge(ZDOID from, ZDOID to, (Sprite, Sprite, Sprite) products)
    {
        internal readonly ZDOID From = from, To = to;
        internal readonly (Sprite, Sprite, Sprite) Products = products;
    }

    private sealed class Tile
    {
        internal int Slot;
        internal readonly RectTransform Root;
        internal readonly Image Icon, Frame;
        internal readonly TMP_Text Caption;
        internal readonly UITooltip Tip;

        internal Tile(LineCanvas graph)
        {
            Root = Rect(graph.root, "Station", 0, 0, 80, 80);
            Root.pivot = Vector2.one * .5f;
            var cell = InventoryGui.instance.m_playerGrid.m_elementPrefab.GetComponent<InventoryElement>();
            var template = cell ? cell.m_button : null;
            var back = Root.gameObject.AddComponent<Image>();
            var image = template ? template.targetGraphic as Image : null;
            if (image)
            {
                back.sprite = image.sprite;
                back.type = image.type;
                back.material = image.material;
                back.color = image.color;
            }
            else back.color = new Color(.15f, .1f, .05f, .9f);
            var button = Root.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            if (template)
            {
                button.transition = template.transition;
                button.colors = template.colors;
                button.spriteState = template.spriteState;
            }
            button.onClick.AddListener(() => { if (LineWindow.Active) graph.Click(Slot); });
            Frame = Stretch("Selected", -2);
            var selected = cell && cell.m_selected ? cell.m_selected.GetComponent<Image>() : null;
            if (selected)
            {
                Frame.sprite = selected.sprite;
                Frame.type = selected.type;
                Frame.color = selected.color;
            }
            else Frame.color = new Color(1f, .65f, .15f, .35f);
            Icon = Stretch("Icon", 3);
            Icon.preserveAspect = true;
            Caption = Label(Root, "", 0, 0, 0, 34, 22);
            var label = Caption.rectTransform;
            label.anchorMin = label.anchorMax = new Vector2(.5f, 0);
            label.pivot = new Vector2(.5f, 1);
            var tooltip = InventoryGui.instance.m_repairButton.GetComponent<UITooltip>();
            if (tooltip && tooltip.m_tooltipPrefab)
            {
                Tip = Root.gameObject.AddComponent<UITooltip>();
                Tip.m_tooltipPrefab = tooltip.m_tooltipPrefab;
            }
        }

        private Image Stretch(string name, float inset)
        {
            var rect = Rect(Root, name, 0, 0, 0, 0);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = -rect.offsetMin;
            var image = rect.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            return image;
        }
    }

    private const float PitchX = 224, PitchY = 174, MinZoom = .58f;
    private readonly RectTransform root;
    private readonly LineCanvasSurface surface;
    private readonly Canvas canvas;
    private readonly LineCanvasSurface.Preview wire;
    private ZDOID start, target;
    private bool reverse;
    internal bool Wiring => start != default;
    private readonly Action<ZDOID> select;
    private readonly List<Node> nodes = new();
    private readonly List<Edge> edges = new();
    private readonly List<(int From, int To)> links = new();
    private readonly List<(Sprite First, Sprite Second, Sprite Third)> items = new();
    private readonly List<Tile> tiles = new();
    private readonly List<Image> badges = new();
    private readonly Dictionary<ZDOID, int> index = new();
    private LineCanvasLayout layout;
    private Vector2 offset;
    private float zoom = 1;
    private ZDOID selected;
    private bool fold = true, fitted = true;
    private bool[] highlight;
    private string[] names;
    private string expand;

    internal LineCanvas(RectTransform viewport, Action<ZDOID> select)
    {
        this.select = select;
        root = Rect(viewport, "Connections", 0, 0, 0, 0);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        canvas = root.GetComponentInParent<Canvas>().rootCanvas;
        surface = root.gameObject.AddComponent<LineCanvasSurface>();
        surface.Graph = this;
        var overlay = Rect(viewport, "Wire", 0, 0, 0, 0);
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        wire = overlay.gameObject.AddComponent<LineCanvasSurface.Preview>();
        wire.raycastTarget = wire.enabled = false;
    }

    public void Dispose()
    {
        if (!root) return;
        surface.Graph = null;
        UnityEngine.Object.Destroy(wire.gameObject);
        root.gameObject.SetActive(false);
        UnityEngine.Object.Destroy(root.gameObject);
    }

    internal void Render(IReadOnlyList<Node> stations, IReadOnlyList<Edge> routes, ZDOID selected, bool resetView = false)
    {
        bool topology = layout == null || nodes.Count != stations.Count || edges.Count != routes.Count;
        bool update = this.selected != selected || resetView;
        if (!topology)
        {
            for (int i = 0; i < nodes.Count; ++i)
            {
                var a = nodes[i];
                var b = stations[i];
                topology |= a.Id != b.Id || a.Prefab != b.Prefab || (a.Name == a.TypeName) != (b.Name == b.TypeName);
                update |= a.Name != b.Name || a.Paused != b.Paused || a.Status != b.Status ||
                    a.TypeName != b.TypeName || a.Icon != b.Icon;
            }
            for (int i = 0; i < edges.Count; ++i)
            {
                var a = edges[i];
                var b = routes[i];
                topology |= a.From != b.From || a.To != b.To;
                update |= a.Products != b.Products;
            }
        }
        if (!topology && !update) return;
        this.selected = selected;
        if (resetView) fitted = fold = true;
        nodes.Clear();
        index.Clear();
        for (int i = 0; i < stations.Count; ++i)
        {
            nodes.Add(stations[i]);
            index[stations[i].Id] = i;
        }
        edges.Clear();
        links.Clear();
        items.Clear();
        for (int i = 0; i < routes.Count; ++i)
        {
            var edge = routes[i];
            edges.Add(edge);
            if (!index.TryGetValue(edge.From, out int from) || !index.TryGetValue(edge.To, out int to)) continue;
            links.Add((from, to));
            items.Add(edge.Products);
        }
        if (topology || resetView) Arrange();
        else Array.Clear(names, 0, names.Length);
        expand = Loc.T("line.expand");
        Refresh();
    }

    private void Arrange()
    {
        CancelWire();
        // Never hide a custom name inside a stack of identical machines.
        var prefabs = new int[nodes.Count];
        for (int i = 0; i < nodes.Count; ++i)
            if (nodes[i].Name == nodes[i].TypeName) prefabs[i] = nodes[i].Prefab;
        layout = new LineCanvasLayout(prefabs, links, fold);
        highlight = new bool[layout.Slots.Count];
        names = new string[layout.Slots.Count];
    }

    private ZDOID Hit(Vector2 cursor, out Vector2 center)
    {
        center = default;
        if (!root.rect.Contains(new Vector2(cursor.x, -cursor.y))) return default;
        foreach (var tile in tiles)
        {
            if (!tile.Root.gameObject.activeSelf) break;
            var p = tile.Root.anchoredPosition;
            center = new Vector2(p.x, -p.y);
            var distance = cursor - center;
            if (Mathf.Abs(distance.x) > surface.Radius + 14 || Mathf.Abs(distance.y) > surface.Radius) continue;
            var members = layout.Slots[tile.Slot].Members;
            if (members.Count == 1) return nodes[members[0]].Id;
            break;
        }
        return default;
    }

    internal void BeginWire(Vector2 cursor)
    {
        if (!CanWire) return;
        start = Hit(cursor, out var center);
        if (!Wiring) return;
        // Body or right port supplies. Dragging the left port chooses an upstream source.
        reverse = cursor.x < center.x - surface.Radius + 14;
        wire.From = wire.To = center + Vector2.right * (reverse ? -surface.Radius : surface.Radius);
        wire.color = new Color(1f, .73f, .23f);
        wire.enabled = true;
    }

    internal void DragWire(Vector2 cursor)
    {
        var id = Hit(cursor, out var center);
        if (id == start) id = default;
        if (target != id)
        {
            target = id;
            wire.color = id == default ? new Color(1f, .73f, .23f) :
                (reverse ? CanConnect(id, start) : CanConnect(start, id)) ?
                    new Color(.42f, 1f, .72f) : new Color(1f, .35f, .2f);
        }
        var end = id == default ? cursor : center + Vector2.right * (reverse ? surface.Radius : -surface.Radius);
        if (reverse) wire.From = end;
        else wire.To = end;
        wire.SetVerticesDirty();
    }

    internal void EndWire(Vector2 cursor)
    {
        var id = Hit(cursor, out _);
        var source = start;
        CancelWire();
        if (!Active || id == default || id == source) return;
        if (reverse) Connect(id, source);
        else Connect(source, id);
    }

    internal void CancelWire()
    {
        start = target = default;
        if (wire) wire.enabled = false;
    }

    private void Click(int slot)
    {
        var members = layout.Slots[slot].Members;
        if (members.Count == 1) select(nodes[members[0]].Id);
        else
        {
            fold = false;
            int first = members[0];
            Arrange();
            Center(layout.Index[first]);
        }
    }

    private void Center(int slot)
    {
        fitted = false;
        zoom = Mathf.Max(.85f, zoom);
        offset = root.rect.size * .5f - Position(slot) * zoom;
        Refresh();
    }

    internal void Fit()
    {
        fitted = true;
        if (!fold) { fold = true; Arrange(); }
        Refresh();
    }

    internal void Move(Vector2 delta, Vector2 cursor, float wheel)
    {
        if (layout == null || !LineWindow.Active) return;
        fitted = false;
        float next = wheel == 0 ? zoom : Mathf.Clamp(wheel > 0 ? zoom * 1.18f : zoom / 1.18f, MinZoom, 1.5f);
        offset = cursor + (offset - cursor) * (next / zoom) + delta;
        zoom = next;
        Refresh();
    }

    private Vector2 Position(int slot)
    {
        var s = layout.Slots[slot];
        return new Vector2((s.Column + .5f) * PitchX, (s.Row + .42f) * PitchY);
    }

    internal void Refresh()
    {
        if (layout == null || !root || !root.gameObject.activeInHierarchy) return;
        var size = root.rect.size;
        if (size.x < 1 || size.y < 1) return;
        var extent = new Vector2(Mathf.Max(1, layout.Width) * PitchX, Mathf.Max(1, layout.Height) * PitchY);
        int active = index.TryGetValue(selected, out int node) ? layout.Index[node] : -1;
        if (fitted)
        {
            zoom = Mathf.Clamp(Mathf.Min(size.x / extent.x, size.y / extent.y), MinZoom, 1f);
            offset = (size - extent * zoom) * .5f;
            // If the minimum readable view overflows, keep a real node visible.
            if (layout.Slots.Count > 0 && (offset.x < 0 || offset.y < 0))
            {
                var center = size * .5f - Position(Math.Max(0, active)) * zoom;
                if (offset.x < 0) offset.x = Mathf.Clamp(center.x, offset.x * 2, 0);
                if (offset.y < 0) offset.y = Mathf.Clamp(center.y, offset.y * 2, 0);
            }
        }
        offset.x = Mathf.Clamp(offset.x, PitchX * zoom * .5f - extent.x * zoom, size.x - PitchX * zoom * .5f);
        offset.y = Mathf.Clamp(offset.y, PitchY * zoom * .58f - extent.y * zoom, size.y - PitchY * zoom * .42f);
        float diameter = 78 * zoom;
        var gold = Jotunn.Managers.GUIManager.Instance.ValheimOrange;
        Array.Clear(highlight, 0, highlight.Length);
        surface.Paths.Clear();
        surface.Ports.Clear();
        surface.Origin = offset;
        surface.Step = 28 * zoom;
        surface.Radius = diameter * .5f + 9;
        int used = 0;
        foreach (var link in layout.Links)
        {
            bool related = active == link.From || active == link.To;
            if (related) highlight[link.From] = highlight[link.To] = true;
            var a = Position(link.From) * zoom + offset;
            var b = Position(link.To) * zoom + offset;
            bool bypass = layout.Slots[link.To].Column != layout.Slots[link.From].Column + 1;
            if (Mathf.Max(a.x, b.x) < -110 || Mathf.Min(a.x, b.x) > size.x + 110 ||
                Mathf.Max(a.y, b.y) < 0 || !bypass && Mathf.Min(a.y, b.y) > size.y) continue;
            bool dim = active >= 0 && !related;
            Color color = dim ? new Color(.88f, .73f, .47f, .38f) :
                active == link.To ? new Color(.45f, .9f, .9f) : related ? gold : new Color(1f, .85f, .55f);
            bool returning = layout.ReturnRows.TryGetValue(link.Edge, out float row);
            float? lane = bypass ? offset.y + (returning ? row * PitchY : layout.Slots[link.From].Top * PitchY + 16) * zoom : null;
            var route = new LineCanvasSurface.Path(a, b, surface.Radius, color, lane);
            surface.Paths.Add(route);
            var products = items[link.Edge];
            var p = route.Center;
            if (!products.First || bypass && !returning || zoom < .7f || p.x < -20 || p.y < -20 || p.x > size.x + 20 || p.y > size.y + 20) continue;
            int count = products.Third ? 3 : products.Second ? 2 : 1;
            for (int index = 0; index < count; ++index)
            {
                if (used == badges.Count)
                {
                    var rect = Rect(root, "Product", 0, 0, 34, 34);
                    rect.pivot = Vector2.one * .5f;
                    rect.SetAsFirstSibling();
                    var badge = rect.gameObject.AddComponent<Image>();
                    badge.raycastTarget = false;
                    badge.preserveAspect = true;
                    badges.Add(badge);
                }
                var icon = badges[used++];
                icon.rectTransform.anchoredPosition = new Vector2(p.x + (index - (count - 1) * .5f) * 30f, -p.y);
                icon.sprite = index == 0 ? products.First : index == 1 ? products.Second : products.Third;
                icon.color = dim ? new Color(1, 1, 1, .5f) : Color.white;
                icon.gameObject.SetActive(true);
            }
        }
        for (int i = used; i < badges.Count; ++i) badges[i].gameObject.SetActive(false);
        surface.SetVerticesDirty();

        used = 0;
        float font = Mathf.Clamp(16 / Mathf.Max(.2f, canvas.scaleFactor), 22, 26);
        for (int i = 0; i < layout.Slots.Count; ++i)
        {
            var p = Position(i) * zoom + offset;
            if (p.x < -110 || p.y < -100 || p.x > size.x + 110 || p.y > size.y + 100) continue;
            if (used == tiles.Count) tiles.Add(new Tile(this));
            var tile = tiles[used++];
            var members = layout.Slots[i].Members;
            var model = nodes[members[0]];
            bool group = members.Count > 1, dim = active >= 0 && !highlight[i] && active != i;
            if (!group) surface.Ports.Add(p);
            tile.Slot = i;
            tile.Root.anchoredPosition = new Vector2(p.x, -p.y);
            tile.Root.sizeDelta = Vector2.one * diameter;
            tile.Frame.enabled = active == i;
            tile.Icon.sprite = model.Icon;
            tile.Icon.enabled = model.Icon;
            tile.Icon.color = model.Paused && !group ? Color.gray : dim ? new Color(1, 1, 1, .55f) : Color.white;
            var label = tile.Caption;
            label.rectTransform.sizeDelta = new Vector2(PitchX * zoom - 8, 34);
            label.color = active == i ? gold : dim ? Color.gray : Color.white;
            label.fontSize = Mathf.Min(font, 32 * zoom);
            string name = group ? names[i] ??= Loc.T("line.groupCount", model.TypeName ?? model.Name, members.Count) : model.Name;
            label.text = name;
            if (tile.Tip)
            {
                tile.Tip.m_topic = name.Replace("<", "‹").Replace(">", "›");
                tile.Tip.m_text = group ? expand : model.Status ?? model.TypeName ?? "";
            }
            tile.Root.gameObject.SetActive(true);
        }
        for (int i = used; i < tiles.Count; ++i) tiles[i].Root.gameObject.SetActive(false);
    }
}
