using AllInOne;
using AllInOne.CommunityPatch;
using UnityEngine;
using TorchDecision = AllInOne.TorchReceipts.Result;

void Check(bool ok, string description)
{
    if (!ok) throw new InvalidOperationException(description);
}

var torches = new TorchLifetime<int>();
var destroyed = new List<int>();
void DestroyTorch(int id)
{
    Check(!torches.Contains(id), "removed before the unload guard runs");
    destroyed.Add(id);
}
long minute = TimeSpan.TicksPerMinute;
torches.Add(1, 41, 10 * minute, DestroyTorch);
torches.Add(2, 42, minute, DestroyTorch);
Check(TorchLifetime<int>.SecondsLeft(10 * minute, 88 * TimeSpan.TicksPerSecond) == 512, "late join 08:32");
Check(TorchLifetime<int>.SecondsLeft(minute, minute - 1) == 1 &&
    TorchLifetime<int>.SecondsLeft(minute, minute + 1) == 0, "round up, clamp at expiry");
torches.Expire(minute, DestroyTorch);
Check(torches.Contains(1) && destroyed.SequenceEqual([2]), "a new duration must not change existing deadlines");
Check(!torches.Remove(2, DestroyTorch), "no second removal after expiry");
for (int i = 3; i <= 22; ++i) torches.Add(i, 42, 10 * minute, DestroyTorch);
torches.Add(23, 42, 2 * minute, DestroyTorch);
Check(torches.Count == 21 && destroyed.SequenceEqual([2, 3]) && torches.Contains(1), "cap is per player");
Check(torches.Remove(1, DestroyTorch) && !torches.Remove(1, DestroyTorch), "simultaneous hammer removal");
torches.Expire(10 * minute, DestroyTorch);
Check(torches.Count == 0 && destroyed.Distinct().Count() == 23 && destroyed.Count == 23, "one cleanup per torch");
torches.Add(24, 41, minute, DestroyTorch);
torches.Clear();
torches.Expire(2 * minute, DestroyTorch);
Check(torches.Count == 0 && destroyed.Count == 23, "never destroy prior session IDs");
Console.WriteLine("Temporary torch deadlines, player caps, removal and session reset passed.");

// The server must remember the decision across disconnects independently
// of whether the corresponding nonpersistent torch is still in the scene.
var receipts = new TorchReceipts();
int lit = 0;
bool SpawnTorch() { ++lit; return true; }
var granted = receipts.Grant(41);
Check(receipts.Resolve(42, granted, true, SpawnTorch) == TorchDecision.Unknown && lit == 0, "wrong character");
Check(receipts.Resolve(41, granted, true, SpawnTorch) == TorchDecision.Placed && lit == 1, "paid torch");
Check(receipts.Resolve(41, granted, true, SpawnTorch) == TorchDecision.Placed && lit == 1, "duplicate commit");
Check(receipts.Resolve(41, granted, false, SpawnTorch) == TorchDecision.Placed && lit == 1, "lost reply and reconnect");
var revoked = receipts.Grant(41);
Check(receipts.Resolve(41, revoked, true, () => false) == TorchDecision.Rejected,
    "server disabled the recipe or revoked access after grant");
Check(receipts.Resolve(41, revoked, true, SpawnTorch) == TorchDecision.Rejected && lit == 1,
    "reenabling the recipe must not revive a rejected commit");
var timedOut = receipts.Grant(41);
receipts.Acknowledge(41, granted);
Check(receipts.Resolve(41, timedOut, false, SpawnTorch) == TorchDecision.Rejected, "expired permit must refund");
Check(receipts.Resolve(41, timedOut, true, SpawnTorch) == TorchDecision.Rejected && lit == 1, "late commit after refund");
receipts.Acknowledge(41, timedOut);
Check(receipts.Resolve(41, timedOut, false, SpawnTorch) == TorchDecision.Unknown, "acknowledged refund cannot replay");
var disconnected = receipts.Grant(41);
Check(receipts.Resolve(41, disconnected, false, SpawnTorch) == TorchDecision.Rejected && lit == 1,
    "disconnect before commit must not spawn");
