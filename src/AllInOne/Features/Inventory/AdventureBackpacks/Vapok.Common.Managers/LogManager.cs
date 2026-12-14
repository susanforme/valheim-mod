using System.Collections.Generic;
using Vapok.Common.Abstractions;

namespace Vapok.Common.Managers;

internal class LogManager
{
	private static LogManager? _instance;

	private readonly Dictionary<string, Logger?> _loggers = new Dictionary<string, Logger>();

	public static ILogIt Log;

	public static void Init(string pluginName, out ILogIt? logger)
	{
		Init();
		logger = GetLogger(pluginName);
	}

	public static void Init()
	{
		if (_instance == null)
		{
			_instance = new LogManager();
			Log = GetLogger("vapok.mod.core");
		}
	}

	public static void Destroy()
	{
		if (_instance == null)
		{
			return;
		}
		foreach (KeyValuePair<string, Logger> logger in _instance._loggers)
		{
			if (logger.Value != null)
			{
				logger.Value.Destroy();
			}
		}
		_instance._loggers.Clear();
	}

	public static ILogIt? GetLogger(string pluginName)
	{
		if (_instance == null)
		{
			return null;
		}
		if (_instance._loggers.ContainsKey(pluginName))
		{
			return _instance._loggers[pluginName];
		}
		_instance._loggers.Add(pluginName, new Logger(pluginName));
		return _instance._loggers[pluginName];
	}
}
