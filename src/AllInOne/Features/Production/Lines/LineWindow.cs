using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Entry = AllInOne.LineCatalog.Entry;

namespace AllInOne;

[HarmonyPatch]
internal static partial class LineWindow
{
    private enum Group { Stations, Chests, Free, Plan }
    private enum Page { Details, Settings, Members, Sources, Destinations, Items, Membership }
    private static Group group;
    private static Page page;
    private static long planId, awaiting;
    private static ZDOID selection, hover;
    private static int graphVersion, listPage, mainPage, sidePage, signature, closedFrame = -1;
    private static float scale, refresh, noticeUntil, awaitUntil;
    private static bool dirty, resetView, inside, modal, showSidebar, showDetail;
    private static string notice, query;
    private static Canvas ui;
    private static RectTransform root, controls, viewport;
    private static Vector2 size;
    private static LineCanvas graph;
    private static RectTransform confirmation;
    private static readonly List<LinePlan> Plans = new();
    private static readonly HashSet<long> Seen = new();
    private static readonly HashSet<long> Partial = new();
    private static readonly List<LineCanvas.Node> Nodes = new();
    private static readonly List<LineCanvas.Edge> Edges = new();
    private static readonly List<Entry> Results = new();
    private static Entry outside;
    internal static bool Open { get; private set; }
    internal static bool Active => Open && root && root.gameObject.activeInHierarchy && !Modal();
    private static bool Modal() => TextInput.IsVisible() || TextInput.instance && TextInput.instance.m_panel.activeSelf ||
        UnifiedPopup.IsVisible();
    private static Entry Selected => LineCatalog.Find(selection) ?? (outside?.Current == true && outside.Id == selection ? outside : null);
    private static LinePlan Plan => Plans.Find(p => p.Id == planId);

    [HarmonyPrefix, HarmonyPatch(typeof(Menu), "Show")]
    private static bool AllInOne_LineMenu() => !StationRecipeMenu.BlockInput && !Open && closedFrame != Time.frameCount;

    internal static void Close()
    {
        if (!Open) return;
        closedFrame = Time.frameCount;
        Open = false;
        filterDraft = null;
        confirmation = null;
        graph?.Dispose();
        graph = null;
        if (root)
        {
            root.gameObject.SetActive(false);
            Object.Destroy(root.gameObject);
        }
        root = controls = viewport = null;
        ui = null;
        Cells.Clear();
        Results.Clear();
        Plans.Clear();
        Seen.Clear();
        Partial.Clear();
        Nodes.Clear();
        Edges.Clear();
        outside = null;
        LineCatalog.Clear();
    }

    private static void Create(InventoryGui gui)
    {
        ui = gui.m_player.GetComponentInParent<Canvas>(true).rootCanvas;
        root = Rect(ui.transform, "AllInOne.Lines", 0, 0, 0, 0);
        root.anchorMin = root.anchorMax = root.pivot = Vector2.one * .5f;
        var frame = root.gameObject.AddComponent<Image>();
        Skin(frame, gui.m_player.Find("Bkg")?.GetComponent<Image>() ?? gui.m_container.Find("Bkg")?.GetComponent<Image>());
        viewport = Rect(root, "Routes", 0, 0, 1, 1);
        viewport.gameObject.AddComponent<RectMask2D>();
        controls = Rect(root, "Controls", 0, 0, 0, 0);
        controls.anchorMin = Vector2.zero;
        controls.anchorMax = Vector2.one;
        Open = true;
        graph = new LineCanvas(viewport, id => Select(id));
    }

    internal static bool Tick()
    {
        var player = Player.m_localPlayer;
        if (!LineSettings.Naming.Value || !player || player.IsDead() || player.IsTeleporting() || !InventoryGui.instance)
        {
            Close();
            return false;
        }
        bool overview = LineSettings.Overview.Value.IsDown(), edit = LineSettings.Edit.Value.IsDown();
        if (!Open)
        {
            if ((!overview && !edit) || GameplayWindows.AnyOpen || !player.TakeInput() || Hud.InRadial() || Hud.IsPieceSelectionVisible() ||
                InventoryGui.IsVisible() || Modal() || Minimap.IsOpen() || Console.IsVisible() ||
                Menu.IsVisible() || Chat.instance && Chat.instance.HasFocus()) return false;
            hover = default;
            if (edit)
            {
                if (StationToggle.Hover(out var z, true))
                {
                    if (!PrivateArea.CheckAccess(z.GetPosition())) return true;
                    hover = z.m_uid;
                }
                else if (!overview) return false;
                else edit = false;
            }
            Create(InventoryGui.instance);
            group = Group.Stations;
            page = Page.Details;
            awaiting = planId = 0;
            query = notice = "";
            signature = listPage = sidePage = mainPage = 0;
            refresh = noticeUntil = 0;
            selection = hover;
            dirty = resetView = true;
            modal = showSidebar = false;
            showDetail = edit;
        }
        else
        {
            if (!root || !ui || Menu.IsVisible() || ConfigActions.ManagerOpen || InventoryGui.IsVisible())
            {
                Close();
                return true;
            }
            bool escape = Input.GetKeyDown(KeyCode.Escape);
            if (Modal())
            {
                // Keep native text entry / confirmation above our controls and
                // prevent mouse and shortcut events reaching the diagram.
                root.gameObject.SetActive(false);
                modal = true;
                return true;
            }
            if (modal)
            {
                root.gameObject.SetActive(true);
                modal = false;
                dirty = true;
                refresh = 0;
                return true;
            }
            if (confirmation)
            {
                if (escape) Dismiss();
                return true;
            }
            if (overview || edit) { Close(); return true; }
            if (escape)
            {
                if (showSidebar) showSidebar = false;
                else if (page != Page.Details) Back();
                else if (showDetail && size.x < 1120) showDetail = false;
                else { Close(); return true; }
                dirty = true;
            }
        }
        var bounds = ((RectTransform)ui.transform).rect.size;
        var next = new Vector2(Mathf.Min(Mathf.Max(1440, bounds.x - 480), bounds.x - 32), Mathf.Min(840, bounds.y - 32));
        if (next != size || !Mathf.Approximately(scale, ui.scaleFactor))
        {
            scale = ui.scaleFactor;
            size = next;
            dirty = true;
        }
        if (Time.unscaledTime >= refresh || graphVersion != LineGraph.Version) Scan();
        if (notice.Length > 0 && Time.unscaledTime >= noticeUntil) { notice = ""; dirty = true; }
        if (dirty)
        {
            dirty = false;
            Layout();
        }
        return true;
    }

