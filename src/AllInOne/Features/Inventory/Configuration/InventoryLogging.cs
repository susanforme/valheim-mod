using AllInOne;
using Vapok.Common.Abstractions;

namespace Vapok.Common.Managers;

// Existing public ILogIt consumers share AllInOne's BepInEx source.
internal sealed class LogManager : ILogIt
{
	internal static readonly ILogIt Log = new LogManager();

	public void Debug(string message) => AllInOnePlugin.Log?.LogDebug(message);
	public void Info(string message) => AllInOnePlugin.Log?.LogInfo(message);
	public void Message(string message) => AllInOnePlugin.Log?.LogMessage(message);
	public void Warning(string message) => AllInOnePlugin.Log?.LogWarning(message);
	public void Error(string message) => AllInOnePlugin.Log?.LogError(message);
	public void Fatal(string message) => AllInOnePlugin.Log?.LogFatal(message);
}
