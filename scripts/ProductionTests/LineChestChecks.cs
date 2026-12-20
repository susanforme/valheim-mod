using AllInOne.Logistics;
using AllInOne.MultiUser;
using UnityEngine;

namespace AllInOne.Logistics
{
    static class LogisticsWorld
    {
        internal sealed class Box
        {
            internal readonly ZDO Record = new() { m_uid = new(82) };
            internal Container Live => null;
        }
        internal static void UpdateLive(Box box, Inventory copy) {}
        internal static void NotifyInventory(Box box) {}
    }
}

namespace AllInOne
{
    static partial class Production { internal const int Reserve = 1, FuelReserve = 1; }

    static class LinePorts
    {
        internal static bool Allowed(Component station, AutomationAction action) => true;
        internal static bool CanProduce(Component station, ZDO source, ItemDrop item) => true;
        internal readonly record struct Intake(int Held, int Limit)
        {
            internal bool IsFuel => true;
            internal static Intake Probe(Component station, ZDO source, ItemDrop item) => new(source.GetInt(8), 8);
            internal int Commit(Component station, ZDO source, ItemDrop item, int count, bool marked)
            {
                if (!source.IsOwner()) return 0;
                source.Set(8, Held + count);
                return count;
            }
        }
    }

    static partial class LineDispatch
    {
        private const int Output = 9;
        static string Destination(ZDO source) => LineCargo.Graph;
        static ItemDrop.ItemData Item(ItemDrop item, LineCargo.Lot lot) => item.m_itemData.Clone();

        internal static void CheckRemote(Action<bool,string> check)
        {
            var source = new ZDO { m_uid = new(81) };
            var box = new LogisticsWorld.Box();
            var plan = new LinePlan { Id=1, Name="Remote", Anchor=source.m_uid, Nodes=[source.m_uid, box.Record.m_uid],
                Links=[new(box.Record.m_uid, source.m_uid), new(source.m_uid, box.Record.m_uid)],
                Boxes=[new() { Id=box.Record.m_uid, Reserve=2, Item="Coal" }] };
            LineGraph.Replace([plan]);
            var coal = ObjectDB.instance.Coal;
            var saved = coal.Component;
            coal.Component = new ItemDrop { gameObject=coal, m_itemData = new() { m_name="Coal", m_dropPrefab=coal } };
            var furnace = new Smelter();
            bool Move(int count, bool commit, LineCargo.Lot offer = null, bool equipped = false, bool quest = false)
            {
                var inv = new Inventory { m_inventory=[new() { m_stack=count, m_name="Coal", m_dropPrefab=coal,
                    m_equipped=equipped, m_questItem=quest }] };
                return Transfer(furnace, source, box, inv, new(1,1), offer, commit);
            }
            int Remaining() => BitConverter.ToInt32(box.Record.GetByteArray(ZDOVars.s_items));
            check(Move(3,false) && source.GetInt(8)==0 && box.Record.GetByteArray(ZDOVars.s_items)==null, "Probe mutated stock");
            check(!Move(3,true,equipped:true) && !Move(3,true,quest:true) && source.GetInt(8)==0, "Protected stock was consumed");
            check(Move(3,true) && source.GetInt(8)==1 && Remaining()==2, "Remote debit and station intake disagreed");
            check(!Move(2,true) && source.GetInt(8)==1 && Remaining()==2, "Remote source reserve ignored");
            source.Owner=false;
            check(!Move(4,true) && Remaining()==2, "Lost station ownership consumed a remote stack");
            source.Owner=true;
            var cargo=new LineCargo();
            cargo.Add("Coal",3,false,LineCargo.Graph);
            source.Set(Output,cargo.Pack());
            box.Record.Owner=false;
            check(!Move(4,true) && !Move(49,true,cargo.Head) && Remaining()==2 && source.GetInt(8)==1 &&
                LineCargo.Read(source.GetByteArray(Output)).Head.Amount==3,
                "Lost chest ownership allowed a station debit or deposit.");
            box.Record.Owner=true;
            check(Move(49,true,cargo.Head) && Remaining()==50 && LineCargo.Read(source.GetByteArray(Output)).Head.Amount==2,
                "Partially filled destination removed the entire outbox");
            check(!Move(50,true,cargo.Head) && Move(0,true,cargo.Head) && Remaining()==2 &&
                !Move(0,true,cargo.Head) && Remaining()==2, "Full box, dispatch remainder or replay duplicated a stack");
            coal.Component=saved;
            LineGraph.Replace([]);
            Console.WriteLine("Headless line chest probe, reserve, atomic debit, refused intake, partial output and replay passed.");
        }
    }
}
