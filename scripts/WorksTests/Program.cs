using System.Reflection;
using UnityEngine;
using ValheimWorks;

static void Check(bool ok,string message)
{
    if (!ok) throw new Exception(message);
}

PlacementChecks.Run();
StationGroundChecks.Run();
var net = ZNet.instance;
var station = new Foundry();
var stationRecord = station.Record;
var register = typeof(FeedProtocol).GetMethod("ValheimWorks_Register",BindingFlags.Static|BindingFlags.NonPublic);
foreach (var peer in net.Peers) register.Invoke(null,[net,peer]);
Check(FeedProtocol.Begin(station,false,null) && station.Commits == 1, "Host must commit once.");
ZNet.Local = 2;
register.Invoke(null,[net,net.Server]);
var client = net.Server.m_rpc;
var server = net.Peers[0].m_rpc;
var owner = net.Peers[1].m_rpc;
void Request()
{
    ZNet.Local = 2;
    Time.unscaledTime += 1;
    Check(FeedProtocol.Begin(station,false,null), "No request.");
    ZNet.Local = 1;
    server.Deliver(client.Sent);
    ZNet.Local = 2;
    client.Deliver(server.Sent);
    station.Pending.MoveNext();
}

Plugin.Ready = false;
Check(!FeedProtocol.Begin(station,false,null), "Accepted before rule sync.");
Plugin.Ready = true;
WardRules.Access = false;
Request();
WardRules.Access = true;
net.Peers[0].m_playerID = 99;
Request();
net.Peers[0].m_playerID = 42;
ZDOMan.instance.Character.Position = new Vector3(7);
Request();
ZDOMan.instance.Character.Position = default;
Check(station.Commits == 1 && stationRecord.GetOwner() == 1, "Access checks failed.");
Request();
Check(station.Commits == 2 && stationRecord.GetOwner() == 2, "No transfer from server.");
client.Deliver(server.Sent);
station.Pending.MoveNext();
Check(station.Commits == 2, "Duplicate reply.");

stationRecord.SetOwner(3);
Request();
Check(station.Commits == 2 && station.Pending.MoveNext(), "Credited before ownership.");
ZNet.Local = 3;
client.Deliver(owner.Sent);
ZNet.Local = 2;
station.Pending.MoveNext();
Check(station.Commits == 3 && stationRecord.GetOwner() == 2, "Remote handoff failed.");
stationRecord.SetOwner(3);
ZNet.Local = 3;
client.Deliver(owner.Sent);
Check(stationRecord.GetOwner() == 3, "Stale handoff replay.");
Request();
stationRecord.SetOwner(2);
stationRecord.SetOwner(3);
stationRecord.SetOwner(2);
Time.unscaledTime += 4;
station.Pending.MoveNext();
Check(station.Commits == 3, "Expired epoch credited.");
stationRecord.SetOwner(3);
Request();
FeedProtocol.Reset();
stationRecord.SetOwner(2);
client.Deliver(server.Sent);
station.Pending.MoveNext();
Check(station.Commits == 3, "Late reply crossed sessions.");
Console.WriteLine("Offline foundry permit, host, identity, ward, range, ownership, replay and session checks passed.");

var staged = new WorkQueue(WorkKind.Prep) { Selected = "pie" };
Check(staged.Receive("Flour", 10, 7, true) == 7 && staged.Count == 0 && staged.Stored("Flour") == 7,
    "Partial recipe charged prematurely.");
var raw = staged.Save();
for (int cut = 0; cut < raw.Length; ++cut)
    Check(WorkQueue.Read(WorkKind.Prep, raw[..cut]) == null, "Truncated delivery loaded.");
staged = WorkQueue.Read(WorkKind.Prep, raw);
Check(staged.DeliveryMarked && staged.Receive("Flour", 10, 200, false) == 193 &&
    staged.Receive("Flour", 10, 1, false) == 0, "Staged stock over capacity.");
for (int i = 0; i < 20; i++)
{
    Check(staged.Enqueue("pie", staged.DeliveryMarked, 100), "Paid batch did not fit.");
    staged.Consume("Flour", 10);
    Check(staged.Stored("Flour") + staged.Count * 10 == 200, "Lost or duplicated staged ingredients.");
    staged = WorkQueue.Read(WorkKind.Prep, staged.Save());
}
Check(!staged.DeliveryMarked && staged.Lots[0].Marked && staged.Save()[0] == 1, "Legacy lot format or mark lost.");

