using System;
using System.Collections.Generic;
using AllInOne;
using VNEI.Logic;
using VNEI.UI;

static void Require(bool ok, string message)
{
	if (!ok) throw new InvalidOperationException(message);
}

{
    const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
    var patch = typeof(AllInOne.Recipes.NativeBatch);
    var begin = patch.GetMethod("AllInOne_BeginBatch", flags).CreateDelegate<Func<InventoryGui, bool, bool>>();
    var finish = patch.GetMethod("AllInOne_FinishBatch", flags).CreateDelegate<Action<InventoryGui, Exception>>();
    var gui = InventoryGui.instance;
    CraftQueue.SelectedAmount = 8;
    Require(!begin(gui, true) && !gui.m_touchMultiCrafting, "Insufficient batch started");
    CraftQueue.SelectedAmount = 7;
    gui.m_selectedRecipe.Recipe.m_requireOnlyOneIngredient = true;
    Require(!begin(gui, true), "Missing alternative ingredient");
    gui.m_selectedRecipe.Recipe.m_requireOnlyOneIngredient = false;
    Require(begin(gui, true) && gui.m_touchMultiCrafting && gui.m_multiCraftAmount == 7 &&
        gui.m_multiCraftDuration == gui.m_craftDuration, "Seven runs did not share a single timer");
    gui.m_craftTimer = 1;
    gui.m_multiCrafting = gui.m_touchMultiCrafting;
    gui.m_touchMultiCrafting = false;
    finish(gui, null);
    Require(!begin(gui, true) && gui.m_multiCraftAmount == 7, "Double click or permit wait lost batch");
    gui.m_craftTimer = -1;
    finish(gui, null);
    Require(!gui.m_multiCrafting && gui.m_multiCraftAmount == 5 && gui.m_multiCraftDuration == 10 &&
        CraftQueue.SelectedAmount == 1, "Batch state leaked into next recipe");
}

var open = typeof(StationSession).GetMethod("AllInOne_BeginInventory",
    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).CreateDelegate<Action<int>>();
var player = Player.m_localPlayer;
var bench = player.m_currentStation = new CraftingStation();
player.m_inCraftingStation = true;
open(3);
Require(player.m_currentStation == bench && player.m_inCraftingStation, "Normal station interaction lost the workbench.");
open(1);
Require(player.m_currentStation == null && !player.m_inCraftingStation && player.m_zanim.Crafting == 0,
    "Tab inherited the workbench or the deferred inventory close.");
player.m_currentStation = bench;
bench.Near = false;
open(3);
Require(player.m_currentStation == null, "Out-of-range station retained.");
player.m_currentStation = bench;
bench.Near = true;
bench.isActiveAndEnabled = false;
open(3);
Require(player.m_currentStation == null, "Disabled station retained.");
open(1);

int entries = 0, completed = 0, disposed = 0;
IEnumerable<byte> Catalog()
{
    try
    {
        for (int i = 1; i <= 5310 + 8540; ++i)
        {
            Require(++entries == i, "Duplicated or skipped catalog record.");
            yield return 0;
        }
        completed++;
    }
    finally { disposed++; }
}
using (var canceled = new IndexBatch(Catalog()))
    Require(!canceled.Advance(0) && entries == 1, "An expired frame should still make one step.");
Require(disposed == 1 && completed == 0, "A world change should discard unfinished catalog work.");
entries = 0;
using (var resumed = new IndexBatch(Catalog()))
{
    for (int i = 1; i <= 5310; ++i)
        Require(!resumed.Advance(0) && entries == i && completed == 0, "Partial catalog published early.");
    Require(resumed.Advance(long.MaxValue) && entries == 13850 && completed == 1, "Incomplete synchronous finish.");
}
Require(disposed == 2, "Catalog iterator leaked.");
Console.WriteLine("Catalog scheduling passed partial, canceled, restarted and synchronous completion checks.");

