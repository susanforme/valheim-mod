using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Steamworks;
using Key = Steamworks.ESteamNetworkingConfigValue;

namespace AllInOne.Networking;

internal static class SteamLimits
{
	private static readonly Dictionary<ZNetPeer, (uint Handle, int Timeout, int Min, int Max, int Buffer)> Applied = new();
	private static bool warned;

	internal static void Remove(ZNetPeer peer) => Applied.Remove(peer);

	internal static void Reset()
	{
		foreach (var peer in Applied.Keys)
			if (peer.m_socket is ZSteamSocket socket && socket.IsConnected())
				Apply(socket.m_con.m_HSteamNetConnection, 0, 0, 0, 0);
		Applied.Clear();
		warned = false;
	}

	internal static void Update(ZNet net)
	{
		bool active = NetworkSettings.Active;
		if (!active && Applied.Count == 0) return;
		bool enhanced = active && NetworkSettings.Improvements.Value && NetworkSettings.Steam.Value;
		int max = enhanced ? NetworkSettings.Ceiling.Value : active ? 50000000 : 0;
		int min = enhanced ? Math.Min(NetworkSettings.Floor.Value, max) : 0;
		int timeout = enhanced ? (int)NetworkSettings.Finite(NetworkSettings.Timeout.Value, 120000) : 0;
		int buffer = enhanced ? NetworkSettings.Buffer.Value : 0;
		foreach (var peer in net.m_peers)
		{
			if (!peer.IsReady() || !(peer.m_socket is ZSteamSocket socket) || !socket.IsConnected()) continue;
			uint handle = socket.m_con.m_HSteamNetConnection;
			bool configured = Applied.TryGetValue(peer, out var previous);
			if ((!configured && !active) || (configured && previous == (handle, timeout, min, max, buffer))) continue;
			Apply(handle, timeout, min, max, buffer);
			if (active) Applied[peer] = (handle, timeout, min, max, buffer);
			else Applied.Remove(peer);
		}
	}

	private static void Apply(uint handle, int timeout, int min, int max, int buffer)
	{
		// Null removes a connection override and restores the inherited setting.
		// Never touch the process-wide Steam defaults or the PlayFab transport.
		IntPtr value = Marshal.AllocHGlobal(sizeof(int));
		try
		{
			bool Set(Key key, int number)
			{
				Marshal.WriteInt32(value, number);
				var ptr = number == 0 ? IntPtr.Zero : value;
				const ESteamNetworkingConfigScope scope = ESteamNetworkingConfigScope.k_ESteamNetworkingConfig_Connection;
				const ESteamNetworkingConfigDataType type = ESteamNetworkingConfigDataType.k_ESteamNetworkingConfig_Int32;
				var connection = new IntPtr((long)handle);
				return Settings.Dedicated
					? SteamGameServerNetworkingUtils.SetConfigValue(key, scope, connection, type, ptr)
					: SteamNetworkingUtils.SetConfigValue(key, scope, connection, type, ptr);
			}

			bool ok = Set(Key.k_ESteamNetworkingConfig_SendRateMax, max);
			ok &= Set(Key.k_ESteamNetworkingConfig_SendRateMin, min);
			ok &= Set(Key.k_ESteamNetworkingConfig_SendBufferSize, buffer);
			ok &= Set(Key.k_ESteamNetworkingConfig_TimeoutConnected, timeout);
			if (!ok) Warn();
		}
		catch (Exception) { Warn(); }
		finally { Marshal.FreeHGlobal(value); }
	}

	private static void Warn()
	{
		if (warned) return;
		warned = true;
		AllInOnePlugin.Log.LogWarning("Steam could not apply all connection settings. Check the current connection and Steam logs.");
	}
}
