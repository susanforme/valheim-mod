using System;
using BepInEx.Logging;

namespace AllInOne.SkillFeatures;

internal class Logger
{
	public static LogLevel Level = LogLevel.Info;

	public static void enableDebugLogging(object sender, EventArgs e)
	{
		if (PerkConfig.EnableDebugMode.Value)
		{
			Level = LogLevel.Debug;
		}
		else
		{
			Level = LogLevel.Info;
		}
	}

	public static void setDebugLogging(bool state)
	{
		if (state)
		{
			Level = LogLevel.Debug;
		}
		else
		{
			Level = LogLevel.Info;
		}
	}

	public static void LogDebug(string message)
	{
		if (Level >= LogLevel.Debug)
		{
			SkillServices.Log.LogInfo(message);
		}
	}

	public static void LogInfo(string message)
	{
		if (Level >= LogLevel.Info)
		{
			SkillServices.Log.LogInfo(message);
		}
	}

	public static void LogWarning(string message)
	{
		if (Level >= LogLevel.Warning)
		{
			SkillServices.Log.LogWarning(message);
		}
	}

	public static void LogError(string message)
	{
		if (Level >= LogLevel.Error)
		{
			SkillServices.Log.LogError(message);
		}
	}
}
