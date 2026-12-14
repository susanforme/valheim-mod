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

ContainerScanner.All.Clear();
var stock = new Container(1, 1);
var backup = new Container(2, 1);
ContainerScanner.All.AddRange([stock, backup]);
var shared = ProductionContainers.Nearby(station, 5, checkWard: true);
stock.Loaded = () => backup.Access = false;
Check(!shared.TryTake("Wood", 1, out _), "Revoked chest counted towards the shared reserve after refresh.");
stock.Loaded = null;
backup.Access = true;
backup.View.Owner = false;
Check(!shared.HasAtLeast("Wood", 2), "Ownership transferred while counting available stock.");
backup.View.Owner = true;
stock.Loaded = () => AllInOne.MultiUser.DrawerRules.Allowed = false;
Check(!shared.TryStore(stock, new ItemDrop.ItemData(), 1), "Drawer filter changed during refresh.");
stock.Loaded = null;
AllInOne.MultiUser.DrawerRules.Allowed = true;
stock.GetInventory().GetItem("Wood").m_dropPrefab = new() { name = "FineWood" };
Check(!shared.TryTake(stock, "Wood", 0, out _), "Automated fuel took protected wood.");
Check(stock.Saves == 0, "Revoked stock was mutated.");
Settings.Dedicated = false;
Player.Local = new();
ContainerScanner.All.Clear();
ContainerScanner.All.Add(backup);
var smelter = new Smelter { Fuel = 2 };
void Feed(ItemDrop.ItemData selected)
{
    var prefix = typeof(Patch_Smelter_OnAddFuel).GetMethod("Prefix", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
    prefix.Invoke(null, prefix.GetParameters().Select(p => p.Name switch
    {
        "__instance" => (object)smelter, "user" => Player.Local, "__runOriginal" => true, "item" => selected,
        _ => throw new Exception(p.Name)
    }).ToArray());
}
Feed(null);
Check(backup.Saves == 0 && !backup.Busy, "Full station pulled fuel.");
smelter.Fuel = 0;
Feed(new());
Check(backup.Saves == 0 && !backup.Busy, "Explicit item interaction pulled extra fuel.");
backup.Loaded = () => Player.Local.position = new(20);
Feed(null);
Check(backup.Saves == 0, "Out-of-range manual withdrawal after ownership handoff.");
Player.Local.position = new(0);
backup.Loaded = null;
Feed(null);
Check(backup.Busy && backup.Saves == 1 && Player.Local.GetInventory().CountItems("Wood") == 1, "Expected one manual withdrawal with priority.");
Console.WriteLine("Reserve revocation, drawer, rare wood and manual fueling checks passed.");
ContainerScanner.All.Clear();
for (int i = 0; i < 64; i++) ContainerScanner.All.Add(new Container(1, 1));
var large = ProductionContainers.Nearby(station, 5, checkWard: true);
Check(!large.TryTake("Wood", 64, out _), "Exact reserve consumed.");
Check(large.Boxes.Sum(b => b.Loads) == 0, "Known reserve shortage reloaded chests.");
Check(large.Boxes.Sum(b => b.AccessChecks) <= 128, "Quadratic permission checks on shortage.");
large.Boxes[0].Loaded = () => large.Boxes[^1].Access = false;
Check(!large.TryTake("Wood", 63, out _), "Revocation ignored in large reserve.");
Check(large.Boxes.Sum(b => b.Loads) == 1, "Rechecked every other chest after confirmed shortage.");
Console.WriteLine("Shared reserve shortage remains a single pass.");

ContainerScanner.All.Clear();
var distant = new Container(3, 5);
distant.View.Owner = false;
ContainerScanner.All.Add(distant);
var nearby = ProductionContainers.Nearby(station, 5, checkWard: true);
Check(!nearby.TryTake("Wood", 0, out _), "Remote stock spent before ownership transferred.");
Check(ChestHandoff.Requests.Single() == (distant, station.View), "Remote chest request lost station identity.");
station.position = new Vector3(50);
Check(!nearby.TryTake("Wood", 0, out _) && ChestHandoff.Requests.Count == 1, "Moved station requested a distant chest.");
station.position = default;
station.View.OwnerRevision++;
Check(!nearby.TryTake("Wood", 0, out _) && ChestHandoff.Requests.Count == 1, "Stale station requested a handoff.");
Check(ProductionContainers.Nearby(station, 5, true, true).Boxes.Count == 0, "Per-device automation requested a remote box.");

Check(!Production.SupportsHandoff(station), "Unknown station requested remote stock.");
station.Component = smelter;
Check(!Production.SupportsHandoff(station), "Disabled production requested remote stock.");
Production.AutoLoad = true;
Check(Production.SupportsHandoff(station), "Auto-load should authorize smelter handoff.");
AutomationRules.Denied = AutomationAction.Input;
Check(!Production.SupportsHandoff(station), "Excluded input still permitted a handoff.");
AutomationRules.Denied = null;
station.Component = new Fireplace();
Check(!Production.SupportsHandoff(station), "Loading ore incorrectly enabled fireplace handoff.");
Production.AutoFuel = true;
Check(Production.SupportsHandoff(station), "Enabled fire should support fuel handoff.");
station.Component = new Beehive();
Check(!Production.SupportsHandoff(station), "Input and fuel incorrectly enabled beehive handoff.");
Production.AutoDeposit = true;
Check(Production.SupportsHandoff(station), "Enabled beehive deposit should support handoff.");
station.Component = new CookingStation();
AllInOnePlugin.AutoCooking = new(false);
Check(!Production.SupportsHandoff(station), "Disabled cooking accepted handoff.");
Settings.Ready = false;
Check(!Production.SupportsHandoff(new GameObject { Component = smelter }), "Pending configuration allowed handoff.");
Settings.Ready = true;
Console.WriteLine("Production handoff source, radius, ownership and device checks passed.");

AllInOne.Pantry.PantryModule.Initialize();
AllInOne.Pantry.PantryModule.Tick();
var hungry = typeof(AllInOne.Pantry.PantryModule).GetMethod("Hungry", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
void QueueMeal(Tameable animal)
{
    hungry.Invoke(null, [animal, true]);
    Time.time = Time.unscaledTime += 1;
    AllInOne.Pantry.PantryModule.Tick();
}
ChestHandoff.Requests.Clear();
distant.name = "piece_chest";
distant.GetInventory().GetItem("Wood").m_dropPrefab = new GameObject { name = "Food" };
var pet = new Tameable();
QueueMeal(pet);
Check(ChestHandoff.Requests.Single() == (distant, pet.View), "Feeding request lost animal identity.");
var moved = new Tameable();
moved.View.m_uid = new(2);
distant.Loaded = () => moved.Ai.position = new Vector3(50);
QueueMeal(moved);
Check(ChestHandoff.Requests.Count == 1, "Moved animal requested a remote chest after refresh.");
Console.WriteLine("Animal handoff source and range checks passed.");

int commonRuns = 0, deviceRuns = 0;
void Schedule(bool shared) => Production.Schedule(smelter, shared, _ => ++commonRuns, _ => ++deviceRuns);
Settings.StationRules = false;
Schedule(false);
Schedule(true);
Settings.StationRules = true;
Schedule(true);
Schedule(false);
Settings.Ready = false;
Schedule(true);
Check(commonRuns == 1 && deviceRuns == 2, "Only one authorized strategy may run for a station tick.");
Console.WriteLine("Shared and per-device production scheduling checks passed.");

var meals = new AllInOne.Domestication.FeedingSchedule<int>();
Check(meals.Reserve(12, 100, automatic: true, 30), "First feeding reservation failed.");
Check(!meals.Reserve(12, 103, automatic: false, 30), "Manual feeding interrupted a granted consumption.");
Check(!meals.Reserve(12, 106, automatic: true, 30), "Automatic feeding ignored the cooldown.");
Check(meals.Reserve(12, 106, automatic: false, 30), "Automatic cooldown blocked a later manual action.");
Check(!meals.Reserve(12, 112, automatic: true, 30), "Manual action cleared automatic cooldown.");
meals.Clear();
Check(meals.Reserve(12, 112, automatic: true, 30), "Stale reservation after a world switch.");
Check(!AllInOne.Domestication.FeedingSchedule<int>.Hungry(100_000_000, 0, 10f), "Boundary allowed duplicate feed.");
Check(AllInOne.Domestication.FeedingSchedule<int>.Hungry(100_000_001, 0, 10f), "Due feeding blocked.");
Check(!AllInOne.Domestication.FeedingSchedule<int>.Hungry(100_000_001, long.MinValue, 10f), "Invalid timestamp accepted.");
Console.WriteLine("Manual and automatic feeding share hunger and reservation rules.");
