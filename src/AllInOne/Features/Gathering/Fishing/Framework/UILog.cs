using System;

namespace AllInOne.Angling.Framework;

internal static class UILog
{
	private const string Prefix = "[AllInOne.Angling.Framework] ";

	public static void Debug(string message) => AllInOnePlugin.Log.LogDebug(Prefix + message);
	public static void Info(string message) => AllInOnePlugin.Log.LogInfo(Prefix + message);
	public static void Warning(string message) => AllInOnePlugin.Log.LogWarning(Prefix + message);
	public static void Error(string message) => AllInOnePlugin.Log.LogError(Prefix + message);

	public static void Error(string message, Exception e)
	{
		Error(message + "\n" + e);
	}
}
