using System;
using System.Linq;
using System.Text.RegularExpressions;
using BepInEx.Logging;

namespace ImmersiveTrader;

internal sealed class ItLog
{
	private readonly ManualLogSource source;

	private static readonly string[] Shown = new string[24]
	{
		"Trader ", "Legendary Mieteg", "Mieteg payment", "Hildir boss killed", "Trust gift", "Contract ", "A shipment", "Cargo payout", "Passports:", "Personal boss",
		"Multiplayer handshake", "MP-TX", "Admin cleared", "Administrator ", "Forced ", "Materialized forced", "Location anchor", "Camp and board layout", "Dummy ", "Removed ",
		"ImmersiveTrader ", "Sea contract ", "IT sea: contract", "Dungeon cooldowns reset"
	};

	private static readonly Regex Trouble = new Regex("fail|could not|not found|(?<!\\b0 )missing|error|exception|stuck|never found|no place|no floor", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	internal ItLog(ManualLogSource source)
	{
		this.source = source;
	}

	internal void Check(string text)
	{
		source.LogInfo(text);
	}

	public void LogInfo(object data)
	{
		string text = (data as string) ?? data?.ToString() ?? "";
		if (Trouble.IsMatch(text))
		{
			source.LogWarning(data);
		}
		else if (Shown.Any((string prefix) => text.StartsWith(prefix, StringComparison.Ordinal)))
		{
			source.LogInfo(data);
		}
		else
		{
			source.LogDebug(data);
		}
	}

	public void LogDebug(object data)
	{
		source.LogDebug(data);
	}

	public void LogMessage(object data)
	{
		source.LogMessage(data);
	}

	public void LogWarning(object data)
	{
		source.LogWarning(data);
	}

	public void LogError(object data)
	{
		source.LogError(data);
	}

	public void LogFatal(object data)
	{
		source.LogFatal(data);
	}

	public void Log(LogLevel level, object data)
	{
		source.Log(level, data);
	}

	public static implicit operator ManualLogSource(ItLog log)
	{
		return log.source;
	}
}
