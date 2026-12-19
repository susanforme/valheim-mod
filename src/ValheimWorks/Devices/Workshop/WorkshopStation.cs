using System;
using System.Collections.Generic;
using UnityEngine;
using Offer = (ItemDrop Product, int Amount, (ItemDrop Item, int Count)[] Inputs, int Quality);

namespace ValheimWorks;

public sealed class WorkshopStation : WorkDevice, Hoverable, Interactable
{
    public WorkKind Kind;
    internal static Func<Component, bool, bool> Schedule;
    internal static Action<Component> Manual;
    internal static readonly int Stock = "VW_WorkQueue_v1".GetStableHashCode();
    private static readonly Dictionary<WorkRecipe, Offer[]> single = new();
    private static Offer[] fish;
    private ZNetView view;
    private WearNTear wear;
    private WorkshopVisuals visuals;
    private bool destroyed, busy, loaded;
    private WorkQueue queue;
    private byte[] snapshot;
    private int attempts, delay = 2;
    private float retry, nextUse;
    private string hover;
    private int language, remaining;
    private bool gamepad;
    internal override ZDO Record => !destroyed && view && view.IsValid() ? view.GetZDO() : null;
    internal bool HasWheel => Kind is WorkKind.Prep or WorkKind.Kettle;
    internal string SelectedId => State?.Selected ?? "";

    private WorkQueue State
    {
        get
        {
            if (Record is not { } z) return null;
            var bytes = z.GetByteArray(Stock);
            if (loaded && ReferenceEquals(snapshot, bytes)) return queue;
            snapshot = bytes;
            loaded = true;
            hover = null;
            attempts = 0;
            queue = WorkQueue.Read(Kind, bytes);
            return queue;
        }
    }

    private void Save(ZDO z)
    {
        snapshot = queue.Save();
        z.Set(Stock, snapshot);
        hover = null;
    }

    internal static void ResetSession()
    {
        RecipeWheel.Reset();
        Recipes.Reset();
        single.Clear();
        fish = null;
    }

    internal static bool Accepts(int prefab, int intent)
    {
        if (prefab == Plugin.Hash) return intent == 0;
        if (!WorkshopAssets.TryKind(prefab, out var kind)) return false;
        var recipes = Recipes.For(kind);
        for (int i = 0; i < recipes.Count; i++)
            if (recipes[i].Id.GetStableHashCode() == intent) return true;
        return false;
    }

    private void Start()
    {
        view = GetComponent<ZNetView>();
        if (Record == null) return;
        wear = GetComponent<WearNTear>();
        wear.m_onDestroyed += Dismantle;
        visuals = GetComponent<WorkshopVisuals>();
        InvokeRepeating(nameof(Pulse), UnityEngine.Random.Range(.05f, .95f), 1f);
    }

    private void OnDestroy()
    {
        FeedProtocol.Forget(this);
        if (wear) wear.m_onDestroyed -= Dismantle;
    }

    private bool CanWrite(ZDO z) => !busy && Plugin.Ready && z != null && z.IsOwner() &&
        z.GetPrefab() == WorkshopAssets.Prefab(Kind).GetStableHashCode() && z.GetFloat(ZDOVars.s_health, 1f) > 0;

    internal WorkRecipe Selection(WorkQueue state) => Kind switch
    {
        WorkKind.Kneader => Recipes.Find(Kind, "BreadDough"),
        WorkKind.Fish => null,
        _ => Recipes.Find(Kind, state.Selected)
    };

    public float GetHoverOffset() => 0;
    public string GetHoverName() => Localization.instance.Localize(WorkshopAssets.Token(Kind));

    public string GetHoverText()
    {
        if (!Plugin.Ready || State is not { } state) return Localization.instance.Localize("$vw_sync");
        int seconds = state.Count == 0 ? 0 : (int)Math.Max(0, state.Started + WorkshopAssets.Seconds(Kind) - Now);
        bool pad = ZInput.IsGamepadActive();
        if (hover != null && language == Loc.Revision && remaining == seconds && gamepad == pad) return hover;
        gamepad = pad;
        language = Loc.Revision;
        remaining = seconds;
        string text = WorkshopAssets.Token(Kind);
        var recipe = Selection(state);
        if (recipe != null)
        {
            text += "\n" + Loc.T("work.target", recipe.Product.m_itemData.m_shared.m_name, recipe.Amount);
            foreach (var (item, count) in recipe.Inputs)
                text += "  " + Loc.T("work.need", item.m_itemData.m_shared.m_name, count);
        }
        text += "\n" + (Kind switch
        {
            WorkKind.Kneader => Loc.T("work.flour", state.Count * 10, state.Capacity * 10),
            WorkKind.Fish => Loc.T("work.fish", state.Count, state.Capacity),
            _ => Loc.T("work.queue", state.Count, state.Capacity)
        });
        foreach (var entry in state.Delivered)
        {
            var raw = ObjectDB.instance.GetItemPrefab(entry.Key);
            if (raw && raw.TryGetComponent<ItemDrop>(out var item))
                text += "\n" + Loc.T("work.delivered", item.m_itemData.m_shared.m_name, entry.Value);
        }
        if (Recipes.Find(Kind, state.Head) is { } active)
            text += "\n" + Loc.T("work.busy", active.Product.m_itemData.m_shared.m_name, active.Amount, seconds);
        if (HasWheel && recipe == null) text += "\n" + Loc.T("work.select");
        else
        {
            text += "\n" + (state.Count == state.Capacity ? Loc.T("work.full") :
                Kind == WorkKind.Fish ? Loc.T("work.addFish") : Loc.T("work.add"));
            if (HasWheel) text += "\n" + Loc.T("work.switch", pad ? "$KEY_JoyRadial" : "$KEY_OpenRadial");
        }
        return hover = Localization.instance.Localize(text);
    }

