using AllInOne;
using UnityEngine;

var failures = new List<string>();
void Check(bool ok, string label)
{
    if (!ok) failures.Add(label);
}
var peer = ZNet.instance.Peer;
var character = ZDOMan.instance.Character;
bool Resolve() => WorldAccess.PlayerFor(9, out _, out _, out _);
Check(WorldAccess.PlayerFor(9, out var id, out _, out var author) && id == 42 && author == "2", "valid actor");
Check(WorldAccess.RemotePlayer(peer, out var remoteId, out var origin, out var resolved) &&
    remoteId == id && resolved == character && origin.x == character.Position.x, "same validated actor and character");
Check(!WorldAccess.RemotePlayer(new ZNetPeer(), out _, out _, out _), "different connection reused actor UID");
ZNet.instance.Server = false;
Check(!WorldAccess.RemotePlayer(peer, out _, out _, out _), "client cannot authorize remote actors");
Check(WorldAccess.HostCharacter(9, 42, out _) && !WorldAccess.HostCharacter(9, 43, out _) &&
    !WorldAccess.HostCharacter(10, 42, out _), "client chest owner must match both host and character");
character.Health = 0;
Check(!WorldAccess.HostCharacter(9, 42, out _), "downed host cannot use a chest");
character.Health = 10;
ZNet.instance.Server = true;
peer.m_playerID = 51;
Check(!WorldAccess.RemotePlayer(peer, out _, out _, out var denied) && denied == null, "invalid actor leaked character");
Check(!Resolve(), "peer ID differs from character identity");
peer.m_playerID = 42;
character.Id = 0;
Check(!Resolve(), "missing character identity");
character.Id = 42;
character.Health = float.NaN;
Check(!Resolve(), "non-finite health");
Check(!WorldAccess.RescueCharacter(peer, out _, out _, out _), "non-finite rescue health");
character.Health = 0;
Check(!Resolve() && WorldAccess.RescueCharacter(peer, out _, out _, out _), "only rescue may resolve zero health");
character.Health = 10;
character.Position = new(float.NaN, 1, 1);
Check(!Resolve(), "non-finite position");
character.Position = default;
peer.m_rpc.Connected = false;
Check(!Resolve(), "stale disconnected peer");
peer.m_rpc.Connected = true;
character.Owner = 12;
Check(!Resolve(), "owner changed");
character.Owner = 9;
character.Prefab = "piece";
ZNetScene.instance.m_prefabs.Add(new());
Check(!Resolve(), "non-player network object used as character");
character.Prefab = "Player";
Settings.Ready = false;
Check(!Resolve(), "session not ready");
Settings.Ready = true;
Check(Resolve(), "ready after reconnect");
ZNet.instance.ListReads = 0;
for (int i=0; i<1000; ++i)
    Check(WorldAccess.PlayerFor(9, out _, out _), "actor lookup without display name");
Check(ZNet.instance.ListReads == 0, "unused display name must not enumerate players");
Check(!WorldAccess.PlayerFor(100, out _, out _, out _), "dedicated server treated as local player");
Settings.Dedicated = false;
Player.m_localPlayer = new();
Check(WorldAccess.PlayerFor(100, out _, out _, out _), "local host");
Check(WorldAccess.ResolvePlayer(100, out _, out _, out var hostRecord) && hostRecord == null,
    "local host must use local inventory");
Check(!WorldAccess.RemotePlayer(new ZNetPeer { m_uid = 100 }, out _, out _, out _), "remote actor claimed host UID");
var equipment = new ZDO { Position = new(6f, 0, 0) };
Check(StationState.CanRequest(100, equipment, 0), "host at interaction boundary");
Player.m_localPlayer.Health = 0;
Check(!WorldAccess.PlayerFor(100, out _, out _), "downed host allowed a normal interaction");
Player.m_localPlayer.Health = 100;
Player.m_localPlayer.Id = 0;
Check(!WorldAccess.PlayerFor(100, out _, out _, out _), "missing host identity");
Settings.Dedicated = true;
Check(WorldAccess.CanChange(default(Vector3), 42), "empty area");
Check(StationState.CanRequest(9, equipment, 0) && !StationState.CanRequest(100, equipment, 0) &&
    !StationState.CanRequest(77, equipment, 0) && !StationState.CanRequest(9, equipment, 1), "remote sender and observed revision");
equipment.Position = new(6.01f, 0, 0);
Check(!StationState.CanRequest(9, equipment, 0), "remote station outside reach");
equipment.Position = default;
ZNet.instance.Server = false;
Check(!StationState.CanRequest(9, equipment, 0), "client granting station permission");
ZNet.instance.Server = true;
ZNetScene.instance.m_prefabs.Add(new() { name="ward", Ward=new() });
ZDOMan.instance.Objects.Add(new() { Prefab="ward" });
Check(!WorldAccess.CanChange(default(Vector3), 42), "late prefab registration missed");
Check(WorldAccess.CanChange(default(Vector3), 808), "ward creator");
Check(!StationState.CanRequest(9, equipment, 0), "ward denied station change");
Check(!WorldAccess.CanChange(default(Vector3), 0), "server automation near ward");
ZNetScene.instance.m_namedPrefabs.Add("extension".GetStableHashCode(), new() { name="extension", Ward=new() });
ZDOMan.instance.Objects[0].Prefab = "extension";
Check(!WorldAccess.CanChange(default(Vector3), 42), "ward registered only in named prefabs");
ZDOMan.instance.Objects.Clear();
Check(WorldAccess.CanChange(default(Vector3), 42), "ward removed within the same frame");
var station = new Behaviour{ View = new ZNetView() };
int runs = 0;
void Supply(Behaviour target) => runs++;
void Deferred(Action change, string label)
{
    int before = runs;
    ResourceTurn.Defer(station, Supply);
    change();
    ResourceTurn.Flush();
    Check(before == runs, label);
}
Deferred(()=>station.View.State.OwnerRevision+=2, "returned to same owner after transfer");
Deferred(()=>station.View.State.m_uid = new(77), "reused station changed network object");
Deferred(()=>ResourceTurn.ManualStation(station), "manual station use must take priority");
Deferred(()=>station.isActiveAndEnabled = false, "disabled station was still processed");
station.isActiveAndEnabled = true;
var record = station.View.State;
Deferred(() => Check(StationState.Change(record, record.OwnerRevision, 0), "owner pause"), "pause after enqueue");
Deferred(() => Settings.StationRules = false, "pause must survive a switch to shared rules");
Check(StationState.Change(record, record.OwnerRevision, 1), "owner resume");
runs = 0;
ResourceTurn.Defer(station, Supply);
ResourceTurn.Defer(station, Supply);
ResourceTurn.Flush();
Check(runs == 1, "dedup and next turn");
BaseChecks.Run(Check);
if (failures.Count != 0) throw new Exception(string.Join(", ", failures));
Console.WriteLine("Actor identity, session, live wards, base coverage and station requirements passed.");
