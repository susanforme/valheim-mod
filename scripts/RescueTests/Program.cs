using UnityEngine;
using static AllInOne.NetworkProtocol;

namespace AllInOne;

internal static partial class TeamRevival
{
    static long Now = 1000000;
    static bool blocked;
    static bool Reachable(Vector3 a, Vector3 b) => !blocked && WorldAccess.Within(a, b, 3);
    static readonly List<(long id, RescuePhase phase)> Events = new();
    static readonly Dictionary<ZRpc, Connection> Channel = new();
    static (long id, Vector3 position, int progress, long[] helpers) last;
    static void Apply(ZDOID character, long id, RescuePhase phase, long serial, int remaining,
        Vector3 position, int progress, List<long> helpers)
    {
        Events.Add((id, phase));
        last = (id, position, progress, helpers.ToArray());
    }

    static void ReadFromServer(ZNetPeer recipient)
    {
        var net = ZNet.instance;
        net.Server = recipient;
        try
        {
            foreach (var bytes in recipient.m_rpc.Inbox)
                ReceiveState(recipient.m_rpc, new ZPackage(bytes));
        }
        finally
        {
            net.Server = null;
            recipient.m_rpc.Inbox.Clear();
        }
    }

    static void Check(bool ok, string label)
    {
        if (!ok) throw new Exception(label);
    }

    static void Step(long ms = 200)
    {
        Now += ms;
        ServerTick();
    }

    static void Main()
    {
        try { Run(); }
        finally { Utils.Scratch.Delete(true); }
    }

