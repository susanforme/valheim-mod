using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Valheim.UI;

namespace ValheimWorks;

// Reuse the HUD's controls, cursor capture, input blocking and radial animations.
// The wheel is a single client component. No per-station canvas or idle Update.
public sealed class RecipeWheel : MonoBehaviour, IRadialConfig
{
    // RadialBase initializes controls, history and death handling only for an
    // OpenRadialConfig. Redirect that entry to our own page, leaving HUD defaults alone.
    private sealed class Entry : OpenRadialConfig, IRadialConfig
    {
        string IRadialConfig.LocalizedName => Loc.T("wheel.title");

        void IRadialConfig.InitRadialConfig(RadialBase radial)
        {
            radial.OnInteractionDelay = PlayerController.SetTakeInputDelay;
            radial.ShouldAnimateIn = true;
            radial.Open(instance);
        }
    }

    private sealed class Label(string text, Sprite icon) : IRadialConfig
    {
        public string LocalizedName => text;
        public Sprite Sprite => icon;
        public void InitRadialConfig(RadialBase radial) { } // GroupElement reads the label and icon only.
    }

    private static RecipeWheel instance;
    private readonly List<WorkRecipe> choices = new();
    private Entry entry;
    private RadialBase menu;
    private WorkshopStation target;
    private Player actor;
    private int page, perPage;

    string IRadialConfig.LocalizedName => Loc.T("wheel.title");
    Sprite IRadialConfig.Sprite => null;

    private void Awake()
    {
        instance = this;
        enabled = false;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            Reset();
            instance = null;
        }
        if (entry) Destroy(entry);
    }

    internal static void Open(WorkshopStation station, Player player)
    {
        if (!instance || !station || !player || player != Player.m_localPlayer || !Plugin.Ready ||
            station.Kind is not (WorkKind.Kettle or WorkKind.Prep) || !Hud.instance ||
            !Hud.instance.m_radialMenu || Hud.InRadial() || !RadialData.SO) return;
        instance.Show(station, player);
    }

    private void Show(WorkshopStation station, Player player)
    {
        choices.Clear();
        int selected = 0;
        string active = station.SelectedId;
        foreach (var recipe in Recipes.For(station.Kind))
        {
            if (!Recipes.Known(player, recipe)) continue;
            if (recipe.Id == active) selected = choices.Count;
            choices.Add(recipe);
        }
        if (choices.Count == 0)
        {
            player.Message(MessageHud.MessageType.Center, Loc.T("wheel.empty"));
            return;
        }
        target = station;
        actor = player;
        menu = Hud.instance.m_radialMenu;
        // Reserve the native Back slot plus a wrap-around Next slot.
        perPage = Mathf.Max(1, RadialData.SO.MaxElementsRange[0] - 2);
        page = selected / perPage;
        if (!entry) entry = ScriptableObject.CreateInstance<Entry>();
        // The vanilla player normally rearms CanOpen only on a dedicated radial key press.
        menu.CanOpen = true;
        menu.Open(entry);
        if (!menu.Active || !ReferenceEquals(menu.CurrentConfig, this))
        {
            player.Message(MessageHud.MessageType.Center, Loc.T("wheel.unavailable"));
            Reset();
            return;
        }
        // A controller can bind Use and radial confirmation to the same button.
        var confirm = menu.GetConfirm;
        bool waiting = true;
        menu.GetConfirm = () =>
        {
            if (!waiting) return confirm();
            waiting = ZInput.GetButton("JoyRadialInteract") || ZInput.GetButton("Use") || ZInput.GetButton("JoyUse");
            return false;
        };
        enabled = true;
    }

    void IRadialConfig.InitRadialConfig(RadialBase radial)
    {
        if (!Valid()) { radial.QueuedClose(); return; }
        var elements = new List<RadialMenuElement>(perPage + 2);
        var back = Instantiate(RadialData.SO.BackElement);
        // BackElement.Init hardcodes an English caption. Retain its native icon
        // and navigation, but use the game's own translated Cancel label.
        if (back.Icon && back.Icon.sprite)
        {
            var cancel = Localization.instance.Localize("$menu_cancel");
            ((GroupElement)back).Init(new Label(cancel, back.Icon.sprite), null, radial);
            back.Interact = () => { radial.Back(); return true; };
        }
        else back.Init(radial);
        elements.Add(back);
        int start = page * perPage;
        int end = Mathf.Min(start + perPage, choices.Count);
        string active = target.SelectedId;
        for (int i = start; i < end; i++)
        {
            var recipe = choices[i];
            var label = new Label(Describe(recipe, recipe.Id == active), recipe.Product.m_itemData.GetIcon());
            var item = Instantiate(RadialData.SO.GroupElement);
            item.Init(label, null, radial);
            item.Interact = () =>
            {
                if (Valid() && Recipes.Known(actor, recipe)) target.Choose(recipe.Id);
                return true;
            };
            item.CloseOnInteract = static () => true;
            elements.Add(item);
        }
        if (choices.Count > perPage)
        {
            int pages = (choices.Count + perPage - 1) / perPage;
            var next = Instantiate(RadialData.SO.GroupElement);
            var icon = target.GetComponent<Piece>().m_icon;
            next.Init(new Label(Loc.T("wheel.next", page + 1, pages), icon), null, radial);
            next.Interact = () =>
            {
                page = (page + 1) % pages;
                radial.StartItemIndex = 0;
                radial.QueuedOpen(this);
                return true;
            };
            elements.Add(next);
        }
        radial.StartItemIndex = 0;
        radial.ConstructRadial(elements);
    }

    private static string Describe(WorkRecipe recipe, bool selected)
    {
        static string Quantity(ItemDrop item, int amount) =>
            Loc.T("wheel.quantity", Localization.instance.Localize(item.m_itemData.m_shared.m_name), amount);

        string product = Quantity(recipe.Product, recipe.Amount);
        var text = new StringBuilder(selected ? Loc.T("wheel.current", product) : product);
        text.Append("\n<size=65%>");
        for (int i = 0; i < recipe.Inputs.Length; i++)
        {
            var (item, count) = recipe.Inputs[i];
            if (i > 0) text.Append(i % 2 == 0 ? "\n" : "  ");
            text.Append(Quantity(item, count));
        }
        return text.Append("</size>").ToString();
    }

    private bool Valid() => Plugin.Ready && actor && actor == Player.m_localPlayer && !actor.IsDead() &&
        !actor.IsTeleporting() && target && (actor.transform.position - target.transform.position).sqrMagnitude <= 36f;

    private void Update()
    {
        if (!menu || !menu.Active || !ReferenceEquals(menu.CurrentConfig, this) || !Valid()) Reset();
    }

    internal static void Reset()
    {
        if (!instance) return;
        var radial = instance.menu;
        if (radial && radial.Active && ReferenceEquals(radial.CurrentConfig, instance)) radial.QueuedClose();
        instance.enabled = false;
        instance.menu = null;
        instance.actor = null;
        instance.target = null;
        instance.choices.Clear();
    }
}