    public bool Interact(Humanoid user, bool hold, bool alt)
    {
        if (!Plugin.Ready || user != Player.m_localPlayer || State is not { } state) return false;
        // Alternate Use belongs to the naming interaction, including on gamepad.
        if (HasWheel && alt) return false;
        if (HasWheel && Selection(state) == null)
        {
            if (!hold) RecipeWheel.Open(this, Player.m_localPlayer);
            return false;
        }
        if (hold && Time.time < nextUse) return false;
        nextUse = Time.time + .35f;
        return Feed(state, null);
    }

    public bool UseItem(Humanoid user, ItemDrop.ItemData item) =>
        Plugin.Ready && user == Player.m_localPlayer && item != null && State is { } state && Feed(state, item);

    internal void Choose(string id)
    {
        if (HasWheel && Plugin.Ready && Recipes.Known(Player.m_localPlayer, Recipes.Find(Kind, id)))
            FeedProtocol.Begin(this, true, id);
    }

    private bool Feed(WorkQueue state, ItemDrop.ItemData item)
    {
        if (state.Count >= state.Capacity) { Notify(Loc.T("work.full")); return false; }
        var recipe = Kind == WorkKind.Fish
            ? ManualInputs.Fish(Player.m_localPlayer.GetInventory(), item, Recipes.For(Kind))
            : Selection(state);
        if (recipe == null) { Notify(Kind == WorkKind.Fish ? Loc.T("work.chooseFish") : Loc.T("work.short")); return false; }
        return FeedProtocol.Begin(this, false, recipe.Id, item);
    }

    internal override void Commit(Player player, bool selecting, string id, int epoch, ItemDrop.ItemData preferred)
    {
        var z = Record;
        if (!CanWrite(z) || z.OwnerRevision != epoch || player != Player.m_localPlayer || player.IsDead() ||
            player.IsTeleporting() || !FeedProtocol.Near(player.transform.position, transform.position) ||
            !PrivateArea.CheckAccess(transform.position) || State is not { } state ||
            Recipes.Find(Kind, id) is not { } recipe) { Notify("$vw_denied"); return; }
        busy = true;
        try
        {
            Manual?.Invoke(this);
            if (selecting)
            {
                if (!HasWheel || !Recipes.Known(player, recipe)) return;
                if (id != state.Selected && !ReturnDelivered(state, z)) return;
                state.Selected = id;
                Save(z);
            }
            else
            {
                if (HasWheel && state.Selected != id) { Notify("$vw_busy"); return; }
                if (state.Count >= state.Capacity) { Notify(Loc.T("work.full")); return; }
                var inv = player.GetInventory();
                var missing = Missing(state, recipe);
                bool marked = false;
                if (missing.Inputs.Length > 0 && !ManualInputs.Take(inv, missing, preferred, out marked)) { Notify(Loc.T("work.short")); return; }
                state.Enqueue(id, marked | Consume(state, recipe), Now);
                Save(z);
                ManualInputs.Changed(inv);
                if (visuals && state.Count == 1) visuals.Show(true, 0f);
            }
            ZDOMan.instance.ForceSendZDO(z.m_uid);
            delay = 2;
            retry = Time.time + 1.5f;
        }
        finally { busy = false; }
    }

