using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NetworkProtocol = AllInOne.NetworkProtocol;
using HarmonyLib;
using Jotunn;
using Jotunn.Entities;
using Jotunn.Managers;

namespace PlanBuild.Blueprints;

internal static class BlueprintSync
{
	private static Action<bool, string> OnAnswerReceived;
	private static int serial, pending;
	private static float deadline;

	private static bool Begin(Action<bool, string> callback)
	{
		if (pending != 0)
		{
			callback?.Invoke(false, Loc.T("BlueprintSync.A_blueprint_request_is_already_pending"));
			return false;
		}
		OnAnswerReceived = callback;
		deadline = UnityEngine.Time.unscaledTime + 45f;
		pending = ++serial;
		return true;
	}

	private static void End(bool success, string message)
	{
		var callback = OnAnswerReceived;
		pending = 0;
		OnAnswerReceived = null;
		callback?.Invoke(success, message);
	}

	internal static void Tick()
	{
		if (pending != 0 && UnityEngine.Time.unscaledTime > deadline)
			End(false, Loc.T("BlueprintSync.Blueprint_server_timed_out_Refresh_the_list"));
	}

	private static bool Reply(long sender, ZPackage packet) =>
		pending != 0 && Shared && sender == ZNet.instance.GetServerPeer()?.m_uid && NetworkProtocol.TryReadHeader(packet) &&
		packet.ReadInt() == pending;


	// Keep Jotunn's fragmented transfer for large blueprints. Bind each write to
	// the authenticated connection and consume its digest once, even on failure.
	private static readonly Dictionary<ZRpc, byte[]> Proofs = new();
	private static bool Shared => PlanAuthority.Ready && Config.AllowServerBlueprints.Value;

	[HarmonyPatch(typeof(ZNet), "OnNewConnection"), HarmonyPostfix]
	private static void Connect(ZNet __instance, ZNetPeer peer)
	{
		if (__instance.IsServer()) peer.m_rpc.Register<ZPackage>(NetworkProtocol.PlanProof, (rpc, pkg) =>
		{
			if (!Shared || pkg == null || pkg.Size() != 40 || !NetworkProtocol.TryReadHeader(pkg) ||
				ZNet.instance.GetPeer(rpc)?.IsReady() != true) return;
			var digest = pkg.ReadByteArray();
			if (digest.Length == 32) Proofs[rpc] = digest;
		});
	}

	private static void Send(CustomRPC method, ZPackage content)
	{
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(method.Name);
		packet.Write(pending);
		packet.Write(content);
		using var hash = SHA256.Create();
		var proof = NetworkProtocol.CreatePacket();
		proof.Write(hash.ComputeHash(packet.GetArray()));
		ZNet.instance.GetServerPeer().m_rpc.Invoke(NetworkProtocol.PlanProof, proof);
		method.SendPackage(ZRoutedRpc.instance.GetServerPeerID(), packet);
	}

	private static bool Verified(ZNetPeer peer, CustomRPC method, ref ZPackage packet, out int request)
	{
		request = 0;
		if (peer == null || !peer.IsReady() || packet == null || !Proofs.TryGetValue(peer.m_rpc, out var proof)) return false;
		Proofs.Remove(peer.m_rpc);
		using var hash = SHA256.Create();
		if (!hash.ComputeHash(packet.GetArray()).SequenceEqual(proof) || !NetworkProtocol.TryReadHeader(packet) ||
			packet.ReadString() != method.Name) return false;
		request = packet.ReadInt();
		packet = packet.ReadPackage();
		return true;
	}

	internal static void ClearServerCache()
	{
		Proofs.Clear();
		pending = 0;
		OnAnswerReceived = null;
		BlueprintManager.ServerBlueprints?.Clear();
		if (!AllInOne.Settings.Dedicated) BlueprintGUI.ClearBlueprints(BlueprintLocation.Server);
	}

	private static CustomRPC GetListRPC;

	private static CustomRPC PushBlueprintRPC;

	private static CustomRPC RemoveServerBlueprintRPC;

