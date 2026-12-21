using AllInOne;
using UnityEngine;
using static AllInOne.LineStorage;

static void Require(bool ok, string message)
{
    if (!ok) throw new InvalidOperationException(message);
}

static void ExpectInvalid(long world)
{
    try { Load(world); }
    catch (InvalidDataException) { return; }
    throw new InvalidOperationException("A missing or corrupt save silently unlocked production lines.");
}

var folder = Directory.CreateTempSubdirectory("AllInOne-LineStorage-");
try
{
    BepInEx.Paths.ConfigPath = folder.FullName;
    var path = Path.Combine(folder.FullName, AllInOnePlugin.PluginName, "Production", "661.bin");
    var a = new ZDOID(2, 1);
    var b = new ZDOID(2, 2);
    var start = new Vector3(1.1f, 2, 3);
    var end = new Vector3(190.11f, 1, 1);
    var data = ZDOMan.instance.Data;
    data[a] = new(a, 16, 12, start);
    data[b] = new(b, 17, 13, end);
    var test = new LinePlan
    {
        Name = "流水线1", Id = 1, Revision = 2, Nodes = [a, b], Anchor = a,
        Links = [new(a, b)], Boxes = [new() { Id = b, Reserve = 5, Item = "Honey" }]
    };
    var large = test.Copy();
    string filter = string.Join("\n", Enumerable.Range(1, 64).Select(i => $"RawMaterial{i:00}"));
    for (uint i = 3; i <= 163; ++i)
    {
        var id = new ZDOID(2, i);
        large.Nodes.Add(id);
        large.Boxes.Add(new() { Id = id, Item = filter });
    }
    var edit = new ZPackage();
    large.WriteEdit(edit, false);
    Require(large.Valid() && edit.Size() > LinePlan.MaxEdit, "Oversized multi-select edit was not exercised.");
    var deletion = new ZPackage();
    large.WriteEdit(deletion, true);
    var decoded = LinePlan.Read(new ZPackage(deletion.GetArray()));
    Require(deletion.Size() < 128 && decoded.Valid() && decoded.Empty && decoded.Id == large.Id &&
        decoded.Revision == large.Revision, "Oversized lines must still support compact, revision-checked deletion.");
    var other = test.Copy();
    other.Id = 3;
    Require(other.Box(b).ToggleItem(null) && other.Box(b).ToggleItem("Honey") && other.Box(b).ToggleItem("Coal") &&
        other.Box(b).Item == "Honey\nCoal" && test.Box(b).Item == "Honey",
        "Multiple choices must stay in a single local draft without changing the live plan.");
    other.Paused = true;
    Require(Load(661).Count == 0, "A new world should have no production lines.");
    Save(661, [test]);
    var original = File.ReadAllBytes(path);
    Save(661, [test, other]);
    Require(File.ReadAllBytes(path + ".bak").SequenceEqual(original), "Backup must retain the previous snapshot.");
    Require(Load(660).Count == 0, "Leaked plans into a different world.");
    Require(Load(661).Count == 2, "Lost one of two lines sharing the same members.");

    var bench = new ZDOID(3, 4);
    data[bench] = new(bench, 18, 14, end);
    var empty = new LinePlan { Id = 7, Name = "Empty", Anchor = bench, Revision = 1 };
    Save(662, [test, empty, other]);
    var moved = new ZDOID(4, 5);
    data.Remove(bench);
    data[moved] = new(moved, 18, 14, end);
    var restored = Load(662);
    Require(restored.Count == 3 && restored[1].Empty && restored[1].Anchor == moved &&
        restored[1].Valid() && restored[2].Box(b).Reserve == 5 && restored[2].Box(b).Accepts("Coal") && !restored[0].Box(b).Accepts("Coal"), "Empty line lost its bench or shifted the next record.");
    data.Remove(moved);
    Require(Load(662).Select(p => p.Id).SequenceEqual(new long[] { 1, 3 }), "Removed bench affected other lines.");
    var last = test.Copy();
    RemoveMissing(last, _ => true);
    last.Anchor = a;
    Require(last.Empty && last.Valid() && last.Links.Count == 0 && last.Boxes.Count == 0, "Last member left stale routes.");

    // Runtime IDs now refer to opposite pieces, as can happen after world reload.
    var kiln = new ZDOID(5, 6);
    data[kiln] = new(kiln, 19, 15, start);
    var loop = test.Copy();
    loop.Nodes.Add(kiln);
    loop.Links.AddRange([new(b, kiln), new(kiln, a)]);
    loop.Box(b).Item = "Wood";
    Save(663, [loop]);
    data[a] = new(a, 17, 13, end);
    data[b] = new(b, 16, 12, start);
    var reloaded = Load(663).Single();
    Require(reloaded.Links.SequenceEqual([new(b, a), new(a, kiln), new(kiln, b)]) &&
        reloaded.Box(a) is { Input: true, Output: true, Item: "Wood", Reserve: 5 },
        "Reopening a world changed the loop direction or the shared chest supply rule.");
    var plans = Load(661);
    Require(plans.Count == 2 && plans[0].Anchor == b && plans[0].Links.Single() == new LineLink(b, a) &&
        plans[1].Box(a).Reserve == 5 && plans[1].Paused, "Misrouted a shared line after renumbering.");
    data[b] = new(b, 16, 42, start);
    plans = Load(661);
    Require(plans.Count == 2 && plans[0].Anchor == a && plans[0].Links.Count == 0 && plans[1].Nodes.Count == 1,
        "Retained a destroyed device or redirected to a replacement with a different creator.");
    data[b] = new(b, 17, 13, end);
    Require(Load(661).Count == 0, "An ambiguous storage address should never be guessed.");

    File.Move(path, path + ".unavailable");
    ExpectInvalid(661);
    File.WriteAllBytes(path, [1, 2, 3]);
    ExpectInvalid(661);
    Console.WriteLine("Line storage, world isolation, backup, remapping and invalid saves passed.");
}
finally { folder.Delete(recursive: true); }