    static void Run()
    {
        Check(RescueAim.Hit(3, .05f, 4) && !RescueAim.Hit(4, .01f, 3) &&
            !RescueAim.Hit(-1, 0, 4) && !RescueAim.Hit(2, .2f, 4), "crosshair distance, overlap and misses");
        var timer = new RescueTimer(0, 45000);
        timer.Hurry(0, true);
        timer.Advance(200, 10, 50);
        timer.Hurry(200, false);
        timer.Advance(1200, 10, 50);
        Check(timer.Deadline == 43200, "hurry release");
        timer.Hurry(1200, true);
        timer.Advance(2200, 10, 50);
        Check(timer.Deadline == 38250, "expired hurry lease");
        for (int ratio = 0; ratio <= 75; ratio++)
        {
            double expected = 0, increment = 1;
            for (int n = 0; n <= 100; n++)
            {
                Check(Math.Abs(RescueTimer.Speed(n, ratio) - expected) < 1e-10, "geometric contribution");
                expected += increment;
                increment *= ratio / 100d;
            }
        }
        timer.Pulse(2, new(2), 100, 2200);
        timer.Advance(2600, 10, 50);
        timer.Pulse(2, new(2), 100, 2600);
        timer.Pulse(3, new(3), 100, 2600);
        timer.Pulse(3, new(3), 100, 2600);
        timer.Advance(3000, 10, 50);
        Check(timer.Work == 1000, "late join or duplicate counted twice");
        Check(timer.Deadline - 3000 == 38250 - 2200, "multiple helpers paused bleedout more than once");
        timer.Stop(2);
        timer.Pulse(3, new(3), 100, 3000);
        timer.Advance(3400, 10, 50);
        Check(timer.Work == 1400, "progress on helper departure");
        timer.Advance(4000, 10, 50);
        Check(timer.Work == 0 && timer.Helpers.Count == 0, "last helper timed out");
        Check(timer.Deadline - 4000 == 38250 - 2200 - 450, "paused beyond the last valid hold");
        timer.Pulse(2, new(2), 100, timer.Deadline);
        Check(timer.Helpers.Count == 0, "hold after death");
        var urgent = new RescueTimer(0, 50);
        urgent.Hurry(0, true);
        urgent.Pulse(2, new(2), 100, 0);
        urgent.Hurry(0, true);
        urgent.Advance(400, 10, 50);
        Check(urgent.Deadline == 450 && urgent.Work == 400, "rescue must pause even accelerated bleedout");
        urgent.Stop(2);
        urgent.Advance(440, 10, 50);
        Check(urgent.Deadline == 450 && urgent.Work == 0, "stop must resume ordinary bleedout");
        var peers = ZNet.instance.GetPeers();
        var a = new ZNetPeer(1, 0);
        var b = new ZNetPeer(2, 2);
        var c = new ZNetPeer(3, 2);
        peers.Add(a);
        peers.Add(b);
        peers.Add(c);
        var observer = new ZNetPeer(4, 99);
        var far = new ZNetPeer(5, 101);
        var pvp = new ZNetPeer(6, 1);
        pvp.Data.Pvp = true;
        peers.Add(far);
        peers.Add(pvp);
        foreach (var peer in peers) Channel.Add(peer.m_rpc, new Connection());
        long attempt = 1;
        void Ask(ZNetPeer peer, RescueAction action, long serial = 0) =>
            Request(peer, peer.Data.m_uid, action, a.Id, action == RescueAction.Fall ? attempt : serial);

        Ask(a, RescueAction.Fall);
        Check(Down.Count == 0, "healthy fall");
        a.Data.Health = 0;
        Request(b, a.Data.m_uid, RescueAction.Fall, 1, 0);
        Check(Down.Count == 0, "forged actor");
        Ask(a, RescueAction.Fall);
        var fall = Down[1];
        Ask(a, RescueAction.Fall);
        Check(fall == Down[1], "duplicate lethal hit reset the clock");
        foreach (var peer in peers) peer.m_rpc.Inbox.Clear();
        Ask(b, RescueAction.Call, fall.Serial);
        Ask(a, RescueAction.Call, fall.Serial - 1);
        Check(peers.All(peer => peer.m_rpc.Inbox.Count == 0), "another player or stale attempt called for help");
        Ask(a, RescueAction.Call, fall.Serial);
        Ask(a, RescueAction.Call, fall.Serial);
        foreach (var peer in new[] { a, b, c })
        {
            Check(peer.m_rpc.Inbox.Count == 1, "caller and nearby allies should each hear one call");
            ReadFromServer(peer);
            Check(Events.Last() == (a.Id, RescuePhase.Call), "call lost its sender or phase");
        }
        Check(far.m_rpc.Inbox.Count == 0 && pvp.m_rpc.Inbox.Count == 0, "call outside audience");
        Now += 4999;
        Ask(a, RescueAction.Call, fall.Serial);
        Check(peers.All(peer => peer.m_rpc.Inbox.Count == 0), "early call bypassed cooldown");
        Now++;
        c.Position = new(101);
        Ask(a, RescueAction.Call, fall.Serial);
        Check(a.m_rpc.Inbox.Count == 1 && b.m_rpc.Inbox.Count == 1 && c.m_rpc.Inbox.Count == 0,
            "call cooldown or audience refresh between server ticks");
        c.Position = new(2);
        Ask(b, RescueAction.Hold, fall.Serial - 1);
        Check(fall.Timer.Helpers.Count == 0, "stale rescue");
        Ask(b, RescueAction.Hold, fall.Serial);
        Ask(c, RescueAction.Hold, fall.Serial);
        Check(fall.Timer.Helpers.Count == 2, "two distinct rescuers");
        blocked = true;
        Step();
        Check(fall.Timer.Helpers.Count == 0, "rescue through wall");
        blocked = false;
        RescueSettings.InterruptOnDamage.Value = true;
        Ask(b, RescueAction.Hold, fall.Serial);
        b.Data.Health -= 5;
        Step();
        Check(fall.Timer.Helpers.Count == 0, "damage did not interrupt");
        RescueSettings.InterruptOnDamage.Value = false;
        for (int i = 0; i < 14; i++)
        {
            Ask(b, RescueAction.Hold, fall.Serial);
            Ask(c, RescueAction.Hold, fall.Serial);
            if (i == 3)
            {
                peers.Add(observer);
                Channel.Add(observer.m_rpc, new Connection());
                a.Position = new(.5f);
            }
            if (i == 10) b.Data.Health -= 5;
            Step();
            if (i == 3)
            {
                Check(observer.m_rpc.Inbox.Count == 1 && far.m_rpc.Inbox.Count == 0 && pvp.m_rpc.Inbox.Count == 0,
                    "position sent to wrong audience");
                ReadFromServer(observer);
                Check(last.position == a.Position && last.id == 1 && last.progress == 30 &&
                    last.helpers.SequenceEqual(new long[] { 2, 3 }), "late observer did not receive rescue details");
                peers.Remove(observer);
                a.Position = new(0);
            }
            if (i < 13) Check(Down.ContainsKey(1), "premature rescue");
        }
        Ask(b, RescueAction.Hold, fall.Serial);
        ReadFromServer(a);
        Check(!Down.ContainsKey(1) && Events.Count(e => e.phase == RescuePhase.Revived) == 1, "one rescue");
        Check(Wounds[1] == Now + 30000, "wound expiry");
        Ask(a, RescueAction.Fall);
        Check(a.m_rpc.Inbox.Count == 0 && Down.Count == 0, "delayed retry killed a revived player");
        ResetServer();
        ++attempt;
        Ask(a, RescueAction.Fall);
        ReadFromServer(a);
        Check(Events.Last().phase == RescuePhase.Dead, "second lethal hit while wounded");
        Step(31000);
        ++attempt;
        Ask(a, RescueAction.Fall);
        long end = Down[1].Timer.Deadline;
        long stale = Down[1].Serial;
        Ask(b, RescueAction.Hold, stale);
        Step();
        Check(Down[1].Timer.Work > 0, "no work before reconnect");
        end += 200;
        a.Data.m_uid = new(10);
        Ask(a, RescueAction.Sync);
        Ask(b, RescueAction.Hold, stale);
        Check(Down[1].Serial != stale && Down[1].Timer.Work == 0 && Down[1].Timer.Helpers.Count == 0 &&
            Down[1].Timer.Deadline == end, "replacement character inherited old holds or reset bleedout");
        peers.Remove(a);
        ResetServer();
        Step(1000);
        a.Data.m_uid = new(11);
        peers.Add(a);
        Ask(a, RescueAction.Sync);
        Check(Down[1].Timer.Deadline == end, "reconnect reset deadline");
        b.Data.Health = c.Data.Health = 0;
        Step();
        Step(1600);
        ReadFromServer(a);
        Check(Events.Last().phase == RescuePhase.Dead, "party wipe");
        a.Data.Dead = true;
        Ask(a, RescueAction.Died);
        Check(!Down.ContainsKey(1), "death did not clear ledger");
        a.Data.Dead = false;
        b.Data.Health = 100;
        b.Position = new(101);
        ++attempt;
        Ask(a, RescueAction.Fall);
        Check(!Down.ContainsKey(1), "distant teammate");
        b.Position = new(1);
        b.Data.Pvp = true;
        ++attempt;
        Ask(a, RescueAction.Fall);
        Check(!Down.ContainsKey(1), "PvP rescue");
        b.Data.Pvp = false;
        ++attempt;
        Ask(a, RescueAction.Fall);
        RescueSettings.TeamRescue.Value = false;
        Step();
        ReadFromServer(a);
        Check(Events.Last().phase == RescuePhase.Dead, "server disabled rescue");
        Console.WriteLine("Rescue authority, damage policy, simultaneous holds, wounds, persistence, PvP and team wipe passed.");
    }
}
