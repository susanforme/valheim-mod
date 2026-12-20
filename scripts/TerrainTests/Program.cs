using AllInOne;

PlantSurfaceChecks.Run();
CropRecoveryChecks.Run();
TerrainHitChecks.Run();

var calls = new List<Tile>();
Action<Tile> duringRefresh = null;
var work = new SurfaceChanges<Tile>(tile =>
{
	calls.Add(tile);
	duringRefresh?.Invoke(tile);
});
var original = new Tile(1);
var neighbor = new Tile(2);
var replacement = new Tile(1);

void Expect(string scenario, params Tile[] expected)
{
	if (!calls.SequenceEqual(expected)) throw new Exception(scenario);
	calls.Clear();
}

for (int i = 0; i < 522; i++)
	if (work.Mark(original) != (i == 0)) throw new Exception("duplicate surface invalidation");
work.Flush();
work.Flush();
Expect("one projection for bulk replay", original);

work.Mark(original);
work.Mark(neighbor);
work.Flush(original);
work.Flush(original);
Expect("view reset flushes only the pending tile", original);
work.Flush();
Expect("neighbor still pending", neighbor);

work.Mark(original);
work.Flush(original);
work.Mark(original);
work.Flush();
Expect("a second edit before a same-frame save is not lost", original, original);

work.Mark(original);
work.Forget(original);
work.Mark(replacement);
work.Forget(original);
work.Flush();
Expect("old unload cannot drop the replacement", replacement);

duringRefresh = tile =>
{
	work.Mark(tile);
	work.Mark(neighbor);
	work.Flush();
};
work.Mark(original);
work.Flush();
Expect("no recursive draining", original);
duringRefresh = null;
work.Flush(neighbor);
work.Flush();
Expect("changes caused during projection survive", neighbor, original);

duringRefresh = _ => { work.Clear(); work.Mark(replacement); };
work.Mark(original);
work.Mark(neighbor);
work.Flush();
if (calls.Count != 1) throw new Exception("old-world work carried over");
calls.Clear();
duringRefresh = null;
work.Flush();
Expect("new world can populate during cleanup", replacement);

work.Mark(neighbor);
duringRefresh = _ => throw new InvalidOperationException();
try { work.Flush(); } catch (InvalidOperationException) { }
duringRefresh = null;
work.Mark(neighbor);
work.Flush();
Expect("failed callback must not block future updates", neighbor, neighbor);
Console.WriteLine("Terrain surface batching and lifecycle passed");

var queue = new TerrainVisualQueue<Tile>(calls.Add);
for (int i = 0; i < 200; i++) queue.Schedule(original);
queue.Schedule(neighbor);
queue.Drain(10, () => false);
Expect("one guaranteed refresh", original);
queue.Schedule(original);
queue.Drain(11, () => false);
queue.Drain(13, () => false);
Expect("defers optional work under load");
queue.Drain(14, () => false);
Expect("dirty tile cannot starve its neighbor", neighbor);
queue.Cancel(original);
queue.Schedule(replacement);
queue.Drain(15, () => true);
Expect("unload drops the queued surface", replacement);
queue.Schedule(original);
queue.Schedule(neighbor);
queue.Schedule(replacement);
int spare = 2;
queue.Drain(17, () => spare-- > 0);
Expect("stop when shared budget runs out", original, neighbor);
queue.Clear();
queue.Schedule(original);
queue.Drain(int.MaxValue, () => false);
queue.Schedule(neighbor);
queue.Drain(int.MinValue + 3, () => false);
Expect("new session and frame counter rollover", original, neighbor);
Console.WriteLine("Terrain visual deadlines passed");

sealed class Tile(int zone)
{
	internal readonly int Zone = zone;
}
