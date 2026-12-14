using AllInOne;
using UnityEngine;

static void Check(bool condition, string problem)
{
    if (!condition) throw new InvalidOperationException(problem);
}

var station = new GameObject();
var first = new Container(1, 2);
var second = new Container(3, 1);
var remote = new Container(6, 10);
ContainerScanner.All.AddRange([remote, second, first]);
var sources = ProductionContainers.Nearby(station, 5, checkWard: false, playerBuiltOnly: true);
Check(sources.Boxes.SequenceEqual([first, second]), "Must sort eligible chests by distance.");
Check(sources.HasAtLeast("Wood", 3) && !sources.HasAtLeast("Wood", 4), "Total includes out-of-range stock.");
Check(first.Saves == 0 && first.Loads == 0, "Reading stock must not claim, reload or save chests.");
first.AccessChecks = 0;
Check(sources.TryTake(first, "Wood", 1, out bool cheated) && cheated, "Lost the metadata of the actual consumed item.");
Check(first.AccessChecks == 1, "Expected one fresh permission check at commit.");
Check(!sources.TryTake(first, "Wood", 1, out _), "Per-chest reserve bypassed.");
Check(!sources.TryTake("Wood", 2, out _), "Combined reserve bypassed.");
second.Open = true;
Check(!sources.TryTake("Wood", 1, out _), "A player opened another chest, stale stock must not count towards reserve.");
second.Open = false;
Check(!sources.TryTake(remote, "Wood", 0, out _), "Out-of-range chest accepted.");
Check(first.Saves == 1 && ContainerScanner.Searches == 1, "Unexpected repeated scan or flush.");

void Blocks(string reason)
{
    Check(!sources.TryTake(first, "Wood", 0, out _), reason);
    Check(!sources.TryStore(first, new ItemDrop.ItemData(), 1), reason);
    Check(first.Saves == 1 && first.GetInventory().CountItems("Wood") == 1, "Denied operation modified stock.");
}
first.m_privacy = Container.PrivacySetting.Private;
first.View.Creator = 84;
Blocks("Private chest changed creator after scan, even if a live mod grants access.");
first.View.Creator = 42;
first.m_privacy = Container.PrivacySetting.Public;
first.Access = false;
Blocks("Original container access revoked.");
first.Access = true;
WorldAccess.Permit = false;
Blocks("Optional ward bypass must not disable mandatory ward protection.");
WorldAccess.Permit = true;
first.Open = true;
Blocks("Chest opened by a player.");
first.Open = false;
first.Busy = true;
Blocks("Manual operation in flight.");
first.Busy = false;
first.m_nview.Owner = false;
Blocks("Lost chest ownership.");
first.m_nview.Owner = true;
station.View.Owner = false;
Blocks("Lost station ownership.");
station.View.Owner = true;
Settings.Ready = false;
Blocks("Server settings not ready.");
Settings.Ready = true;
first.Loaded = () => first.m_privacy = Container.PrivacySetting.Private;
first.View.Creator = 84;
Blocks("Private chest changed creator after scan, even if a live mod grants access.");
first.View.Creator = 42;
first.m_privacy = Container.PrivacySetting.Public;
first.Access = false;
Blocks("Access revoked during inventory refresh.");
first.Access = true;
first.Loaded = () => first.m_nview.OwnerRevision++;
Blocks("Ownership changed during inventory refresh.");
first.Loaded = null;
Check(sources.TryTake("Wood", 1, out _) && !sources.TryTake("Wood", 1, out _), "Must preserve the combined reserve after repeated withdrawals.");
Check(sources.TryStore(first, new ItemDrop.ItemData(), 1), "Allowed deposit failed.");
Check(first.GetInventory().CountItems("Wood") == 1 && first.Saves == 3, "Wrong final inventory.");
Check(!sources.TryStore(first, new ItemDrop.ItemData(), 50), "Insufficient space must not partially store.");
Check(first.GetInventory().CountItems("Wood") == 1 && first.Saves == 3, "Partial deposit leaked into the original inventory.");
Console.WriteLine("Production permission, quantity, refresh, metadata and single-scan checks passed.");
