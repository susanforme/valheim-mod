using AllInOne;

static void Check(bool ok, string message)
{
    if (!ok) throw new Exception(message);
}

// Retain the previous filter semantics, including whitespace and literal stars.
static bool Legacy(string[] patterns, string text)
{
    if (string.IsNullOrEmpty(text)) return false;
    foreach (var pattern in patterns)
    {
        var key = pattern.Trim();
        if (key.StartsWith("*") ? text.EndsWith(key.Substring(1), StringComparison.OrdinalIgnoreCase)
            : key.EndsWith("*") ? text.StartsWith(key.Substring(0, key.Length - 1), StringComparison.OrdinalIgnoreCase)
            : text.Equals(key, StringComparison.OrdinalIgnoreCase)) return true;
    }
    return false;
}

var filter = new CompassFilter();
foreach (string config in new[] { "", "*", " *old* ", " A*,, B , *新 ", "Shout,Ping", ",  ,", "老* , *港口" })
{
    filter.Load(config);
    var previous = config.Split(',', StringSplitOptions.RemoveEmptyEntries);
    foreach (string pin in new[] { null, "", "abbey", "A", "B", "C", "新", "港口", "老家", "old*", "shout", "PiNg" })
        Check(filter.Matches(pin) == Legacy(previous, pin), "Filter mismatch: " + config + " / " + pin);
}
foreach (var id in new[] { -1, 0, 7, 10, 12, 23, 512 })
    Check(CompassPins.TypeName((Minimap.PinType)id) == ((Minimap.PinType)id).ToString(), "Type mismatch");

var pins = Enumerable.Range(0, 1000).Select(_ => new Minimap.PinData()).ToArray();
Check(CompassPins.FirstVisit(pins[0]) && CompassPins.FirstVisit(pins[1]) && !CompassPins.FirstVisit(pins[0]), "Pin identity");
CompassPins.EndScan();
Check(CompassPins.FirstVisit(pins[0]), "Previous scan leaked");
CompassPins.Reset();
Check(CompassPins.FirstVisit(pins[0]), "Previous world leaked");
CompassPins.EndScan();

var patterns = new[] { " Sh* ", "*ing", " Icon0" };
filter.Load(string.Join(",", patterns));
int Scan(bool old)
{
    int found = 0;
    for (int i = 0; i < pins.Length; i++)
    {
        var type = (i & 1) == 0 ? Minimap.PinType.Player : Minimap.PinType.Ping;
        if (old)
        {
            if (Legacy(patterns, type.ToString())) found++;
        }
        else
        {
            if (CompassPins.FirstVisit(pins[i]) && filter.Matches(CompassPins.TypeName(type))) found++;
            if (CompassPins.FirstVisit(pins[i])) throw new Exception("Duplicate pin");
        }
    }
    if (!old) CompassPins.EndScan();
    return found;
}
long Measure(bool old)
{
    for (int i = 0; i < 10; i++) Check(Scan(old) == 500, "Scan count");
    long start = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 100; i++) Check(Scan(old) == 500, "Scan changed");
    return GC.GetAllocatedBytesForCurrentThread() - start;
}
long before = Measure(true), after = Measure(false);
Check(after == 0 && before > 0, "Compass scan allocates");
Console.WriteLine($"100,000 pin type/filter checks: {before} -> {after} allocated bytes (includes duplicate detection).");

// Offline stand-ins. The real Minimap.PinData uses reference equality.
static class Minimap
{
    internal enum PinType { Icon0, Shout = 7, Player = 10, Ping = 12, Extra = 23 }
    internal sealed class PinData { }
}