	public static void Init()
	{
		GetListRPC = NetworkManager.Instance.AddRPC(NetworkProtocol.PlanList, GetListRPC_OnServerReceive, GetListRPC_OnClientReceive);
		PushBlueprintRPC = NetworkManager.Instance.AddRPC(NetworkProtocol.PlanUpload, PushBlueprintRPC_OnServerReceive, PushBlueprintRPC_OnClientReceive);
		RemoveServerBlueprintRPC = NetworkManager.Instance.AddRPC(NetworkProtocol.PlanRemove, RemoveServerBlueprintRPC_OnServerReceive, RemoveServerBlueprintRPC_OnClientReceive);
		Patches.Harmony.PatchAll(typeof(BlueprintSync));
		GetLocalBlueprints();
	}

	internal static void GetLocalBlueprints()
	{
		Logger.LogInfo("Loading known blueprints");
		var list = new List<string>();
		try
		{
			Directory.CreateDirectory(Config.BlueprintSaveDirectoryConfig.Value);
			foreach (var root in new[] { Config.BlueprintSearchDirectoryConfig.Value, Config.BlueprintSaveDirectoryConfig.Value })
			{
				if (!Directory.Exists(root)) continue;
				list.AddRange(Directory.EnumerateFiles(root, "*.blueprint", SearchOption.AllDirectories));
				list.AddRange(Directory.EnumerateFiles(root, "*.vbuild", SearchOption.AllDirectories));
			}
		}
		catch (Exception e) { Logger.LogWarning(Loc.T("BlueprintSync.Some_blueprints_could_not_be_read") + e.Message); }
		foreach (string item in list)
		{
			try
			{
				if (BlueprintManager.LocalBlueprints.ContainsKey(Path.GetFileNameWithoutExtension(item))) continue;
				Blueprint blueprint = Blueprint.FromFile(item);
				BlueprintManager.LocalBlueprints.Add(blueprint.ID, blueprint);
			}
			catch (Exception arg)
			{
				Logger.LogWarning($"Could not load blueprint {item}: {arg}");
			}
		}
		BlueprintManager.RegisterKnownBlueprints();
		BlueprintGUI.RefreshBlueprints(BlueprintLocation.Local);
	}

	internal static void GetServerBlueprints(Action<bool, string> callback, bool useCache = true)
	{
		if (!Shared)
		{
			callback?.Invoke(arg1: false, Localization.instance.Localize("$msg_bpmarket_server_disabled"));
		}
		else if (ZNet.instance != null && !ZNet.instance.IsServer() && ZNet.m_connectionStatus == ZNet.ConnectionStatus.Connected)
		{
			if (useCache && BlueprintManager.ServerBlueprints.Any())
			{
				Logger.LogMessage("Getting server blueprint list from cache");
				callback?.Invoke(arg1: true, string.Empty);
			}
			else
			{
				Logger.LogMessage("Requesting server blueprint list");
				if (!Begin(callback)) return;
				var request = NetworkProtocol.CreatePacket();
				request.Write(pending);
				GetListRPC.SendPackage(ZRoutedRpc.instance.GetServerPeerID(), request);
			}
		}
		else
		{
			callback?.Invoke(arg1: false, GetNotConnectedMessage());
		}
	}

	private static string GetNotConnectedMessage()
	{
		return Localization.instance.Localize((ZNet.instance != null && ZNet.instance.IsServer()) ? "$msg_bpmarket_hosting" : "$msg_bpmarket_notconnected");
	}

	private static IEnumerator GetListRPC_OnServerReceive(long sender, ZPackage pkg)
	{
		if (Shared && ZNet.instance.GetPeer(sender)?.IsReady() == true && pkg?.Size() == 8 && NetworkProtocol.TryReadHeader(pkg))
		{
			Logger.LogDebug($"Sending blueprint data to peer #{sender}");
			GetLocalBlueprints();
			GetListRPC.SendPackage(sender, BlueprintManager.LocalBlueprints.ToZPackage(pkg.ReadInt()));
		}
		yield break;
	}

