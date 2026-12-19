using System;
using System.Collections.Generic;
using System.Reflection;
using AllInOne;
using AllInOne.Display;
using UnityEngine;
using Valheim.UI;

internal static class LatencyTests
{
	internal static void Run()
	{
		const string method = NetworkProtocol.PlayerLatency;
		var net = ZNet.instance = new ZNet(true);
		var socket = new ZSteamSocket();
		var steam = new ZNetPeer { m_characterID = new(2), m_socket = socket };
		var relay = new ZNetPeer { m_characterID = new(3), m_uid = 3 };
		net.Peers.AddRange([steam, relay]);
		PeerSession.Tick();
		PlayerLatency.Tick();
		if (socket.Reads != 0 || relay.m_rpc.Sent != 0) throw new Exception("Idle list probed peers.");
		void Request(ZRpc rpc)
		{
			var request = NetworkProtocol.CreatePacket();
			request.Write(0);
			request.SetPos(0);
			rpc.Send(method, request);
		}
		Request(steam.m_rpc);
		var echo = relay.m_rpc.Last;
		Time.unscaledTime += .125f;
		relay.m_rpc.Send(method, echo);
		Request(steam.m_rpc);
		Request(relay.m_rpc);
		if (socket.Reads != 1 || steam.m_rpc.Sent != 1 || relay.m_rpc.Sent != 2 || net.LinearLookups != 0)
			throw new Exception("Repeated requests bypassed sampling cache or throttle.");
		var reply = relay.m_rpc.Last;

		net = ZNet.instance = new ZNet(false);
		var host = new ZNetPeer { m_server = true };
		net.Peers.Add(host);
		PeerSession.Tick();
		PlayerLatency.Tick();
		var menu = new SessionPlayerList();
		var entries = new List<SessionPlayerListEntry> { new(3), new(1), new(2) { IsOwnPlayer = true } };
		typeof(PlayerLatency).GetMethod("AllInOne_PlayerPing", BindingFlags.Static | BindingFlags.NonPublic)
			.Invoke(null, [menu, entries]);
		PlayerLatency.Tick();
		host.m_rpc.Send(method, reply);
		if (entries[0]._characterNameText.text != "Name   125" || entries[1]._characterNameText.text != "Name   0" ||
			entries[2]._characterNameText.text != "Name   47") throw new Exception("Incorrect latency for duplicate player names.");
		menu.isActiveAndEnabled = false;
		Time.unscaledTime += 4;
		PlayerLatency.Tick();
		if (host.m_rpc.Sent != 1) throw new Exception("Closed menu still requested updates.");
		PeerSession.Reset();
		PlayerLatency.Tick();
		Console.WriteLine("Player list latency, cache, relay and closed-menu checks passed.");
	}
}

internal sealed partial class ZNet
{
	internal record User(Splatform.PlatformUserID m_id);
	internal record Info(User m_userInfo, ZDOID m_characterID);
	internal Info[] GetPlayerList() => [new(new(new("1")), new(1)), new(new(new("2")), new(2)), new(new(new("3")), new(3))];
}
partial class Player { internal ZDOID GetZDOID() => ZNet.instance.IsServer() ? new(1) : new(2); }
internal class ZSteamSocket
{
	internal int Reads;
	internal void GetConnectionQuality(out float a, out float b, out int ping, out float tx, out float rx)
	{
		Reads++;
		a = b = 1; ping = 47; tx = rx = 0;
	}
}
namespace UnityEngine
{
	internal static class Mathf { internal static int RoundToInt(float value) => (int)Math.Round(value); }
	internal class Component { public static implicit operator bool(Component c) => c != null; }
}
namespace TMPro { internal class TextMeshProUGUI : Component { internal string text = "Name"; } }
namespace Valheim.UI
{
	internal class SessionPlayerList : Component { internal bool isActiveAndEnabled = true; }
	internal class SessionPlayerListEntry(int id) : Component
	{
		internal Splatform.PlatformUserID User => new(id.ToString());
		internal bool IsOwnPlayer;
		internal TMPro.TextMeshProUGUI _characterNameText = new();
	}
}
namespace HarmonyLib
{
	internal class HarmonyPatch : Attribute { public HarmonyPatch(Type type, string name) {} }
	internal class HarmonyPostfix : Attribute {}
}