var craftingGrid = PanelLayout.Fit(590, 660, PanelLayout.CraftingHeader);
Require(craftingGrid == (11, 9, 1f), "The crafting grid should fill the panel at native inventory scale.");
Require(PanelLayout.Fit(0, 0, PanelLayout.CraftingHeader) == default, "A hidden panel must wait for layout.");
Require(PanelLayout.Fit(590, 660, PanelLayout.AugaHeader) == (11, 10, 1f), "Auga already reserves tab space.");
foreach (int header in new[] { PanelLayout.CraftingHeader, PanelLayout.AugaHeader })
foreach (int width in new[] { 260, 310, 480, 560, 590, 760, 1200 })
foreach (int height in new[] { 280, 410, 600, 659, 660, 780, 1080 })
{
    var (columns, rows, scale) = PanelLayout.Fit(width, height, header);
    Require(columns >= 6 && rows >= 4 && scale > 0 && scale <= 1, "Unusable encyclopedia grid.");
    Require((columns * 50 + 10) * scale <= width + 0.01f, "Grid exceeds panel width.");
    Require((rows * 50 + 100) * scale + header + 10 <= height + 0.01f, "Grid overlaps the tabs or footer.");
    if (width >= 310 && height >= header + 310) Require(scale == 1, "Normal panels should inherit canvas scale.");
}
Console.WriteLine("Encyclopedia layout passed hidden, narrow, standard, resized and Auga panel checks.");

Require(PanelLayout.Tabs(0, 0, 0, 105, 1) == default, "Hidden tab strip must wait for layout.");
foreach (int count in new[] { 1, 2, 4, 5, 6, 9, 4, 2 })
foreach (float panelWidth in new[] { 260f, 396f, 590f, 760f })
foreach (float firstX in new[] { -550f, -270f, 75f })
{
    float left = -panelWidth / 2, right = panelWidth / 2;
    // A wider third-party tab followed by the encyclopedia at the right edge.
    float total = (count - 1) * 103 + 130;
    var (x, ratio, gap) = PanelLayout.Tabs(left, right, firstX, total, count);
    Require(x >= left && ratio > 0 && ratio <= 1 && gap >= 0, "Invalid tab placement or scale.");
    if (total + 4 * (count - 1) + 16 <= panelWidth)
        Require(ratio == 1, "Hiding tabs should restore the original widths.");
    for (int i = 0; i < count; i++)
    {
        x += (i == 0 ? 130 : 103) * ratio;
        Require(x <= right + .01f, "The last tab went outside the visible crafting panel.");
        x += gap;
    }
}
Console.WriteLine("Crafting tab bounds passed for narrow, resized and crowded panels.");

foreach (float title in new[] { 64f, 118f, 64f })
foreach (float panel in new[] { 590f, 396f, 260f })
{
    var (x, ratio, gap, bookRatio) = PanelLayout.CraftingTabs(0, panel, 0, 400, 4, 100, title);
    Require(ratio > 0 && bookRatio > 0 && x + 300 * ratio + 100 * bookRatio + gap * 3 <= panel + .01f,
        "Matching the crafting font pushed a tab outside the panel.");
    Require(100 * bookRatio >= title - .01f, "Encyclopedia label lost space after a language or width change.");
}

Require(!CraftProgress.OwnsQueue(true, false, true, false), "Display controls own their recipe queue.");
Require(!CraftProgress.OwnsQueue(true, false, false, true), "Native multi-craft cannot also run the custom queue.");
Require(CraftProgress.OwnsQueue(false, true, true, false), "Upgrade queue remains available when display handles regular crafts.");
Require(!CraftProgress.OwnsQueue(false, false, false, false), "Recycling has no craft queue.");
var progress = new CraftProgress();
progress.Begin(4);
Require(progress.Finish() == 0, "A stopped timer without a craft cancels the queue.");
progress.Begin(4);
Require(progress.Record(2, 3, false, true) == 0 && progress.Finish() == 0, "A denied craft cannot advance the queue or pins.");
progress.Begin(4);
Require(progress.Record(2, 2, true, true) == 0 && progress.Finish() == 0, "No completed craft on inventory failure.");
progress.Begin(4);
Require(progress.Record(2, 3, true, false) == 0 && progress.Finish() == 0, "An unsuccessful upgrade cannot advance the queue.");
progress.Begin(4);
Require(progress.Record(2, 3, true, true) == 1 && progress.Finish() == 3, "Both the queue and pin list consume one successful craft.");
Require(progress.Finish() == 0, "A completion cannot advance twice.");
progress.Begin(4);
Require(progress.Record(2, 4, true, true) == 2 && progress.Finish() == 2, "Count completed recipes, not timer events.");
progress.Begin(4);
progress.Reset();
Require(progress.Record(1, 2, true, true) == 1 && progress.Finish() == 0, "Independent crafts can unpin after cancelling the queue without restarting it.");
Require(progress.Record(float.NaN, 2, true, true) == 0, "A missing profile cannot signal success.");