receipts.Clear();
Check(receipts.Resolve(41, disconnected, false, SpawnTorch) == TorchDecision.Unknown, "prior session cannot manufacture refunds");
Console.WriteLine("Temporary torch settlement, late commits, duplicate replies and reconnect queries passed.");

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

var costs = new PrefabCosts();
costs.Observe(1, 4700);
costs.Observe(2, 150);
Check(!costs.Delay(1, false, false, 20, 0, false) && costs.Delay(1, false, true, 6, 1, false), "near progress and ordering");
Check(!costs.Delay(2, true, true, 20, 0, false), "cheap distant work");
Check(!costs.Delay(1, true, false, 8, .8, false), "spare frame time");
for (int i = 0; i < 8; i++)
    Check(costs.Delay(1, true, false, 14, .8, false) == (i % 4 != 3), "bounded distant wait");
Check(!costs.Delay(1, true, true, 30, 0, true), "quota fairness must survive prediction");
for (int i = 0; i < 8; i++)
    Check(costs.Delay(1, true, false, 8, 1, false, busy: true) == (i % 4 != 3), "house reservation starved a tree");
Check(!costs.Delay(2, true, false, 8, 1, false, busy: true) &&
    !costs.Delay(1, true, false, 8, 1, true, busy: true), "retaining cheap or guaranteed distant work");
// v1.0.62, frame 9864: three empty passes, then a full rebuild and Beech1.
for (int i = 0; i < 3; ++i)
    Check(costs.Delay(1, true, false, 16, 0, false) && !costs.YieldedToTerrain, "ordinary deferral");
Check(costs.Delay(1, true, false, 8, 1, false, rebuilt: true) && costs.YieldedToTerrain, "avoid fourth-pass overlap");
Check(!costs.Delay(1, true, false, 20, 0, false, rebuilt: true) && !costs.YieldedToTerrain, "continuous rebuilds starved distant work");
Check(!costs.Delay(1, true, false, 20, 0, true, rebuilt: true) &&
    !costs.Delay(2, true, false, 20, 0, false, rebuilt: true), "quota release or cheap work blocked by terrain");
for (int i = 0; i < 8; i++) costs.Observe(1, 200);
Check(!costs.Delay(1, true, true, 30, 0, false), "transient spike");
costs.Observe(1, 4700);
costs.Reset();
Check(!costs.Delay(1, true, true, 30, 0, false), "no stale costs after world change");
costs.Observe(3, 1065);
Check(!costs.Delay(3, false, true, 18, 0, false), "medium clone blocked near work");
Check(!costs.Delay(3, true, false, 14, .25, false), "ordinary distant pass");
Check(costs.Delay(3, true, true, 14, .25, false), "insufficient remaining time");
Check(!costs.Delay(3, true, true, 18, .25, false, rebuilt: true), "two consecutive medium deferrals");
Check(costs.Delay(3, true, false, 14, 2, false, rebuilt: true), "medium clone and terrain");
Check(!costs.Delay(3, true, false, 14, 2, true, rebuilt: true), "guaranteed release");
Check(costs.Delay(3, true, false, 16, 2, false), "cadence overrun");
costs.Reset();

var hint = new ScenePacingHint();
hint.Complete(4986, 2, 5200);
Check(hint.Fits(5.5) && !hint.Fits(12) && !hint.Fits(double.NaN), "catch-up must fit a short frame");
Check(hint.Interval(5.5) > 1f / 46 && hint.Interval(5.5) < 1f / 45, "estimated CPU load guard");
hint.Complete(5000, 1, 20000);
Check(!hint.Ready, "a costly pass must not accelerate");
hint.Complete(5000, 0, 250);
Check(!hint.Ready, "unready zones must not trigger extra scans");
hint.Complete(137, 10, 1000);
Check(!hint.Ready, "small queue");
hint.Complete(138, 10, 1000);
Check(hint.Ready, "large queue");
Check(hint.Interval(5) == 1f / 60 && hint.Interval(30) == ScenePacingHint.Normal &&
    hint.Interval(5) == ScenePacingHint.Normal, "wait for normal pass after a hitch");

