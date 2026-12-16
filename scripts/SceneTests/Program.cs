using AllInOne;
using AllInOne.CommunityPatch;
using UnityEngine;

void Check(bool ok, string description)
{
    if (!ok) throw new InvalidOperationException(description);
}

var batch = new CreationBudget(4, 12);
batch.Start(100, .5);
Check(batch.Limit(24, 599) == 12 && batch.Limit(24, 600) == 0, "shared deadline");
batch.Protected = true;
Check(batch.Limit(24, 800) == 24 && batch.Limit(10, 800, true) == 0, "protected objects");
var turn = new DistantTurn();
for (int i = 0; i < 15; ++i)
    Check(turn.Take(true, 10, 10, 0) == (i % 5 == 4), "distant fairness");
Check(!turn.Take(true, 11, 10, 0), "vanilla cap");
Check(!turn.Take(false, 1, 10, 0), "empty distant list");

var scene = new ZNetScene();
ZDO[] Fill(int count)
{
    scene = new();
    var data = Enumerable.Range(1, count).Select(i => new ZDO(i)).ToArray();
    foreach (var obj in data) scene.m_instances[obj] = new ZNetView(obj);
    return data;
}
void Sweep(List<ZDO> near = null, List<ZDO> distant = null)
{
    Check(!SceneCleanup.Prefix(scene, near ?? [], distant ?? [], true), "duplicate vanilla cleanup");
    Time.frameCount += 256;
}

Settings.Dedicated = true;
Rules.Removal.Value = 2;
var records = Fill(9);
Sweep();
Check(scene.m_instances.Count == 7, "headless time cap");
WorldBudget.Scan = false;
var replacement = scene.m_instances[records[4]] = new ZNetView(records[4]);
records[5].m_uid = new ZDOID(99);
records[6].Persistent = records[7].Persistent = false;
records[6].Owned = true;
Sweep([records[2]], [records[3]]);
Check(scene.m_instances.Count == 5 && records[2].Created && records[3].Created, "reentered objects");
Check(!replacement.Destroyed && records[5].Created, "replaced view or recycled ZDO");
Check(ZDOMan.instance.Destroyed.SequenceEqual(new[]{records[6]}) && SectorChanges.Version == 1, "authority and invalidation");
Sweep();
Check(scene.m_instances.Count == 4, "backlog must drain between scans");

WorldBudget.Scan = true;
Rules.Removal.Value = 0;
Rules.UnloadLimit.Value = 1;
int reads = Stopwatch.Reads;
Fill(5);
Sweep();
Check(scene.m_instances.Count == 4 && Stopwatch.Reads == reads, "count only, no clock");
SceneCleanup.Reset();
WorldBudget.Scan = false;
Sweep();
Check(scene.m_instances.Count == 4, "session reset");
WorldBudget.Scan = true;
Sweep();
WorldBudget.Scan = false;
Fill(3);
Sweep();
Check(scene.m_instances.Count == 3, "replacement scene");
Settings.Dedicated = false;
Player.m_localPlayer = new() { Teleporting = true };
Sweep();
Check(scene.m_instances.Count == 0, "teleport bypass");
Player.m_localPlayer = null;
Fill(4);
Sweep();
Check(scene.m_instances.Count == 0, "loading bypass");

Player.m_localPlayer = new();
WorldBudget.Scan = true;
Rules.Removal.Value = 4;
Rules.UnloadLimit.Value = 0;
FrameBudget.Advance(Time.frameCount, 10, 2, false);
using (FrameBudget.Enter()) Stopwatch.Now += 3000;
Fill(6);
Sweep();
Check(scene.m_instances.Count == 5, "progress under exhausted shared allowance");
FrameBudget.Reset();
records = Fill(2);
var relinked = scene.m_instances[records[0]];
relinked.Link = records[1];
scene.m_instances[records[1]] = null;
Sweep([.. records]);
Check(scene.m_instances.Count == 0 && !relinked.Destroyed && records.All(x => !x.Created), "safe orphan recovery");
Console.WriteLine("Scene budgets, starvation, ownership, orphan recovery, teleport and session checks passed.");
