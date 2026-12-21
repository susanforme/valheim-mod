using AllInOne;
using AllInOne.Display;
using System.Text;
using AllInOne.Preloader;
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
string tabCaption = null;
Loc.Changed += () => tabCaption = Loc.T("Plugin.VNEI");
void Check(string language, string expected)
{
    game.Language = language;
    UnityEngine.Time.unscaledTime += 2;
    Loc.Poll();
    using var reader = new StreamReader(Assembly.GetExecutingAssembly()
        .GetManifestResourceStream($"AllInOne.Localization.{expected}.json")!);
    var words = JObject.Parse(reader.ReadToEnd());
    if (words.Properties().Any(p => p.Name.StartsWith("CommunityPatch.perf.") ||
        p.Name.StartsWith("CommunityPatch.spawn.") || p.Name.StartsWith("CommunityPatch.zdo.") ||
        p.Name.StartsWith("cave.log."))) throw new Exception("Internal diagnostics in player translations");
    foreach (var key in new[] { "production.ranges.name", "production.ranges.help", "config.Bindings.AreaRepairRadius.help" })
        if (words[key] == null || Loc.T(key) != (string)words[key])
            throw new Exception($"{language} lost the range setting {key}");
    foreach (var key in new[] { "sailing.config.speed", "sailing.config.speed.help", "config.Bindings.BoatSpeed.help" })
        if (Loc.T(key) != (string)words[key]) throw new Exception($"{language} lost the sailing setting {key}");
    if (Loc.T("sailing.hud.hull") != (string)words["sailing.hud.hull"] ||
        Loc.T("sailing.hud.points", 289, 300) != "289 / 300")
        throw new Exception($"{language} lost the compact ship durability row");
    if (Loc.T("sailing.kmh", 2.5f / 1.9438445f * 3.6f) != $"{4.63f:0.0} km/h")
        throw new Exception($"{language} lost the compact ship speed unit");
    if (tabCaption != (string)words["Plugin.VNEI"] ||
        Loc.T("LittleUISettings.Midnight_Early_Morning_Before_Dawn_Dawn_Morning").Split(',').Length != 12)
        throw new Exception($"{language} did not refresh the encyclopedia or clock");
    foreach (string key in new[] { "CraftFromContainers.Pulled_items_to_inventory",
        "ReclaimModule.Slot_is_Trashed_and_will_be_a", "SurfaceMovement.Speedy_Path", "LittleUISettings.PING" })
        if (Loc.T(key) != (string)words[key]) throw new Exception($"{language} missing display text {key}");
    foreach (var token in words.Properties().Where(p => p.Name.StartsWith("token.quickstackstore_")))
        if (game.Words[token.Name["token.".Length..]] != (string)token.Value)
            throw new Exception($"{language} did not refresh {token.Name}");
    const string partial = "token.quickstackstore_restockresultmessagepartial";
    if (Loc.T(partial, 2, 5) != string.Format((string)words[partial], 2, 5))
        throw new Exception($"{language} lost restock counts");
    var storageTitle = Loc.T("logistics.window.titleCount", 18);
    if (!storageTitle.Contains("18") || storageTitle != string.Format((string)words["logistics.window.titleCount"], 18) ||
        Loc.T("logistics.window.outside") != (string)words["logistics.window.outside"])
        throw new Exception($"{language} lost the workbench storage translation");
    if (expected == "zh" && (Loc.T("logistics.window.tidy") != "跨箱整理" ||
        Loc.T("logistics.window.sortAll") != "逐箱整理" || Loc.T("logistics.window.sort") != "整理此箱" ||
        Loc.T("logistics.window.gather") != "集中到此箱" || Loc.T("logistics.window.quickStack") != "存储"))
        throw new Exception($"{language} lost the warehouse action labels");
    foreach (var key in new[] { "logistics.window.tidyHint", "logistics.window.sortAllHint", "logistics.window.gatherHint" })
        if (Loc.T(key, 24) != string.Format((string)words[key], 24) || !Loc.T(key, 24).Contains("24"))
            throw new Exception($"{language} lost the container limit in {key}");
    if (Loc.T("cancel") == Loc.T("token.quickstackstore_trashconfirmationokaybutton") ||
        Loc.T("token.quickstackstore_trashlabel") == Loc.T("token.quickstackstore_trashconfirmationokaybutton") ||
        Loc.T("storage.trash.confirm", "Wood", 7) != string.Format((string)words["storage.trash.confirm"], "Wood", 7) ||
        !Loc.T("token.quickstackstore_quicktrashconfirmation", 12).Contains("12"))
        throw new Exception($"{language} lost the trash confirmation action or quantity.");
    var rows = new StringBuilder();
    const string itemStyle = "<color=#ffffffff>{0}</color>", amountStyle = "<color=#ffa500ff>{0}</color>";
    game.Words.Remove("Charcoal paste");
    ChestPreviewText.Append(rows, "{1} {0}", itemStyle, amountStyle, "Charcoal paste", 12);
    string paste = expected == "zh" ? "木炭膏" : "Charcoal paste";
    if (rows.ToString() != $"\n<color=#ffa500ff>12</color> <color=#ffffffff>{paste}</color>")
        throw new Exception($"{language} lost the closed chest translation or styling");
    game.Words["Charcoal paste"] = "external-title";
    game.Words["$item_wood"] = "localized-wood";
    ChestPreviewText.Append(rows.Clear(), "{0} x{1}", "{0}", "{0}", "Charcoal paste", 2);
    ChestPreviewText.Append(rows, "{0} x{1}", "{0}", "{0}", "$item_wood", 3);
    ChestPreviewText.Append(rows, "{0} x{1}", "{0}", "{0}", "Other Mod Item", 5);
    if (rows.ToString() != "\nexternal-title x2\nlocalized-wood x3\nOther Mod Item x5")
        throw new Exception("Closed chest preview must resolve individual names and preserve custom layouts");
    foreach (var action in new[] { "$inventory_pickup", "$piece_beehive_extract" })
    {
        game.Words[action] = expected + "-action";
        var hint = Loc.T("Hints.area", "$KEY_AltKeys", Loc.GameText(action));
        if (!hint.Contains(expected + "-action") || hint.Contains(action) ||
            !hint.Contains("$KEY_AltKeys + $KEY_Use</b>") || !Loc.T("Hints.Replant_as", "plant").Contains("plant</color>"))
            throw new Exception($"{language} lost the area action, key binding or replant hint");
    }
    if (Loc.T("building.torch.description", 17) != string.Format((string)words["building.torch.description"], 17) ||
        Loc.T("building.torch.remaining", "08:32") != string.Format((string)words["building.torch.remaining"], "08:32"))
        throw new Exception($"{language} lost the temporary torch duration or timer");
    foreach (var key in new[] { "aio_chest_busy", "aio_chest_out_of_range", "aio_chest_player_unavailable", "aio_chest_rules_pending",
                                "aio_temporary_torch", "item_blueprintrune", "item_blueprintrune_desc", "item_plan_hammer",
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
int previewRevision = Loc.Revision;
setup.Invoke(null, [game, game, "Chinese"]);
if (Loc.Revision == previewRevision) throw new Exception("Reloading translations retained stale chest previews");
Check("Chinese", "zh");
Check("English", "en");
Check("Chinese_Trad", "zh");
Check("German", "en");
game = Localization.instance = new Localization();
Check("Chinese", "zh");
Console.WriteLine("Valheim JSON, spawn and archery rules, headless preferences and blueprint language registration passed.");
DevcommandsChecks.Run();
AllInOne.CommunityPatch.PerformanceChecks.Run();
AllInOne.Logistics.LogisticsWorld.CheckAreas();
AllInOne.TerrainTools.HoeChecks.Run();
for (uint mode = 0; mode < 1024; mode++)
{
    uint updated = ConsoleInput.InputMode(mode, 1);
    if ((updated & 0x40) != 0 || (updated & ~0xc0u) != (mode & ~0xc0u) ||
        ((mode & 0x40) != 0 && (updated & 0x80) == 0) || ConsoleInput.InputMode(updated, 1) != updated ||
        ConsoleInput.InputMode(mode, 2) != mode || ConsoleInput.InputMode(mode, 0) != mode)
        throw new Exception("Unexpected console mode change");
}
Console.WriteLine("Console QuickEdit, shared terminal and input mode preservation checks passed.");

// Stand-ins for the game language table and preferences. No game or network is running.
class Localization
{
    public static Localization instance;
    public readonly Dictionary<string, string> Words = new();
    public string Language;
    public string GetSelectedLanguage() => Language;
    public string Localize(string id) => Words.GetValueOrDefault(id, id);
    public void AddWord(string key, string value) => Words[key] = value;
}
namespace UnityEngine
{
    static class Time { public static int frameCount; public static float unscaledTime, unscaledDeltaTime; }
    static class PlayerPrefs
    {
        public static int Reads;
        public static string GetString(string key, string fallback) { Reads++; return fallback; }
    }
}
namespace AllInOne
{
    static class DataPaths { internal static string LanguageFile(string code) => null; }
    static class AllInOnePlugin { internal const string PluginGuid = "Test"; internal static LogSink Log { get; } = new(); }
    class LogSink
    {
        public bool DebugEnabled { get; set; }
        public readonly List<string> Debug = new();
        public int DebugCount => Debug.Count;
        public void LogDebug(string message) => Debug.Add(message);
        public void LogInfo(string message) {}
        public Action<string> OnWarning = message => throw new Exception(message);
        public void LogWarning(string message) => OnWarning(message);
    }
}
