// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using System;

namespace AllInOne.RecipePins;

internal static class DebugLogger
{
	private static readonly string Prefix = Loc.T("DebugLogger.Recipe_pins");

	public static void Log(string message)
	{
		if (IsDebugEnabled())
		{
			AllInOnePlugin.Log.LogInfo(Prefix + message);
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

	public static void Verbose(string message)
	{
		if (IsDebugEnabled())
		{
			AllInOnePlugin.Log.LogDebug(Prefix + message);
		}
	}

	private static bool IsDebugEnabled()
	{
		if (PinModule.Instance != null && PinModule.EnableDebugLogging != null)
		{
			return PinModule.EnableDebugLogging.Value;
		}
		return false;
	}
}
