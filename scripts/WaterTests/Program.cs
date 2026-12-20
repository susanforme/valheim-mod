using AllInOne.Terrain.Caves.Voxels;
using System.IO.Compression;
using AllInOne.Terrain.Water;

static void Check(bool ok, string label)
{
	if (!ok) throw new InvalidOperationException(label);
	Console.WriteLine("OK " + label);
}

static int Cell(int x, int z = 0) => (z + 32) * FloodPage.Size + x + 32;
static float[] Land() => Enumerable.Repeat(2f, FloodPage.Count).ToArray();
static void Run(FloodGrid grid, float seconds = 10, int fps = 200)
{
	for (int i = 0; i < seconds * fps; i++) grid.Step(1f / fps);
}

static float Canal(int fps)
{
	var grid = new FloodGrid();
	var baseMap = Land();
	baseMap[Cell(0)] = -1;
	var ground = (float[])baseMap.Clone();
	for (int x = 1; x <= 5; x++) ground[Cell(x)] = -.04f;
	ground[Cell(6)] = -1;
	ground[Cell(9)] = -3;
	var page = grid.UpdateGround(0, 0, ground, baseMap, true);
	grid.Step(0);
	Check(page.Depth[Cell(1)] == 0, "paused");
	Run(grid, 30, fps);
	Check(page.Depth[Cell(6)] > .05f, $"shallow sea-connected trench at {fps} FPS");
	Check(page.Depth[Cell(9)] == 0, "isolated pit");
	return page.Depth[Cell(6)];
}
Check(Math.Abs(Canal(60) - Canal(240)) < .001f, "fixed simulation time across display rates");

var grid = new FloodGrid();
var original = Land();
original[Cell(0)] = -1;
var heights = (float[])original.Clone();
heights[Cell(1, -1)] = -1;
heights[Cell(1, 1)] = -1;
var page = grid.UpdateGround(0, 0, heights, original, true);
Run(grid);
Check(page.Depth[Cell(1, -1)] > .99f && page.Depth[Cell(1, 1)] == 0, "collision triangle, no flooding across the other diagonal");
Check(grid.Query(.5f, -.5f, out bool wet, out _) && wet, "visible narrow channel");
Check(grid.Query(.5f, .5f, out wet, out _) && !wet, "dry diagonal bank");
heights[Cell(0)] = 1;
heights[Cell(1, -1)] = 1;
grid.UpdateGround(0, 0, heights, original, true);
heights[Cell(0)] = -1;
heights[Cell(1, -1)] = -1;
grid.UpdateGround(0, 0, heights, original, true);
Run(grid);
Check(page.Reclaimed[Cell(0)] && page.Depth[Cell(1,-1)] == 0, "raised seabed remains dry when excavated");

grid.Clear();
original = Land();
original[Cell(-2)] = -1;
heights = (float[])original.Clone();
heights[Cell(-1)] = heights[Cell(0)] = heights[Cell(1)] = -1;
heights[Cell(0)] = .01f;
page = grid.UpdateGround(0, 0, heights, original, true);
Run(grid);
Check(page.Depth[Cell(1)] == 0, "dam stops incoming water");
heights[Cell(0)] = -1;
grid.UpdateGround(0, 0, heights, original, true);
Run(grid);
Check(page.Depth[Cell(1)] > .98f, "reopening wakes a sleeping canal");
heights[Cell(0)] = 1;
heights[Cell(2)] = -1;
grid.UpdateGround(0, 0, heights, original, true);
Run(grid);
Check(Math.Abs(page.Depth[Cell(1)] + page.Depth[Cell(2)] - 1) < .003f && page.Depth[Cell(2)] > .48f,
	"connected basins share stored water without generating any");

