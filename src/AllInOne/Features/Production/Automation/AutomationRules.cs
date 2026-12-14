// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne;

internal enum AutomationAction
{
	Input,
	Fuel,
	Output
}

internal static class AutomationRules
{
	private static readonly string[] Raw = new string[3];

	private static readonly HashSet<string>[] Off = new HashSet<string>[3];

	private static ConfigEntry<string> Entry(AutomationAction action)
	{
		return action switch
		{
			AutomationAction.Fuel => AllInOnePlugin.AutomationNoFuel,
			AutomationAction.Input => AllInOnePlugin.AutomationNoInput,
			_ => AllInOnePlugin.AutomationNoOutput,
		};
	}

	private static HashSet<string> Disabled(AutomationAction action)
	{
		ConfigEntry<string> configEntry = Entry(action);
		string text = ((configEntry == null) ? "" : configEntry.Value);
		if (Off[(int)action] == null || Raw[(int)action] != text)
		{
			Raw[(int)action] = text;
			Off[(int)action] = FeaturePolicy.ReadSet(text);
		}
		return Off[(int)action];
	}

	internal static bool Allows(Component station, AutomationAction action)
	{
		if (station != null)
		{
			return !Disabled(action).Contains(ChestSizes.Key(station.gameObject));
		}
		return false;
	}
}
