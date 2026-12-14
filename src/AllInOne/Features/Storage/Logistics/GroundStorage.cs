using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AllInOne.PortalList;
using BepInEx.Configuration;
using ServerSync;
using UnityEngine;
using Item = ItemDrop.ItemData;

namespace AllInOne.Logistics;

internal static class GroundStorage
{
	private const string Section = "Logistics";
	private const string FileName = "Azumatt.AzuAutoStore.yml";
	private static ConfigEntry<bool> fish;
	private static ConfigEntry<float> interval, delay;
	private static ConfigEntry<int> pauseSeconds;
	private static ConfigEntry<KeyboardShortcut> pauseKey;
	private static CustomSyncedValue<string> snapshot;
	private static GroundRules rules;
	private static string path;
	private static DateTime lastWrite;
	private static bool fileSeen, showError;
	private static float nextPoll, nextRead, nextKey;
	private static ZNet session;
	private static int sequence;
	private static readonly Dictionary<ZRpc, (int Id, float Cooldown)> Peers = new();
	private static readonly Dictionary<ZDOID, float> Paused = new();

	internal static float Interval => interval.Value;
	internal static float Delay => delay.Value;
	internal static bool FishSuction => Settings.Ready && fish.Value;
	internal static bool Ready => Settings.Ready && rules != null;
	internal static float SearchRange => Math.Max(LogisticsModule.GroundRange, rules?.MaxRange ?? 0);

	internal static void Bind()
	{
		string section = Loc.T("logistics.group");
		fish = Settings.Module(Section, "Fish suction", false, section, Loc.T("ground.fish"), Loc.T("ground.fish.help"));
		interval = Settings.Module(Section, "Collection interval", .5f, section, Loc.T("ground.interval"),
			Loc.T("ground.interval.help"), range: new AcceptableValueRange<float>(.25f, 120f));
		delay = Settings.Module(Section, "Collection delay", 2f, section, Loc.T("ground.delay"),
			Loc.T("ground.delay.help"), range: new AcceptableValueRange<float>(0, 300));
		pauseSeconds = Settings.Module(Section, "Pause seconds", 10, section, Loc.T("ground.seconds"),
			Loc.T("ground.seconds.help"), range: new AcceptableValueRange<int>(0, 600));
		pauseKey = Settings.Module(Section, "Pause key", new KeyboardShortcut(KeyCode.Period, KeyCode.LeftShift),
			section, Loc.T("ground.pause"), Loc.T("ground.pause.help"), local: true);
		path = Path.Combine(Path.GetDirectoryName(Settings.File.ConfigFilePath), FileName);
		snapshot = new CustomSyncedValue<string>(Settings.Sync, NetworkProtocol.GroundRules, "{}");
		snapshot.ValueChanged += Apply;
		Apply();
		Reload();
	}

	private static void Reload()
	{
		if (Settings.Remote) return;
		string data;
		try
		{
			var file = new FileInfo(path);
			if (!file.Exists && !fileSeen) return;
			fileSeen = true;
			if (!file.Exists || file.Length > 262144)
			{
				lastWrite = default;
				throw new InvalidDataException();
			}
			if (file.LastWriteTimeUtc == lastWrite) return;
			string yaml = File.ReadAllText(path);
			lastWrite = file.LastWriteTimeUtc;
			data = GroundRules.Snapshot(yaml);
		}
		catch (Exception error)
		{
			if (snapshot.Value.Length != 0)
				AllInOnePlugin.Log.LogWarning(Loc.T("ground.invalid", FileName) + " " + error.Message);
			data = "";
		}
		if (snapshot.Value != data) snapshot.Value = data;
	}

	private static void Apply()
	{
		rules = null;
		showError = true;
		if (string.IsNullOrEmpty(snapshot.Value)) return;
		try
		{
			rules = GroundRules.Parse(snapshot.Value);
			showError = false;
		}
		catch (Exception error)
		{
			AllInOnePlugin.Log.LogWarning(Loc.T("ground.invalid", FileName) + " " + error.Message);
		}
	}

	internal static bool Allows(ZDO chest, Item item)
	{
		if (!Ready || chest == null || !chest.IsValid() || !ZNetScene.instance || item?.m_shared == null || !item.m_dropPrefab) return false;
		var prefab = ZNetScene.instance.GetPrefab(chest.GetPrefab());
		return prefab && rules.Allows(prefab.name, item.m_dropPrefab.name, group => GroundGroups.Contains(group, item));
	}

	internal static bool CanCollect(LogisticsWorld.Box box, Item item, Vector3 point)
	{
		if (!Ready || pauseSeconds.Value > 0 && Paused.TryGetValue(box.Record.m_uid, out float until) && until > Time.unscaledTime) return false;
		float radius = rules.Range(box.PrefabName, LogisticsModule.GroundRange);
		return radius > 0 && LogisticsModule.Within(point, box.Position, radius) && Allows(box.Record, item);
	}

