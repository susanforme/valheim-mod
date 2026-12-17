using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;

namespace AllInOne.Networking;

internal static class NetworkSettings
{
	internal static ConfigEntry<bool> Enabled, Improvements, Adaptive, Larger, Live, Actors, Steam, PublishPositions, SmoothMarkers;
	internal static ConfigEntry<int> PeerCap, Batch, Floor, Ceiling, Buffer;
	internal static ConfigEntry<float> Interval, Timeout, Broadcast, Teleport;
	internal static bool Compatible = true, OwnScheduler = true;
	internal static bool Active => Compatible && Settings.Ready && Enabled.Value;
	internal static bool Enhanced => Active && Improvements.Value;
	internal static bool Share => Enhanced && PublishPositions.Value;
	internal static bool Interpolate => Share && !Settings.Dedicated && SmoothMarkers.Value;

	internal static void Initialize()
	{
		Enabled = ExtensionSettings.Bind("Network", "1 - General", "Enabled", true);
		Improvements = ExtensionSettings.Bind("Network", "1 - General", "Enable Networking Improvements", true);
		Adaptive = ExtensionSettings.Bind("Network", "2 - ZDO Sending", "Adaptive ZDO Scheduler", true);
		Interval = ExtensionSettings.Bind("Network", "2 - ZDO Sending", "Send Interval", 0.05f, new AcceptableValueRange<float>(0.01f, 0.2f));
		PeerCap = ExtensionSettings.Bind("Network", "2 - ZDO Sending", "Max Peers Per Frame", 0, new AcceptableValueRange<int>(0, 128));
		Larger = ExtensionSettings.Bind("Network", "2 - ZDO Sending", "Increase Batch Size", true);
		Batch = ExtensionSettings.Bind("Network", "2 - ZDO Sending", "Batch Size", 20480, new AcceptableValueRange<int>(10240, 262144));
		Live = ExtensionSettings.Bind("Network", "2 - ZDO Sending", "Refresh Peer Interest Position", true);
		Actors = ExtensionSettings.Bind("Network", "3 - Send Priority", "Prioritize Players And Creatures", true);
		Steam = ExtensionSettings.Bind("Network", "4 - Steam", "Use Improved Steam Settings", true);
		Timeout = ExtensionSettings.Bind("Network", "4 - Steam", "Connection Timeout", 120000f, new AcceptableValueRange<float>(30000, 600000));
		Ceiling = ExtensionSettings.Bind("Network", "4 - Steam", "Send Rate Ceiling", 50000000, new AcceptableValueRange<int>(153600, 50000000));
		Floor = ExtensionSettings.Bind("Network", "4 - Steam", "Send Rate Floor", 153600, new AcceptableValueRange<int>(16384, 50000000));
		Buffer = ExtensionSettings.Bind("Network", "4 - Steam", "Send Buffer Size", 4194304, new AcceptableValueRange<int>(524288, 16777216));
		// Keep the old wire key for the server's opt-out from public position broadcasts.
		PublishPositions = ExtensionSettings.Bind("Network", "5 - Map Markers", "Smooth Player Markers", true);
		SmoothMarkers = ExtensionSettings.Bind("Network", "5 - Map Markers", "Interpolate Player Markers", true, local: true);
		Broadcast = ExtensionSettings.Bind("Network", "5 - Map Markers", "Position Send Interval", 0.5f, new AcceptableValueRange<float>(0.1f, 2));
		Teleport = ExtensionSettings.Bind("Network", "5 - Map Markers", "Teleport Threshold", 50f, new AcceptableValueRange<float>(10, 500), local: true);
	}

	internal static float Finite(float value, float fallback) => float.IsNaN(value) || float.IsInfinity(value) ? fallback : value;

	internal static void CheckConflicts()
	{
		Compatible = true;
		foreach (var id in new[] { "VitByr.VBNetTweaks", "org.bepinex.plugins.valheim_plus" })
			if (Chainloader.PluginInfos.ContainsKey(id))
			{
				Compatible = false;
				AllInOnePlugin.Log.LogWarning(string.Format("Detected {0}. Built-in network optimization is disabled here to avoid conflicts.", id));
			}

		OwnScheduler = true;
		DevcommandsCompat.Reset();
		foreach (var name in new[] { "Update", "SendZDOToPeers2", "SendZDOs", "CreateSyncList", "ServerSortSendZDOS" })
		{
			var method = AccessTools.DeclaredMethod(typeof(ZDOMan), name);
			if (method == null) continue;
			var patches = Harmony.GetPatchInfo(method);
			if (patches == null) continue;
			foreach (var owner in patches.Owners)
			{
				if (owner == AllInOnePlugin.PluginGuid) continue;
				if (name == "SendZDOs" && owner == DevcommandsCompat.Owner)
				{
					// Optional plugin changes must not interrupt ZNet.Awake.
					try { if (DevcommandsCompat.BindSendHooks(patches)) continue; }
					catch (System.Exception error) { AllInOnePlugin.Log.LogDebug(error); }
				}
				// Don't turn off or remove another plugin's patches.
				// ReturnToSender replaces the caller instead of patching the send method.
				if (name == "Update" && owner != "redseiko.valheim.returntosender") continue;
				if (name is "SendZDOToPeers2" or "Update") OwnScheduler = false;
				AllInOnePlugin.Log.LogWarning(string.Format("Network method {0} is also patched by {1}. An overlapping scheduler takes precedence.", name, owner));
			}
		}
	}
}
