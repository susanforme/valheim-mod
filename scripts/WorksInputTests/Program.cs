using ValheimWorks;

static void Check(bool ok, string message)
{
    if (!ok) throw new InvalidOperationException(message);
}

var inv = new Inventory();
var items = inv.GetAllItems();
var copper = new ItemDrop();
var tin = new ItemDrop();
var bronze = new WorkRecipe([(copper, 2), (tin, 1)]);
var bar = copper.Stack(1, cheated: true);
var second = copper.Stack(1);
var last = tin.Stack(1);
items.AddRange([bar, second]);
Check(!ManualInputs.Take(inv, bronze, null, out _) && bar.m_stack == 1 && second.m_stack == 1,
    "Missing tin consumed copper.");
items.Remove(second);
items.Add(last);
Check(!ManualInputs.Take(inv, bronze, last, out _) && last.m_stack == 1 && bar.m_stack == 1,
    "Missing copper consumed tin.");
items.Add(second);
Check(ManualInputs.Take(inv, bronze, last, out var provenance) && provenance && items.Count == 0,
    "Failed to atomically charge two split copper bars and one tin.");
Check(!ManualInputs.Take(inv, bronze, null, out _), "Held use consumed a second charge.");

var flour = new ItemDrop();
var honey = new ItemDrop();
var dough = new WorkRecipe([(flour, 10)]);
var a = flour.Stack(7);
var b = flour.Stack(5, cheated: true);
items.AddRange([a, b]);
var mixed = new WorkRecipe([(flour, 10), (honey, 2)]);
Check(!ManualInputs.Take(inv, mixed, null, out bool marked) && !marked && a.m_stack == 7 && b.m_stack == 5,
    "Lost flour while missing honey.");
var h = honey.Stack(2);
items.Add(h);
Check(!ManualInputs.Take(inv, dough, h, out _) && !ManualInputs.Take(inv, dough, flour.Stack(10), out _),
    "Unrelated or stale preferred item accepted.");
Check(ManualInputs.Take(inv, mixed, b, out marked) && marked && items.SequenceEqual([a]) &&
      a.m_stack == 2 && b.m_stack == 0 && h.m_stack == 0, "Wrong batch or preferred stack.");
Check(inv.Changes == 0, "Premature notification.");
ManualInputs.Changed(inv);
Check(inv.Changes == 1, "Missing notification.");
var repeated = new WorkRecipe([(flour, 1), (flour, 2)]);
Check(!ManualInputs.Take(inv, repeated, a, out _) && a.m_stack == 2, "Double counted the same stack.");
a.m_stack = 3;
Check(ManualInputs.Take(inv, repeated, a, out marked) && !marked && items.Count == 0, "Repeated input not aggregated.");
a.m_stack = 10;
items.AddRange([a, a]);
Check(!ManualInputs.Take(inv, dough, null, out _) && a.m_stack == 10, "Accepted aliased stacks.");
items.Clear();

var tuna = new ItemDrop();
var pike = new ItemDrop();
var big = tuna.Stack(1, 4);
var small = pike.Stack(2, 2);
var other = tuna.Stack(3, 2);
var outdated = pike.Stack(1, 1, level: 0);
var tuna4 = new WorkRecipe([(tuna, 1)], 4);
var tuna2 = new WorkRecipe([(tuna, 1)], 2);
var pike2 = new WorkRecipe([(pike, 1)], 2);
var pike1 = new WorkRecipe([(pike, 1)], 1);
WorkRecipe[] options = [pike1, tuna4, tuna2, pike2];
items.AddRange([big, outdated, small, other, flour.Stack(10)]);
Check(ManualInputs.Fish(inv, null, options) == null && !ManualInputs.Take(inv, pike2, null, out _),
    "Quick feed must not consume quality 2+.");
items.Add(pike.Stack(1, 1));
Check(ManualInputs.Fish(inv, null, options) == pike1 && ManualInputs.Take(inv, pike1, null, out _) &&
    ManualInputs.Fish(inv, null, options) == null && small.m_stack == 2 && other.m_stack == 3 && big.m_stack == 1,
    "Held interaction fell through to collectible fish.");
Check(ManualInputs.Fish(inv, big, options) == tuna4 && ManualInputs.Fish(inv, tuna.Stack(1,4), options) == null,
    "Selected a replacement for preferred fish.");
Check(!ManualInputs.Take(inv, pike1, null, out _) && !ManualInputs.Take(inv, pike2, other, out _) &&
    !ManualInputs.Take(inv, tuna2, big, out _), "Wrong species, world level or quality accepted.");
Check(ManualInputs.Take(inv, tuna4, big, out _) && big.m_stack == 0 && small.m_stack == 2 && other.m_stack == 3,
    "Did not take exactly one of selected fish.");

var random = new Random(520);
for (int trial = 0; trial < 10000; ++trial)
{
    items.Clear();
    for (int i = 0; i < 6; i++)
        items.Add((random.Next(2) == 0 ? flour : honey).Stack(random.Next(1, 8), level: random.Next(2)));
    int Available(ItemDrop source) => items.Where(x => x.m_dropPrefab == source.gameObject && x.m_worldLevel >= Game.m_worldLevel).Sum(x => x.m_stack);
    int f = Available(flour), m = Available(honey);
    bool enough = f >= 10 && m >= 2;
    Check(ManualInputs.Take(inv, mixed, null, out _) == enough && Available(flour) == f - (enough ? 10 : 0)
        && Available(honey) == m - (enough ? 2 : 0), "Incomplete batch or material conservation error.");
}
Console.WriteLine("Workshop manual input, preferred fish, stale item, duplicate reference, callback and 10,000 atomic batch checks passed.");

class Inventory
{
    private readonly List<ItemDrop.ItemData> items = new();
    public List<ItemDrop.ItemData> GetAllItems() => items;
    public int Changes;
    private void Changed(bool success, bool cheatedStateChanged)
    {
        if (success || cheatedStateChanged) throw new Exception("Unexpected change flags.");
        Changes++;
    }
}
class GameObject
{
    public static implicit operator bool(GameObject value) => value != null;
}
class ItemDrop : GameObject
{
    public readonly GameObject gameObject = new();
    public class ItemData
    {
        public int m_quality, m_worldLevel, m_stack;
        public bool m_cheated;
        public GameObject m_dropPrefab;
    }
    public ItemData Stack(int amount, int quality = 1, bool cheated = false, int level = 1) =>
        new() { m_dropPrefab = gameObject, m_quality = quality, m_stack = amount, m_worldLevel = level, m_cheated = cheated };
}
record WorkRecipe((ItemDrop Item, int Count)[] Inputs, int Quality = 0);
static class Game { public const int m_worldLevel = 1; }