grid.Clear();
var leftBase = Land();
leftBase[Cell(30)] = -2;
var left = (float[])leftBase.Clone();
left[Cell(31)] = left[Cell(32)] = -1;
var right = Land();
right[Cell(-32)] = right[Cell(-31)] = -1;
var b = grid.UpdateGround(0, 0, right, Land(), true);
Run(grid);
Check(b.Depth[Cell(-31)] == 0, "missing neighbour is not an ocean");
var a = grid.UpdateGround(-1, 0, left, leftBase, true);
Run(grid);
Check(b.Depth[Cell(-31)] > .98f && b.Depth[Cell(-32)] == a.Depth[Cell(32)], "late-loaded zone across a negative coordinate");
var state = ZoneState.Capture(a);
var bytes = state.Serialize();
Check(bytes.Length == 8987 && BitConverter.ToInt32(bytes) == 1 && BitConverter.ToInt32(bytes, 4) == 65, "v1 water format");
using var compressed = new MemoryStream();
using (var gz = new GZipStream(compressed, CompressionMode.Compress, true)) gz.Write(bytes);
Check(ZoneState.Decode(compressed.ToArray()).Serialize().SequenceEqual(bytes), "GZip round trip");
Check(ZoneState.Decode(new byte[] { 1, 2, 3 }) == null && ZoneState.Deserialize(bytes[..^1]) == null, "damaged data rejected");
grid.Clear();
grid.ApplyRecord(-1, 0, state);
a = grid.UpdateGround(-1, 0, left, leftBase, false);
b = grid.UpdateGround(0, 0, right, Land(), true);
float before = a.Depth[Cell(31)];
Run(grid);
Check(b.Depth[Cell(-31)] > .98f && before == a.Depth[Cell(31)], "remote sea-fed zone acts as read-only water supply");
grid.Clear();
grid.ApplyRecord(-1, 0, state);
left[Cell(30)] = 1;
a = grid.UpdateGround(-1, 0, left, leftBase, false);
b = grid.UpdateGround(0, 0, right, Land(), true);
Run(grid);
Check(b.Depth[Cell(-31)] == 0, "disconnected remote water is not an infinite source");
grid.SetAuthority(a, true);
Run(grid);
Check(b.Depth[Cell(-31)] > .1f, "ownership handoff resumes finite flow");
grid.Clear();
Check(grid.SimulatedSamples == 0 && grid.Page(-1, 0) == null, "session reset");

// Regression for old 0.3.0: 4 cm inlet never wakes at 240 FPS.
foreach (int fps in new[] {60, 240})
{
	grid.Clear();
	original = Land();
	original[Cell(0)] = -1;
	heights = (float[])original.Clone();
	heights[Cell(1)] = -.04f;
	page = grid.UpdateGround(0, 0, heights, original, true);
	Run(grid, 30, fps);
	Check(page.Depth[Cell(1)] > .039f && grid.Sleeping, $"4 cm inlet fills and settles at {fps} FPS");
}

grid.Clear();
original = Land();
original[Cell(32)] = -1;
var ocean = grid.UpdateGround(-1, 0, original, original, false, ready: false);
var shore = Land();
shore[Cell(-32)] = -1;
right = (float[])shore.Clone();
right[Cell(-31)] = -1;
b = grid.UpdateGround(0, 0, right, shore, true);
Run(grid);
Check(!ocean.Loaded && b.Depth[Cell(-31)] > .99f, "natural shore without a terrain compiler");

// The vanilla heightmap stays high after a pickaxe cut. Only columns open to
// the sky should connect seawater through the channel to the lower basin.
var roof = new[] { 1f, -1f, -1f, .5f, -.5f };
var cut = new[] { 1f, -1f, -1f, -.5f, -.5f };
float pavement = OpenSurface.Height(roof, 0, 1, 5, -2f);
float floor = OpenSurface.Height(cut, 0, 1, 5, -2f);
Check(pavement == 1.5f && floor == -1.5f, "topmost voxel crossing, subcell interpolation");
var sea = Land();
sea[Cell(0)] = -2;
var profile = (float[])sea.Clone();
profile[Cell(1)] = pavement;
profile[Cell(2)] = floor;
var bridge = new FloodGrid();
var basin = bridge.UpdateGround(0, 0, profile, sea, true);
Run(bridge);
Check(basin.Depth[Cell(2)] == 0, "intact voxel roof keeps channel disconnected");
profile[Cell(1)] = floor;
bridge.UpdateGround(0, 0, profile, sea, true);
Run(bridge);
Check(basin.Depth[Cell(2)] > 1f, "open voxel trench connects to natural sea");

using var expandedWater = new MemoryStream();
using (var zip = new GZipStream(expandedWater, CompressionMode.Compress, true))
{
	zip.Write(bytes);
	zip.WriteByte(0);
}
Check(ZoneState.Decode(expandedWater.ToArray()) == null, "v1 water format rejects an extra uncompressed byte");