	private static IEnumerator GetListRPC_OnClientReceive(long sender, ZPackage pkg)
	{
		if (!Reply(sender, pkg))
		{
			yield break;
		}
		Logger.LogDebug("Received blueprints from server");
		bool arg = true;
		string arg2 = string.Empty;
		try
		{
			BlueprintManager.ServerBlueprints.Clear();
			BlueprintManager.ServerBlueprints = BlueprintDictionary.FromZPackage(pkg);
			BlueprintGUI.RefreshBlueprints(BlueprintLocation.Server);
		}
		catch (Exception ex)
		{
			arg = false;
			arg2 = ex.Message;
		}
		finally
		{
			End(arg, arg2);
		}
	}

	internal static bool SaveLocalBlueprint(string id)
	{
		if (BlueprintManager.LocalBlueprints == null)
		{
			return false;
		}
		if (!BlueprintManager.LocalBlueprints.TryGetValue(id, out var value))
		{
			return false;
		}
		Logger.LogMessage("Saving local blueprint " + id);
		value.DestroyBlueprint(deleteFile: false);
		value.ToFile();
		BlueprintManager.RegisterKnownBlueprints();
		BlueprintGUI.RefreshBlueprints(BlueprintLocation.Local);
		return true;
	}

	internal static bool SaveTempBlueprint(string id, string name, string category, string description)
	{
		if (BlueprintManager.TemporaryBlueprints == null)
		{
			return false;
		}
		if (!BlueprintManager.TemporaryBlueprints.TryGetValue(id, out var value))
		{
			return false;
		}
		Logger.LogMessage("Saving temporary blueprint " + id);
		string text = Blueprint.CreateIDString(name);
		Blueprint blueprint = Blueprint.FromBlob(text, value.ToBlob(includeThumbnail: true));
		blueprint.Name = name;
		blueprint.Creator = Player.m_localPlayer.GetPlayerName();
		blueprint.Category = (string.IsNullOrEmpty(category) ? "Blueprints" : category);
		blueprint.Description = description;
		blueprint.FileLocation = Path.Combine(Config.BlueprintSaveDirectoryConfig.Value, blueprint.ID + ".blueprint");
		blueprint.ThumbnailLocation = blueprint.FileLocation.Replace(".blueprint", ".png");
		if (BlueprintManager.LocalBlueprints.ContainsKey(text))
		{
			BlueprintManager.LocalBlueprints[text].DestroyBlueprint(deleteFile: false);
			BlueprintManager.LocalBlueprints.Remove(text);
		}
		blueprint.ToFile();
		blueprint.CreatePiece();
		BlueprintManager.LocalBlueprints.Add(blueprint.ID, blueprint);
		BlueprintManager.RegisterKnownBlueprints();
		BlueprintGUI.RefreshBlueprints(BlueprintLocation.Local);
		BlueprintGUI.RefreshBlueprints(BlueprintLocation.Temporary);
		return true;
	}

	internal static bool SaveServerBlueprint(string id)
	{
		if (!Shared)
		{
			return false;
		}
		if (BlueprintManager.ServerBlueprints == null)
		{
			return false;
		}
		if (!BlueprintManager.ServerBlueprints.TryGetValue(id, out var value))
		{
			return false;
		}
		Logger.LogDebug("Saving server blueprint " + id);
		if (BlueprintManager.LocalBlueprints.ContainsKey(id))
		{
			BlueprintManager.LocalBlueprints[id].DestroyBlueprint(deleteFile: false);
			BlueprintManager.LocalBlueprints.Remove(id);
		}
		value.ToFile();
		BlueprintManager.LocalBlueprints.Add(value.ID, value);
		BlueprintManager.RegisterKnownBlueprints();
		BlueprintGUI.RefreshBlueprints(BlueprintLocation.Local);
		return true;
	}

	internal static void PushLocalBlueprint(string id, Action<bool, string> callback)
	{
		if (!Shared)
		{
			callback?.Invoke(arg1: false, Localization.instance.Localize("$msg_bpmarket_server_disabled"));
		}
		else if (ZNet.instance != null && !ZNet.instance.IsServer() && ZNet.m_connectionStatus == ZNet.ConnectionStatus.Connected)
		{
			if (BlueprintManager.LocalBlueprints.TryGetValue(id, out var value))
			{
				Logger.LogMessage("Sending blueprint " + id + " to server");
				if (!Begin(callback)) return;
				Send(PushBlueprintRPC, value.ToZPackage());
			}
			else
			{
				callback?.Invoke(arg1: false, Localization.instance.Localize("$msg_bpmarket_notfound", id));
			}
		}
		else
		{
			callback?.Invoke(arg1: false, GetNotConnectedMessage());
		}
	}

