using System;
using TMPro;
using UnityEngine;

namespace AllInOne.Display;

internal static class NetworkPing
{
	private static GameObject panel;
	private static TextMeshProUGUI latency, percentage;
	private static PacketLossGraph graph;
	private static ZNet session;
	private static object connection;
	private static PartyCounters counters;
	private static float next;
	private static int lastPing = -2, lastLoss = -2, language = -1;
	private static bool showLoss, failed;

	// Called by the existing client display loop. No Hud.Update patch, probe
	// packets, or reads of the game's reset-on-read traffic counters.
	internal static void Tick()
	{
		if (!DisplayModule.showNetworkPing.Value || !DisplayModule.modEnabled.Value)
		{
			if (!ReferenceEquals(session, null) || !ReferenceEquals(panel, null)) Reset();
			return;
		}
		float now = Time.unscaledTime;
		var net = ZNet.instance;
		bool chart = DisplayModule.showPacketLoss.Value && net && !net.IsServer();
		if (now < next && chart == showLoss) return;
		var hud = Hud.instance;
		if (!ReferenceEquals(net, session) || panel && (!hud || !hud.m_rootObject || panel.transform.parent != hud.m_rootObject.transform))
			Reset();
		session = net;
		next = now + 1f;
		showLoss = chart;
		if (!net || net.HaveStopped || !Settings.Ready || !Player.m_localPlayer || !hud ||
			!hud.m_rootObject || !hud.m_rootObject.activeInHierarchy || !hud.m_hoverName || failed)
		{
			Hide();
			return;
		}

		try
		{
			bool host = net.IsServer();
			var server = host ? null : net.GetServerPeer();
			var peers = host ? net.GetPeers() : null;
			var steam = new SteamSamples();
			bool party = false;
			int connected = 0;
			for (int i = 0; i < (host ? peers.Count : 1); i++)
			{
				var peer = host ? peers[i] : server;
				if (peer == null || !peer.IsReady() || peer.m_socket?.IsConnected() != true) continue;
				connected++;
				if (host) break;
				if (peer.m_socket is ZPlayFabSocket) { party = true; break; }
				if (peer.m_socket is not ZSteamSocket socket) continue;
				socket.GetConnectionQuality(out var local, out var remote, out var ms, out _, out _);
				steam.Add(ms, local, remote);
			}
			if (connected == 0) { Hide(); return; }

			if (!panel) Create(hud);
			if (graph.gameObject.activeSelf != chart)
			{
				graph.gameObject.SetActive(chart);
				percentage.gameObject.SetActive(chart);
				ClearHistory();
			}
			int ping, loss;
			if (host)
			{
				Track(net);
				ping = 0;
				loss = -1;
			}
			else if (party)
			{
				var handle = PartyStatistics.Read(chart, out ping, out var sent, out var dropped);
				Track(handle);
				loss = chart && handle != null ? counters.Sample(sent, dropped) : -1;
			}
			else
			{
				Track(server.m_socket);
				ping = steam.Ping;
				loss = chart ? steam.Loss : -1;
			}
			if (language != Loc.Revision)
			{
				language = Loc.Revision;
				lastPing = lastLoss = -2;
			}
			if (ping != lastPing)
			{
				if (ping < 0) latency.text = Loc.T("hud.network.unavailable");
				else latency.SetText(party ? Loc.T("hud.network.relay") : Loc.T("hud.ping"), (float)ping);
				lastPing = ping;
			}
			if (chart)
			{
				graph.Sample(loss);
				if (loss != lastLoss)
				{
					if (loss < 0) percentage.text = Loc.T("hud.network.noLossData");
					else percentage.SetText(Loc.T("hud.network.loss"), (float)(loss / 10), (float)(loss % 10));
					lastLoss = loss;
				}
			}
			if (!panel.activeSelf) panel.SetActive(true);
		}
		catch (Exception error)
		{
			// An incompatible transport or HUD must not interrupt the gameplay loop.
			failed = true;
			Hide();
			AllInOnePlugin.Log.LogWarning("Network HUD disabled for this session: " + error);
		}
	}

	private static void Track(object current)
	{
		if (ReferenceEquals(current, connection)) return;
		connection = current;
		ClearHistory();
	}

	private static void ClearHistory()
	{
		counters = default;
		lastPing = lastLoss = -2;
		if (graph) graph.Clear();
	}

	private static void Hide()
	{
		if (panel && panel.activeSelf) panel.SetActive(false);
		Track(null);
	}

	internal static void Reset()
	{
		Hide();
		if (panel) UnityEngine.Object.Destroy(panel);
		panel = null;
		latency = percentage = null;
		graph = null;
		session = null;
		next = 0;
		failed = false;
	}

	private static void Create(Hud hud)
	{
		panel = new GameObject("AllInOneNetwork", typeof(RectTransform), typeof(Canvas));
		panel.SetActive(false);
		var parent = hud.m_rootObject.transform;
		panel.layer = parent.gameObject.layer;
		Position((RectTransform)panel.transform, parent, 16, 12, 390, 26);
		latency = Label("Latency", hud.m_hoverName, 0, 133);
		percentage = Label("Loss", hud.m_hoverName, 266, 124);
		graph = new GameObject("History", typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<PacketLossGraph>();
		graph.gameObject.layer = panel.layer;
		Position(graph.rectTransform, panel.transform, 135, 2, 124, 22);
		graph.raycastTarget = false;
		ClearHistory();
	}

	private static TextMeshProUGUI Label(string name, TMP_Text source, float x, float width)
	{
		var text = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
		text.gameObject.layer = panel.layer;
		Position(text.rectTransform, panel.transform, x, 0, width, 26);
		text.font = source.font;
		text.fontSharedMaterial = source.fontSharedMaterial;
		text.fontSize = 18;
		text.textWrappingMode = TextWrappingModes.NoWrap;
		text.alignment = TextAlignmentOptions.MidlineLeft;
		text.raycastTarget = false;
		return text;
	}

	private static void Position(RectTransform rect, Transform parent, float x, float y, float width, float height)
	{
		rect.SetParent(parent, false);
		rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
		rect.anchoredPosition = new Vector2(x, -y);
		rect.sizeDelta = new Vector2(width, height);
	}
}
