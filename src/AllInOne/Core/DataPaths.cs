using System.IO;
using BepInEx;

namespace AllInOne;

internal static class DataPaths
{
	private const string LanguageFolder = "Languages";
	internal const string BlueprintExtension = ".aiobp";

	private static string Root => Path.Combine(Paths.ConfigPath, AllInOnePlugin.PluginName);

	internal static string Languages => Path.Combine(Root, LanguageFolder);

	internal static string LanguageFile(string language) => Path.Combine(Languages, language + ".json");

	internal static string Blueprints => Path.Combine(Root, "Blueprints");

	internal static string LegacyBlueprints => Path.Combine(Paths.ConfigPath, "Unbound_blueprints");

	internal static string MapPins => Path.Combine(Root, "MapPins.txt");
	internal static string LegacyMapPins => Path.Combine(Paths.ConfigPath, "Unbound_pins.txt");
}
