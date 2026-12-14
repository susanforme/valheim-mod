using AllInOne;
using UnityEngine;

static void Check(bool ok, string failure)
{
    if (!ok) throw new InvalidOperationException(failure);
}

TreeFell.Poll();
VeinMine.Poll();
long baseline = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < 10000; i++) { TreeFell.Poll(); VeinMine.Poll(); }
long idle = GC.GetAllocatedBytesForCurrentThread() - baseline;
Console.WriteLine($"TreeFell + VeinMine, 10000 idle polls: {idle} allocated bytes");
var ore = new MineRock5();
var stone = new MineRock();
var hit = new HitData();
VeinMine.OnDamage(ore, hit, ore.m_dropItems, 1);
VeinMine.OnAreaBroken(ore, 0);
VeinMine.OnDamage(stone, hit, stone.m_dropItems, 1);
VeinMine.OnAreaBroken(stone, 0);
AllInOnePlugin.VeinMineStone.Value = false;
VeinMine.Poll();
Check(stone.m_nview.Sent == 0 && ore.m_nview.Sent == 4, "Disabling stone must only remove stone jobs and preserve the frame limit.");
AllInOnePlugin.VeinMineStone.Value = true;
ore.m_nview.OnSend = () => AllInOnePlugin.VeinMineOre.Value = false;
VeinMine.Poll();
Check(ore.m_nview.Sent == 5, "A mid-frame rule change must stop the next hit.");
AllInOnePlugin.VeinMineOre.Value = true;
VeinMine.Poll();
Check(ore.m_nview.Sent == 5 && stone.m_nview.Sent == 0, "A cancelled job resumed.");
VeinMine.OnDamage(ore, hit, ore.m_dropItems, 1);
AllInOnePlugin.VeinMineOre.Value = false;
VeinMine.Poll();
AllInOnePlugin.VeinMineOre.Value = true;
VeinMine.OnAreaBroken(ore, 0);
VeinMine.Poll();
Check(ore.m_nview.Sent == 5, "A disabled pending hit started a job.");

var tree = new TreeBase();
var log = new TreeLog();
TreeFell.OnHit(tree, hit);
AllInOnePlugin.TreeFellLogs.Value = false;
TreeFell.Poll();
AllInOnePlugin.TreeFellLogs.Value = true;
TreeFell.OnLogSpawned(log);
Time.time++;
TreeFell.Poll();
Check(log.Splits == 0, "A disabled spot matched a later log.");
TreeFell.OnHit(tree, hit);
TreeFell.OnLogSpawned(log);
Time.time++;
TreeFell.Poll();
Check(log.Splits == 1, "Allowed log should be split exactly once.");
TreeFell.OnHit(tree, hit);
TreeFell.OnLogSpawned(log);
VeinMine.OnDamage(stone, hit, stone.m_dropItems, 1);
VeinMine.OnAreaBroken(stone, 0);
TreeFell.Reset();
VeinMine.Reset();
Time.time++;
TreeFell.OnLogSpawned(log);
Time.time++;
TreeFell.Poll();
VeinMine.Poll();
Check(log.Splits == 1 && stone.m_nview.Sent == 0, "A previous world leaked gathering work.");

TreeFell.OnHit(tree, hit);
TreeFell.OnLogSpawned(log);
Player.m_localPlayer.Dead = true;
TreeFell.Poll();
Player.m_localPlayer.Dead = false;
Time.time++;
TreeFell.Poll();
Check(log.Splits == 1, "Player death retained pending work.");
Time.time += 10;
TreeFell.Poll();
long before = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < 10000; i++) { TreeFell.Poll(); VeinMine.Poll(); }
long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
Check(allocated == 0, "Idle polling allocated " + allocated + " bytes.");
Console.WriteLine("Gathering rule and idle allocation checks passed.");
