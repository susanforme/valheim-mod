using AllInOne;
using UnityEngine;

static void Check(bool condition, string problem)
{
    if (!condition) throw new InvalidOperationException(problem);
}

LineChecks.Run(Check);
LineBoxChecks.Run(Check);
LineDispatch.CheckRemote(Check);
FurnaceChecks.Run(Check);
LineCanvasChecks.Run(Check);
FoundryChecks.Run(Check);
WorkshopChecks.Run(Check);
var kilnCircle = new RangeCircle(0, 0, 2, 0);
var upstairs = new RangeCircle(0, 0, 2, 12);
Check(upstairs.Floor == 12 && upstairs.Radius == kilnCircle.Radius, "Station elevation changed the radius.");
Check(Math.Abs(new RangeCircle(0, 0, 2, 12, 1).Radius - Math.Sqrt(3)) < 1e-5, "Incorrect kiln outlet section.");
Check(new RangeCircle(0, 0, 2, 12, 2.01f).Radius == 0, "Outlet cannot reach its station floor.");
var hidden = new List<(float From, float To)>();
var arcs = new List<(float From, float To)>();
Check(!upstairs.CoveredBy(kilnCircle, true, hidden) &&
    !upstairs.CoveredBy(new RangeCircle(1, 0, 2, 10), false, hidden) && hidden.Count == 0,
    "Stations on separate floors must not hide or clip each other.");
Check(!kilnCircle.CoveredBy(kilnCircle, false, hidden) && kilnCircle.CoveredBy(kilnCircle, true, hidden),
    "Overlapping identical stations must retain one outline.");
Check(kilnCircle.CoveredBy(new RangeCircle(1, 0, 4, 0), false, hidden), "Nested ring was not suppressed.");
Check(!kilnCircle.CoveredBy(new RangeCircle(4, 0, 2, 0), false, hidden) && hidden.Count == 0,
    "Touching circles should not cut each other.");
Check(!kilnCircle.CoveredBy(new RangeCircle(2, 0, 2, 0), false, hidden), "Overlap removed entire ring.");
RangeCircle.Visible(hidden, arcs);
Check(arcs.Count == 1 && Math.Abs(arcs[0].From - Math.PI / 3) < 1e-5 &&
    Math.Abs(arcs[0].To - Math.PI * 5 / 3) < 1e-5, "Incorrect seam at the outlet.");
kilnCircle.CoveredBy(new RangeCircle(-2, 0, 2, 0), false, hidden);
RangeCircle.Visible(hidden, arcs);
Check(arcs.Count == 2 && Math.Abs(arcs.Sum(a => a.To - a.From) - Math.PI * 2 / 3) < 1e-5,
    "Both uncovered arcs should be visible.");

var fire = new Fireplace();
var permanentFire = new Fireplace { m_infiniteFuel = true };
AllInOnePlugin.InfiniteFireFuel = new(true);
Settings.Ready = false;
InfiniteFire.Apply(fire);
Check(!fire.m_infiniteFuel, "Local fire preset applied before rule sync.");
Settings.Ready = true;
InfiniteFire.Apply(fire);
Check(fire.m_infiniteFuel, "Synced infinite fuel not applied.");
AllInOnePlugin.InfiniteFireFuel = new(false);
InfiniteFire.Apply(fire);
InfiniteFire.Apply(permanentFire);
Check(!fire.m_infiniteFuel && permanentFire.m_infiniteFuel, "Disabling infinite fuel changed native fire rules.");
AllInOnePlugin.InfiniteFireFuel = new(true);
InfiniteFire.Apply(fire);
InfiniteFire.ResetSession();
Check(!fire.m_infiniteFuel && permanentFire.m_infiniteFuel, "Fire override leaked across sessions.");
AllInOnePlugin.InfiniteFireFuel = new(false);

