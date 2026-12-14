using AllInOne;
using UnityEngine;
using Problem = AllInOne.BlueprintLibrary.Problem;

static class BlueprintFileTests
{
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    public static void Run()
    {
        var root = Directory.CreateTempSubdirectory("aio-blueprints-");
        try
        {
            DataPaths.Blueprints = Path.Combine(root.FullName, "Blueprints");
            DataPaths.LegacyBlueprints = Path.Combine(root.FullName, "Unbound_blueprints");
            TestFiles();
        }
        finally { root.Delete(true); }
        Console.WriteLine("Saved blueprint selection, edits, legacy files, malformed data and placement bounds passed");
    }

    private static void TestFiles()
    {
        var list = new BlueprintLibrary();
        list.Refresh();
        Check(list.Files.Count == 0 && list.Current == null && list.Error == Problem.None, "empty library");
        Directory.CreateDirectory(DataPaths.LegacyBlueprints);
        string legacy = Path.Combine(DataPaths.LegacyBlueprints, "old.vtbp");
        string row = "wall|3|2|4|0|0|0|1|";
        string original = "vtbp 2\n" + row + "opaque inventory";
        File.WriteAllText(legacy, original);
        list.Refresh();
        Check(list.Legacy && list.Current.Count == 1 && !list.Rename("new") && !list.Delete() &&
              File.ReadAllText(legacy) == original, "legacy files must stay read-only");

        var bp = new Blueprint { Name = "a", Terrain = new float[9], TerrainSize = 3 };
        bp.Terrain[1] = -1.25f;
        bp.Entries.Add(new Blueprint.Entry { PrefabName = "beam", Position = new(3,2,-4), Rotation = new(0,0,0,1) });
        bp.Entries.Add(new Blueprint.Entry { PrefabName = "floor", Position = new(0,-3,1), Rotation = new(0,0,0,1) });
        string first = bp.Save();
        bool refused = false;
        try { bp.Save(); } catch (IOException) { refused = true; }
        Check(refused, "capture overwrote existing file");
        File.SetLastWriteTimeUtc(first, DateTime.UtcNow.AddMinutes(-1));
        bp.Name = "b";
        string second = bp.Save();
        list = new BlueprintLibrary();
        list.Refresh();
        Check(!list.Legacy && list.Files.Count == 2 && list.Selected.FullName == second &&
              list.Current.Count == 2 && list.Current.Terrain[1] == -1.25f && list.Extents == new Vector3(5,2,3),
              "fresh session did not load latest geometry");
        Check(Blueprint.Fits(list.Extents, 5,2,3) && !Blueprint.Fits(list.Extents,4,2,3) &&
              !Blueprint.Fits(list.Extents,5,1,3) && !Blueprint.Fits(list.Extents,5,2,2) &&
              !Blueprint.Fits(new(float.NaN,0,0), 5,2,3) && !Blueprint.Fits(new(0,-1,0), 5,2,3),
              "server bounds changed or invalid");
        Check(list.Select(list.Files[1]) && list.Current.Name == "a", "select older");
        list.Refresh(first);
        Check(list.Selected.FullName == first, "lost manual selection");
        foreach (string bad in new[] {"", " ", "..", "./x", "a/b", @"..\x", "x:stream", "AUX", "x.", "q.aiobp", new string('a',65)})
            Check(!list.Rename(bad) && list.Error == Problem.Invalid, bad);
        Check(!list.Rename("B") && list.Error == Problem.Duplicate && File.Exists(first) && File.Exists(second),
              "case insensitive collision");
        Check(list.Rename(" 北境小屋 ") && list.Current.Name == "北境小屋" && !File.Exists(first), "rename");
        var renamed = list.Selected.FullName;
        File.AppendAllText(renamed, "\n");
        Check(!list.CheckSelection() && list.Current == null, "changed file kept the old placement preview");
        Check(!list.Delete() && list.Error == Problem.Changed && File.Exists(renamed), "deleted an external edit");
        list.Refresh(renamed);
        Check(list.Delete() && !File.Exists(renamed) && list.Selected.FullName == second, "delete and reselect");

        string badPath = Path.Combine(DataPaths.Blueprints, "invalid.aiobp");
        const string header = "AllInOne.Blueprint 1\n";
        foreach (string bad in new[] { "bad version", header, header + row + "\nbroken",
                    header + row.Replace("|3|", "|NaN|"), header + row.Replace("|1|", "|0|"),
                    header + "#terrain|3|0\n" + row, header + "#terrain|1|Infinity\n" + row })
        {
            File.WriteAllText(badPath, bad);
            File.SetLastWriteTimeUtc(badPath, DateTime.UtcNow.AddMinutes(1));
            list.Refresh();
            Check(list.Error == Problem.Skipped && list.Selected.FullName == second, "invalid newest did not fall back");
            Check(!list.Select(list.Files[0]) && list.Current == null && list.Error == Problem.Unreadable,
                  "invalid selection kept previous preview");
        }
        Check(list.Delete() && list.Delete() && list.Legacy && list.Selected.FullName == legacy,
              "fallback after last deletion");
        File.Delete(legacy);
        Check(!list.CheckSelection() && list.Current == null, "removed file kept the old placement preview");
        list.Refresh();
        Check(list.Files.Count == 0 && list.Current == null && list.Selected == null, "stale selection");
    }
}
