using BepInEx.Configuration;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal sealed class PluginHost
{
	internal ConfigEntry<KeyCode> QuestLogKey;

	internal ConfigEntry<float> WyrmSpitInterval;

	internal ConfigEntry<float> WyrmHealth;

	internal void LoggerGarden(string message)
	{
		ImmersiveTrader.Plugin.Log.LogInfo(message);
	}

	internal void BindConfig(ConfigFile config)
	{
		QuestLogKey = config.Bind("General Settings", "QuestLog Keybind", KeyCode.J, new ConfigDescription("Key that opens and closes the Quest Log from anywhere. None = off.", null, ConfigLayout.Attr(100)));
		WyrmSpitInterval = FixedSettings.Of("Quests: Brinewyrm", "SpitIntervalSeconds", 3.5f);
		WyrmHealth = FixedSettings.Of("Quests: Brinewyrm", "Health", 650f);
	}
}