var bag = new Stock(false, 1, 0);
var first = new Stock(true, 1, 4);
var second = new Stock(true, 3, 1);
var sources = new List<Stock> { bag, first, second };
Require(first.Count("wood", -1) == 4 && first.Count("wood", 1) == 1, "Reserve once per item and chest, not per tier.");
Require(MaterialPlan<Stock>.Tier(sources, "wood", 2, 5) == 1, "Choose the lowest sufficient tier across inventories.");
Require(MaterialPlan<Stock>.Tier(sources, "wood", 2, 6) == 0, "Do not combine tiers to meet a single tier requirement.");
Require(bag.Claims + first.Claims + second.Claims == 0, "Preview must never claim stock.");

var plan = new MaterialPlan<Stock>();
plan.Require("wood", 2, 2);
plan.Require("wood", 2, 2);
Require(plan.Prepare(sources, -1), "Merge duplicate recipe entries before allocation.");
Require(bag.Low == 1 && first.Low == 1 && second.Low == 3, "Preflight must be read-only.");
second.Writable = false;
Require(!plan.Commit() && bag.Low == 1 && first.Low == 1, "Permission changed. No partial debit.");
second.Writable = true;
Require(plan.Prepare(sources, -1) && plan.Commit(), "Commit after successful preparation.");
Require(bag.Low == 0 && first.Low == 0 && second.Low == 1 && first.High == 4, "Exact debit and quality.");
Require(!plan.Commit(), "Repeated commit must be rejected.");

var handoff = new MaterialPlan<Stock>();
handoff.Require("wood", 1, 2);
first.Writable = false;
Require(!handoff.Prepare(sources, 2) && handoff.AwaitingHandoff && !handoff.Commit(), "Pending handoff never spends items.");
first.Writable = true;
Require(handoff.Prepare(sources, 2) && !handoff.AwaitingHandoff, "Fresh check after handoff.");
var specific = new MaterialPlan<Stock>();
specific.Require("wood", 2, 2);
Require(specific.Prepare(sources, 2) && specific.Commit() && first.High == 2, "Respect explicit quality.");
var shortage = new MaterialPlan<Stock>();
shortage.Require("wood", 1, 2);
shortage.Require("missing", 1, 1);
Require(!shortage.Prepare(sources, -1) && !shortage.Commit() && first.High == 2, "Insufficient second material must not consume the first.");
var stale = new MaterialPlan<Stock>();
stale.Require("wood", 1, 2);
Require(stale.Prepare(sources, -1), "Prepare before inventory changes.");
second.Low = 0;
Require(!stale.Commit() && second.High == 1, "Recheck reserves before commit.");
Require(MaterialBudget.Batches(new[] { new[] { 1, 1 } }, 2, false) == 0, "Mixed quality cannot fund a batch.");
Require(MaterialBudget.Batches(new[] { new[] { 0, 0 }, new[] { 2, 2 } }, 2, true) == 1, "Reserve cannot be consumed twice across tiers.");
Require(MaterialBudget.Batches(new[] { new[] { 1, 1 }, new[] { 1, 2 } }, 2, true) == 2, "Spend personal inventory before the chest.");
var permit = new CraftPermit(72, 5f);
Require(!permit.Reply(71, true, 2f) && !permit.Answered, "Late response for a previous operation.");
Require(permit.Reply(72, true, 2f) && !permit.Reply(72, false, 3f), "Only the first correlated reply is accepted.");
Require(permit.Use(4f) && !permit.Use(4f), "A single response cannot repeat a batch operation.");
var late = new CraftPermit(73, 5f);
Require(!late.Reply(73, true, 6f) && !late.Use(6f), "Timeout cannot authorize a later craft.");
var denied = new CraftPermit(74, 5f);
Require(denied.Reply(74, false, 2f) && !denied.Use(3f), "Server denial must stop the craft.");
// The same physical source cannot fund a second debit in a single operation.
var aliased = new Stock(false, 1, 0);
var doubleSpend = new MaterialPlan<Stock>();
doubleSpend.Require("wood", 2, 2);
Require(!doubleSpend.Prepare(new() { aliased, aliased }, 1) && !doubleSpend.Commit() && aliased.Low == 1,
	"An aliased inventory funded the same cost twice.");
