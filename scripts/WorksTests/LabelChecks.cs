using System.Text.Json;
using AllInOne;
using AllInOne.Display;

static class LabelChecks
{
    internal static void Run()
    {
        static void Equal(string actual, string expected)
        {
            if (actual != expected) throw new Exception($"Expected '{expected}', got '{actual}'");
        }
        var chest = new Container();
        var record = chest.m_nview.GetZDO();
        record.BoxName = "我的";
        record.StationName = "一号";
        foreach (var language in new[] { "zh", "en" })
        {
            Loc.Load(language);
            Equal(PieceLabel.Box(chest, "宝箱"), "宝箱(我的)");
            Equal(PieceLabel.Format("Chest", "  Mine  "), "Chest(Mine)");
            Equal(PieceLabel.Format("Chest", " "), "Chest");
            Equal(PieceLabel.Format("Chest", null), "Chest");
            Equal(PieceLabel.Format("Chest", "Chest"), "Chest(Chest)");
            Equal(PieceLabel.Format("", "A"), "A");
            Equal(PieceLabel.Format("Chest", "$KEY_Use"), "Chest($KEY_Use)");
            Equal(PieceLabel.Format("Chest", "<b>"), "Chest(‹b›)");
            var name = PieceLabel.StationName(record);
            Equal(PieceLabel.Format("熔炉", name), "熔炉(一号)");
            const string body = " 2/10\n[E] Add ore\n[U] Pause";
            var text = PieceLabel.Hover("<color=yellow>熔炉</color>" + body, "熔炉", name);
            Equal(text, "<color=yellow>熔炉(一号)</color>" + body);
            Equal(PieceLabel.Hover(text, "熔炉", name), text);
            Equal(PieceLabel.Hover("[E] Add ore", "Smelter", "A"), "Smelter(A)\n[E] Add ore");
            Equal(PieceLabel.Hover("Smelter", "Smelter", ""), "Smelter");
            Equal(record.BoxName, "我的");
            Equal(record.StationName, "一号");
        }
        DisplayModule.chestCustomName.Value = LineSettings.Naming.Value = false;
        Equal(PieceLabel.Box(chest, "Chest"), "Chest");
        Equal(PieceLabel.StationName(record), "");
        DisplayModule.chestCustomName.Value = LineSettings.Naming.Value = true;
        Console.WriteLine("Shared chest, station, multiline hover and localization checks passed.");
    }
}

namespace AllInOne
{
    static class Loc
    {
        static string pattern;
        public static int Revision;
        internal static void Load(string code)
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, code + ".json")));
            pattern = doc.RootElement.GetProperty("display.namedPiece").GetString();
            Revision++;
        }
        public static string T(string key, params object[] args) =>
            key == "display.namedPiece" ? string.Format(pattern, args) : throw new Exception(key);
    }
    static class LineSettings { public static AllInOnePlugin.Entry<bool> Naming = new(true); }
}
namespace AllInOne.Display
{
    static class DisplayModule { public static AllInOnePlugin.Entry<bool> chestCustomName = new(true); }
}
namespace AllInOne.Logistics
{
    static class LogisticsModule { public static string Label(ZDO record) => record.BoxName; }
}
