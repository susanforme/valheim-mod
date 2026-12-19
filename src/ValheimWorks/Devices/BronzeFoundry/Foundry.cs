using System;
using UnityEngine;

namespace ValheimWorks;

public sealed class Foundry : WorkDevice
{
    internal static Func<Component, bool, bool> Schedule;
    internal static Action<Component> Manual;
    internal static readonly int Stock = "VW_BronzeBatch_v1".GetStableHashCode();
    private ZNetView view;
    private WearNTear wear;
    private bool busy, destroyed;
    private int offers, idleDelay = 2;
    private float nextSearch;
    private long shown = -1;
    private int shownSeconds;
    private int revision;
    private string status, prompt;
    private FoundryVisuals visuals;
    internal override ZDO Record => view && view.IsValid() && !destroyed ? view.GetZDO() : null;

    private void Start()
    {
        view = GetComponent<ZNetView>();
        if (Record == null) return; // construction ghost
        Assets.ResolveItems();
        wear = GetComponent<WearNTear>();
        wear.m_onDestroyed += Dismantle;
        var port = GetComponentInChildren<Switch>();
        port.m_onHover = () => Hover(true);
        port.m_onUse = (_, user, item) => user == Player.m_localPlayer && Feed(item);
        visuals = GetComponent<FoundryVisuals>();
        InvokeRepeating(nameof(Pulse), UnityEngine.Random.Range(.05f, .95f), 1f);
    }

    private void OnDestroy()
    {
        FeedProtocol.Forget(this);
        if (wear) wear.m_onDestroyed -= Dismantle;
    }

    internal string Hover(bool atPort)
    {
        if (!Plugin.Ready || Record == null) return Localization.instance.Localize("$vw_sync");
        long data = Record.GetLong(Stock);
        var batch = Batch.Read(data);
        int remaining = batch.Working ? (int)Math.Max(0, batch.Started + Plugin.Seconds - Now) : 0;
        if (shown != data || shownSeconds != remaining || revision != Loc.Revision)
        {
            revision = Loc.Revision;
            shown = data;
            shownSeconds = remaining;
            string activity = batch.Working ? Loc.T("foundry.casting", remaining) : "$vw_idle";
            var copper = Assets.Copper.m_itemData.m_shared.m_name;
            var tin = Assets.Tin.m_itemData.m_shared.m_name;
            status = Localization.instance.Localize(Loc.T("foundry.stock", copper, batch.Copper, Batch.CopperMax, tin, batch.Tin, Batch.TinMax, activity));
            var need = batch.NextCharge;
            string action = batch.Available >= Batch.TinMax ? "$vw_full" :
                Loc.T("foundry.prompt", need.Copper, copper, need.Tin, tin);
            prompt = status + "\n" + Localization.instance.Localize(action);
        }
        return atPort ? prompt : status;
    }

    private bool Feed(ItemDrop.ItemData item)
    {
        if (!Plugin.Ready) { Notify("$vw_sync"); return false; }
        if (Record is not { } z) return false;
        var batch = Batch.Read(z.GetLong(Stock));
        batch.Advance(Now, Plugin.Seconds);
        if (batch.Available >= Batch.TinMax) { Notify("$vw_full"); return false; }
        var inventory = Player.m_localPlayer.GetInventory();
        var need = batch.NextCharge;
        if (item != null && !((need.Copper > 0 && item.m_dropPrefab == Assets.Copper.gameObject) ||
            (need.Tin > 0 && item.m_dropPrefab == Assets.Tin.gameObject))) return false;
        if (inventory.CountItems(Assets.Copper.m_itemData.m_shared.m_name) < need.Copper ||
            inventory.CountItems(Assets.Tin.m_itemData.m_shared.m_name) < need.Tin)
        {
            Notify("$vw_missing");
            return false;
        }
        return FeedProtocol.Begin(this, false, null, item);
    }

    private bool CanWrite(ZDO z) => !busy && Plugin.Ready && z != null && z.IsOwner() &&
        z.GetPrefab() == Plugin.Hash && z.GetFloat(ZDOVars.s_health, 1) > 0;