var overflow = new MaterialPlan<Stock>();
overflow.Require("wood", int.MaxValue, 1);
overflow.Require("wood", 1, 1);
Require(!overflow.Prepare(sources, -1), "Overflowing duplicate costs must reject the action.");
Require(MaterialBudget.Batches(new[] { new[] { int.MaxValue }, new[] { int.MaxValue } }, 2, false) == int.MaxValue,
	"High stack limits wrapped a valid batch count.");
var charges = new MaterialCosts();
charges.Add("wood", 2, 1);
charges.Add("wood", 3, 1);
Require(charges.Items["wood"].Amount == 5, "Batch preview must sum repeated ingredients");
var options = new MaterialCosts();
options.Add("wood", 2, 1, true);
options.Add("wood", 3, 1, true);
Require(options.Items["wood"].Amount == 2, "Alternative ingredients must not count the same stock twice");
Require(!MaterialBudget.ValidTier(1, 3, -1, 0), "Wildcard tier bypassed quality-specific authorisation");
Require(!MaterialBudget.ValidTier(1, 3, 2, 1), "Two boxes submitted incompatible tiers");
Require(MaterialBudget.ValidTier(1, 3, 2, 2) && MaterialBudget.ValidTier(0, 3, -1, 0), "Legitimate tiers rejected");
Require(MaterialBudget.ValidTier(-1, 3, -1, 0) && !MaterialBudget.ValidTier(-1, 3, -1, 2),
	"Batch planting must accept the same unqualified seed tier as single placement.");
var itemSnapshot = new ReclaimSnapshot(8, 2, 1);
Require(itemSnapshot.Matches(8, 2, 1) && !itemSnapshot.Matches(1, 2, 1) &&
	!itemSnapshot.Matches(8, 1, 1) && !itemSnapshot.Matches(8, 2, 3), "Stale reclaim preview admitted");
var inputs = new RecipeInputs<object>();
object a = new(), b = new();
var recipes = new List<object>{ a, b };
inputs.Save(recipes);
Require(inputs.Matches(recipes), "Unchanged page should be reused");
recipes[1] = new object();
Require(!inputs.Matches(recipes), "A different recipe list with the same size reused stale filters");
inputs.Clear();
Require(!inputs.Matches(new() { a, b }), "Cache survived close");
var seeds = new Stock(false, 1, 0);
CraftFromContainers.CheckPlantMaterials();
var extra = new MaterialPlan<Stock>();
extra.Require("wood", 2, 2);
Require(!extra.PayPersonal(seeds) && seeds.Low == 1 && !extra.Paid, "Unfunded extra placement must not spawn");
seeds.Low++;
Require(extra.PayPersonal(seeds) && seeds.Low == 0 && extra.Paid, "Paid placement must spend exactly once");
Require(!extra.Prepare(new() { seeds }, -1) && !extra.Paid, "Old payment status leaked into another placement");
Require(!MaterialBudget.Refundable(true, true) && !MaterialBudget.Refundable(false, false) &&
	MaterialBudget.Refundable(true, false), "Reclaim returned all alternatives or used a disabled recipe");
