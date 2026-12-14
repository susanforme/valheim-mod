using System;
using System.Collections.Generic;
using AllInOne.Logistics;
using AllInOne.InventoryFeatures;

static void Require(bool ok, string message)
{
	if (!ok) throw new InvalidOperationException(message);
}

var stone = new StorageTotals();
Require(!stone.Visible, "A container-name match alone has no item total.");
stone.Add("石头", 0, "石头", "Stone", 50);
stone.Add("石头", 0, "石头", "Stone", 30);
stone.Add("石头", 1, "石头", "Stone", 40);
stone.Add("石头", 2, "石头", "Stone", 60);
stone.Add("石头", 3, "石头", "Stone", 100);
stone.Add("石头", 4, "石头", "Stone", 20);
Require(stone.Visible && stone.Total == 300 && stone.Containers == 5 && stone.InBox(0) == 80 &&
	stone.InBox(4) == 20 && stone.InBox(5) == 0, "Incorrect total or per-container count.");

var partial = new StorageTotals();
partial.Add("sto", 0, "石头", "Stone", 10);
Require(partial.Visible && partial.Total == 10, "An unambiguous partial match should show totals.");
partial.Add("sto", 1, "石斧", "StoneAxe", 1);
Require(!partial.Visible && partial.InBox(0) == 0, "Ambiguous results must not mix different items.");

var exact = new StorageTotals();
exact.Add("sToNe", 0, "石斧", "StoneAxe", 2);
exact.Add("sToNe", 1, "石镐", "PickaxeStone", 1);
exact.Add("sToNe", 2, "石头", "Stone", 6);
exact.Add("sToNe", 3, "石斧", "StoneAxe", 1);
Require(exact.Visible && exact.Name == "石头" && exact.Total == 6 && exact.Containers == 1 &&
	exact.InBox(0) == 0 && exact.InBox(2) == 6, "Case-insensitive exact prefab match should win.");

var many = new StorageTotals();
for (int i = 0; i < 70; i++) many.Add("Stone", i, "Stone", "Stone", 50);
Require(many.Total == 3500 && many.Containers == 70, "The 64-row display limit must not cap the total.");
Console.WriteLine("Storage totals passed multi-stack, five-box, ambiguous, exact and over-limit searches.");

var snapshot = GroundRules.Snapshot("""
	# local note
	groups:
	  Gems: [Ruby, Amber]
	piece_chest_wood:
	  Range: 12.5
	  exclude: [Gems, Stone, Food]
	  includeOverride: [Ruby]
	piece_chest_private:
	  range: 0
	  exclude: [All]
	  includeOverride: [Wood]
	""");
Require(!snapshot.Contains("local note"), "Local comments must stay on the server.");
var rules = GroundRules.Parse(snapshot);
const string wood = "piece_chest_wood", personal = "piece_chest_private";
Require(rules.Range(wood, 5) == 12.5f && rules.Range(personal, 5) == 0 && rules.Range("Cart", 5) == 5 &&
	rules.MaxRange == 12.5f, "Per-prefab radius or default was lost in transit.");
Require(rules.Allows(wood, "Ruby", _ => false) && !rules.Allows(wood, "Amber", _ => false) &&
	!rules.Allows(wood, "Stone", _ => false) && !rules.Allows(wood, "Carrot", group => group == "Food") &&
	rules.Allows(personal, "Wood", _ => false) && !rules.Allows(personal, "Stone", _ => false) &&
	rules.Allows("Cart", "Stone", _ => true), "Group, prefab or override precedence failed.");
Require(GroundRules.Parse(GroundRules.Snapshot("{}")).Allows(wood, "Stone", _ => true), "Reset must clear all rules.");
foreach (string invalid in new[] { "", "A: {range: NaN}", "A: {range: -1}", "A: {range: 51}",
	"A: {Range: 3, range: 2}", "A: {exclude: Food}", "A: {exlude: []}", "groups: []", "A: {}\nA: {}" })
{
	bool rejected = false;
	try { GroundRules.Snapshot(invalid); }
	catch (Exception error) when (error is System.IO.InvalidDataException or YamlDotNet.Core.YamlException) { rejected = true; }
	Require(rejected, "Malformed rule accepted: " + invalid);
}
Console.WriteLine("Ground rules passed snapshot, radius, override, reset and invalid-input checks.");

// Hotkeys, the nearby warehouse and an open chest must agree on a single scope.
var both = new TransferScope(open: true, onlyCurrent: false, allowNearby: true, range: 8);
Require(both.Current && both.Nearby && both.InRange(64f) && !both.InRange(65f), "Area boundary must agree with the server.");
var explicitBox = new TransferScope(true, true, true, 10);
Require(explicitBox.Current && !explicitBox.Nearby, "Explicit target expanded to nearby chests.");
Require(!new TransferScope(false, true, true, 10).Nearby, "Closed target redirected to another box.");
Require(!new TransferScope(false, false, false, 10).Nearby, "Disabled area transfer accepted.");
Require(!new TransferScope(false, false, true, float.NaN).Nearby, "Invalid radius accepted.");
Require(!new TransferScope(false, false, true, float.PositiveInfinity).Nearby, "Infinite radius accepted.");
Require(!both.InRange(float.NaN), "Invalid chest coordinates accepted.");
var session = new TransferSession();
int firstTransfer = session.Begin();
Require(firstTransfer != 0 && session.Begin() == 0, "Repeated hotkey during an ownership request.");
session.Reset();
int nextTransfer = session.Begin();
session.End(firstTransfer);
Require(!session.Current(firstTransfer) && session.Current(nextTransfer), "Stale completion cleared a new transfer.");
session.End(nextTransfer);
Require(!session.Busy, "Transfer did not release its slot.");
Require(TransferScope.Refill(20, 15, 18, 6) == (2, 20), "Projected stock lost a simultaneous local addition.");
Require(TransferScope.Refill(20, 18, 15, 6) == (2, 20), "A delayed owner reply led to double withdrawal.");
Require(TransferScope.Refill(20, 19, 21, 6) == (0, 21), "Full target requested another item.");

