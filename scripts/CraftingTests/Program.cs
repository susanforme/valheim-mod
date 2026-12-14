using System;
using System.Collections.Generic;
using AllInOne;

static void Require(bool ok, string message)
{
	if (!ok) throw new InvalidOperationException(message);
}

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
Console.WriteLine("Crafting tests passed");

sealed class Stock(bool reserve, int low, int high) : IMaterialSource
{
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