var batch = new WorkQueue(WorkKind.Prep) { Selected = "pie" };
Check(batch.Enqueue("pie",false,500) && batch.Enqueue("pie",true,501), "Failed to load identical recipes.");
batch.Selected = "platter";
Check(batch.Enqueue("platter",false,502), "Mixed queue rejected.");
batch = WorkQueue.Read(WorkKind.Prep,batch.Save());
Check(batch.Selected == "platter" && batch.Head == "pie" && batch.Count == 3, "New selection rewrote an existing order.");
Check(!batch.Advance(507,8,2) && batch.Advance(560,8,2) && batch.Marked && batch.Output == 4 &&
    batch.Head == "platter" && batch.Started == 516, "Incorrect catch-up or merged different orders.");
Check(!batch.Advance(560,8,3), "Undelivered output was overwritten.");
batch = WorkQueue.Read(WorkKind.Prep,batch.Save());
Check(batch.ProductRecipe == "pie" && batch.Output == 4 && batch.Marked, "Lost pending output on reload.");
batch.Drain();
Check(batch.Advance(560,8,3) && batch.Output == 3 && !batch.Marked && batch.Count == 0, "Catch-up missed next product.");
var bytes = batch.Save();
for (int i=0;i<bytes.Length;++i)
    Check(WorkQueue.Read(WorkKind.Prep,bytes[..i]) == null, "Truncated state accepted.");

var rng = new Random(541);
foreach (var kind in Enum.GetValues<WorkKind>())
{
    batch = new WorkQueue(kind);
    int capacity = kind is WorkKind.Fish or WorkKind.Prep ? 20 : 10;
    int paid = 0, delivered = 0;
    long now = 30;
    int Yield(string id) => id == "Fish1@1" ? 1 : 4;
    for (int step = 0; step < 10000; ++step)
    {
        string id = rng.Next(2) == 0 ? "Fish1@1" : "Fish2@3";
        bool space = batch.Count < capacity;
        Check(batch.Enqueue(id,false,now) == space, "Input capacity mismatch.");
        if (space) paid += Yield(id);
        now += rng.Next(14);
        batch.Advance(now,10,Yield(batch.Head));
        if (rng.Next(3) == 0) { delivered += batch.Output; batch.Drain(); }
        batch = WorkQueue.Read(kind,batch.Save());
        Check(paid == delivered + batch.Output + batch.Lots.Sum(l => l.Count * Yield(l.Id)), "Queue conservation.");
    }
}
net.Peers[0].m_playerID = 42;
ZDOMan.instance.Furnace = new ZDO(9,1);
Time.unscaledTime += 10;
Check(FeedProtocol.Begin(station,false,"bad"), "Failed to send recipe intent.");
ZNet.Local = 1;
server.Deliver(client.Sent);
ZNet.Local = 2;
client.Deliver(server.Sent);
station.Pending.MoveNext();
Check(station.Commits == 3 && station.Record.GetOwner() == 1, "Accepted an unrelated recipe.");
Time.unscaledTime += 1;
Check(FeedProtocol.Begin(station,true,"bread"), "Selection permit.");
ZNet.Local = 1;
server.Deliver(client.Sent);
ZNet.Local = 2;
client.Deliver(server.Sent);
station.Pending.MoveNext();
Check(station.Commits == 4, "Authorized workshop selection did not commit.");
var bench = new RepairBench();
ZDOMan.instance.Furnace = new ZDO(RepairBench.Hash,1);
void TryRepair(bool enabled, string intent, int expected)
{
    Time.unscaledTime += 1;
    Plugin.RepairEnabled = true;
    Check(FeedProtocol.Begin(bench,false,intent), "Missing repair request.");
    ZNet.Local = 1;
    Plugin.RepairEnabled = enabled;
    server.Deliver(client.Sent);
    ZNet.Local = 2;
    Plugin.RepairEnabled = true;
    client.Deliver(server.Sent);
    client.Deliver(server.Sent);
    bench.Pending.MoveNext();
    Check(bench.Commits == expected, "Unexpected repair permit or duplicate response.");
}
TryRepair(false, "VW_RepairBench", 0);
TryRepair(true, "bread", 0);
WardRules.Access = false;
TryRepair(true, "VW_RepairBench", 0);
WardRules.Access = true;
TryRepair(true, "VW_RepairBench", 1);
Console.WriteLine("Repair bench permission, server disable, ownership transfer and duplicate response passed.");
Console.WriteLine("Workshop queue, ownership, capacity, outstanding output and 40,000 random save/load steps passed.");
