using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Entry = AllInOne.LineCatalog.Entry;

namespace AllInOne;

internal static partial class LineWindow
{
    private static bool CanEdit => inside && LineSettings.Active && LineNetwork.Ready;

    private sealed class Prompt(RectTransform owner, string original, Action<string> submit) : TextReceiver
    {
        public string GetText() => original;
        public void SetText(string text)
        {
            if (Open && owner && owner == root) submit(text.Trim());
        }
    }

    private static void Ask(string title, string original, int limit, Action<string> submit)
    {
        if (TextInput.instance) TextInput.instance.RequestText(new Prompt(root, original, submit), title, limit);
    }

    private static void Dismiss()
    {
        confirmation.gameObject.SetActive(false);
        UnityEngine.Object.Destroy(confirmation.gameObject);
        confirmation = null;
        refresh = 0;
    }

    // Keep the diagram mounted and intercept clicks above it. A native menu
    // popup would hand cursor and Escape handling back to the game.
    private static void Confirm(string title, string message, Action action)
    {
        if (confirmation) return;
        confirmation = Rect(root, "Confirm", 0, 0, size.x, size.y);
        confirmation.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .65f);
        float width = Mathf.Min(620, size.x - 32);
        var panel = Rect(confirmation, "Panel", (size.x - width) / 2, (size.y - 252) / 2, width, 252);
        Skin(panel.gameObject.AddComponent<Image>(), root.GetComponent<Image>());
        Label(panel, title, 14, 14, width - 28, 42, 24).color = Jotunn.Managers.GUIManager.Instance.ValheimOrange;
        var text = Label(panel, message, 24, 56, width - 48, 112);
        text.textWrappingMode = TMPro.TextWrappingModes.Normal;
        void ButtonAt(float x, string caption, Action clicked)
        {
            var rect = Rect(panel, "Button", x, 178, width / 2 - 36, 48);
            var image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Style(button, InventoryGui.instance.m_takeAllButton);
            Label(rect, caption, 0, 0, width / 2 - 36, 48);
            button.onClick.AddListener(() =>
            {
                if (!Active || !confirmation || !rect || !rect.IsChildOf(confirmation)) return;
                Dismiss();
                clicked?.Invoke();
            });
        }
        ButtonAt(24, Loc.GameText("$menu_cancel"), null);
        ButtonAt(width / 2 + 12, title, action);
    }

    private static void Save(LinePlan draft, bool delete = false)
    {
        if (!CanEdit || !draft.Valid() || !LineNetwork.Submit(draft, delete))
        {
            Notify(Loc.T("line.denied"));
            return;
        }
        if (!delete && draft.Revision == 0)
        {
            awaiting = draft.Id;
            awaitUntil = Time.unscaledTime + 6;
        }
        refresh = 0;
        dirty = true;
    }

    private static void Add(LinePlan plan, Entry entry)
    {
        if (plan.Nodes.Contains(entry.Id)) return;
        if (plan.Empty) plan.Anchor = entry.Id;
        plan.Nodes.Add(entry.Id);
        if (entry.Box) plan.Boxes.Add(new LineBox { Id = entry.Id });
    }

    private static ZDOID NearestBench()
    {
        var position = Player.m_localPlayer.transform.position;
        var area = BaseDetection.MembershipAt(position);
        float nearest = float.PositiveInfinity;
        ZDOID id = default;
        foreach (var station in CraftingStation.m_allStations)
        {
            if (!station || !station.m_nview || !station.m_nview.IsValid()) continue;
            var z = station.m_nview.GetZDO();
            if (z.GetPrefab() != LineNetwork.Workbench || z.GetLong(ZDOVars.s_creator) == 0 ||
                z.GetFloat(ZDOVars.s_health, 1f) <= 0 || !area.Contains(z.GetPosition())) continue;
            float distance = (z.GetPosition() - position).sqrMagnitude;
            if (distance >= nearest || !PrivateArea.CheckAccess(z.GetPosition(), 0f, false)) continue;
            nearest = distance;
            id = z.m_uid;
        }
        return id;
    }

    private static void NewLine()
    {
        if (awaiting != 0) return;
        var bench = NearestBench();
        if (bench == default) { Notify(Loc.T("line.denied")); return; }
        int number = 1;
        string name;
        do { name = Loc.T("line.defaultName", number++); } while (Plans.Exists(p => p.Name == name));
        Save(new LinePlan { Id = DateTime.UtcNow.Ticks, Anchor = bench, Name = name });
    }

    private static void Remove(LinePlan plan, Entry node)
    {
        Confirm(Loc.T("line.remove"), Loc.T("line.removeConfirm", node.Name), () =>
        {
            var draft = plan.Copy();
            LineStorage.RemoveMissing(draft, id => id == node.Id);
            if (draft.Empty) draft.Anchor = NearestBench();
            Save(draft);
            selection = default;
            Back();
        });
    }

    private static void NameTarget(Entry entry)
    {
        if (!entry.Current) { Notify(Loc.T("line.denied")); return; }
        var z = entry.Record;
        int revision = StationState.Revision(z);
        var name = z.GetString(SaveKeys.StationName);
        Ask(Loc.T("line.byName"), z.GetString(SaveKeys.StationTarget), LineSettings.Limit.Value, value =>
        {
            var edit = new LineEdit(name, value);
            if (!z.IsValid() || z.m_uid != entry.Id || !edit.Valid(z)) Notify(Loc.T("line.invalid", LineSettings.Limit.Value));
            else if (!edit.Matches(z)) StationToggle.Submit(z, revision, null, edit);
        });
    }

    private static void PlanSettings(LinePlan plan)
    {
        Row(Loc.T("logistics.window.rename"), () =>
            Ask(Loc.T("logistics.window.rename"), plan.Name, 32, name =>
            {
                var draft = plan.Copy();
                draft.Name = name;
                Save(draft);
            }));
        Row(plan.Paused ? Loc.T("line.resume") : Loc.T("line.pause"), () =>
        {
            var draft = plan.Copy();
            draft.Paused = !draft.Paused;
            Save(draft);
        });
        Row(plan.Mode switch
        {
            LineMode.Ordered => Loc.T("line.roundRobin"),
            LineMode.Priority => Loc.T("line.strict"),
            _ => Loc.T("line.balance")
        }, () =>
        {
            var draft = plan.Copy();
            draft.Mode = (LineMode)(((int)draft.Mode + 1) % 3);
            Save(draft);
        });
        Row(Loc.T("line.add"), () => Visit(Page.Members));
        Row(Loc.T("line.delete"), () =>
            Confirm(Loc.T("line.delete"), Loc.T("line.deleteConfirm", plan.Name), () => Save(plan, true)));
    }

    private static void BoxSettings(LinePlan plan, LineBox box)
    {
        void Change(Action<LineBox> change)
        {
            var draft = plan.Copy();
            change(draft.Box(box.Id));
            Save(draft);
        }
        Row(box.Input ? Loc.T("line.receive") : Loc.T("line.noReceive"), () => Change(b => b.Input = !b.Input));
        Row(box.Output ? Loc.T("line.supply") : Loc.T("line.noSupply"), () => Change(b => b.Output = !b.Output));
        var prefab = box.Item.Length > 0 ? ObjectDB.instance.GetItemPrefab(box.Item) : null;
        var item = prefab ? prefab.GetComponent<ItemDrop>() : null;
        Row(item ? Loc.T("line.filter", Loc.GameText(item.m_itemData.m_shared.m_name)) : Loc.T("line.any"),
            () => Visit(Page.Items), item ? item.m_itemData.GetIcon() : null);
        Row(Loc.T("line.reserve", box.Reserve), () =>
            Ask(Loc.T("line.reserveHint"), box.Reserve.ToString(), 7, value =>
            {
                if (int.TryParse(value, out int amount) && amount is >= 0 and <= 1000000) Change(b => b.Reserve = amount);
                else Notify(Loc.T("line.reserveHint"));
            }));
    }

    private static void Items(LinePlan plan, Entry node)
    {
        void Filter(string id)
        {
            var draft = plan.Copy();
            draft.Box(node.Id).Item = id;
            Save(draft);
            Back();
        }
        Row(Loc.T("line.any"), () => Filter(""));
        foreach (var item in LineCatalog.Items(node))
        {
            string id = item.gameObject.name;
            Row(Loc.GameText(item.m_itemData.m_shared.m_name), () => Filter(id), item.m_itemData.GetIcon());
        }
    }

    private static void NodeSettings(LinePlan plan, Entry node)
    {
        Row(Loc.T("line.distance", node.Type, node.Distance), null);
        Row(Loc.T("logistics.window.rename"), () =>
        {
            if (!LineCatalog.Rename(node)) Notify(Loc.T("line.denied"));
        });
        if (!node.Box)
        {
            Row(node.Paused ? Loc.T("line.resume") : Loc.T("line.pause"), () =>
            {
                if (!LineCatalog.Toggle(node)) Notify(Loc.T("line.denied"));
            });
        }
        if (plan != null && CanEdit && !Partial.Contains(plan.Id))
        {
            Row(Loc.T("line.sources"), () => Visit(Page.Sources));
            Row(Loc.T("line.destinations"), () => Visit(Page.Destinations));
            if (plan.Box(node.Id) is { } box) BoxSettings(plan, box);
        }
        if (plan != null && CanEdit) Row(Loc.T("line.remove"), () => Remove(plan, node));
        if (CanEdit)
        {
            if (plan == null || !Partial.Contains(plan.Id)) Row(Loc.T("line.membership"), () => Visit(Page.Membership));
            if (!node.Box)
            {
                Row(Loc.T("line.byName"), () => NameTarget(node));
                var target = node.Record.GetString(SaveKeys.StationTarget);
                if (target.Length > 0) Row(Loc.T("line.flow", target), null);
            }
        }
    }

    private static void Membership(Entry entry)
    {
        Row(Loc.T("line.new"), NewLine);
        foreach (var plan in Plans)
        {
            bool member = plan.Nodes.Contains(entry.Id);
            if (!member && Partial.Contains(plan.Id)) continue;
            Row(member ? plan.Name : Loc.T("line.join", plan.Name), () =>
            {
                if (!member)
                {
                    var draft = plan.Copy();
                    Add(draft, entry);
                    Save(draft);
                    return;
                }
                Navigate(Group.Plan, plan.Id);
                Select(entry.Id);
            }, gold: member);
        }
    }

    private static void Choices(LinePlan plan, Entry selected)
    {
        bool add = page == Page.Members, outgoing = page == Page.Destinations;
        Row(query.Length == 0 ? Loc.T("logistics.window.search") : Loc.T("line.filter", query), () =>
            Ask(Loc.T("logistics.window.search"), query, 64, value => { query = value; sidePage = 0; dirty = true; }));
        var members = new HashSet<ZDOID>(plan.Nodes);
        var linked = new HashSet<ZDOID>();
        if (!add)
        {
            foreach (var link in plan.Links)
            {
                if ((outgoing ? link.From : link.To) != selected.Id) continue;
                var id = outgoing ? link.To : link.From;
                linked.Add(id);
                var entry = LineCatalog.Find(id);
                string name = entry?.Name ?? Loc.T("line.unloaded");
                Row(Loc.T("line.unlink", name), () =>
                {
                    var draft = plan.Copy();
                    draft.Links.Remove(link);
                    Save(draft);
                }, entry?.Icon, true, outgoing && plan.Mode == LineMode.Priority ? () =>
                {
                    var draft = plan.Copy();
                    draft.Links.Remove(link);
                    draft.Links.Insert(0, link);
                    Save(draft);
                } : null);
            }
        }
        foreach (var other in LineCatalog.Entries)
        {
            if (add ? members.Contains(other.Id) : selected.Id == other.Id || linked.Contains(other.Id)) continue;
            if (query.Length > 0 && other.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0 &&
                other.Type.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0) continue;
            if (!add && !(outgoing ? LineCatalog.Compatible(selected, other) : LineCatalog.Compatible(other, selected))) continue;
            if (rowCount < sidePage * perPage || rowCount >= (sidePage + 1) * perPage) { rowCount++; continue; }
            var candidate = other;
            Row(Loc.T("line.distance", other.Name, other.Distance), () =>
            {
                var draft = plan.Copy();
                Add(draft, candidate);
                if (!add) draft.Links.Add(outgoing ? new(selected.Id, candidate.Id) : new(candidate.Id, selected.Id));
                Save(draft);
            }, other.Icon);
        }
        if (rowCount == 1) Row(Loc.T("line.noMatch"), null);
    }
}