// The sparse candidate list changes only with the terrain or reclaimed
// seabed. A fully flooded low cell must remain in the solver on wakeup.
var sparse = new FloodGrid();
var flat = Land();
flat[Cell(0)] = -1f;
var trench = (float[])flat.Clone();
var sparsePage = sparse.UpdateGround(0, 0, trench, flat, true);
Check(sparsePage.Candidates.Count == 0, "natural sea needs no solver nodes");
trench[Cell(1)] = -1f;
sparse.UpdateGround(0, 0, trench, flat, true);
Run(sparse);
Check(sparsePage.Candidates.Count == 1 && sparsePage.Depth[Cell(1)] > .99f, "full cell remains a flow candidate");
trench[Cell(1)] = 1f;
sparse.UpdateGround(0, 0, trench, flat, true);
Check(sparsePage.Candidates.Count == 0, "grading invalidates the sparse flow index");
trench[Cell(0)] = 1f;
sparse.UpdateGround(0, 0, trench, flat, true);
trench[Cell(0)] = -1f;
sparse.UpdateGround(0, 0, trench, flat, true);
Check(sparsePage.Candidates.Count == 1 && sparsePage.Candidates[0] == Cell(0), "reclaimed seabed becomes an isolated basin");

// River sources are relative to the sea and reconstructed from the section,
// never persisted as standing water.
static float[] River(int x, float height)
{
	var samples = Enumerable.Repeat(float.NegativeInfinity, FloodPage.Count).ToArray();
	samples[Cell(x)] = height;
	return samples;
}

var upland = new FloodGrid();
var hill = Enumerable.Repeat(52f, FloodPage.Count).ToArray();
// A section can touch a natural tile that has no TerrainComp. Its fixed
// source at the border must still feed the neighbouring owner's first cut.
var springBank = (float[])hill.Clone();
springBank[Cell(31)] = springBank[Cell(32)] = 48f;
var firstCut = (float[])hill.Clone();
firstCut[Cell(-32)] = 48f;
upland.SetRiver(FloodGrid.Key(-1, 0), River(31, 50f), true);
var naturalBank = upland.UpdateGround(-1, 0, springBank, springBank, false, ready: false);
var branch = upland.UpdateGround(0, 0, firstCut, hill, true);
Run(upland);
Check(!naturalBank.Loaded && branch.Depth[Cell(-32)] > 1.99f,
	"river on an unedited adjacent tile supplies the first elevated cut");
upland.Clear();
var channel = (float[])hill.Clone();
for (int x = 0; x <= 6; x++) channel[Cell(x)] = 48f;
channel[Cell(7)] = 46f;
channel[Cell(10)] = 45f;
var high = upland.UpdateGround(0, 0, channel, hill, true);
Run(upland);
Check(upland.Sleeping && upland.SimulatedSamples == 0, "dry upland cuts do not participate in simulation");
var river = River(0, 50f);
upland.SetRiver(0, river, true);
upland.Step(0f);
Check(high.Depth[Cell(1)] == 0 && high.IsRiver(Cell(0)), "paused inflow preserves the original river");
Run(upland, 60);
Check(high.Depth[Cell(7)] > 3.99f && high.Depth[Cell(10)] == 0 && upland.SimulatedSamples == 7,
	"elevated river supplies only the connected side channel");
Check(high.Custom && high.Peak > 49.99f && upland.Query(7, 0, out wet, out float level) && wet && Math.Abs(level - 50f) < .01f,
	"highland water has a visible and queryable surface");
Check(upland.Sleeping, "settled upland channel sleeps");
var highSave = ZoneState.Capture(high);
var encoded = highSave.Serialize();
Check(highSave.Levels[Cell(0)] == ZoneState.Dry && BitConverter.ToInt32(encoded) == 2, "river source excluded from highland saves");
using var elevated = new MemoryStream();
using (var gz = new GZipStream(elevated, CompressionMode.Compress, true)) gz.Write(encoded);
var restored = ZoneState.Decode(elevated.ToArray());
Check(restored != null && restored.Serialize().SequenceEqual(encoded) && ZoneState.Deserialize(encoded[..^1]) == null,
	"elevated snapshot round trip above 32 metres and truncated record rejection");
upland.Clear();
upland.ApplyRecord(0, 0, restored);
high = upland.UpdateGround(0, 0, channel, hill, false);
Run(upland);
Check(!high.IsRiver(Cell(0)) && high.Depth[Cell(7)] > 3.99f && high.Depth[Cell(0)] == 0,
	"late join restores high water without stale sources or remote integration");