var station = new GameObject();
var first = new Container(1, 2);
var second = new Container(3, 1);
var remote = new Container(6, 10);
ContainerScanner.All.AddRange([remote, second, first]);
var sources = ProductionContainers.Nearby(station, 5, checkWard: false, playerBuiltOnly: true);
Check(sources.Boxes.SequenceEqual([first, second]), "Must sort eligible chests by distance.");
Check(sources.HasAtLeast("Wood", 3) && !sources.HasAtLeast("Wood", 4), "Total includes out-of-range stock.");
Check(first.Saves == 0 && first.Loads == 0, "Reading stock must not claim, reload or save chests.");
var other = new GameObject();
var recipeStation = new ZDO();
Check(StationState.MatchesInput("", "CopperOre") && StationState.MatchesInput("CopperOre", "CopperOre") &&
    !StationState.MatchesInput("CopperOre", "TinOre") && !StationState.MatchesInput("CopperOre", null),
    "Input selection must use exact prefab identities.");
Check(StationState.Change(recipeStation, 0, 0, "CopperOre") && !StationState.Paused(recipeStation) &&
    !StationState.Change(recipeStation, 0, 0, "TinOre") && recipeStation.GetString(SaveKeys.StationInput) == "CopperOre" &&
    StationState.Change(recipeStation, 0, 2) && StationState.Change(recipeStation, 0, 3, "") && StationState.Paused(recipeStation),
    "Recipe selection must preserve pause and reject stale requests.");
Check(!StationState.Paused(station.View), "An old world should not need a migration.");
Settings.Ready = false;
Check(!StationState.Change(station.View, 0, 0), "State changed before rule sync.");
Settings.Ready = true;
station.View.Owner = false;
Check(!StationState.Change(station.View, 0, 0), "Non-owner applied a change.");
station.View.Owner = true;
other.View.OwnerRevision = 2;
Check(!StationState.Change(other.View, 0, 0), "Stale permit survived an ownership change.");
Check(StationState.Change(station.View, 0, 0) && !StationState.Change(station.View, 0, 0) &&
    StationState.Paused(station.View) && !StationState.Paused(other.View), "Concurrent actions toggled twice or affected a neighbour.");
foreach (bool specific in new[] { true, false })
{
    Settings.StationRules = specific;
    foreach (Station device in new Station[] { new Smelter(), new Beehive(), new SapCollector(), new Fermenter(), new CookingStation(), new Fireplace() })
        Check(!Production.CanRunDeferred(device, station.View), "A paused device ran queued work.");
    Check(!AllInOne.Stations.DeviceSupply.CanRun(station.View) && !sources.TryTake(first, "Wood", 0, out _) &&
        !sources.TryStore(first, new ItemDrop.ItemData(), 1), "Paused station used previously scanned containers.");
}
Check(StationState.Change(station.View, 0, 1) && !StationState.Change(station.View, 0, 0) &&
    Production.CanRunDeferred(new Beehive(), station.View), "Resume failed or replayed an old disable.");
Console.WriteLine("Station state, duplicate requests, ownership and queued work checks passed.");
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

const System.Reflection.BindingFlags pantryMethods = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
var pantry = typeof(AllInOne.Pantry.PantryModule);
Check(pantry.GetMethod("Prepare", pantryMethods) == null, "HarmonyX calls Prepare before any animal or meal exists.");
AllInOne.Pantry.PantryModule.Initialize();
AllInOne.Pantry.PantryModule.Tick();
var hungry = pantry.GetMethod("Hungry", pantryMethods);
void QueueMeal(Tameable animal)
{
    hungry.Invoke(null, [animal, true]);
    Time.time = Time.unscaledTime += 1;
    AllInOne.Pantry.PantryModule.Tick();
}
ChestHandoff.Requests.Clear();
distant.name = "piece_chest";
var pet = new Tameable();
var food = distant.GetInventory().GetItem("Wood");
food.m_dropPrefab = new GameObject { name = "Food" };
food.m_stack = 1;
Check(AllInOne.Pantry.PantryModule.SelectFood(pet.Ai, distant.GetInventory()) == null,
    "Automatic feeding consumed the last portion by default.");
food.m_stack++;
Check(AllInOne.Pantry.PantryModule.SelectFood(pet.Ai, distant.GetInventory()) == food,
    "Automatic feeding did not resume after restocking.");
