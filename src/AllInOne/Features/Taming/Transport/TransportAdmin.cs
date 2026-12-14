using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using AllInOne;
using BepInEx.Configuration;
using UnityEngine;
using YamlDotNet.Serialization;

namespace TeleportCreatures;

internal sealed class TransportAdmin<T> where T : class, new()
{
	private sealed class Connection { internal int Seen; }
	private readonly ConditionalWeakTable<ZRpc, Connection> Peers = new();
	private const int MaxBytes = 65536;
	private static readonly string Idle = Loc.T("TransportAdmin.Idle"), Export = Loc.T("TransportAdmin.Export_draft"), Submit = Loc.T("TransportAdmin.Submit_draft");
	private ConfigEntry<string> command;
	private int pending, serial;
	private float expiry, checkAt;
	private string revision, queued;
	private ZRpc destination;
	private readonly TransportDocument<T> document;
	private readonly ConfigEntry<bool> master;
	private readonly string channel, file, group;
	private string PathName => Path.Combine(Path.GetDirectoryName(AllInOne.Settings.File.ConfigFilePath),
		file);

	internal TransportAdmin(TransportDocument<T> document, ConfigEntry<bool> master, string channel,
		string module, string section, string group)
	{
		this.document = document;
		this.master = master;
		this.channel = channel;
		this.group = group;
		file = $"Anonymous.AllInOne.{module}.draft.yml";
		command = AllInOne.Settings.Module(section, "Admin draft", Idle, group, Loc.T("TransportAdmin.Admin_draft"),
			Loc.T("config.TransportAdmin.Admin_draft.help", file),
			true, new AcceptableValueList<string>(Idle, Export, Submit));
		command.Value = Idle;
		// Delay one frame so a file reload can cancel any action read from disk.
		AllInOne.Settings.File.ConfigReloaded += (_, _) => queued = null;
		command.SettingChanged += (_, _) =>
		{
			string action = command.Value;
			if (action == Idle) return;
			command.Value = Idle;
			if (!AllInOne.Settings.Dedicated && ConfigActions.ManagerOpen && AllInOne.Settings.Ready)
				queued = action;
		};
	}

	internal void Reset()
	{
		pending = 0;
		queued = null;
		revision = null;
		destination = null;
		checkAt = 0;
	}

	internal void Tick()
	{
		var net = ZNet.instance;
		if (queued != null)
		{
			string action = queued;
			queued = null;
			try { Execute(action); }
			catch (Exception e) { Notice(Loc.T("TransportAdmin.Action_failed") + e.Message); }
		}
		if (!net || Time.unscaledTime < checkAt) return;
		checkAt = Time.unscaledTime + 0.5f;
		if (pending != 0 && Time.unscaledTime > expiry)
		{
			pending = 0;
			Notice(Loc.T("TransportAdmin.No_server_confirmation_Export_again_to_verify"));
		}
		foreach (var peer in net.GetPeers())
		{
			var rpc = peer.m_rpc;
			if (rpc == null || !peer.IsReady() || (!net.IsServer() && !peer.m_server) || Peers.TryGetValue(rpc, out _)) continue;
			Peers.Add(rpc, new Connection());
			rpc.Register<ZPackage>(channel, OnAdmin);
		}
	}

	private string Revision()
	{
		using var hash = SHA256.Create();
		return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(
			master.Value + "\n" + Newtonsoft.Json.JsonConvert.SerializeObject(document.Current))));
	}

	private void Execute(string action)
	{
		var server = ZNet.instance?.GetServerPeer()?.m_rpc;
		if (!AllInOne.Settings.Remote || server == null || !Peers.TryGetValue(server, out _))
		{
			Notice(Loc.T("TransportAdmin.Solo_players_and_hosts_edit_travel_rules"));
			return;
		}
		if (pending != 0) return;
		if (action == Export)
		{
			string content = "# Enabled: " + master.Value + "\n" +
				new SerializerBuilder().DisableAliases().Build().Serialize(document.Current);
			if (File.Exists(PathName)) File.Copy(PathName, PathName + ".bak", true);
			File.WriteAllText(PathName, content, new UTF8Encoding(false));
			revision = Revision();
			destination = server;
			Notice(Loc.T("transport.exported", PathName));
			return;
		}
		if (action != Submit || revision == null || destination != server)
		{
			Notice(Loc.T("TransportAdmin.Export_a_draft_in_this_session_first"));
			return;
		}
		string yaml = File.ReadAllText(PathName);
		Parse(yaml, out _);
		var request = NetworkProtocol.CreatePacket();
		pending = ++serial;
		expiry = Time.unscaledTime + 10f;
		request.Write(pending);
		request.Write(revision);
		request.Write(yaml);
		server.Invoke(channel, request);
	}

	private T Parse(string yaml, out bool enabled)
	{
		if (Encoding.UTF8.GetByteCount(yaml) > MaxBytes) throw new InvalidDataException(Loc.T("TransportAdmin.Draft_exceeds_64_KiB"));
		string line = new StringReader(yaml).ReadLine();
		const string header = "# Enabled: ";
		if (line == null || !line.StartsWith(header, StringComparison.Ordinal) ||
			!bool.TryParse(line.Substring(header.Length), out enabled))
			throw new InvalidDataException(Loc.T("TransportAdmin.The_first_line_must_be_Enabled_True"));
		return document.Parse(yaml);
	}

	private void OnAdmin(ZRpc rpc, ZPackage packet)
	{
		var net = ZNet.instance;
		if (!net || !AllInOne.Settings.Ready || !Peers.TryGetValue(rpc, out var state) || packet == null ||
			packet.Size() > MaxBytes + 128) return;
		try
		{
			if (!NetworkProtocol.TryReadHeader(packet)) return;
			int token = packet.ReadInt();
			if (!net.IsServer())
			{
				if (pending == 0 || token != pending || destination != rpc || net.GetServerPeer()?.m_rpc != rpc) return;
				pending = 0;
				revision = null;
				string resultKey = packet.ReadString();
				if (resultKey is NetworkProtocol.DraftDenied
					or NetworkProtocol.DraftOutdated or NetworkProtocol.DraftAccepted)
					Notice(Loc.T(resultKey, group));
				else
					Notice(resultKey); // Earlier hosts returned a fully formatted message.
				return;
			}
			var peer = net.GetPeer(rpc);
			if (peer == null || !peer.IsReady() || peer.m_characterID.IsNone() || token <= state.Seen) return;
			state.Seen = token;
			string result;
			if (!net.IsAdmin(rpc.GetSocket().GetHostName())) result = NetworkProtocol.DraftDenied;
			else if (!document.CanCommit || packet.ReadString() != Revision()) result = NetworkProtocol.DraftOutdated;
			else
			{
				var candidate = Parse(packet.ReadString(), out bool enabled);
				if (packet.GetPos() != packet.Size()) return;
				document.Commit(candidate);
				master.Value = enabled;
				result = NetworkProtocol.DraftAccepted;
			}
			var reply = NetworkProtocol.CreatePacket();
			reply.Write(token);
			reply.Write(result);
			rpc.Invoke(channel, reply);
		}
		catch (Exception e) { TransportModule.Log.LogWarning(Loc.T("TransportAdmin.Rejected_draft", group) + e.Message); }
	}

	private void Notice(string message)
	{
		TransportModule.Log.LogInfo(message);
		if (MessageHud.instance) MessageHud.instance.ShowMessage(MessageHud.MessageType.Center, message);
	}
}