    // The permitted player must own both inventories at the instant of transfer.
    internal override void Commit(Player player, bool option, string recipe, int epoch, ItemDrop.ItemData preferred)
    {
        var z = Record;
        if (!CanWrite(z) || z.OwnerRevision != epoch || player != Player.m_localPlayer ||
            player.IsDead() || player.IsTeleporting() || !FeedProtocol.Near(player.transform.position, transform.position) ||
            !PrivateArea.CheckAccess(transform.position)) { Notify("$vw_denied"); return; }
        busy = true;
        try
        {
            Manual?.Invoke(this);
            if (Record != z || !z.IsOwner() || z.OwnerRevision != epoch) { Notify("$vw_busy"); return; }
            var state = Batch.Read(z.GetLong(Stock));
            long now = Now;
            state.Advance(now, Plugin.Seconds);
            var need = state.NextCharge;
            if (!state.Add(need.Copper, need.Tin, false, now)) { Notify("$vw_full"); return; }
            var inv = player.GetInventory();
            if (!ManualInputs.Take(inv, Assets.Charge(need), preferred, out bool marked)) { Notify("$vw_missing"); return; }
            state.Marked |= marked;
            z.Set(Stock, state.Pack());
            ManualInputs.Changed(inv);
            ZDOMan.instance.ForceSendZDO(z.m_uid);
            idleDelay = 2;
            nextSearch = Time.time + 1.5f;
        }
        finally { busy = false; }
    }

    private void Pulse()
    {
        if (!Plugin.Ready || Record is not { } z) return;
        long raw = z.GetLong(Stock);
        var batch = Batch.Read(raw);
        long now = Now;
        if (visuals) visuals.Show(batch, now);
        if (!CanWrite(z)) { offers = 0; return; }
        batch.Advance(now, Plugin.Seconds);
        if (batch.Pack() != raw) z.Set(Stock, batch.Pack());
        // Allow two deferred turns for a remote chest handoff, then use the world outlet.
        if (batch.Bronze > 0)
        {
            if (offers < 2 && Schedule?.Invoke(this, true) == true)
            {
                offers++;
                return;
            }
            Drop(Assets.Bronze, batch.Bronze, batch.Marked, z);
            batch.Drain(now);
            z.Set(Stock, batch.Pack());
        }
        offers = 0;
        if (Schedule != null && !batch.Working && Time.time >= nextSearch)
        {
            nextSearch = Time.time + idleDelay;
            idleDelay = Math.Min(8, idleDelay * 2);
            Schedule(this, false);
        }
    }

    internal void Service(Func<Component, int, int, int, bool, (bool Success, bool Marked)> exchange)
    {
        var z = Record;
        if (!CanWrite(z)) return;
        var batch = Batch.Read(z.GetLong(Stock));
        if (batch.Bronze == 0 && batch.Working) return;
        busy = true;
        try
        {
            int copper = batch.Bronze == 0 ? batch.NeedCopper : 0;
            int tin = batch.Bronze == 0 ? batch.NeedTin : 0;
            var result = exchange(this, copper, tin, batch.Bronze, batch.Marked);
            if (!result.Success) return;
            if (batch.Bronze > 0) batch.Drain(Now);
            else batch.Add(copper, tin, result.Marked, Now);
            z.Set(Stock, batch.Pack());
            offers = 0;
            idleDelay = 2;
            nextSearch = 0;
        }
        finally { busy = false; }
    }

    private void Dismantle()
    {
        var z = Record;
        if (z == null || !z.IsOwner()) return;
        destroyed = true;
        var batch = Batch.Read(z.GetLong(Stock));
        z.Set(Stock, 0L);
        Drop(Assets.Copper, batch.Copper, batch.Marked, z);
        Drop(Assets.Tin, batch.Tin, batch.Marked, z);
        Drop(Assets.Bronze, batch.Bronze, batch.Marked, z);
    }
}

public sealed class FoundryLabel : MonoBehaviour, Hoverable
{
    private Foundry station;
    private void Awake() => station = GetComponentInParent<Foundry>();
    public string GetHoverText() => station ? station.Hover(false) : "";
    public string GetHoverName() => Localization.instance.Localize("$vw_foundry");
    public float GetHoverOffset() => 0;
}