upland.SetRiver(0, river, true);
upland.SetAuthority(high, true);
channel[Cell(3)] = 51f;
channel[Cell(8)] = 47f;
upland.UpdateGround(0, 0, channel, hill, true);
Run(upland, 30);
Check(high.Depth[Cell(3)] == 0 && high.Depth[Cell(8)] > 0 && high.Depth[Cell(8)] < 2.9f,
	"backfill stops replenishment without lifting a column into the air");
channel[Cell(3)] = 48f;
upland.UpdateGround(0, 0, channel, hill, true);
Run(upland, 60);
Check(high.Depth[Cell(8)] > 2.99f, "reopening a raised bank resumes flow");
upland.SetRiver(0, river, false);
float stored = high.Depth.Sum();
Run(upland, 30);
Check(Math.Abs(high.Depth.Sum() - stored) < .005f, "removal leaves finite branch water");
upland.Clear();
upland.SetRiver(0, river, true);
upland.EnableRivers(false);
high = upland.UpdateGround(0, 0, channel, hill, true);
Run(upland);
Check(!high.Custom && high.Depth.Sum() == 0, "server disable before terrain arrives");
upland.EnableRivers(true);
var other = River(0, 51f);
upland.SetRiver(0, other, true);
upland.SetRiver(0, river, false);
Check(high.Supply(Cell(0), out level) && level == 51f, "overlapping sections survive independent removal");
upland.Remove(0, 0);
high = upland.UpdateGround(0, 0, channel, hill, true);
Check(high.IsRiver(Cell(0)), "section survives terrain reload");
upland.Clear();
Check(FloodGrid.Shore(-3f, float.NegativeInfinity, 1f) == -3f &&
	FloodGrid.Shore(2f, float.NegativeInfinity, 1f) == 1f, "dry edge meets the floor and never rises above the water");
var bank = Land();
bank[Cell(0)] = bank[Cell(1)] = -2;
upland.SetRiver(0, River(0, 0), true);
var coast = upland.UpdateGround(0, 0, bank, Land(), true);
Check(upland.Query(.5f, 0f, out wet, out level) && wet && level == -1f &&
	upland.Query(1f, 0f, out wet, out _) && !wet, "mesh and water query agree at advancing front");
Run(upland);
Check(coast.Depth[Cell(1)] > 1.99f, "sea-level artificial river supplies an inland cut");

upland.Clear();
var valley = (float[])hill.Clone();
for (int x = 2; x <= 15; x++) valley[Cell(x)] = 49f;
var outlet = (float[])valley.Clone();
outlet[Cell(0)] = outlet[Cell(1)] = 48f;
upland.SetRiver(0, river, true);
high = upland.UpdateGround(0, 0, outlet, valley, true);
Run(upland, 45);
Check(high.Depth[Cell(8)] > .01f && high.Depth[Cell(8)] < .95f && high.Depth[Cell(9)] == 0, "overland spread drains at an open edge instead of forming a wall");
var valleySave = ZoneState.Capture(high);
upland.ApplyRecord(0, 0, valleySave);
Run(upland, 45);
Check(high.Depth[Cell(8)] > .01f && high.Depth[Cell(9)] == 0, "reloading cannot extend overland spread");

var large = new FloodGrid();
var drySite = Enumerable.Repeat(48f, FloodPage.Count).ToArray();
for (int z = 5; z < 15; z++)
for (int x = 0; x < 10; x++)
	large.UpdateGround(x, z, drySite, hill, true);
large.Step(.02f);
Check(large.Sleeping && large.SimulatedSamples == 0, "100 disconnected graded zones stay asleep");
var longCut = (float[])hill.Clone();
for (int x = -32; x <= 32; x++) longCut[Cell(x)] = 47f;
var longLeft = large.UpdateGround(0, 0, longCut, hill, true);
var longRight = large.UpdateGround(1, 0, longCut, hill, true);
large.SetRiver(0, River(-32, 50f), true);
Run(large, 240, 50);
Check(large.SimulatedSamples == 127 && longRight.Depth[Cell(25)] > .02f &&
	longRight.Depth[Cell(-32)] == longLeft.Depth[Cell(32)], "long cross-zone trench simulates only 127 owned samples");