	internal static void Reset()
	{
		Peers.Clear();
		Paused.Clear();
		GroundGroups.Reset();
		session = null;
		sequence = 0;
		nextPoll = nextRead = nextKey = 0;
		showError = rules == null;
	}

	internal static void Tick()
	{
		var net = ZNet.instance;
		if (!ReferenceEquals(session, net)) { Reset(); session = net; }
		if (!net || !Settings.Ready) return;
		float now = Time.unscaledTime;
		if (net.IsServer() && now >= nextRead)
		{
			nextRead = now + 1;
			Reload();
		}
		if (!ZNetScene.instance || ZDOMan.instance == null) return;
		if (now >= nextPoll)
		{
			nextPoll = now + .5f;
			foreach (var peer in net.GetPeers())
			{
				var rpc = peer.m_rpc;
				if (rpc == null || !peer.IsReady() || !net.IsServer() && !peer.m_server || Peers.ContainsKey(rpc)) continue;
				Peers.Add(rpc, default);
				rpc.Register<ZPackage>(NetworkProtocol.GroundPause, Receive);
			}
			foreach (var rpc in Peers.Keys.Where(rpc => !rpc.IsConnected()).ToArray()) Peers.Remove(rpc);
			if (Paused.Count > 0)
				foreach (var id in Paused.Keys.Where(id => Paused[id] <= now).ToArray()) Paused.Remove(id);
		}
		if (Settings.Dedicated || !Player.m_localPlayer) return;
		if (showError)
		{
			showError = false;
			Notify(Loc.T("ground.invalid", FileName));
		}
		if (!Ready || !LogisticsModule.GroundEnabled || now < nextKey || pauseKey.Value.MainKey == KeyCode.None ||
			!pauseKey.Value.IsDown() || QuickStackStore.KeybindChecker.IgnoreKeyPresses()) return;
		nextKey = now + 1;
		if (net.IsServer()) { ShowResult(Toggle(ZNet.GetUID())); return; }
		var remote = net.GetServerPeer()?.m_rpc;
		if (remote == null || !remote.IsConnected() || !Peers.ContainsKey(remote)) { ShowResult(0); return; }
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(++sequence);
		remote.Invoke(NetworkProtocol.GroundPause, packet);
	}

	private static void Receive(ZRpc rpc, ZPackage packet)
	{
		var net = ZNet.instance;
		if (!net || !ZNetScene.instance || ZDOMan.instance == null || rpc == null || !rpc.IsConnected() ||
			!Peers.TryGetValue(rpc, out var state) || !NetworkProtocol.TryReadHeader(packet) ||
			packet.Size() - packet.GetPos() != sizeof(int)) return;
		int value = packet.ReadInt();
		if (!net.IsServer())
		{
			if (rpc == net.GetServerPeer()?.m_rpc) ShowResult(value);
			return;
		}
		var peer = net.GetPeer(rpc);
		if (peer == null || !peer.IsReady() || value <= state.Id || Time.unscaledTime < state.Cooldown) return;
		Peers[rpc] = (value, Time.unscaledTime + .75f);
		var reply = NetworkProtocol.CreatePacket();
		reply.Write(Toggle(peer.m_uid));
		rpc.Invoke(NetworkProtocol.GroundPause, reply);
	}

	// Only the server changes the pause set, and only for the authenticated
	// builder's accessible boxes in range. No client supplies identity or duration.
	private static int Toggle(long sender)
	{
		if (!Ready || !LogisticsModule.GroundEnabled || pauseSeconds.Value <= 0 ||
			!PortalPermissions.PlayerFor(sender, out var user, out var point, out _)) return 0;
		var ids = new HashSet<ZDOID>();
		foreach (var record in LogisticsWorld.Nearby(point, LogisticsModule.Range))
		{
			if (record.GetLong(ZDOVars.s_creator) != user ||
				!LogisticsModule.Within(point, record.GetPosition(), LogisticsModule.Range + 6)) continue;
			var box = LogisticsWorld.FindBox(record);
			if (box != null && !box.Cargo && LogisticsModule.Within(point, box.Position, LogisticsModule.Range) &&
				box.CanAccess(user)) ids.Add(record.m_uid);
		}
		float now = Time.unscaledTime;
		bool resume = ids.All(id => Paused.TryGetValue(id, out float until) && until > now);
		foreach (var id in ids)
			if (resume) Paused.Remove(id);
			else Paused[id] = now + pauseSeconds.Value;
		return resume ? -ids.Count : ids.Count;
	}

	private static void ShowResult(int value) => Notify(value == 0 ? Loc.T("ground.denied") :
		value < 0 ? Loc.T("ground.resumed", -value) : Loc.T("ground.paused", value, pauseSeconds.Value));

	private static void Notify(string text)
	{
		if (Player.m_localPlayer) Player.m_localPlayer.Message(MessageHud.MessageType.Center, text);
	}
}
