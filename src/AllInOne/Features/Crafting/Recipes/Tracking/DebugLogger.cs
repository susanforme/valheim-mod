// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using System;

namespace AllInOne.RecipePins;

internal static class DebugLogger
{
	private static string Prefix => Loc.T("DebugLogger.Recipe_pins");

	public static void Log(string message)
	{
		if (AllInOnePlugin.Log.DebugEnabled)
		{
			AllInOnePlugin.Log.LogDebug(Prefix + message);
		}
	}

	public static void Warning(string message)
	{
		AllInOnePlugin.Log.LogWarning(Prefix + message);
	}

	public static void Error(string message)
	{
		AllInOnePlugin.Log.LogError(Prefix + message);
	}

	public static void Error(string message, Exception ex)
	{
		AllInOnePlugin.Log.LogError(Prefix + message + "\nException: " + ex.Message + "\nStackTrace: " + ex.StackTrace);
	}

	public static void Verbose(string message) => Log(message);
}