	internal static void PushServerBlueprint(string id, Action<bool, string> callback)
	{
		if (!Shared)
		{
			callback?.Invoke(arg1: false, Localization.instance.Localize("$msg_bpmarket_server_disabled"));
		}
		else if (ZNet.instance != null && !ZNet.instance.IsServer() && ZNet.m_connectionStatus == ZNet.ConnectionStatus.Connected)
		{
			if (BlueprintManager.ServerBlueprints.TryGetValue(id, out var value))
			{
				Logger.LogMessage("Sending blueprint " + id + " to server");
				if (!Begin(callback)) return;
				Send(PushBlueprintRPC, value.ToZPackage());
			}
			else
			{
				callback?.Invoke(arg1: false, Localization.instance.Localize("$msg_bpmarket_notfound", id));
			}
		}
		else
		{
			callback?.Invoke(arg1: false, GetNotConnectedMessage());
		}
	}

	private static IEnumerator PushBlueprintRPC_OnServerReceive(long sender, ZPackage pkg)
	{
		if (!Shared)
		{
			yield break;
		}
		ZNetPeer zNetPeer = ZNet.instance.GetPeer(sender);
		if (!Verified(zNetPeer, PushBlueprintRPC, ref pkg, out int request)) yield break;
		Logger.LogDebug($"Received blueprint from peer #{sender}");
		bool data = true;
		_ = string.Empty;
		string data2;
		try
		{
			Blueprint blueprint = Blueprint.FromZPackage(pkg);
			if ((BlueprintManager.LocalBlueprints.ContainsKey(blueprint.ID) || File.Exists(blueprint.FileLocation)) && !ZNet.instance.IsAdmin(zNetPeer.m_rpc.GetSocket().GetHostName()))
			{
				throw new Exception("$msg_bpmarket_admin_restricted");
			}
			if (!blueprint.ToFile())
			{
				throw new Exception("$msg_bpmarket_save_failed");
			}
			if (BlueprintManager.LocalBlueprints.ContainsKey(blueprint.ID))
			{
				BlueprintManager.LocalBlueprints.Remove(blueprint.ID);
			}
			BlueprintManager.LocalBlueprints.Add(blueprint.ID, blueprint);
			data2 = blueprint.ID;
		}
		catch (Exception ex)
		{
			data = false;
			data2 = ex.Message;
		}
		ZPackage zPackage = NetworkProtocol.CreatePacket();
		zPackage.Write(request);
		zPackage.Write(data);
		zPackage.Write(data2);
		PushBlueprintRPC.SendPackage(sender, zPackage);
	}

	private static IEnumerator PushBlueprintRPC_OnClientReceive(long sender, ZPackage pkg)
	{
		if (!Reply(sender, pkg))
		{
			yield break;
		}
		Logger.LogDebug("Received push answer from server");
		bool flag = pkg.ReadBool();
		string text = pkg.ReadString();
		try
		{
			if (flag && BlueprintManager.LocalBlueprints.TryGetValue(text, out var value))
			{
				if (BlueprintManager.ServerBlueprints.ContainsKey(text))
				{
					BlueprintManager.ServerBlueprints.Remove(text);
				}
				BlueprintManager.ServerBlueprints.Add(value.ID, value);
				BlueprintGUI.RefreshBlueprints(BlueprintLocation.Server);
			}
		}
		finally
		{
			End(flag, !flag && text is "$msg_bpmarket_admin_restricted" or "$msg_bpmarket_save_failed"
				? Localization.instance.Localize(text) : text);
		}
	}

	internal static bool RemoveLocalBlueprint(string id)
	{
		if (BlueprintManager.LocalBlueprints == null)
		{
			return false;
		}
		if (!BlueprintManager.LocalBlueprints.TryGetValue(id, out var value))
		{
			return false;
		}
		Logger.LogDebug("Removing local blueprint " + id);
		value.DestroyBlueprint();
		BlueprintManager.LocalBlueprints.Remove(id);
		BlueprintManager.RegisterKnownBlueprints();
		BlueprintGUI.RefreshBlueprints(BlueprintLocation.Local);
		return true;
	}

