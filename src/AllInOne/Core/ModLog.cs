using BepInEx.Configuration;
using BepInEx.Logging;

namespace AllInOne;

internal enum LogOutput
{
	[AllInOne.LocalizedDescription("extensions.enum.Toggle.Off")]
	Off,
	[AllInOne.LocalizedDescription("extensions.enum.LogLevels.Fatal")]
	Fatal,
	[AllInOne.LocalizedDescription("extensions.enum.LogLevels.Error")]
	Error,
	[AllInOne.LocalizedDescription("extensions.enum.LogLevels.Warning")]
	Warning,
	[AllInOne.LocalizedDescription("extensions.enum.LogLevels.Info")]
	Info,
	[AllInOne.LocalizedDescription("extensions.enum.LogLevels.Debug")]
	Debug
}

// Filter only this plugin's messages. The BepInEx listeners keep their own filters.
internal sealed class ModLog(ManualLogSource source)
{
	internal ConfigEntry<LogOutput> Level { private get; set; }
	internal bool DebugEnabled => Level?.Value == LogOutput.Debug;
	internal bool InfoEnabled => Level?.Value >= LogOutput.Info;

	// Use Debug?.Write(...) so C# skips the entire argument expression, including
	// calls to Unity and localization. A nullable struct needs no delegate or closure.
	internal readonly struct DebugWriter(ModLog owner, string? prefix)
	{
		internal void Write(string message) => owner.LogDebug(prefix == null ? message : prefix + message);
	}

	internal DebugWriter? Debug => DebugWhen(true);
	internal DebugWriter? DebugWhen(bool enabled, string? prefix = null) =>
		enabled && DebugEnabled ? new DebugWriter(this, prefix) : null;

	internal void Log(LogLevel level, object data)
	{
		var required = level switch
		{
			LogLevel.Fatal => LogOutput.Fatal,
			LogLevel.Error => LogOutput.Error,
			LogLevel.Warning => LogOutput.Warning,
			LogLevel.Message or LogLevel.Info => LogOutput.Info,
			_ => LogOutput.Debug
		};
		if (Level?.Value >= required) source.Log(level, data);
	}

	internal void LogFatal(object data) => Log(LogLevel.Fatal, data);
	internal void LogError(object data) => Log(LogLevel.Error, data);
	internal void LogWarning(object data) => Log(LogLevel.Warning, data);
	internal void LogMessage(object data) => Log(LogLevel.Message, data);
	internal void LogInfo(object data) => Log(LogLevel.Info, data);
	internal void LogDebug(object data) => Log(LogLevel.Debug, data);
}
