using BepInEx.Logging;
using Vapok.Common.Abstractions;
using Vapok.Common.Managers.Configuration;

namespace Vapok.Common.Managers;

// Existing public ILogIt consumers share AllInOne's BepInEx source.
internal sealed class LogManager : ILogIt
{
	internal static readonly ILogIt Log = new LogManager();

	private static void Write(LogLevels threshold, LogLevel level, string message)
	{
		if (ConfigSyncBase.LoggingEnabled?.Value == false || ConfigSyncBase.LogLevel?.Value > threshold) return;
		AllInOne.AllInOnePlugin.Log?.Log(level, message);
	}

	public void Debug(string message) => Write(LogLevels.Debug, LogLevel.Debug, message);
	public void Info(string message) => Write(LogLevels.Info, LogLevel.Info, message);
	public void Message(string message) => AllInOne.AllInOnePlugin.Log?.LogMessage(message);
	public void Warning(string message) => Write(LogLevels.Warning, LogLevel.Warning, message);
	public void Error(string message) => Write(LogLevels.Error, LogLevel.Error, message);
	public void Fatal(string message) => Write(LogLevels.Fatal, LogLevel.Fatal, message);
}
