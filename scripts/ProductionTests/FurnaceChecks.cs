using AllInOne;
using AllInOne.Stations;
using AllInOne.Storage;

static class MessageHud { public enum MessageType { Center } }
partial class Smelter
{
    public int GetQueueSize() => m_nview.Queued.Count;
    public bool IsItemAllowed(string prefab) => m_conversion.Any(r => r.m_from.gameObject.name == prefab);
    public object m_addOreSwitch => null;
    public int Replays;
    public void OnAddOre(object input, Player player, ItemDrop.ItemData item)
    {
        Replays++;
        bool accepted = false;
        if (CraftFromContainers.Smelter_OnAddOre_Patch.AllInOne_AddOre(this, player, ref item, m_nview, ref accepted, true))
            throw new Exception("Fill must finish in the owner prefix");
    }
}
record ZNetPeer(long m_uid, ZRpc m_rpc);
sealed class ZRpc
{
    public Queue<ZPackage> Messages = new();
    public void Invoke(string name, ZPackage packet) => Messages.Enqueue(packet);
    public bool IsConnected() => true;
}
static class PeerSession
{
    public static bool Current => true;
    public static readonly ZNetPeer Host = new(1, new()), Other = new(2, new()), Actor = new(42, new());
    public static ZNetPeer GetClient(ZRpc rpc) => rpc == Actor.m_rpc ? Actor : null;
    public static ZNetPeer GetClient(long owner) => owner == Other.m_uid ? Other : null;
}
sealed class PeerChannel<T>(string name, Action<ZRpc,ZPackage> receive) : Dictionary<ZRpc,T>
{
    public static Action<ZRpc,ZPackage> Receive;
    public void Activate()
    {
        if (name != NetworkProtocol.ManualOre) throw new Exception("Unexpected RPC");
        Receive = receive;
        TryAdd(PeerSession.Host.m_rpc, default);
        TryAdd(PeerSession.Actor.m_rpc, default);
        TryAdd(PeerSession.Other.m_rpc, default);
    }
}
namespace AllInOne
{
    static class StationRecipeMenu
    {
        public static bool Unlocked = true;
        public static ItemDrop Find(string id) => new() { m_itemData = new() { m_name = id } };
        public static bool Known(ItemDrop item) => Unlocked;
    }
    static partial class CraftFromContainers
    {
        static readonly BepInEx.Configuration.ConfigEntry<string> oreDisallowTypes = new("");
        static bool Take(Container box, UnityEngine.Vector3 center, string name, int count, ZDO record, string selected, string prefab)
        {
            if (count < 1 || !box.IsOwner() || record.GetString(SaveKeys.StationInput) != selected ||
                box.GetInventory().GetItem(name)?.m_dropPrefab?.name != prefab) return false;
            box.GetInventory().RemoveItem(name, count);
            return true;
        }
    }
}
internal static class FurnaceChecks
{
    internal static void Run(Action<bool, string> check)
    {
        Settings.Dedicated = false;
        var player = Player.Local = new Player();
        var furnace = new Smelter { m_maxOre = 4 };
        var view = furnace.m_nview;
        KeptItemChecks.Run(player, check);
        ItemDrop.ItemData Add(string name)
        {
            var item = new ItemDrop { gameObject = new() { name = name } };
            var data = item.m_itemData = new() { m_name = name, m_dropPrefab = item.gameObject, m_stack = 2 };
            furnace.m_conversion.Add(new() { m_from = item });
            player.GetInventory().m_inventory.Add(data);
            return data;
        }
        var iron = Add("IronScrap");
        var copper = Add("CopperOre");
        view.Set(SaveKeys.StationInput, "CopperOre");
        bool accepted = true;
        bool Native(ref ItemDrop.ItemData item) => CraftFromContainers.Smelter_OnAddOre_Patch
            .AllInOne_AddOre(furnace, player, ref item, view, ref accepted, true);
        ItemDrop.ItemData chosen = iron;
        check(Native(ref chosen) && chosen == iron && iron.m_stack == 2, "Explicit input was overridden.");
        chosen = null;
        KeptItems.Toggle(player, copper);
        check(Native(ref chosen) && chosen == iron, "Automatic selection picked protected copper.");
        chosen = copper;
        check(Native(ref chosen) && chosen == copper, "Explicit copper input was blocked.");
        KeptItems.Toggle(player, copper);
        chosen = null;
        StationRecipeMenu.Unlocked = false;
        check(Native(ref chosen) && chosen == iron, "Undiscovered preference blocked other carried inputs.");
        StationRecipeMenu.Unlocked = true;
        chosen = null;
        ManualOre.Tick();
        view.Owner = false;
        ZNetScene.instance.Prefab = new() { Component = furnace };
        check(!Native(ref chosen) && PeerSession.Other.m_rpc.Messages.Count == 1 && copper.m_stack == 2, "Spent before ownership.");
        PeerSession.Other.m_rpc.Messages.Clear();
        ManualOre.Reset();
        view.Owner = true;
        check(Native(ref chosen) && chosen == copper, "Single press did not prefer carried copper over iron.");
        check(CraftFromContainers.ManualInputs(furnace, "CopperOre").Select(i => i.gameObject.name)
            .SequenceEqual(["CopperOre", "IronScrap"]) && furnace.m_conversion[0].m_from.gameObject.name == "IronScrap",
            "Manual order mutated the automatic recipe list.");

        var near = new Container(1, 0);
        var far = new Container(2, 0);
        near.GetInventory().m_inventory = [iron.Clone()];
        far.GetInventory().m_inventory = [copper.Clone()];
        ContainerScanner.All.AddRange([near, far]);
        CraftFromContainers.HandlesOre = true;
        player.GetInventory().m_inventory.Remove(copper);
        chosen = null;
        check(Native(ref chosen) && chosen == iron && far.GetInventory().CountItems("CopperOre") == 2,
            "Chest copper took priority over carried iron.");
        player.GetInventory().m_inventory.Clear();
        chosen = null;
        check(!Native(ref chosen) && accepted && view.Queued.SequenceEqual(["CopperOre"]) &&
            far.GetInventory().CountItems("CopperOre") == 1 && near.GetInventory().CountItems("IronScrap") == 2,
            "Empty bag must prefer a farther box with copper.");
        far.View.Owner = false;
        check(!Native(ref chosen) && accepted && view.Queued.Last() == "IronScrap" &&
            far.GetInventory().CountItems("CopperOre") == 1, "Spent unowned copper or failed to use available iron.");
        far.View.Owner = true;
        view.Queued.Clear();

        CraftFromContainers.FillOre = true;
        player.GetInventory().m_inventory.AddRange([iron, copper]);
        check(!Native(ref chosen) && accepted && view.Queued.SequenceEqual(["CopperOre","CopperOre","IronScrap","IronScrap"]) &&
            player.Last == "production.recipe.mixed" && player.GetInventory().m_inventory.Count == 0,
            "Fill must prefer carried copper and fall back to carried iron.");
        check(!Native(ref chosen) && !accepted && player.Last == "$msg_itsfull", "Full furnace did not reject.");
        view.Queued.Clear();
        check(!Native(ref chosen) && accepted && view.Queued.SequenceEqual(["CopperOre", "IronScrap"]) &&
            near.GetInventory().CountItems("IronScrap") == 0 && far.GetInventory().CountItems("CopperOre") == 0,
            "Chest fill failed to order or debit both materials.");
        check(Native(ref chosen) && !accepted && chosen == null && view.Queued.Count == 2,
            "Empty sources must keep the native no-material message.");
        check(view.GetString(SaveKeys.StationInput) == "CopperOre" &&
            !StationState.MatchesInput(view.GetString(SaveKeys.StationInput), "IronScrap"), "Manual use relaxed automation.");
        check(!ManualOre.AllInOne_ValidateOre(furnace, 2) && ManualOre.AllInOne_ValidateOre(furnace, ZNet.GetUID()),
            "Only local owner may queue ore even with matching recipe.");
        CheckHandoffs(player, furnace, iron, check);
        CraftFromContainers.HandlesOre = CraftFromContainers.FillOre = false;
        ContainerScanner.All.Clear();
        Player.Local = null;
        Settings.Dedicated = true;
        Console.WriteLine("Manual ore, direct stack, known items, server handoff, ward, timeout, last slot and fill passed.");
    }