	internal static bool RemoveTempBlueprint(string id)
	{
		if (BlueprintManager.TemporaryBlueprints == null)
		{
			return false;
		}
		if (!BlueprintManager.TemporaryBlueprints.TryGetValue(id, out var value))
		{
			return false;
		}
		Logger.LogDebug("Removing temporary blueprint " + id);
		value.DestroyBlueprint(deleteFile: false);
		BlueprintManager.TemporaryBlueprints.Remove(id);
		BlueprintManager.RegisterKnownBlueprints();
		BlueprintGUI.RefreshBlueprints(BlueprintLocation.Temporary);
		return true;
	}

	internal static void RemoveServerBlueprint(string id, Action<bool, string> callback)
	{
		if (!Shared)
		{
			callback?.Invoke(arg1: false, Localization.instance.Localize("$msg_bpmarket_server_disabled"));
		}
		else if (ZNet.instance != null && !ZNet.instance.IsServer() && ZNet.m_connectionStatus == ZNet.ConnectionStatus.Connected)
		{
			if (BlueprintManager.ServerBlueprints.TryGetValue(id, out var _))
			{
				Logger.LogMessage("Removing blueprint " + id + " from server");
				if (!Begin(callback)) return;
				ZPackage zPackage = new ZPackage();
				zPackage.Write(id);
				Send(RemoveServerBlueprintRPC, zPackage);
			}
			else
			{
				callback?.Invoke(arg1: false, Localization.instance.Localize("$msg_bpmarket_notfound", id));
			}
		}
		else
		{
			callback?.Invoke(arg1: false, GetNotConnectedMessage());
		}
	}

	private static IEnumerator RemoveServerBlueprintRPC_OnServerReceive(long sender, ZPackage pkg)
	{
		if (!Shared)
		{
			yield break;
		}
		ZNetPeer zNetPeer = ZNet.instance.GetPeer(sender);
		if (!Verified(zNetPeer, RemoveServerBlueprintRPC, ref pkg, out int request)) yield break;
		Logger.LogDebug($"Received blueprint removal request from peer #{sender}");
		bool data = true;
		_ = string.Empty;
		string data2;
		try
		{
			string text = pkg.ReadString();
			if (BlueprintManager.LocalBlueprints.ContainsKey(text) && !ZNet.instance.IsAdmin(zNetPeer.m_rpc.GetSocket().GetHostName()))
			{
				throw new Exception("$msg_bpmarket_admin_restricted");
			}
			if (BlueprintManager.LocalBlueprints.TryGetValue(text, out var value))
			{
				Logger.LogMessage("Removing blueprint " + text + " from server");
				value.DestroyBlueprint();
				BlueprintManager.LocalBlueprints.Remove(text);
			}
			data2 = text;
		}
		catch (Exception ex)
		{
			data = false;
			data2 = ex.Message;
		}
		ZPackage zPackage = NetworkProtocol.CreatePacket();
		zPackage.Write(request);
		zPackage.Write(data);
		zPackage.Write(data2);
		RemoveServerBlueprintRPC.SendPackage(sender, zPackage);
	}

	private static IEnumerator RemoveServerBlueprintRPC_OnClientReceive(long sender, ZPackage pkg)
	{
		if (!Reply(sender, pkg))
		{
			yield break;
		}
		Logger.LogDebug("Received remove answer from server");
		bool flag = pkg.ReadBool();
		string text = pkg.ReadString();
		try
		{
			if (flag && BlueprintManager.ServerBlueprints.ContainsKey(text))
			{
				BlueprintManager.ServerBlueprints.Remove(text);
				BlueprintGUI.RefreshBlueprints(BlueprintLocation.Server);
			}
		}
		finally
		{
			End(flag, !flag && text is "$msg_bpmarket_admin_restricted" or "$msg_bpmarket_save_failed"
				? Localization.instance.Localize(text) : text);
		}
	}

	[HarmonyPatch(typeof(ZNet), "OnDestroy")]
	[HarmonyPrefix]
	private static void ZNet_OnDestroy_Prefix()
	{
		ClearServerCache();
	}
}
