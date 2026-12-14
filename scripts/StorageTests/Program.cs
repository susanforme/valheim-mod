using System;
using AllInOne.Logistics;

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