// Deterministic load model, not an FPS measurement. Each third call is an
// indivisible 4.7 ms object. The next frame includes this pass's actual cost.
(int Count, int Passes, int PeakUs) Drain(bool accelerate, int baseUs)
{
    FrameBudget.Reset();
    var pacing = new ScenePacingHint();
    int total = 0, passes = 0, peak = 0, previous = baseUs, timer = 0;
    for (int elapsed = 0; elapsed < 8_000_000; elapsed += previous)
    {
        FrameBudget.Advance(++Time.frameCount, previous / 1000d, 4, false);
        timer += previous;
        var interval = accelerate ? pacing.Interval(previous / 1000d) : ScenePacingHint.Normal;
        bool boost = accelerate && pacing.Fits(previous / 1000d);
        previous = baseUs;
        if (timer < interval * 1_000_000) continue;
        timer = 0;
        passes++;
        var work = new CreationBudget(4, 12);
        work.Start(1, FrameBudget.CreationMs(boost, 4));
        int spent = 0, count = 0;
        do
        {
            spent += ++total % 3 == 0 ? 4700 : 180;
            count++;
        } while (count < work.Limit(40, spent + 1));
        pacing.Complete(5000 - total + count, count, 900 + spent);
        previous += 900 + spent;
        peak = Math.Max(peak, previous);
    }
    FrameBudget.Reset();
    return (total, passes, peak);
}
var normal = Drain(false, 5500);
var faster = Drain(true, 5500);
Check(faster.Count > normal.Count && faster.PeakUs <= normal.PeakUs &&
    (faster.Passes - normal.Passes) * 5960 <= 640000, "bounded catch-up");
Check(Drain(true, 18000) == Drain(false, 18000), "no extra load on slow frames");
Console.WriteLine($"Synthetic 8 s near queue: {normal} -> {faster} (calls, passes, peak us)");

var scan = new NearPrefabScan();
var pending = new ZDO(1) { Created = false };
for (int i = 0; i < 5000; i++)
    Check(!scan.Skip(pending), "visible prefab filtered out");
Check(ZNetScene.instance.Reads == 1 && ZNet.instance.Reads == 1, "repeated lookup inside one scan");
pending.Prefab = 2;
Check(scan.Skip(pending) && !pending.Created, "missing prefab must be preserved without claiming it");
ZNetScene.instance.Known = 2;
Check(!scan.Skip(pending), "do not cache missing prefabs");
ZNetScene.instance.Known = 1;
scan = default;
Check(scan.Skip(pending), "no positive result across scans");
pending.Persistent = false;
Check(!scan.Skip(pending), "nonpersistent object");
pending.Persistent = true;
ZNet.instance.Server = false;
scan = default;
Check(!scan.Skip(pending), "client must not apply server-only preservation");
ZNet.instance.Server = true;
Performance.Preserve.Value = false;
scan = default;
Check(!scan.Skip(pending), "preservation disabled");
pending.Created = true;
Check(scan.Skip(pending), "already created");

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
    Check(!SceneCleanup.AllInOne_Remove(scene, near ?? [], distant ?? [], true), "duplicate vanilla cleanup");
    Time.frameCount += 256;
}

Settings.Dedicated = true;
Rules.Removal = 2;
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
Rules.Removal = 0;
Rules.UnloadLimit = 1;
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
Rules.Removal = 4;
Rules.UnloadLimit = 0;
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

// Same queue with near-free Destroy submissions. Native destruction runs later.
Stopwatch.Cost = 0;
Rules.UnloadLimit = 250;
PerformanceMetrics.Enabled = true;
Rules.Sweep = 0;
Fill(250);
Sweep();
Check(FrameTrace.Last == (250, 0), "unpaced control");
Rules.Sweep = 100;
Fill(250);
Sweep();
Check(FrameTrace.Last == (84, 166), "native destroy burst not spread");
WorldBudget.Scan = false;
Sweep();
Check(FrameTrace.Last == (84, 82), "continuation lost pacing");
Sweep();
Check(FrameTrace.Last == (82, 0) && scene.m_instances.Count == 0, "failed to drain");
WorldBudget.Scan = true;
Fill(500);
Sweep();
Check(FrameTrace.Last == (250, 250), "large backlog throttled");
Settings.Dedicated = true;
Fill(250);
Sweep();
Check(FrameTrace.Last == (250, 0), "headless cleanup throttled");
Console.WriteLine("Scene budgets, starvation, ownership, orphan recovery, teleport and session checks passed.");
