using Magic_Supremacy;

static void Check(bool ok, string reason)
{
    if (!ok) throw new InvalidOperationException(reason);
}

var index = new RikoWorldIndex();
var results = new List<ZDO>();
string[] types = ["Forest", "Swamp", "Mountain", "Plains", "Mist", "Ash"];
foreach (string type in types) index.Register(type);
var world = new ZDOMan(512 * 512);
var first = world.Add(0, types[0]);
world.m_portalObjects.Add(1, [first, world.Add(-1, types[0])]);
for (int i = 1; i < types.Length; i++) world.Add(i * 40000, types[i]);
var killed = world.Add(2, types[0]);
killed.Killed = 1;
var moving = world.Add(210000, types[0]);
var invalid = world.Add(5, types[0]);
invalid.Valid = false;
for (int i = 0; i < 100000; i++) world.Add(i, "Other");

Check(!index.Advance(world, 0) && index.Scanning, "the first update scanned a whole world");
Check(index.Alive(types[0], results) == int.MaxValue, "partial count allowed spawning");
index.Collect(types[0], results);
Check(results.Count == 0, "partial results used for cleanup");
// Change both sides of the cursor during the scan.
world.m_objectsBySector[210000].Remove(moving);
world.m_objectsBySector[0].Add(moving);
index.Observe(moving);
var spawned = world.Add(1, types[0]);
index.Observe(spawned);
index.Observe(spawned);
var removed = world.Add(0, types[0]);
index.Observe(removed);
world.Live.Remove(removed.m_uid);
int updates = 1;
while (!index.Advance(world, 1)) Check(++updates < 500, "index failed to finish");
Check(updates >= 63, "sparse sectors were not budgeted");
Check(index.Alive(types[0], results) == 4, "duplicate, dead, portal, invalid, moved or newly spawned ID");
foreach (string type in types.Skip(1)) Check(index.Alive(type, results) == 1, type);
index.Collect(types[0], results);
Check(results.Count == 5 && results.Contains(killed), "delayed cleanup lost a killed ZDO");
first.Killed = 1;
Check(index.Alive(types[0], results) == 3, "stale alive count");
spawned.Hash = types[2].GetStableHashCode();
index.Observe(spawned);
Check(index.Alive(types[0], results) == 2 && index.Alive(types[2], results) == 2, "prefab changed");
world.Live.Remove(moving.m_uid);
Check(index.Alive(types[0], results) == 1, "removed ID kept counting");
Check(index.Advance(world, 90) && !index.Scanning, "early reconciliation");
var missed = world.Add(204000, types[0]);
Check(index.Advance(world, 91) && index.Scanning, "rescan should retain a usable index");
Check(index.Alive(types[0], results) == 1, "rescan published a partial replacement");
index.Observe(world.Add(1, types[0]));
int ticks = 0;
while (index.Scanning)
    Check(++ticks < 500 && index.Advance(world, 92), "refresh stalled");
Check(index.Alive(types[0], results) == 3, "missed ID or concurrent spawn lost");
Check(world.PrefabLookups < 201000, "unrelated records visited more than once per sweep");
Console.WriteLine($"Two sweeps over 100,000 unrelated objects: {world.PrefabLookups} prefab reads, {ticks+1} updates on refresh.");

var next = new ZDOMan(5000);
next.Add(0, types[1]);
Check(!index.Advance(next, 0) && !index.HasCandidates, "world transition leaked IDs");
Check(index.Advance(next, 1) && index.Alive(types[0], results) == 0, "old world still visible");
next.m_objectsBySector = new List<ZDO>[5000];
next.Live.Clear();
Check(!index.Advance(next, 2) && index.Advance(next, 3) && !index.HasCandidates, "same manager reloaded");
index.Reset();
index.Observe(first);
Check(!index.Active && !index.HasCandidates && !index.Scanning, "teardown retained state");
Console.WriteLine("Riko index checks passed.");

readonly record struct ZDOID(int Id);

sealed class ZDOMan(int size)
{
    public List<ZDO>[] m_objectsBySector = new List<ZDO>[size];
    public readonly Dictionary<int, List<ZDO>> m_portalObjects = new();
    public readonly Dictionary<ZDOID, ZDO> Live = new();
    public int PrefabLookups;
    private int serial;
    public ZDO GetZDO(ZDOID id) => Live.GetValueOrDefault(id);
    public ZDO Add(int sector, string prefab)
    {
        var zdo = new ZDO(this, new ZDOID(++serial), prefab.GetStableHashCode());
        Live.Add(zdo.m_uid, zdo);
        if (sector >= 0) (m_objectsBySector[sector] ??= new()).Add(zdo);
        return zdo;
    }
}

sealed class ZDO(ZDOMan owner, ZDOID id, int hash)
{
    public ZDOID m_uid = id;
    public int Killed;
    public int Hash = hash;
    public bool Valid = true;
    public bool IsValid() => Valid;
    public int GetPrefab() { owner.PrefabLookups++; return Hash; }
    public int GetInt(string key) => key == "MS_Riko_Killed" ? Killed : throw new Exception(key);
}

static class Hashes
{
    public static int GetStableHashCode(this string name) => name.GetHashCode(StringComparison.Ordinal);
}