pet.View.Owner = false;
QueueMeal(pet);
Check(ChestHandoff.Requests.Count == 0, "A non-owner tried to feed an animal.");
pet.View.Owner = true;
hungry.Invoke(null, [pet, true]);
QueueMeal(pet);
Check(ChestHandoff.Requests.Single() == (distant, pet.View), "Feeding request lost animal identity.");
var moved = new Tameable();
moved.View.m_uid = new(2);
distant.Loaded = () => moved.Ai.position = new Vector3(50);
QueueMeal(moved);
Check(ChestHandoff.Requests.Count == 1, "Moved animal requested a remote chest after refresh.");
Settings.Dedicated = true;
Player.Local = null;
ZNetScene.instance = new();
AllInOne.Pantry.PantryModule.Tick();
var searchesBeforeFeeding = ContainerScanner.Searches;
QueueMeal(pet);
Check(ContainerScanner.Searches == searchesBeforeFeeding + 1, "Headless feeding retained the previous world's cooldown or required a local player.");
Check(ChestHandoff.Requests.Count == 1, "Server AI requested a player-owned chest.");
AllInOne.Pantry.PantryModule.Shutdown();
Settings.Dedicated = false;
Player.Local = new();
Console.WriteLine("Animal patch registration, ownership, range and headless session checks passed.");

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
AllInOne.Stations.DeviceCooldownChecks.Run();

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
Check(!AllInOne.Domestication.FeedingSchedule<int>.HasMeal(1_000_000_000, 0) &&
    !AllInOne.Domestication.FeedingSchedule<int>.HasMeal(1_000_000_000, 1_000_000_001) &&
    AllInOne.Domestication.FeedingSchedule<int>.HasMeal(1_000_000_000, 1_000_000_000),
    "Missing or future meals must not start taming and a fresh meal must count.");
Check(AllInOne.Domestication.FeedingSchedule<int>.Hungry(100_000_000, 0, 600f, wild: true) &&
    !AllInOne.Domestication.FeedingSchedule<int>.Hungry(100_000_000, 1, 600f, wild: true),
    "Wild animals need a first meal even before the world's first feeding interval expires.");
Console.WriteLine("Manual and automatic feeding share hunger and reservation rules.");

Settings.Ready = true;
Settings.StationRules = true;
var kiln = new Smelter();
kiln.gameObject.name = "charcoal_kiln";
kiln.gameObject.Component = kiln;
kiln.m_nview = kiln.gameObject.View;
var coal = new ItemDrop { gameObject = ObjectDB.instance.Coal };
coal.m_itemData.m_name = "$item_coal";
coal.gameObject.Component = coal;
var receiver = new Container(4, 0);
var tooFar = new Container(4.01f, 0);
receiver.View.Owner = false;
ContainerScanner.All.Clear();
ContainerScanner.All.AddRange([tooFar, receiver]);
ChestHandoff.Requests.Clear();
bool MayTransfer(Container box, long id = 42) => CoalAutomation.AllowsHandoff(kiln.gameObject, kiln.m_nview, box, id);
void FlushCoal() => SmelterHold.Flush(kiln, kiln.m_nview);
int Held() => kiln.m_nview.GetInt(SaveKeys.SmelterCount);
Check(MayTransfer(receiver) && MayTransfer(new Container(-2, 0)) && !MayTransfer(tooFar),
    "Handoff must use the configured radius at the outlet and pivot.");
Check(MayTransfer(receiver, 77), "A different station owner cannot request an authorized public box.");
receiver.m_privacy = Container.PrivacySetting.Private;
Check(!MayTransfer(receiver, 77), "A non-creator requested a private chest.");
receiver.m_privacy = Container.PrivacySetting.Public;
WorldAccess.Permit = false;
Check(!MayTransfer(receiver) && !CoalAutomation.HandleOutput(kiln, coal, 2, false), "Ward bypassed.");
WorldAccess.Permit = true;
AllInOne.Stations.DeviceRules._kilnAutomation = new(AllInOne.Stations.Automation.Fuel);
Check(!MayTransfer(receiver) && !CoalAutomation.HandleOutput(kiln, coal, 2, false), "Fuel mode authorized a deposit.");
AllInOne.Stations.DeviceRules._kilnAutomation = new(AllInOne.Stations.Automation.Deposit);
Settings.Ready = false;
Check(!MayTransfer(receiver) && !CoalAutomation.HandleOutput(kiln, coal, 2, false), "Unsynced rules used.");
Settings.Ready = true;
Check(CoalAutomation.HandleOutput(kiln, coal, 2, true) && Held() == 2 && receiver.Saves == 0 &&
    ChestHandoff.Requests.Single() == (receiver, kiln.m_nview), "Remote output was dropped or written before handoff.");