var firstRefill = TransferScope.Refill(20, 12, 15, 2);
Require(TransferScope.Refill(20, firstRefill.Projected, 15, 8) == (3, 20), "A second box ignored an unsettled refill.");
Console.WriteLine("Storage transfer scope, late ownership replies and projected refill checks passed.");

foreach (var (width, height) in new[] { (5, 6), (8, 12), (10, 12), (1, 1), (19, 7) })
{
	var pages = new StoragePage(width, height);
	var seen = new HashSet<(int, int)>();
	for (int page = 0; page < pages.Count; ++page)
	for (int i = 0; i < StoragePage.Size; ++i)
	{
		var (x, y) = pages.Slot(page, i);
		if (x == -1 && y == -1) continue;
		Require(x >= 0 && x < width && y >= 0 && y < height && seen.Add((x, y)),
			"An empty or occupied chest cell mapped to an invalid or duplicated address.");
	}
	Require(seen.Count == width * height, "Pagination made part of the chest unreachable.");
}
var woodPages = new StoragePage(5, 6);
Require(woodPages.Slot(0, 5) == (-1, -1) && woodPages.Slot(1, 0) == (0, 3),
	"Padding on a short chest row must not accept a drop into another row.");
var meat = StorageGroups.Family("RawMeat");
Require(meat != null && meat == StorageGroups.Family("DeerMeat") && meat == StorageGroups.Family("CookedWolfMeat") &&
	meat != StorageGroups.Family("MeatPlatter") && meat != StorageGroups.Family("WolfPelt") &&
	StorageGroups.Family("UnknownMaterial") == null, "Meat grouping mixed unrelated prefabs.");
Require(StorageGroups.Family("CopperOre") != StorageGroups.Family("Copper") &&
	StorageGroups.Family("Wood") == StorageGroups.Family("FineWood"), "Raw and processed material families diverged.");
Console.WriteLine("Storage page coverage, drop coordinates and prefab families passed.");

for (int count = 1; count <= 14; ++count)
{
	var bag = new BagRows(count);
	if (count <= 4)
	{
		Require(!bag.Scrollable && bag.Height == count && bag.Travel == 0, "Short bags must not grow.");
		continue;
	}
	Require(bag.Scrollable && bag.Height > 4.15f && bag.Height < 4.3f, "Show a sliver of the fifth row.");
	Require(bag.Visible(0, 4) && !bag.Visible(0, 5) && bag.Visible(bag.Travel, 0) &&
		bag.Visible(bag.Travel, count - 1) && !bag.Visible(bag.Travel, count), "Clipping and pinned row disagree.");
	float offset = 0;
	for (int row = 4; row < count; row++)
	{
		float next = bag.Step(offset, 1);
		Require(next > offset && next <= bag.Travel && next + bag.Height >= row + 1, "Wheel hid a row.");
		Require(bag.Follow(offset, row) == next, "Gamepad selection must scroll into view.");
		offset = next;
	}
	Require(offset + bag.Height == count && bag.Step(offset, 1) == offset, "Last row must fit exactly.");
	Require(bag.Follow(offset, 0) == offset && bag.Follow(offset, count) == offset, "Pinned slots must not scroll.");
	for (int row = count - 4; row > 0; --row)
	{
		float next = bag.Step(offset, -1);
		Require(next < offset && next == row - 1 && bag.Follow(offset, row) == next, "Failed to scroll back.");
		offset = next;
	}
	Require(offset == 0 && bag.Step(offset, -1) == 0, "Scrolling past the top.");
}
Console.WriteLine("Inventory preview, wheel bounds and selection passed for 1–14 rows.");

var area = new AllInOne.Storage.SelectionArea();
static bool Selectable(int i) => i != 10 && i != 17;
area.Begin(19, 8, false);
area.Extend(9, Selectable);
Require(area.Selected.SetEquals([9, 11, 18, 19]), "Reverse rectangle included a hole or wrapped a row.");
area.Begin(0, 8, true);
area.Extend(11, Selectable);
area.Extend(0, Selectable);
Require(area.Selected.SetEquals([0, 9, 11, 18, 19]), "Shrinking an additive drag lost the first selection.");
area.Begin(9, 8, true);
area.Extend(18, Selectable);
Require(area.Selected.SetEquals([0, 11, 19]), "Subtracting a rectangle changed unrelated cells.");
area.Begin(19, 8, true);
area.Extend(19, Selectable);
Require(area.Selected.SetEquals([0, 11]), "Click did not toggle the selected stack.");
area.Begin(0, 8, false);
area.Extend(111, Selectable);
Require(area.Selected.Count == 110, "Large grid selection lost stacks.");
for (int i = 0; i < 10000; i++)
	Require(!area.Extend(111, static _ => throw new Exception("Unchanged cell rescanned.")), "Unchanged cell repainted.");
area.Clear();
Require(area.Selected.Count == 0, "Window state leaked.");
Console.WriteLine("Selection rectangles, additive and subtractive clicks, holes and unchanged cells passed.");
SelectionChecks.Run(Require);
