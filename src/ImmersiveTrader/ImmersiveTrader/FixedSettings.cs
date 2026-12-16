using System.IO;
using BepInEx.Configuration;

namespace ImmersiveTrader;

internal static class FixedSettings
{
	private static readonly ConfigFile File = new ConfigFile(Path.Combine(BepInEx.Paths.ConfigPath, Path.GetRandomFileName()), saveOnInit: false)
	{
		SaveOnConfigSet = false
	};

	internal static ConfigEntry<T> Of<T>(string section, string key, T value)
	{
		return File.Bind(section, key, value);
	}
}