kiln.m_nview.Owner = false;
receiver.View.Owner = true;
FlushCoal();
Check(Held() == 2 && receiver.Saves == 0, "Previous station owner flushed pending output.");
kiln.m_nview.Owner = true;
receiver.Open = true;
FlushCoal();
Check(Held() == 2 && receiver.Saves == 0, "Output entered an open chest.");
receiver.Open = false;
Settings.Dedicated = true;
Player.Local = null;
FlushCoal();
FlushCoal();
Check(Held() == 0 && receiver.Saves == 1 && receiver.GetInventory().m_inventory.Last() is { m_stack: 2, m_cheated: true }
    && tooFar.Saves == 0 && ItemDrop.Drops.Count == 0, "Output duplicated, lost flags or exceeded range.");
receiver.Busy = true;
Check(CoalAutomation.HandleOutput(kiln, coal, 3, false) && Held() == 3, "Busy chest lost pending output.");
ZNet.instance.Now = ZNet.instance.Now.AddSeconds(9);
Check(CoalAutomation.HandleOutput(kiln, coal, 1, false) && Held() == 4, "Pending output didn't accumulate.");
ZNet.instance.Now = ZNet.instance.Now.AddSeconds(2);
FlushCoal();
FlushCoal();
Check(Held() == 0 && ItemDrop.Drops.Count == 4, "Timeout moved or dropped output more than once.");
Check(CoalAutomation.HandleOutput(kiln, coal, 1, true), "Expected held output before dismantling.");
SmelterHold.Release(kiln);
SmelterHold.Release(kiln);
Check(Held() == 0 && ItemDrop.Drops.Count == 5 && ItemDrop.Drops.Last(), "Dismantling lost or duplicated held output.");
Check(CoalAutomation.HandleOutput(kiln, coal, 1, false), "Expected held output before permissions change.");
receiver.Busy = false;
receiver.Access = false;
FlushCoal();
Check(Held() == 0 && receiver.Saves == 1 && ItemDrop.Drops.Count == 6, "Revoked chest received output.");
receiver.Access = true;
Check(!CoalAutomation.HandleOutput(kiln, coal, 49, false) && Held() == 0 && receiver.Saves == 1, "Full chest partially consumed output.");
receiver.Busy = true;
Check(CoalAutomation.HandleOutput(kiln, coal, 2, true) && Held() == 2, "No pending output before pause.");
receiver.Busy = false;
Check(StationState.Change(kiln.m_nview, 0, 0) && !Production.CanRunDeferred(kiln, kiln.m_nview) &&
    !Production.CanRunDeferred(kiln, kiln.m_nview) && !CoalAutomation.HandleOutput(kiln, coal, 1, false) &&
    Held() == 0 && receiver.Saves == 1 && ItemDrop.Drops.Count == 8 && ItemDrop.Drops.Last(),
    "Paused kiln must release held output once and leave new output to vanilla.");
Check(StationState.Change(kiln.m_nview, 0, 1), "Kiln did not resume.");
Console.WriteLine("Kiln range, handoff, retry, access, headless flush, timeout and release checks passed.");

