using System;
using System.Diagnostics;
using BepInEx.Logging;
using Vapok.Common.Abstractions;
using Vapok.Common.Managers.Configuration;

namespace Vapok.Common.Managers;

internal class Logger : ILogIt
{
	private readonly ManualLogSource _logger;

	public Logger(string loggerName)
	{
		_logger = BepInEx.Logging.Logger.CreateLogSource(loggerName);
	}

	public void Destroy()
	{
		BepInEx.Logging.Logger.Sources.Remove(_logger);
	}

	public void Debug(string message)
	{
		if (ConfigSyncBase.LoggingEnabled == null || ConfigSyncBase.LogLevel == null || (ConfigSyncBase.LoggingEnabled.Value && ConfigSyncBase.LogLevel.Value <= LogLevels.Debug))
		{
			LogIt(LogLevel.Debug, message);
		}
	}

	public void Info(string message)
	{
		if (ConfigSyncBase.LoggingEnabled == null || ConfigSyncBase.LogLevel == null || (ConfigSyncBase.LoggingEnabled.Value && ConfigSyncBase.LogLevel.Value <= LogLevels.Info))
		{
			LogIt(LogLevel.Info, message);
		}
	}

	public void Message(string message)
	{
		LogIt(LogLevel.Message, message);
	}

	public void Warning(string message)
	{
		if (ConfigSyncBase.LoggingEnabled == null || ConfigSyncBase.LogLevel == null || (ConfigSyncBase.LoggingEnabled.Value && ConfigSyncBase.LogLevel.Value <= LogLevels.Warning))
		{
			LogIt(LogLevel.Warning, message);
		}
	}

	public void Error(string message)
	{
		if (ConfigSyncBase.LoggingEnabled == null || ConfigSyncBase.LogLevel == null || (ConfigSyncBase.LoggingEnabled.Value && ConfigSyncBase.LogLevel.Value <= LogLevels.Error))
		{
			LogIt(LogLevel.Error, message);
		}
	}

	public void Fatal(string message)
	{
		if (ConfigSyncBase.LoggingEnabled == null || ConfigSyncBase.LogLevel == null || (ConfigSyncBase.LoggingEnabled.Value && ConfigSyncBase.LogLevel.Value <= LogLevels.Fatal))
		{
			LogIt(LogLevel.Fatal, message);
		}
	}

	private void LogIt(LogLevel level, string message)
	{
		Type declaringType = new StackFrame(2).GetMethod().DeclaringType;
		string name = new StackFrame(2).GetMethod().Name;
		_logger.Log(level, $"[{declaringType}.{name}] {message}");
	}
}