var remoteState = ZoneState.Capture(longLeft);
large.Clear();
large.ApplyRecord(0, 0, remoteState);
large.SetRiver(0, River(-32, 50f), true);
longLeft = large.UpdateGround(0, 0, longCut, hill, false);
longRight = large.UpdateGround(1, 0, longCut, hill, true);
before = longLeft.Depth[Cell(31)];
Run(large, 10, 50);
Check(longRight.Depth[Cell(-31)] > .01f && longLeft.Depth[Cell(31)] == before,
	"remote river-fed channel supplies the next owner read-only");

var mouth = new FloodGrid();
var seashore = Land();
seashore[Cell(2)] = -1f;
var delta = (float[])seashore.Clone();
delta[Cell(0)] = delta[Cell(1)] = -1;
mouth.SetRiver(0, River(0, 1), true);
var inlet = mouth.UpdateGround(0, 0, delta, seashore, true);
Run(mouth, 60, 50);
Check(inlet.Depth[Cell(1)] > 1 && inlet.Depth[Cell(1)] < 2 && inlet.Depth[Cell(2)] == 0,
	"elevated river drains to the ocean without raising the sea");
Check(mouth.Sleeping, "steady river discharge does not keep the solver awake");

var breach = new FloodGrid();
var low = Land();
var raised = (float[])low.Clone();
raised[Cell(0)] = raised[Cell(1)] = 5;
raised[Cell(2)] = 7;
breach.SetRiver(0, River(0, 6), true);
var bankPage = breach.UpdateGround(0, 0, raised, low, true);
Run(breach, 10, 50);
Check(bankPage.Depth[Cell(1)] > 0 && bankPage.Depth[Cell(2)] == 0,
	"breached raised bank below the river passes water while a higher crest stays dry");

// A zero budget forces one small batch per Update independent of machine speed.
static (FloodGrid Grid, FloodPage Page) SlicedCanal()
{
	var grid = new FloodGrid();
	var map = Land();
	for (int z = -2; z <= 2; z++)
	for (int x = -24; x <= 24; x++)
		map[Cell(x, z)] = .5f;
	grid.SetRiver(0, River(-24, 1.5f), true);
	return (grid, grid.UpdateGround(0, 0, map, Land(), true));
}

foreach (float dt in new[] { .02f, .2f })
{
	var (sliced, result) = SlicedCanal();
	var (direct, baseline) = SlicedCanal();
	int frames = 0;
	do
	{
		sliced.Step(dt, 0);
		direct.Step(dt, 1000);
		if (++frames > 60) throw new InvalidOperationException("no build progress");
		if (result.PersistDirty || result.Depth.Any(value => value != 0f))
			throw new InvalidOperationException("a partial graph advanced water");
	} while (sliced.Rebuilding);
	Check(frames > 10 && !direct.Rebuilding && ZoneState.Capture(result).Trivial,
		$"sliced build withholds depth and records for {frames} frames, dt={dt}");
	sliced.Step(dt);
	direct.Step(dt);
	Check(result.Depth[Cell(-23)] > 0 && result.Depth[Cell(-23)] < baseline.Depth[Cell(-23)],
		"first flowing frame does not replay the entire backlog");
	for (int i = 0; i <= frames * (int)Math.Round(dt / .02f); i++)
	{
		sliced.Step(dt);
		direct.Step(dt);
	}
	Check(result.Depth.SequenceEqual(baseline.Depth), $"sliced and immediate depths agree after catch-up, dt={dt}");
}

var (editing, edited) = SlicedCanal();
editing.Step(.02f, 0);
editing.Step(0);
Check(editing.Rebuilding && editing.SimulatedSamples == 0, "pause holds an unpublished build");
var dam = (float[])edited.Ground.Clone();
for (int z = -2; z <= 2; z++) dam[Cell(-23, z)] = 2f;
editing.UpdateGround(0, 0, dam, Land(), true);
Run(editing, 2, 50);
Check(edited.Depth[Cell(-22)] == 0 && edited.Depth[Cell(-24, 1)] > 0, "dam cancels a pending channel search");
var (handoff, handingOff) = SlicedCanal();
for (int i = 0; i < 18; i++) handoff.Step(.02f, 0);
Check(handoff.Rebuilding, "large pipe table is built incrementally");
handoff.SetAuthority(handingOff, false);
Run(handoff, 2, 50);
Check(handingOff.Depth.Sum() == 0 && handoff.Sleeping, "ownership transfer cancels partially linked pipes");
handoff.SetAuthority(handingOff, true);
handoff.Step(.02f, 0);
handoff.EnableRivers(false);
Run(handoff, 2, 50);
Check(handingOff.Depth.Sum() == 0 && handoff.Sleeping, "server disable cancels queued supply");
handoff.EnableRivers(true);
handoff.Step(.02f, 0);
handoff.Remove(0, 0);
handoff.Clear();
handoff.UpdateGround(0, 0, handingOff.Ground, hill, true);
Run(handoff);
Check(handoff.Sleeping && handoff.SimulatedSamples == 0, "no pending search survives unload and reset");