    private static void Scan()
    {
        refresh = Time.unscaledTime + 1;
        inside = LineCatalog.Scan();
        outside = null;
        if (hover != default && LineCatalog.Find(hover) == null && ZDOMan.instance.GetZDO(hover) is { } record &&
            record.IsValid() && WorldAccess.Within(Player.m_localPlayer.transform.position, record.GetPosition(), StationState.Reach)
            && PrivateArea.CheckAccess(record.GetPosition(), 0, false)) outside = LineCatalog.Hovered(record);
        graphVersion = LineGraph.Version;
        int hash = (inside, LineNetwork.Ready, LineSettings.Active).GetHashCode();
        // A workbench removal may have left the line anchor in another base.
        // Offer detach for local nodes only. Never draw a link across the split.
        Plans.Clear();
        Seen.Clear();
        Partial.Clear();
        foreach (var entry in LineCatalog.Entries)
        {
            hash = unchecked(hash * 31 + (entry.Id, entry.Name, entry.Paused, entry.Available,
                !entry.Box && LineDispatch.HasOutput(entry.Record), entry.Record.GetString(SaveKeys.StationTarget),
                group != Group.Plan ? Mathf.RoundToInt(entry.Distance) : 0).GetHashCode());
            foreach (var plan in LineGraph.At(entry.Id))
            {
                if (entry.Box && group == Group.Plan && plan.Id == planId)
                    hash = unchecked(hash * 31 + entry.Record.DataRevision.GetHashCode());
                if (!Seen.Add(plan.Id)) continue;
                Plans.Add(plan);
                if (plan.Nodes.Exists(static id => LineCatalog.Find(id) == null)) Partial.Add(plan.Id);
            }
        }
        if (inside && LineGraph.EmptyPlans.Count != 0)
        {
            var area = BaseDetection.MembershipAt(Player.m_localPlayer.transform.position);
            foreach (var plan in LineGraph.EmptyPlans)
            {
                var bench = ZDOMan.instance.GetZDO(plan.Anchor);
                if (bench != null && bench.IsValid() && area.Contains(bench.GetPosition()) &&
                    PrivateArea.CheckAccess(bench.GetPosition(), 0f, false)) Plans.Add(plan);
            }
        }
        Plans.Sort(static (a,b) => a.Id.CompareTo(b.Id));
        foreach (var plan in Plans)
            hash = unchecked(hash * 31 + (plan.Id, plan.Revision).GetHashCode());
        if (outside != null) hash ^= (outside.Id, outside.Name, outside.Paused).GetHashCode();
        int created = awaiting == 0 ? -1 : Plans.FindIndex(p => p.Id == awaiting);
        if (created >= 0)
        {
            // Reveal the new row even when it lands on another sidebar page.
            listPage = created / LinesPerPage(size.y - 150);
            Navigate(Group.Plan, awaiting);
            awaiting = 0;
            if (size.x >= 1120) Visit(Page.Members);
        }
        if (awaiting != 0 && Time.unscaledTime > awaitUntil) { awaiting = 0; Notify(Loc.T("line.denied")); }
        if (planId != 0 && Plan == null)
        {
            if (Plans.Count == 0) Navigate(Group.Stations);
            else Navigate(Group.Plan, Plans[Math.Min(listPage * LinesPerPage(size.y - 150), Plans.Count - 1)].Id);
        }
        if (selection != default && (Selected == null || Plan is { } active && !active.Nodes.Contains(selection)))
        {
            selection = default;
            Back();
        }
        if (signature != hash) { dirty = true; signature = hash; }
    }

    private static void Navigate(Group next, long id = 0)
    {
        group = next;
        planId = id;
        selection = default;
        filterDraft = null;
        page = Page.Details;
        mainPage = sidePage = 0;
        query = "";
        resetView = dirty = true;
        showSidebar = showDetail = false;
    }

    private static void Back()
    {
        filterDraft = null;
        page = Page.Details;
        dirty = true;
        sidePage = 0;
        query = "";
    }

    private static void Select(ZDOID id)
    {
        selection = id;
        showDetail = true;
        Back();
    }

    private static void Visit(Page next)
    {
        Back();
        page = next;
        showDetail = true;
    }

    private static void Notify(string message)
    {
        notice = message;
        noticeUntil = Time.unscaledTime + 4;
        dirty = true;
    }
}
