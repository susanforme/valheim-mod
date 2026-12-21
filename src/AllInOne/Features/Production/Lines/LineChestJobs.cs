using System;
using AllInOne.Logistics;
using AllInOne.MultiUser;
using UnityEngine;

namespace AllInOne;

internal static partial class LineDispatch
{
    // An assigned chest can be outside the owner's loaded scene, even in a
    // single-player world. The client asks only to service its station. Resolve
    // directions, item, quantity and permissions again from server records.
    private static bool RemoteOutput(ZDOID id)
    {
        foreach (var target in LineGraph.Targets(id))
        {
            if (!LineGraph.IsBox(target) || !LineBoxes.CanRequest(id, target, true, true)) continue;
            var box = ContainerScanner.Resolve(target);
            if (!box || Settings.Dedicated && !box.m_nview.IsOwner()) return true;
        }
        return false;
    }

    private static bool Accessible(ZDO station, LogisticsWorld.Box box, bool deposit, BaseCoverage area)
    {
        if (box == null || box.Cargo || !box.Idle || box.Record.GetFloat(ZDOVars.s_health, 1f) <= 0 ||
            ChestAuthority.InFlight(box.Record.m_uid) || !SameBase(station, box.Record, area) || !area.Contains(box.Position) ||
            !LineBoxes.CanRequest(station.m_uid, box.Record.m_uid, deposit, true) ||
            !Permitted(station, box.Record)) return false;
        // Idle checks both the live and replicated player-use flags. IsInUse()
        // also reports our own logistics lease while CommitBox is running.
        long user = station.GetLong(ZDOVars.s_creator);
        return box.CanAccess(user) && WorldAccess.CanChange(box.Position, user);
    }

    private static bool StartBoxJob(ZDO source, Component station, LineCargo.Lot output)
    {
        bool deposit = output != null;
        var ids = LineBoxes.At(source.m_uid);
        if (ids.Count == 0) return false;
        var route = Routes(source.m_uid);
        if (!deposit)
        {
            if (Time.unscaledTime < route.NextSupply) return false;
            route.NextSupply = Time.unscaledTime + .5f;
            if (source.IsOwner() && !SimulationReady(source)) return false;
        }
        var area = BaseDetection.MembershipAt(source.GetPosition());
        if (!area.Inside) return false;
        int start = deposit ? route.NextOutput : route.NextBox;
        int reads = 0, scanned = 0;
        int count = deposit ? ids.Count - start : ids.Count;
        for (int i = 0; i < count; ++i)
        {
            int index = (start + i) % ids.Count;
            // Continue next poll before falling back to a ground drop. Do not
            // scan an entire large line in a single RPC or automation tick.
            if (++scanned > 16 || reads >= 4)
            {
                if (deposit) route.NextOutput = index;
                else route.NextBox = index;
                return deposit;
            }
            var id = ids[index];
            if (!LineBoxes.CanRequest(source.m_uid, id, deposit, true)) continue;
            var box = LogisticsWorld.FindBox(id);
            if (!Accessible(source, box, deposit, area)) continue;
            if (!ResourceTurn.CanAutomate(box.Record))
            {
                // An in-flight supply lease will release this chest. Retry
                // the same destination before marking the lot for fallback.
                if (!deposit || !LogisticsModule.Reserved(box.Record)) continue;
                route.NextOutput = index;
                return true;
            }
            reads++;
            try
            {
                var inventory = LogisticsWorld.ReadInventory(box, out var size);
                if (inventory == null || !Transfer(station, source, box, inventory, size, output, false)) continue;
            }
            catch (Exception error)
            {
                AllInOnePlugin.Log.LogDebug("Unreadable line chest: " + error.Message);
                continue;
            }
            if (deposit) route.NextOutput = 0;
            else route.NextBox = (index + 1) % ids.Count;
            serial = Math.Max(serial + 1, DateTime.UtcNow.Ticks);
            var job = new Job(source, null, serial, output, 0, 0) { Box = box, BoxId = id };
            if (!Available(job.Source)) return false;
            Jobs.Add(job);
            Acquire(job.Source, job.Stamp, !deposit);
            return true;
        }
        if (deposit) route.NextOutput = 0;
        return false;
    }

    // Hold the station until the existing warehouse lease has committed or
    // timed out. Ordinary warehouse and player requests retain priority.
    private static bool ScheduleBox(Job job)
    {
        var lease = job.Source;
        var box = job.Box;
        var id = job.BoxId;
        if (job.Version != LineGraph.Version || !LineSettings.Active || !LineNetwork.Ready ||
            !ResourceTurn.CanAutomate(box.Record) || box.Record.m_uid != id || !lease.Record.IsOwner()) return false;
        return LogisticsAuthority.ScheduleAutomation(box, CommitBox, _ => lease.Return(job.Stamp));

        bool CommitBox()
        {
            var source = lease.Record;
            if (!LineSettings.Active || !LineNetwork.Ready || job.Version != LineGraph.Version ||
                !lease.Current(job.Stamp) || !source.IsOwner() || !ResourceTurn.CanAutomate(source) ||
                StationState.Paused(source) || !box.Record.IsValid() || box.Record.m_uid != id || !box.Record.IsOwner() ||
                !Accessible(source, box, job.Offered != null, BaseDetection.MembershipAt(source.GetPosition()))) return false;
            var station = LinePorts.Station(source);
            if (!station || job.Offered == null && ZNetScene.instance.FindInstance(source.m_uid) && !SimulationReady(source))
                return false;
            var copy = LogisticsWorld.ReadInventory(box, out var size, material: true);
            return copy != null && Transfer(station, source, box, copy, size, job.Offered, true);
        }
    }
}
