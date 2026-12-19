using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne;

internal static class LineSettings
{
    internal static ConfigEntry<bool> Naming, Enabled, Split, Show;
    internal static ConfigEntry<int> Limit;
    internal static ConfigEntry<float> Range;
    internal static ConfigEntry<KeyboardShortcut> Edit, Overview;
    internal static bool Active => Settings.Ready && !ServerSync.ConfigSync.ProcessingServerUpdate &&
        Naming?.Value == true && Enabled?.Value == true;

    internal static void Bind()
    {
        const string section = "36. Production";
        Naming = Settings.Bind(section, "StationNaming", true, Loc.T("line.naming"), Loc.T("line.naming.help"));
        Enabled = Settings.Bind(section, "StationFlows", true, Loc.T("line.enabled"), Loc.T("line.enabled.help"));
        Split = Settings.Bind(section, "StationSplit", true, Loc.T("line.split"), Loc.T("line.split.help"));
        Limit = Settings.Bind(section, "StationNameLength", 32, Loc.T("line.limit"), Loc.T("line.limit.help"), new AcceptableValueRange<int>(1, 64));
        Range = Settings.Bind(section, "StationFlowRange", 10f, Loc.T("line.range"), Loc.T("line.range.help"), new AcceptableValueRange<float>(1, 100));
        Edit = Settings.Bind(section, "StationEditKey", new KeyboardShortcut(KeyCode.U, KeyCode.LeftAlt),
            Loc.T("line.edit"), Loc.T("line.edit.help"));
        Overview = Settings.Bind(section, "StationLinesKey", new KeyboardShortcut(KeyCode.U, KeyCode.LeftControl),
            Loc.T("line.overview"), Loc.T("line.overview.help"));
        Show = Settings.Bind(section, "ShowStationFlows", true, Loc.T("line.show"), Loc.T("line.show.help"));
    }
}
