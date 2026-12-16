using AllInOne;
using BepInEx.Configuration;
using BepInEx.Logging;

static void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}

static string Describe(ref int reads) => $"probe {++reads}";

static void Emit(ModLog log, bool enabled, ref int reads)
{
    log.DebugWhen(enabled, "prefix ")?.Write(Describe(ref reads));
}

using var source = new ManualLogSource("AllInOne.LogTests");
var output = new List<(LogLevel, object)>();
source.LogEvent += (_, e) => output.Add((e.Level, e.Data));
var log = new ModLog(source);
int reads = 0;
log.Debug?.Write(Describe(ref reads));
var file = new ConfigFile(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".cfg"), false) { SaveOnConfigSet = false };
var level = file.Bind("Settings", "LogLevel", LogOutput.Warning);
log.Level = level;
foreach (var threshold in Enum.GetValues<LogOutput>())
{
    level.Value = threshold;
    bool allowDiagnostics = threshold != LogOutput.Debug;
    for (int i = 0; i < 5000; i++) Emit(log, allowDiagnostics, ref reads);
    long start = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 100000; i++) Emit(log, allowDiagnostics, ref reads);
    long allocated = GC.GetAllocatedBytesForCurrentThread() - start;
    Check(allocated == 0, $"Disabled diagnostic calls allocated {allocated} bytes at {threshold}");
    Check(reads == 0 && output.Count == 0, "Disabled log evaluated its arguments");
}
level.Value = LogOutput.Debug;
log.Debug?.Write(Describe(ref reads));
Emit(log, true, ref reads);
level.Value = LogOutput.Warning;
log.Debug?.Write(Describe(ref reads));
log.LogWarning("visible");
Check(reads == 2 && output.Count == 3, "Unexpected log count after live changes");
Check(output[0].Equals((LogLevel.Debug, (object)"probe 1")) &&
      output[1].Equals((LogLevel.Debug, (object)"prefix probe 2")) &&
      output[2].Equals((LogLevel.Warning, (object)"visible")), "Diagnostic prefix or level changed");
Console.WriteLine("Deferred diagnostics passed. Disabled calls evaluated no arguments and allocated 0 bytes.");

namespace AllInOne
{
    sealed class LocalizedDescriptionAttribute(string key) : System.ComponentModel.DescriptionAttribute(key);
}
