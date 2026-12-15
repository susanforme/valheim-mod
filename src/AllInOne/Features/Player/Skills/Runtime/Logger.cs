namespace AllInOne.SkillFeatures;

internal static class Logger
{
	public static bool DebugEnabled => SkillServices.Log?.DebugEnabled == true;

	public static void LogDebug(string message) => SkillServices.Log?.LogDebug(message);
	public static void LogInfo(string message) => SkillServices.Log?.LogInfo(message);
	public static void LogWarning(string message) => SkillServices.Log?.LogWarning(message);
	public static void LogError(string message) => SkillServices.Log?.LogError(message);
}