    private void Pulse()
    {
        if (!Plugin.Ready || State is not { } state) return;
        var z = Record;
        long now = Now;
        int seconds = WorkshopAssets.Seconds(Kind);
        bool owner = CanWrite(z);
        if (owner && state.Count > 0 && state.Output == 0 && Recipes.Find(Kind, state.Head) is { } recipe &&
            state.Advance(now, seconds, recipe.Amount)) Save(z);
        if (visuals) visuals.Show(state.Count > 0, Mathf.Clamp01((now - state.Started) / (float)seconds));
        if (!owner) { attempts = 0; return; }
        if (state.Output > 0)
        {
            var result = Recipes.Find(Kind, state.ProductRecipe);
            if (result == null) return;
            if (attempts < 2 && Schedule?.Invoke(this, true) == true) { attempts++; return; }
            Drop(result.Product, state.Output, state.Marked, z);
            state.Drain();
            Save(z);
        }
        attempts = 0;
        // Only prepay one automatic batch. Manual queues can fill all available slots.
        if (state.Count > 0 || Schedule == null || Time.time < retry || HasWheel && state.Selected.Length == 0) return;
        retry = Time.time + delay;
        delay = Math.Min(8, delay * 2);
        Schedule(this, false);
    }

    private static Offer OfferFor(WorkRecipe r) => (r.Product, r.Amount, r.Inputs, r.Quality);

    private static Offer[] One(WorkRecipe recipe)
    {
        if (!single.TryGetValue(recipe, out var offer)) single.Add(recipe, offer = new[] { OfferFor(recipe) });
        return offer;
    }

    internal void Service(Func<Component, Offer[], int, bool, (int Index, bool Marked)> exchange)
    {
        var z = Record;
        if (!CanWrite(z) || State is not { } state || state.Output == 0 && state.Count > 0) return;
        bool output = state.Output > 0;
        var recipe = output ? Recipes.Find(Kind, state.ProductRecipe) : Selection(state);
        IReadOnlyList<WorkRecipe> candidates = null;
        Offer[] offers;
        if (!output && Kind == WorkKind.Fish)
        {
            candidates = Recipes.For(Kind);
            if (candidates.Count == 0) return;
            if (fish == null)
            {
                fish = new Offer[candidates.Count];
                for (int i = 0; i < fish.Length; i++) fish[i] = OfferFor(candidates[i]);
            }
            offers = fish;
        }
        else
        {
            if (recipe == null) return;
            var missing = output ? recipe : Missing(state, recipe);
            offers = missing == recipe ? One(recipe) : new[] { OfferFor(missing) };
        }
        busy = true;
        try
        {
            var (index, marked) = exchange(this, offers, state.Output, state.Marked);
            if ((uint)index >= (uint)offers.Length) return;
            if (output) state.Drain();
            else
            {
                var chosen = candidates == null ? recipe : candidates[index];
                state.Enqueue(chosen.Id, marked | Consume(state, chosen), Now);
            }
            Save(z);
            if (!output && visuals) visuals.Show(true, 0f);
            attempts = 0;
            delay = 2;
            retry = 0;
        }
        finally { busy = false; }
    }

    private static WorkRecipe Missing(WorkQueue state, WorkRecipe recipe)
    {
        if (state.Delivered.Count == 0) return recipe;
        var missing = new List<(ItemDrop, int)>();
        foreach (var (item, amount) in recipe.Inputs)
        {
            int need = amount - state.Stored(item.gameObject.name);
            if (need > 0) missing.Add((item, need));
        }
        return new WorkRecipe(recipe.Id, recipe.Product, recipe.Amount, missing.ToArray(), recipe.Quality);
    }

    private static bool Consume(WorkQueue state, WorkRecipe recipe)
    {
        if (state.Delivered.Count == 0) return false;
        bool marked = state.DeliveryMarked;
        foreach (var (item, amount) in recipe.Inputs) state.Consume(item.gameObject.name, amount);
        return marked;
    }

    private bool ReturnDelivered(WorkQueue state, ZDO z)
    {
        if (state.Delivered.Count == 0) return true;
        foreach (var name in state.Delivered.Keys)
            if (!ObjectDB.instance.GetItemPrefab(name)) return false;
        foreach (var entry in state.Delivered)
            Drop(ObjectDB.instance.GetItemPrefab(entry.Key).GetComponent<ItemDrop>(), entry.Value, state.DeliveryMarked, z);
        state.Delivered.Clear();
        state.DeliveryMarked = false;
        return true;
    }

    private void Dismantle()
    {
        var z = Record;
        if (z == null || !z.IsOwner() || State is not { } state) return;
        destroyed = true;
        z.Set(Stock, new WorkQueue(Kind).Save());
        ReturnDelivered(state, z);
        if (state.Output > 0 && Recipes.Find(Kind, state.ProductRecipe) is { } result)
            Drop(result.Product, state.Output, state.Marked, z);
        foreach (var lot in state.Lots)
        {
            var recipe = Recipes.Find(Kind, lot.Id);
            if (recipe == null) continue;
            foreach (var (item, count) in recipe.Inputs)
                Drop(item, count * lot.Count, lot.Marked, z, recipe.Quality);
        }
    }
}