Require(MaterialBudget.Uncredited(10, 48, 50) == 8 && MaterialBudget.Uncredited(10, 48, 48) == 10 &&
	MaterialBudget.Uncredited(10, 48, 58) == 0, "Partial inventory merges duplicated a ground refund.");
var grid = new PlantBudget<string>(12, 2, 10f);
Require(grid.Add("box1/rev1/seed", 3) && !grid.Add("box1/rev1/seed", 10), "Aliased box inflated a planting allowance");
grid.Add("box2/rev3/stone", 2);
var row = new List<(string, int)> { ("box1/rev1/seed", 1), ("box2/rev3/stone", 1) };
Require(!grid.Reply(11, true, 1) && !grid.Use(row, 2), "Previous request or missing reply allowed planting");
Require(grid.Reply(12, true, 2) && !grid.Reply(12, true, 2), "Duplicate batch authorization");
Require(!grid.Use(new() { ("box1/rev1/seed", 2), ("box2/rev4/stone", 1) }, 3), "Ownership change accepted");
Require(!grid.Use(new() { ("box1/rev1/seed", 4) }, 3), "Overdrawn allowance accepted");
Require(!grid.Use(new() { ("box1/rev1/seed", 2), ("box1/rev1/seed", 2) }, 3), "Repeated debit overdrawn");
Require(grid.Use(row, 3) && grid.Use(row, 4) && !grid.Use(row, 4), "A batch must fund precisely two payments");
var expiry = new PlantBudget<string>(13, 1, 5f);
expiry.Add("seed", 10);
Require(expiry.Reply(13, true, 1) && !expiry.Use(new() { ("seed", 1) }, 5), "Expired grid authorization reused");
var refusal = new PlantBudget<string>(14, 1, 10f);
refusal.Add("seed", 1);
Require(refusal.Reply(14, false, 2) && !refusal.Use(new() { ("seed", 1) }, 3), "Denied grid authorization reused");
var preview = new MaterialCountSnapshot();
int Preview()
{
	preview.Clear();
	for (int box = 0; box < 80; ++box)
	{
		preview.BeginBox();
		preview.Add("wood", 5, true);
		preview.Add("wood", 2, true);
		preview.Add("stone", 1, true);
		preview.Add("iron", 4, false);
	}
	return preview.Read("wood", int.MaxValue);
}
Require(Preview() == 480 && preview.Read("wood", 10) == 10 && preview.Read("stone", 8) == 0 &&
	preview.Read("iron", 500) == 320, "Per-box reserve, repeated stacks or count cap changed.");
long allocated = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < 1000; i++) Preview();
long bytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
Require(bytes == 0, "Material counts allocated after warm-up.");
Require(!preview.Matches(0, 0, false), "Unpublished material counts were visible.");
preview.Publish(5, 0, true);
Require(preview.Matches(5, 0, true) && !preview.Matches(6, 0, true) && !preview.Matches(5, 1, true) &&
	!preview.Matches(5, 0, false), "Warehouse update, world level or reserve change reused stale UI totals.");
preview.Clear();
Require(!preview.Matches(5, 0, true) && preview.Read("wood", 32) == 0, "Stale material preview");
Console.WriteLine($"Crafting tests passed, 80 boxes x 1000 preview counts allocated {bytes} bytes.");

sealed class Stock(bool reserve, int low, int high) : IMaterialSource
{
	public object Identity => this;
	public int Low = low, High = high, Claims;
	public bool Writable = true;
	public int Count(string name, int quality) => name == "wood" ? MaterialBudget.Available(
		Low + High, quality switch { 1 => Low, 2 => High, _ => Low + High }, reserve) : 0;
	public bool Acquire() { Claims++; return Writable; }
	public bool CanWrite => Writable;
	public void Spend(string name, int quality, int amount)
	{
		if (quality == 1) Low -= amount;
		else if (quality == 2) High -= amount;
		else throw new InvalidOperationException("Missing quality.");
	}
}
