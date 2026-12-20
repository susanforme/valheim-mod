using System;
using BepInEx.Logging;
using UnityEngine;

namespace Common;

public static class ModLogger
{
	public static LogLevel Level = LogLevel.Info;

	internal static void OnDebugModeChanged(object sender, EventArgs e)
	{
		RefreshLevel();
	}

	public static void RefreshLevel()
	{
		Level = (ModContext.DebugEnabled ? LogLevel.Debug : LogLevel.Info);
	}

	public static void SetDebugLogging(bool state)
	{
		Level = (state ? LogLevel.Debug : LogLevel.Info);
	}

	public static void LogDebug(string message)
	{
		if (Level >= LogLevel.Debug)
		{
			Write(LogLevel.Info, "[DEBUG]" + message);
		}
	}

	public static void LogInfo(string message)
	{
		if (Level >= LogLevel.Info)
		{
			Write(LogLevel.Info, message);
		}
	}

	public static void LogWarning(string message)
	{
		if (Level >= LogLevel.Warning)
		{
			Write(LogLevel.Warning, message);
		}
	}

	public static void LogError(string message)
	{
		if (Level >= LogLevel.Error)
		{
			Write(LogLevel.Error, message);
		}
	}

	private static void Write(LogLevel level, string message)
	{
		ManualLogSource log = ModContext.Log;
		if (log == null)
		{
			Debug.Log($"[Common][{level}] {message}");
		}
		else
		{
			log.Log(level, message);
		}
	}
}
