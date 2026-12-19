using System.Reflection;
using PartyCSharpSDK;
using PlayFab.Party;

namespace AllInOne.Display;

// ZPlayFabSocket inherits ZNetStats, whose quality and ping are always zero.
// Read the already active Party network once, even for a host with many guests.
internal static class PartyStatistics
{
	private static readonly FieldInfo Manager = typeof(PlayFabMultiplayerManager).GetField("_multiplayerManager", BindingFlags.Static | BindingFlags.NonPublic);
	private static readonly FieldInfo Network = typeof(PlayFabMultiplayerManager).GetField("_networkHandle", BindingFlags.Instance | BindingFlags.NonPublic);
	private static readonly PARTY_NETWORK_STATISTIC[] PingOnly =
	{
		PARTY_NETWORK_STATISTIC.PARTY_NETWORK_STATISTIC_AVERAGE_RELAY_SERVER_ROUND_TRIP_LATENCY_IN_MILLISECONDS
	};
	private static readonly PARTY_NETWORK_STATISTIC[] WithLoss =
	{
		PingOnly[0], PARTY_NETWORK_STATISTIC.PARTY_NETWORK_STATISTIC_SENT_PROTOCOL_PACKETS,
		PARTY_NETWORK_STATISTIC.PARTY_NETWORK_STATISTIC_DROPPED_PROTOCOL_PACKETS
	};

	internal static object Read(bool lossEnabled, out int ping, out ulong sent, out ulong dropped)
	{
		ping = -1;
		sent = dropped = 0;
		// Do not call Get(): it can search the scene and initialize Party.
		if (Manager?.GetValue(null) is not PlayFabMultiplayerManager manager || !manager ||
			!manager.IsConnectedToNetworkState() || Network?.GetValue(manager) is not PARTY_NETWORK_HANDLE handle) return null;
		var request = lossEnabled ? WithLoss : PingOnly;
		if (SDK.PartyNetworkGetNetworkStatistics(handle, request, out var values) != 0 ||
			values == null || values.Length < request.Length) return null;
		if (values[0] > 0 && values[0] <= int.MaxValue) ping = (int)values[0];
		if (lossEnabled)
		{
			sent = values[1];
			dropped = values[2];
		}
		return handle;
	}
}