// The only local cut borders a much larger remote sea-fed basin.
// Scanning 252 border cells and 1024 connected wet cells should yield
// every 32 operations. A second pass over the wet cells is unnecessary.
var crossOwner = new FloodGrid();
var remoteBed = Land();
var remoteSea = Land();
var suppliedState = new ZoneState();
Array.Fill(suppliedState.Levels, ZoneState.Dry);
for (int z = -16; z < 16; z++)
for (int x = 0; x < 32; x++)
{
	remoteBed[Cell(x, z)] = -1;
	suppliedState.Levels[Cell(x, z)] = 0;
}
remoteSea[Cell(-1)] = remoteBed[Cell(-1)] = -1;
crossOwner.ApplyRecord(-1, 0, suppliedState);
var upstream = crossOwner.UpdateGround(-1, 0, remoteBed, remoteSea, false);
var localBed = Land();
localBed[Cell(-32)] = -1;
var downstream = crossOwner.UpdateGround(0, 0, localBed, Land(), true);
int slices = 0;
do
{
	crossOwner.Step(.02f, 0);
	if (++slices > 150) throw new InvalidOperationException("remote trace stalled");
} while (crossOwner.Rebuilding);
Check(slices >= 40 && slices <= 42 && downstream.Depth[Cell(-32)] == 0,
	"remote supply traversal caches each wet cell in one sliced pass");
Run(crossOwner, 5, 50);
Check(downstream.Depth[Cell(-32)] > .98f && upstream.Depth[Cell(31)] == 1f && !upstream.Authority, "sliced supply is read-only on the remote owner");

// Both builds take more than ten frames. Changing a different owner's
// isolated pond must not discard the work or reset the catch-up clock.
var (busy, flowing) = SlicedCanal();
var (quiet, control) = SlicedCanal();
var distant = busy.UpdateGround(-2, 0, flowing.Ground, Land(), false);
quiet.UpdateGround(-2, 0, control.Ground, Land(), false);
var pond = new ZoneState();
Array.Fill(pond.Levels, ZoneState.Dry);
for (int frame = 0; frame < 100; frame++)
{
	if (frame % 10 == 0)
	{
		pond.Levels[Cell(1)] = 700 + frame;
		busy.ApplyRecord(-2, 0, pond);
	}
	busy.Step(.02f, 0);
	quiet.Step(.02f, 0);
}
Check(control.Depth[Cell(-23)] > 0 && flowing.Depth.SequenceEqual(control.Depth) &&
	Math.Abs(distant.Depth[Cell(1)] - .29f) < .0001f,
	"remote updates do not starve an unrelated sliced build or change its integration");

var (adjacent, ownCut) = SlicedCanal();
adjacent.UpdateGround(-1, 0, ownCut.Ground, Land(), false);
for (int frame = 0; frame < 100; frame++)
{
	pond.Levels[Cell(1)] = 700 + frame;
	adjacent.ApplyRecord(-1, 0, pond);
	adjacent.Step(.02f, 0);
}
Check(ownCut.Depth.SequenceEqual(control.Depth),
	"an isolated pond on the adjacent tile cannot reset a local build");

// A depth change on a live supply updates the pressure, even while the
// corresponding search is still yielding. It must not restart that search.
var oscillating = new FloodGrid();
oscillating.ApplyRecord(-1, 0, suppliedState);
oscillating.UpdateGround(-1, 0, remoteBed, remoteSea, false);
var live = oscillating.UpdateGround(0, 0, localBed, Land(), true);
for (int frame = 0; frame < 200; frame++)
{
	suppliedState.Levels[Cell(31)] = suppliedState.Levels[Cell(31, 1)] = frame % 2 == 0 ? -800 : -700;
	oscillating.ApplyRecord(-1, 0, suppliedState);
	oscillating.Step(.02f, 0);
}
Check(live.Depth[Cell(-32)] > .15f && live.Depth[Cell(-32)] <= .301f && !oscillating.Rebuilding,
	"live remote pressure converges despite a snapshot on every frame");
