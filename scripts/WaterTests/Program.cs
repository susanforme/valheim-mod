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
