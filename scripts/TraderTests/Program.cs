using HypnoCode;
using ImmersiveTrader;

static void Check(bool success, string message)
{
    if (!success) throw new Exception(message);
}

const string mod = "ImmersiveTrader";
const string file = "ImmersiveTrader-reputation.txt";
var root = Directory.CreateTempSubdirectory("trader-tests-");
try
{
    BepInEx.Paths.BepInExRootPath = Path.Combine(root.FullName, "BepInEx");
    string data = StateFile.Folder(mod);
    string config = Path.Combine(BepInEx.Paths.BepInExRootPath, "config");
    string old = Path.Combine(root.FullName, "HypnoCode-state", mod);
    string backup = Path.Combine(data, "backups", "previous");
    string path = StateFile.PathOf(mod, file);
    Check(path == Path.Combine(data, file), "Wrong ledger location");
    foreach (string dir in new[] { old, config, backup })
    {
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, file), "world|user|shop\t42");
    }
    File.WriteAllText(path + ".bak", "world|user|shop\t33");
    File.WriteAllText(Path.Combine(backup, "ImmersiveTrader-camps.cfg"), "old");
    File.WriteAllText(Path.Combine(data, "ImmersiveTrader-camps.cfg"), "stale");

    var store = new StandingStore(() => path, 64);
    Check(store.HoldsNothing() && !File.Exists(path), "Missing ledger resurrected");
    store.Write("world|user|shop", 1, 7);
    store.Reload();
    Check(store.Table.Count == 0 && !store.HoldsNothing() && store.Table["world|user|shop"].Points == 7,
        "Reopening merged an external ledger");
    var snapshot = StateFile.Snapshot(data, "manual", out int count);
    Check(count == 1 && File.Exists(Path.Combine(data, "backups", snapshot, file)), "Snapshot included configuration");
    StateFile.Rewrite(path, []);
    store.Reload();
    Check(store.HoldsNothing(), "Empty ledger resurrected");
    Check(StateFile.RestoreFrom(data, "../config") == -1, "Accepted an invalid backup name");
    Check(StateFile.RestoreFrom(data, "previous") == 1 && File.ReadAllText(path).TrimEnd().EndsWith("42"),
        "Explicit restore failed");
    Check(File.ReadAllText(Path.Combine(data, "ImmersiveTrader-camps.cfg")) == "stale" &&
        !File.Exists(Path.Combine(config, "ImmersiveTrader-camps.cfg")), "Restore touched configuration");
    Check(File.ReadAllText(Path.Combine(old, file)).EndsWith("42") &&
        File.ReadAllText(Path.Combine(config, file)).EndsWith("42"), "Modified legacy files");
    Console.WriteLine("Trader data isolation, reputation, backup and explicit restore passed.");
}
finally { root.Delete(true); }

namespace BepInEx
{
    internal static class Paths { internal static string BepInExRootPath; }
}

namespace ImmersiveTrader
{
    internal static class WorldStore { internal static bool Ready() => true; }
}