Settings.Dedicated = false;
Player.Local = new();
ContainerScanner.All.Clear();
receiver.GetInventory().m_inventory.Clear();
receiver.GetInventory().m_inventory.Add(new ItemDrop.ItemData { m_name = "Wood", m_stack = 7 });
ContainerScanner.All.Add(receiver);
var furnace = new Smelter { m_name = "$piece_blastfurnace", m_fuelItem = coal };
furnace.gameObject.Component = furnace;
furnace.m_nview = furnace.gameObject.View;
bool FuelHandoff(Container box) => CoalAutomation.AllowsHandoff(furnace.gameObject, furnace.m_nview, box, 42);
void FeedCoal() => CoalAutomation.SupplyFurnace(furnace, true);
int Stock() => receiver.GetInventory().CountItems(coal.m_itemData.m_shared.m_name);
Check(CoalAutomation.HandleOutput(kiln, coal, 3, false) && Stock() == 3, "Kiln did not supply the shared chest.");
Check(FuelHandoff(receiver) && !FuelHandoff(new Container(5.01f, 0)), "Furnace radius borrowed the kiln outlet.");
receiver.View.Owner = false;
ChestHandoff.Requests.Clear();
var oreOnly = CoalAutomation.SupplyFurnace(furnace, false);
Check(!oreOnly.TryTakeInOrder("Wood", 1, out _) && ChestHandoff.Requests.Single() == (receiver, furnace.m_nview) &&
    receiver.GetInventory().CountItems("Wood") == 7, "Full fuel prevented the ore-only chest handoff.");
ChestHandoff.Requests.Clear();
FeedCoal();
Check(ChestHandoff.Requests.Single() == (receiver, furnace.m_nview) && Stock() == 3 && furnace.m_nview.FuelCalls == 0,
    "Furnace consumed fuel before handoff.");
receiver.View.Owner = true;
FeedCoal();
furnace.m_name = "$piece_smelter";
FeedCoal();
FeedCoal();
Check(Stock() == 1 && furnace.m_nview.FuelCalls == 2, "Smelter and blast furnace ignored the reserve or duplicate fueled.");
var closerChest = new Container(1, 0);
ContainerScanner.All.Add(closerChest);
Check(CoalAutomation.HandleOutput(kiln, coal, 1, false) && Stock() == 2 && closerChest.Saves == 0,
    "The kiln should route a single coal to the matching chest before a nearer empty chest.");
ContainerScanner.All.Remove(closerChest);
FeedCoal();
Check(Stock() == 1 && furnace.m_nview.FuelCalls == 3, "The furnace did not resume after the kiln restocked coal.");
furnace.m_name = "$cws_stone_kiln";
Check(!FuelHandoff(receiver), "Absent steel mod authorized transfer.");
AllInOne.Stations.DeviceRules._hasOdinSteelWorks = true;
AllInOne.Stations.DeviceSupply.Reserve = 0;
Check(FuelHandoff(receiver), "Enabled steel kiln rejected shared fuel.");
AllInOne.Stations.DeviceRules._steelKilnAutomation = new(AllInOne.Stations.Automation.Deposit);
FeedCoal();
Check(!FuelHandoff(receiver) && Stock() == 1, "Output-only steel kiln consumed fuel.");
AllInOne.Stations.DeviceRules._steelKilnAutomation = new(AllInOne.Stations.Automation.Fuel);
FeedCoal();
Check(receiver.GetInventory().CountItems("Wood") == 7, "Furnace consumed wood instead of coal.");
Check(Stock() == 0 && furnace.m_nview.FuelCalls == 4, "Coal did not reach the steel kiln exactly once.");
Console.WriteLine("Kiln to shared chest to smelter, blast furnace and optional steel kiln checks passed.");

foreach (var source in new[] { 0, 1, 2 })
foreach (var queued in new[] { false, true })
foreach (var bypass in new[] { false, true })
{
    furnace.m_nview.Set("source", source);
    PlayerProfile.s_bypassCheatChecks = bypass;
    Check(ProductionContainers.OutputCheated(furnace.m_nview, queued) == (!bypass && (source == 2 || queued)),
        "Station and ingredient flags did not match vanilla output.");
}
PlayerProfile.s_bypassCheatChecks = false;
Production.AutoDeposit = true;
Production.SharedOutput = [];
foreach (bool marked in new[] { true, false })
{
    Check(SmelterHold.Add(furnace, "Coal", 2, cheated: marked) &&
        !SmelterHold.Add(furnace, "Coal", 1, cheated: !marked), "Mixed unrelated output flags.");
    SmelterHold.Flush(furnace, furnace.m_nview);
    SmelterHold.Flush(furnace, furnace.m_nview);
}
Check(Production.SharedOutput.SequenceEqual(new[] { true, false }), "Held output duplicated or carried stale flags.");
Console.WriteLine("Shared output flags, deferred deposits and batch isolation passed.");
