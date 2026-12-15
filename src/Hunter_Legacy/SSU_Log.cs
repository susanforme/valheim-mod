using BepInEx.Logging;
internal static class SSU_Log
{
	private static readonly ManualLogSource _log = Logger.CreateLogSource("SlingshotSecondaryUnlock");
	public static void Info(string s)
	{
		_log.LogInfo(s);
	}

	public static void Err(string s)
	{
		_log.LogError(s);
	}
}
