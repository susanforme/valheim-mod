using AllInOne;
using Newtonsoft.Json.Linq;
using System.Reflection;

// Exercise the game reference DLL and real embedded data, not the newer NuGet runtime.
foreach (var name in new[] { "WorldSpawns.json", "BetterArcheryRecipes.json" })
{
    using var reader = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(name)!);
    var source = JObject.Parse(reader.ReadToEnd());
    string raw = RuleJson.Compact(source);
    if (!source.HasValues || raw.Contains('\n') || raw.Contains('\r') || !JToken.DeepEquals(source, JObject.Parse(raw)))
        throw new Exception(name + " did not survive the configuration round trip");
}

Loc.Init(true);
if (UnityEngine.PlayerPrefs.Reads != 0) throw new Exception("Dedicated startup accessed preferences");
Loc.Init(false);
var game = Localization.instance = new Localization();
void Check(string language, string expected)
{
    game.Language = language;
    UnityEngine.Time.unscaledTime += 2;
    Loc.Poll();
    using var reader = new StreamReader(Assembly.GetExecutingAssembly()
        .GetManifestResourceStream($"AllInOne.Localization.{expected}.json")!);
    var words = JObject.Parse(reader.ReadToEnd());
    foreach (var key in new[] { "item_blueprintrune", "item_blueprintrune_desc", "item_plan_hammer",
                                "item_plan_hammer_description", "piece_plan_delete", "piece_blueprint_capture" })
    {
        if (!game.Words.TryGetValue(key, out var value) || value != (string)words["token." + key])
            throw new Exception($"{language} did not install {key}");
    }
}
Check("Chinese", "zh");
// A second language table (e.g. another mod's English lookup) must not take over the UI.
var setup = typeof(Loc).GetMethod("Setup", BindingFlags.Static | BindingFlags.NonPublic)!;
setup.Invoke(null, [new Localization(), game, "English"]);
if (Loc.CurrentLanguage != "Chinese") throw new Exception("Unrelated language table changed the UI");
game.Words.Clear();
setup.Invoke(null, [game, game, "Chinese"]);
Check("Chinese", "zh");
Check("English", "en");
Check("Chinese_Trad", "zh");
Check("German", "en");
game = Localization.instance = new Localization();
Check("Chinese", "zh");
Console.WriteLine("Valheim JSON, spawn and archery rules, headless preferences and blueprint language registration passed.");

// Stand-ins for the game language table and preferences. No game or network is running.
class Localization
{
    public static Localization instance;
    public readonly Dictionary<string, string> Words = new();
    public string Language;
    public string GetSelectedLanguage() => Language;
    public string Localize(string id) => Words.GetValueOrDefault(id);
    public void AddWord(string key, string value) => Words[key] = value;
}
namespace UnityEngine
{
    static class Time { public static float unscaledTime; }
    static class PlayerPrefs
    {
        public static int Reads;
        public static string GetString(string key, string fallback) { Reads++; return fallback; }
    }
}
namespace AllInOne
{
    static class DataPaths { internal static string LanguageFile(string code) => null; }
    static class AllInOnePlugin { internal static LogSink Log { get; } = new(); }
    class LogSink { public void LogWarning(string message) => throw new Exception(message); }
}