    static void CheckHandoffs(Player player, Smelter furnace, ItemDrop.ItemData ore, Action<bool,string> check)
    {
        var view = furnace.m_nview;
        furnace.m_conversion.RemoveAt(1);
        furnace.m_name = "$piece_charcoalkiln";
        furnace.m_maxOre = 1;
        view.Set(SaveKeys.StationInput, "");
        view.Queued.Clear();
        view.Owner = false;
        view.OtherOwner = 0;
        ore.m_stack = 2;
        player.GetInventory().m_inventory.Add(ore);
        ZDOMan.instance.Station = view;
        ZNet.instance.Server = false;
        ManualOre.Tick();
        void Ask()
        {
            bool ok = true;
            ItemDrop.ItemData item = null;
            check(!CraftFromContainers.Smelter_OnAddOre_Patch.AllInOne_AddOre(furnace, player, ref item, view, ref ok, true)
                && !ok && !view.IsOwner(), "Caller claimed or filled a remote furnace.");
        }
        void Handle()
        {
            ZNet.instance.Server = Settings.Dedicated = true;
            Player.Local = null;
            UnityEngine.Time.unscaledTime += 1;
            PeerChannel<float>.Receive(PeerSession.Actor.m_rpc, PeerSession.Host.m_rpc.Messages.Dequeue());
            ZNet.instance.Server = Settings.Dedicated = false;
            Player.Local = player;
            view.Owner = view.OtherOwner == ZNet.GetUID();
        }
        Ask(); Ask();
        check(PeerSession.Host.m_rpc.Messages.Count == 1 && ore.m_stack == 2, "Repeat click bypassed pending handoff.");
        check(!ManualOre.AllInOne_ValidateOre(furnace, 0), "Unowned kiln accepted raw RPC.");
        WorldAccess.Permit = false;
        Handle();
        check(!view.HasOwner(), "Unowned furnace assigned through ward.");
        WorldAccess.Permit = true;
        UnityEngine.Time.unscaledTime += 4;
        ManualOre.Tick();
        check(furnace.Replays == 0 && ore.m_stack == 2, "Timeout charged ore.");
        Ask();
        Handle();
        ManualOre.Tick(); ManualOre.Tick();
        check(furnace.Replays == 1 && view.Queued.Count == 1 && ore.m_stack == 1 &&
            !ManualOre.AllInOne_ValidateOre(furnace, ZNet.GetUID()), "Last slot filled twice or raw RPC bypassed capacity.");
        view.Queued.Clear();
        view.Owner = false;
        view.OtherOwner = 2;
        Ask();
        Handle();
        check(PeerSession.Other.m_rpc.Messages.Count == 1 && !view.IsOwner(), "Server stole an owned furnace.");
        ZNet.instance.ClientId = 2;
        view.Owner = true;
        view.Queued.Add("IronScrap"); // Another player filled the final slot before granting control.
        PeerChannel<float>.Receive(PeerSession.Host.m_rpc, PeerSession.Other.m_rpc.Messages.Dequeue());
        check(!view.Owner && view.OtherOwner == 42, "Owner did not hand off to the actual sender.");
        ZNet.instance.ClientId = 42;
        view.Owner = true;
        ManualOre.Tick();
        check(furnace.Replays == 2 && view.Queued.Count == 1 && ore.m_stack == 1, "Replayed fill ignored live capacity.");
        view.Queued.Clear();
        view.Owner = false;
        view.OtherOwner = 0;
        Ask();
        ++view.OwnerRevision;
        Handle();
        ManualOre.Tick();
        check(!view.HasOwner() && furnace.Replays == 2 && ore.m_stack == 1, "Stale owner revision survived handoff.");
        ManualOre.Reset();
        ZNet.instance.Server = true;
        ZNetScene.instance.Prefab = null;
        ZDOMan.instance.Station = null;
    }
}
