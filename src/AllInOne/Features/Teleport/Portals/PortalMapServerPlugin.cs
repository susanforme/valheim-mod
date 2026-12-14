// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using BepInEx;

namespace AllInOne;

[BepInPlugin(AllInOnePlugin.PluginGuid + ".PortalMapServer", AllInOnePlugin.PluginName + " Portal Map Server", AllInOnePlugin.PluginVersion)]
[BepInDependency(AllInOnePlugin.PluginGuid)]
[BepInProcess("valheim_server.exe")]
public sealed class PortalMapServerPlugin : BaseUnityPlugin
{
	private void Update()
	{
		if (Settings.Dedicated && PeerSession.Current) PortalMapNetwork.Poll();
	}
}
