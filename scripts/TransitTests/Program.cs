using AllInOne;
using AllInOne.Vehicles.Boats;
using QuickTeleport.Teleport;
using static Recorder;
using TeleportCreatures;
using AllInOne.Vehicles.Carts;

// Exercise the production Harmony callbacks directly. Player and transport endpoints
// are counters, so these tests do not require Unity or assert multiplayer behavior.
var player = Player.m_localPlayer;
int count = 0;
void Check(bool condition)
{
	if (!condition) throw new InvalidOperationException($"Transit check {count + 1} failed: " + string.Join(",", Calls));
	count++;
}
void Attempt(bool allowed = true, bool ran = true, bool result = true, bool started = true,
	bool error = false, bool repeat = false)
{
	Calls.Clear();
	bool proceed = TransitDeparture.Prefix(player, default, default, allowed, out var state);
	try
	{
		if (error) return; // original threw, Harmony skips the postfix
		player.Moving = started;
		TransitDeparture.Postfix(player, default, default, true, ran && proceed, result, state);
		if (repeat) TransitDeparture.Postfix(player, default, default, true, ran && proceed, result, state);
	}
	finally
	{
		TransitDeparture.Finalizer(player, default, default, state);
		player.Moving = false;
	}
}
void Cancelled()
{
	Check(!Calls.Any(x => x.Contains("accept")) && Calls.Count(x => x == "boat reject") == 1 &&
		Calls.Count(x => x == "cart clear") == 1 && Calls.Count(x => x == "creature clear") == 1);
}
Attempt(allowed: false, ran: false);
Cancelled();
Check(!Calls.Any(x => x.Contains("prepare")));
Attempt(allowed: false); // another prefix re-enabled the original without our checks
Cancelled();
Attempt(ran: false); // a later mod skipped TeleportTo and returned true
Cancelled();
Attempt(result: false);
Cancelled();
Attempt(started: false);
Cancelled();
Attempt(error: true);
Cancelled();
CreatureDeparture.Block = true;
Attempt();
Cancelled();
Check(!Calls.Contains("cart prepare"));
CreatureDeparture.Block = false;
CartDeparture.Block = true;
Attempt();
Cancelled();
CartDeparture.Block = false;
Attempt(repeat: true);
Check(Calls.SequenceEqual(new[] { "creature prepare", "cart prepare", "cart accept", "creature accept", "boat accept", "timer accept", "cart clear", "creature clear" }));
player.Moving = true;
Attempt(); // retry while already moving must not discard the first journey
Check(Calls.Count == 0);
TransitDeparture.Prefix(new Player(), default, default, true, out var remote);
TransitDeparture.Finalizer(player, default, default, remote);
Check(Calls.Count == 0);
TransitDeparture.Prefix(player, default, default, true, out var outer);
bool nestedAllowed = TransitDeparture.Prefix(player, default, default, true, out var inner);
TransitDeparture.Finalizer(player, default, default, inner);
Check(inner == null && Calls.Count == 2);
Check(!nestedAllowed); // A nested call must not bypass the outer departure's checks.
TransitDeparture.Finalizer(player, default, default, outer);
Cancelled();
TransitDeparture.Finalizer(player, default, default, outer);
Cancelled();
Check(!Patch_TeleportWorld_PortalMap.Prefix(new TeleportWorld(), player, false) && PortalMap.Opened == 0);
Check(!Patch_TeleportWorld_PortalMap.Prefix(new TeleportWorld(), player, true) && PortalMap.Opened == 1);
Console.WriteLine($"{count} departure checks passed.");
CreatureAuthorityTests.Run();
PendingRequestTests.Run();

foreach (bool debug in new[] { false, true })
{
	QuickTeleport.QuickTeleportPlugin.DiagnosticsEnabled = debug;
	var policy = new TeleportPolicy(new TeleportProfile(true, .2f, .5f, ArrivalSafety.FullWorld));
	var entry = new ZDO();
	DestinationState Scan() => DestinationStateFactory.FromObjects(new[] { entry });
	policy.MarkPlayerMoved();
	Check(!policy.CanComplete(true, Scan()));
	policy.Advance(.3f, true);
	entry.Revision++;
	Check(!policy.CanComplete(true, Scan()));
	entry.m_uid = new(2);
	Check(!policy.CanComplete(true, Scan()));
	policy.Advance(.3f, true);
	Check(!policy.CanComplete(true, Scan()));
	policy.Advance(.2f, true);
	Check(policy.CanComplete(true, Scan()));
	Check(entry.Reads == (debug ? 5 : 0));
	Check(policy.DestinationMembershipChanges == (debug ? 1 : 0));
	Check(debug ? policy.DestinationRevisionChanges > 0 : policy.DestinationRevisionChanges == 0);
}
Console.WriteLine("Arrival stability preserved with diagnostics on and off.");

Check(BoatPlacementSearch.IsSupportedFootprint(0, 32));
Check(!BoatPlacementSearch.IsSupportedFootprint(32.1f, 1));
Check(!BoatPlacementSnapshot.TryCreate(2, 4, 0, 0, null, "", out _));
foreach (float invalid in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity })
{
	Check(!BoatPlacementSearch.IsSupportedFootprint(invalid, 2));
	Check(!BoatPlacementSearch.SideCandidates(0, 0, invalid, 1, 2).Any());
	Check(!BoatPlacementSnapshot.TryCreate(2, 4, 1, invalid, null, "", out _));
	Check(BoatPlacementSnapshot.TryCreate(2, 4, 1, 0, null, "", out var boat, invalid) &&
		boat.SourceWaterlineOffset == null);
}
Console.WriteLine("Boat bounds and optional waterline checks passed.");
