using System;
using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Managers;
using UnityEngine;

namespace ValheimWorks;

// A manual device, with no CraftingStation, queue or input/output containers.
public sealed class RepairBench : WorkDevice, Hoverable, Interactable
{
    private const string Prefab = "VW_RepairBench", Impact = "VW_RepairImpact_v1";
    internal static readonly int Hash = Prefab.GetStableHashCode();
    private static Piece piece;
    private static Player menuPlayer;
    private ZNetView view;
    private RepairVisuals visuals;
    private float nextImpact;
    internal override ZDO Record => view && view.IsValid() ? view.GetZDO() : null;

    // These members are private in the installed game. Resolve once on clients.
    private static class Menu
    {
        internal static readonly AccessTools.FieldRef<Player, bool> Loading =
            AccessTools.FieldRefAccess<Player, bool>("m_isLoading");
        internal static readonly Action<Player> Learn = AccessTools.MethodDelegate<Action<Player>>(
            AccessTools.Method(typeof(Player), "UpdateKnownRecipesList", Type.EmptyTypes));
        internal static readonly Action<Player> Rebuild = AccessTools.MethodDelegate<Action<Player>>(
            AccessTools.Method(typeof(Player), "UpdateAvailablePiecesList", Type.EmptyTypes));
    }

    internal static void Register()
    {
        var reference = PrefabManager.Instance.GetPrefab("piece_workbench");
        var root = Assets.CreatePiece(Prefab, reference);
        root.AddComponent<RepairBench>();
        var body = Assets.Body(root, new DeviceFootprint(2, 1), .88f);
        Assets.Box(body, new Vector3(-.401f, 1.07f, .105f), new Vector3(1.006f, .38f, .4f));
        Assets.Box(body, new Vector3(.535f, 1.231f, 0), new Vector3(.67f, .702f, .49f));
        Assets.AddPiece(root, reference, "$vw_repair", "$vw_repair_desc", "repair.png",
            () => RepairVisuals.Build(root), new RequirementConfig("Wood", 10, 0, true),
            new RequirementConfig("Stone", 5, 0, true));
        piece = root.GetComponent<Piece>();
        piece.m_enabled = Plugin.RepairEnabled;
    }

    internal static void Refresh()
    {
        if (!piece) return;
        bool active = Plugin.RepairEnabled;
        bool changed = piece.m_enabled != active;
        piece.m_enabled = active;
        if (GUIManager.IsHeadless()) return;
        var player = Player.m_localPlayer;
        if (!Plugin.Ready || !player || !ZoneSystem.instance || Menu.Loading(player)) { menuPlayer = null; return; }
        if (!changed && menuPlayer == player) return;
        menuPlayer = player;
        Menu.Learn(player);
        if (player.InPlaceMode()) Menu.Rebuild(player);
    }

    private void Start()
    {
        view = GetComponent<ZNetView>();
        if (Record == null) return;
        visuals = GetComponent<RepairVisuals>();
        view.Register<int>(Impact, OnImpact);
    }

    private void OnDestroy() => FeedProtocol.Forget(this);
    public float GetHoverOffset() => 0;
    public string GetHoverName() => Localization.instance.Localize("$vw_repair");
    public string GetHoverText() => Localization.instance.Localize(!Plugin.Ready ? "$vw_sync" :
        Plugin.RepairEnabled ? Loc.T("repair.prompt") : Loc.T("repair.disabled"));
    public bool UseItem(Humanoid user, ItemDrop.ItemData item) => false;

    public bool Interact(Humanoid user, bool hold, bool alt)
    {
        if (hold || !user || user != Player.m_localPlayer || !user.IsOwner() || user.IsDead()) return false;
        if (!Plugin.RepairEnabled) { Notify(!Plugin.Ready ? "$vw_sync" : Loc.T("repair.disabled")); return false; }
        return FeedProtocol.Begin(this, false, Prefab);
    }

    internal override void Commit(Player player, bool option, string recipe, int epoch, ItemDrop.ItemData preferred)
    {
        if (!Plugin.RepairEnabled || recipe != Prefab || !player || player != Player.m_localPlayer ||
            !player.IsOwner() || player.IsDead() || player.IsTeleporting() || !(player.GetHealth() > 0) ||
            Record is not { } z || !z.IsOwner() || z.OwnerRevision != epoch || z.GetPrefab() != Hash ||
            !(z.GetFloat(ZDOVars.s_health, 1) > 0) || !FeedProtocol.Near(player.transform.position, z.GetPosition()) ||
            !PrivateArea.CheckAccess(z.GetPosition())) { Notify("$vw_denied"); return; }
        int count = RepairItems.All(player);
        if (count == 0) { Notify(Loc.T("repair.none")); return; }
        Notify(Loc.T("repair.done", count));
        // Local feedback is immediate. The echo is only for nearby observers.
        if (visuals) visuals.Strike();
        view.InvokeRPC(ZNetView.Everybody, Impact, epoch);
    }

    private void OnImpact(long sender, int epoch)
    {
        if (!visuals || !Plugin.RepairEnabled || sender == ZNet.GetUID() || Time.unscaledTime < nextImpact ||
            Record is not { } z || z.GetOwner() != sender || z.OwnerRevision != epoch) return;
        nextImpact = Time.unscaledTime + .15f;
        visuals.Strike();
    }
}
