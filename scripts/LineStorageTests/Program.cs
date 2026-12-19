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
    var other = test.Copy();
    other.Id = 3;
    other.Paused = true;
    Require(Load(661).Count == 0, "A new world should have no production lines.");
    Save(661, [test]);
    var original = File.ReadAllBytes(path);
    Save(661, [test, other]);
    Require(File.ReadAllBytes(path + ".bak").SequenceEqual(original), "Backup must retain the previous snapshot.");
    Require(Load(660).Count == 0, "Leaked plans into a different world.");
    Require(Load(661).Count == 2, "Lost one of two lines sharing the same members.");

    // Runtime IDs now refer to opposite pieces, as can happen after world reload.
    data[a] = new(a, 17, 13, end);
    data[b] = new(b, 16, 12, start);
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