suppliedState.Levels[Cell(31)] = suppliedState.Levels[Cell(31, 1)] = 0;
oscillating.ApplyRecord(-1, 0, suppliedState);
oscillating.Step(.02f, 0);
Check(!oscillating.Rebuilding, "a pressure-only change does not rebuild the supply graph");
Run(oscillating, 5, 50);
Check(live.Depth[Cell(-32)] > .98f, "a pressure update wakes the existing inlet");

var drying = new FloodGrid();
drying.ApplyRecord(-1, 0, suppliedState);
drying.UpdateGround(-1, 0, remoteBed, remoteSea, false);
var isolated = drying.UpdateGround(0, 0, localBed, Land(), true);
for (int frame = 0; frame < 20; frame++) drying.Step(.02f, 0);
Check(drying.Rebuilding, "the remote supply trace is in flight");
var closed = ZoneState.Deserialize(suppliedState.Serialize());
for (int z = -16; z < 16; z++) closed.Levels[Cell(29, z)] = ZoneState.Dry;
drying.ApplyRecord(-1, 0, closed);
for (int frame = 0; frame < 100; frame++) drying.Step(.02f, 0);
Check(drying.Sleeping && isolated.Depth[Cell(-32)] == 0,
	"a remote cut made during a trace cannot leak a stale step of water");

// A more distant page matters if the neighbouring owner depends on it.
var relay = new FloodGrid();
var relayBed = Land();
var full = new ZoneState();
Array.Fill(full.Levels, ZoneState.Dry);
for (int x = -32; x <= 32; x++)
{
	relayBed[Cell(x)] = -1f;
	full.Levels[Cell(x)] = 0;
}
var spring = Land();
spring[Cell(0)] = -1f;
var interrupted = ZoneState.Deserialize(full.Serialize());
interrupted.Levels[Cell(8)] = ZoneState.Dry;
relay.ApplyRecord(-2, 0, interrupted);
relay.ApplyRecord(-1, 0, full);
relay.UpdateGround(-2, 0, relayBed, spring, false);
relay.UpdateGround(-1, 0, relayBed, Land(), false);
var receiver = relay.UpdateGround(0, 0, localBed, Land(), true);
Run(relay, 3, 50);
Check(relay.Sleeping && receiver.Depth[Cell(-32)] == 0, "a dry gap in a remote relay stops replenishment");
relay.ApplyRecord(-2, 0, full);
Run(relay, 3, 50);
Check(receiver.Depth[Cell(-32)] > .9f, "a changed remote supply path wakes a sleeping local cut");

// Keep the timed diagnostic separate from deterministic correctness checks.
if (args.Contains("--stress"))
{
	var bed = Land();
	for (int z = -30; z <= 30; z++)
	for (int x = -30; x <= 30; x++)
		bed[Cell(x, z)] = .5f;
	var load = new FloodGrid();
	for (int z = 0; z < 4; z++)
	for (int x = 0; x < 4; x++)
	{
		load.UpdateGround(x, z, bed, Land(), true);
		load.SetRiver(FloodGrid.Key(x, z), River(-24, 1.5f), true);
	}
	load.UpdateGround(-2, 0, bed, Land(), false);
	var watch = new System.Diagnostics.Stopwatch();
	var times = new double[500];
	int firstWet = -1;
	for (int frame = 0; frame < times.Length; frame++)
	{
		watch.Restart();
		if (frame % 50 == 0)
		{
			pond.Levels[Cell(1)] = 700 + frame;
			load.ApplyRecord(-2, 0, pond);
		}
		load.Step(.02f, .25);
		times[frame] = watch.Elapsed.TotalMilliseconds;
		if (firstWet < 0 && load.Page(0, 0).Depth[Cell(-23)] > 0) firstWet = frame;
	}
	Array.Sort(times);
	Console.WriteLine($"16 basins, 500 frames: first wet frame {firstWet}, depth {load.Page(0, 0).Depth[Cell(-23)]:F4}, " +
		$"median {times[249]:F3} ms, p95 {times[474]:F3} ms, max {times[499]:F3} ms");
	Check(firstWet >= 0, "16 basins make progress with a remote snapshot every second");
}
