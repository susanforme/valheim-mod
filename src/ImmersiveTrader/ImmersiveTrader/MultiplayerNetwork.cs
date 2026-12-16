using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using HarmonyLib;
using HypnoCode;
using HypnoCode.Dungeons;
using ImmersiveTrader.Components;
using ImmersiveTrader.Models;
using ImmersiveTrader.Quests;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader;

internal static class MultiplayerNetwork
{
	private sealed record Participant(long Peer, long PlayerId, Vector3 Position, bool Local);

	internal sealed class RemotePlayer
	{
		public long Peer;

		public long PlayerId;

		public string Name = string.Empty;

		public Vector3 Position;

		public static implicit operator long(RemotePlayer player)
		{
			return player.PlayerId;
		}
	}

	private sealed class PassportTicker : MonoBehaviour
	{
		private float nextClaimAt;

		private float nextLocalAt;

		private ZNet? localDone;

		private int localVersion = -1;

		private void Update()
		{
			ZNet instance = ZNet.instance;
			Player localPlayer = Player.m_localPlayer;
			if (!(instance == null) && !(localPlayer == null) && _reputation != null)
			{
				if (instance.IsServer())
				{
					LocalCharacter(instance, localPlayer);
				}
				else
				{
					Claim(instance, localPlayer);
				}
			}
		}

		private void Claim(ZNet net, Player local)
		{
			if (_passportClaimFor != net || _passportAcked || _passportAttempts >= 6 || Time.unscaledTime < nextClaimAt)
			{
				return;
			}
			nextClaimAt = Time.unscaledTime + 4f;
			_passportAttempts++;
			List<string> list = PassportStore.All(local);
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)3);
			zPackage.Write(local.GetPlayerID());
			zPackage.Write(list.Count);
			foreach (string item in list)
			{
				zPackage.Write(item);
			}
			SendServer(_reputation, zPackage);
		}

		private void LocalCharacter(ZNet net, Player local)
		{
			if (Time.unscaledTime < nextLocalAt)
			{
				return;
			}
			nextLocalAt = Time.unscaledTime + 5f;
			long playerID = local.GetPlayerID();
			if (playerID == 0L)
			{
				return;
			}
			try
			{
				if (localDone != net)
				{
					PassportService.ClaimResult claimResult = PassportService.Process(playerID, PassportStore.All(local));
					if (claimResult.Deferred)
					{
						return;
					}
					localDone = net;
					localVersion = -1;
					if (claimResult.Changed.Count > 0)
					{
						Plugin.Log.LogInfo($"Passports: the local character's reputation was raised from its passport ({claimResult.Changed.Count} trader(s)).");
					}
				}
				int num = TraderReputation.Version(playerID);
				if (num != localVersion)
				{
					string text = PassportService.Issue(playerID);
					if (text != null)
					{
						PassportStore.Store(local, text);
						localVersion = num;
					}
				}
			}
			catch (Exception ex)
			{
				nextLocalAt = Time.unscaledTime + 120f;
				Plugin.Log.LogWarning("Passports of the local character: " + ex.Message);
			}
		}
	}

	private static CustomRPC? _cooldownResets;

	private static CustomRPC? _campEdits;

	private static CustomRPC? _cancellation;

	private static Action<IReadOnlyList<MultiplayerIssuedLedger.ActiveJob>>? _onCancellationList;

	private static string _pendingCancellationList = string.Empty;

	private static string _cancellingTrader = string.Empty;

	private static CustomRPC? _checkPlayer;

	private const byte CooldownsCleared = 5;

	private static CustomRPC? _contractPossession;

	internal static float ContractAnswerAt = -100f;

	private static readonly Dictionary<(string World, long Player), (float Seen, string[] Tokens)> CarriedContracts = new Dictionary<(string, long), (float, string[])>();

	private static readonly Dictionary<long, float> UncreditedLogged = new Dictionary<long, float>();

	internal const int ProtocolVersion = 1;

	private static CustomRPC? _handshake;

	private static CustomRPC? _reputation;

	private static CustomRPC? _cooldown;

	private static CustomRPC? _delivery;

	private static CustomRPC? _contractTurnIn;

	private static CustomRPC? _cargoPurchase;

	private static CustomRPC? _contractIssue;

	private static CustomRPC? _ordinaryPurchase;

	private static CustomRPC? _trustReward;

	private static CustomRPC? _contractProgress;

	private static CustomRPC? _bossProgress;

	private static CustomRPC? _creatureDeath;

	private const float ParticipationRadius = 100f;

	private static readonly Dictionary<string, int> ReputationCache = new Dictionary<string, int>();

	private static readonly Dictionary<string, int> CooldownCache = new Dictionary<string, int>();

	private static ZNet? _refusedBy;

	private static string _refusedServerVersion = "";

	private static float _refusedToldAt = -1000f;

	private const float ReputationFreshSeconds = 45f;

	private static readonly Dictionary<string, float> ReputationStamp = new Dictionary<string, float>();

	private const float AskEvery = 3f;

	private static readonly Dictionary<string, float> AskedAt = new Dictionary<string, float>();

	private static readonly Dictionary<string, float> CooldownStamp = new Dictionary<string, float>();

	private static string _reportedFor = string.Empty;

	private static bool _reportedBlind;

	private static CustomRPC? _dungeonCooldowns;

	private static CustomRPC? _traderLocations;

	private static CustomRPC? _layoutCheck;

	private static CustomRPC? _campGeneration;

	private static CustomRPC? _adminStatus;

	private static ZNet? _adminSession;

	private static bool _adminKnown;

	private static bool _adminGranted;

	private static CustomRPC? _mietegAdmin;

	private static CustomRPC? _mietegState;

	private static CustomRPC? _mietegDelivery;

	private static CustomRPC? _orders;

	private static readonly Dictionary<(long Peer, long Player), int> PassportSent = new Dictionary<(long, long), int>();

	private static ZNet? _passportClaimFor;

	private static bool _passportAcked;

	private static int _passportAttempts;

	private static PassportTicker? _passportTicker;

	private static readonly Dictionary<long, float> PassportClaimAt = new Dictionary<long, float>();

	private static CustomRPC? _enhancementStock;

	private static EnhancementStockMode? _lastStockMode;

	private static ZNet? _session;
	private static readonly Dictionary<long, ZRpc> TradingPeers = new();
	private static bool _accepted, _stockReady;
	private static float _retryHandshake;

	private static float _nextStockCheck;

	private static CustomRPC? _customStock;

	internal static bool ContractAnswerFresh => Time.time - ContractAnswerAt < 20f;

	internal static bool IsServerAuthority
	{
		get
		{
			if (ZNet.instance != null)
			{
				return ZNet.instance.IsServer();
			}
			return false;
		}
	}

	internal static bool IsDedicatedServer
	{
		get
		{
			if (ZNet.instance != null)
			{
				return ZNet.instance.IsDedicated();
			}
			return false;
		}
	}

	internal static bool ServerGrantsAdmin
	{
		get
		{
			if (_adminSession == ZNet.instance && _adminKnown)
			{
				return _adminGranted;
			}
			return false;
		}
	}

	internal static bool AdminStatusKnown
	{
		get
		{
			if (_adminSession == ZNet.instance)
			{
				return _adminKnown;
			}
			return false;
		}
	}

	private static void RegisterCooldownResets()
	{
		_cooldownResets = NetworkManager.Instance.AddRPC("CooldownResets", ServerCooldownResets, ClientCooldownResets);
	}

	internal static void AskCooldownResets(Player player)
	{
		if (IsServerAuthority)
		{
			CooldownResets.Apply(player, CooldownResets.For(player.GetPlayerID()));
		}
		else if (_cooldownResets != null)
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)0);
			zPackage.Write(player.GetPlayerID());
			SendServer(_cooldownResets, zPackage);
		}
	}

	internal static void BroadcastCooldownResets()
	{
		CooldownResets.AskAgain();
		if (_cooldownResets == null || ZNet.instance == null || !IsServerAuthority)
		{
			return;
		}
		foreach (ZNetPeer peer in ZNet.instance.GetPeers())
		{
			if (peer != null && peer.IsReady())
			{
				ZPackage zPackage = new ZPackage();
				zPackage.Write((byte)1);
				_cooldownResets.SendPackage(peer.m_uid, zPackage);
			}
		}
	}

	private static IEnumerator ServerCooldownResets(long sender, ZPackage package)
	{
		if (IsServerAuthority && package.ReadByte() == 0)
		{
			long num = package.ReadLong();
			if (FindAuthorizedPlayer(sender, num) != null)
			{
				CooldownResets.Marks marks = CooldownResets.For(num);
				ZPackage zPackage = new ZPackage();
				zPackage.Write((byte)2);
				zPackage.Write(num);
				zPackage.Write(marks.Contract);
				zPackage.Write(marks.Dungeon);
				zPackage.Write(marks.DungeonDay);
				_cooldownResets?.SendPackage(sender, zPackage);
				yield return null;
			}
		}
	}

	private static IEnumerator ClientCooldownResets(long sender, ZPackage package)
	{
		if (!IsTrustedServerSender(sender))
		{
			yield break;
		}
		switch (package.ReadByte())
		{
		case 1:
			CooldownResets.AskAgain();
			break;
		case 2:
		{
			long num = package.ReadLong();
			CooldownResets.Marks marks = new CooldownResets.Marks
			{
				Contract = package.ReadDouble(),
				Dungeon = package.ReadDouble(),
				DungeonDay = package.ReadInt()
			};
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer != null && localPlayer.GetPlayerID() == num)
			{
				CooldownResets.Apply(localPlayer, marks);
			}
			yield return null;
			break;
		}
		}
	}

	private static void RegisterCampEdits()
	{
		_campEdits = NetworkManager.Instance.AddRPC("CampEditsV1", ServerCampEdit, ClientCampEdit);
	}

	internal static bool SaveCampEdit(string token, string id, string revision, IReadOnlyList<string> snapshots)
	{
		if (_campEdits == null || !ServerGrantsAdmin)
		{
			return false;
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)0);
		zPackage.Write(token);
		zPackage.Write(id);
		zPackage.Write(revision);
		zPackage.Write(snapshots.Count);
		foreach (string snapshot in snapshots)
		{
			zPackage.Write(snapshot);
		}
		return SendServer(_campEdits, zPackage);
	}

	private static IEnumerator ServerCampEdit(long sender, ZPackage package)
	{
		if (!IsServerAuthority || package.ReadByte() != 0)
		{
			yield break;
		}
		string text = package.ReadString();
		if (!IsPeerAdmin(sender))
		{
			ReplyCampEdit(sender, text, "", success: false, "Server administrator privileges are required.");
			yield break;
		}
		string text2 = "";
		try
		{
			text2 = package.ReadString();
			string expectedRevision = package.ReadString();
			int num = package.ReadInt();
			if (text.Length > 64 || num < 1 || num > 64 || package.Size() > 8388608)
			{
				throw new InvalidDataException("Invalid camp edit request size.");
			}
			List<string> list = new List<string>();
			for (int i = 0; i < num; i++)
			{
				list.Add(package.ReadString());
			}
			string arg = CampEdits.Save(text2, expectedRevision, list);
			TraderCampBlueprint.RebuildAll();
			Plugin.Log.LogInfo($"Administrator {sender} saved camp {text2}. Backup: {arg}");
			BroadcastCampEdit(text, text2, text2 + ": camp layout saved by the server.");
		}
		catch (Exception ex)
		{
			ReplyCampEdit(sender, text, text2, success: false, "Camp save failed; draft retained: " + ex.Message);
		}
		yield return null;
	}

	internal static void BroadcastCampEdit(string token, string id, string message)
	{
		ReplyCampEdit(0L, token, id, success: true, message);
	}

	private static void ReplyCampEdit(long recipient, string token, string id, bool success, string message)
	{
		if (_campEdits != null)
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)1);
			zPackage.Write(token);
			zPackage.Write(id);
			zPackage.Write(success);
			zPackage.Write(message);
			if (success)
			{
				zPackage.Write(File.ReadAllText(CampBlueprintConfig.FilePath));
			}
			_campEdits.SendPackage(recipient, zPackage);
		}
	}

	private static IEnumerator ClientCampEdit(long sender, ZPackage package)
	{
		if (!IsTrustedServerSender(sender) || package.ReadByte() != 1)
		{
			yield break;
		}
		string token = package.ReadString();
		string arg = package.ReadString();
		bool flag = package.ReadBool();
		string text = package.ReadString();
		try
		{
			if (flag)
			{
				string content = package.ReadString();
				CampBlueprintConfig.ServerLayout = content;
				CampEditor.Saved(token, success: true);
				TraderCampBlueprint.RebuildAll();
			}
			else
			{
				CampEditor.Saved(token, success: false);
			}
			Console.instance?.Print(text);
		}
		catch (Exception arg2)
		{
			CampEditor.Saved(token, success: false);
			Plugin.Log.LogError($"Camp edit {arg} synchronization failed: {arg2}");
			Console.instance?.Print("Camp sync failed; check the log and reconnect to obtain the host layout.");
		}
		yield return null;
	}

	private static void RegisterCancellation()
	{
		_cancellation = NetworkManager.Instance.AddRPC("IssuedItemCancellation", ServerCancellation, ClientCancellation);
	}

	internal static void RequestCancellationList(Player player, string kind, string trader, Action<IReadOnlyList<MultiplayerIssuedLedger.ActiveJob>> callback)
	{
		if (IsServerAuthority)
		{
			callback(MultiplayerIssuedLedger.GetActive(player, kind, trader));
			return;
		}
		_onCancellationList = callback;
		_pendingCancellationList = kind + "|" + trader;
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)0);
		zPackage.Write(player.GetPlayerID());
		zPackage.Write(kind);
		zPackage.Write(trader);
		if (!SendServer(_cancellation, zPackage))
		{
			_onCancellationList = null;
			_pendingCancellationList = string.Empty;
			player.Message(MessageHud.MessageType.Center, Tr.T("Cannot reach the server to list active orders."));
		}
	}

	internal static void RequestCancellation(Player player, MultiplayerIssuedLedger.ActiveJob job)
	{
		if (IsServerAuthority)
		{
			bool flag = MultiplayerIssuedLedger.Cancel(player, job.Token, job.Kind, job.Trader, job.Subject);
			player.Message(MessageHud.MessageType.Center, RefusalReason.Speaker(job.Trader) + ": " + (flag ? "Fine, I'll strike it from my ledger. The coins stay with me, and so does the wait for a new one." : "I can't cancel that - it's already settled or on its way."));
			return;
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)1);
		zPackage.Write(player.GetPlayerID());
		zPackage.Write(job.Token);
		zPackage.Write(job.Kind);
		zPackage.Write(job.Trader);
		zPackage.Write(job.Subject);
		_cancellingTrader = job.Trader;
		if (!SendServer(_cancellation, zPackage))
		{
			player.Message(MessageHud.MessageType.Center, Tr.T("Cannot reach the server to cancel this order."));
		}
	}

	private static bool CanCancelNear(Vector3 position, string trader)
	{
		if (trader == "legendary_mieteg")
		{
			return LegendaryMietegSchedule.IsActiveNear(position, 25f);
		}
		if (TraderLocationDirectory.TryGet(trader, out var position2))
		{
			return Vector2.Distance(new Vector2(position.x, position.z), new Vector2(position2.x, position2.z)) <= 120f;
		}
		return false;
	}

	private static IEnumerator ServerCancellation(long sender, ZPackage p)
	{
		if (!ReadyToTrade(sender)) yield break;
		byte b = p.ReadByte();
		long num = p.ReadLong();
		RemotePlayer remotePlayer = FindAuthorizedPlayer(sender, num);
		switch (b)
		{
		case 0:
		{
			string text2 = p.ReadString();
			string text3 = p.ReadString();
			IReadOnlyList<MultiplayerIssuedLedger.ActiveJob> readOnlyList2;
			if (remotePlayer == null || (!(text2 == "contract") && !(text2 == "cargo")) || !CanCancelNear(remotePlayer.Position, text3))
			{
				IReadOnlyList<MultiplayerIssuedLedger.ActiveJob> readOnlyList = Array.Empty<MultiplayerIssuedLedger.ActiveJob>();
				readOnlyList2 = readOnlyList;
			}
			else
			{
				readOnlyList2 = MultiplayerIssuedLedger.GetActive(remotePlayer, text2, text3);
			}
			IReadOnlyList<MultiplayerIssuedLedger.ActiveJob> readOnlyList3 = readOnlyList2;
			ZPackage zPackage2 = new ZPackage();
			zPackage2.Write((byte)0);
			zPackage2.Write(num);
			zPackage2.Write(text2);
			zPackage2.Write(text3);
			zPackage2.Write(readOnlyList3.Count);
			foreach (MultiplayerIssuedLedger.ActiveJob item in readOnlyList3)
			{
				zPackage2.Write(item.Token);
				zPackage2.Write(item.Subject);
			}
			_cancellation?.SendPackage(sender, zPackage2);
			break;
		}
		case 1:
		{
			string token = p.ReadString();
			string text = p.ReadString();
			string trader = p.ReadString();
			string subject = p.ReadString();
			bool data = remotePlayer != null && (text == "contract" || text == "cargo") && CanCancelNear(remotePlayer.Position, trader) && MultiplayerIssuedLedger.Cancel(remotePlayer, token, text, trader, subject);
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)1);
			zPackage.Write(num);
			zPackage.Write(data);
			_cancellation?.SendPackage(sender, zPackage);
			break;
		}
		}
		yield return null;
	}

	private static IEnumerator ClientCancellation(long sender, ZPackage p)
	{
		if (!IsTrustedServerSender(sender))
		{
			yield break;
		}
		byte b = p.ReadByte();
		long num = p.ReadLong();
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.GetPlayerID() != num)
		{
			yield break;
		}
		switch (b)
		{
		case 0:
		{
			string text = p.ReadString();
			string text2 = p.ReadString();
			int num2 = p.ReadInt();
			if (num2 < 0 || num2 > 64)
			{
				yield break;
			}
			List<MultiplayerIssuedLedger.ActiveJob> list = new List<MultiplayerIssuedLedger.ActiveJob>();
			for (int i = 0; i < num2; i++)
			{
				list.Add(new MultiplayerIssuedLedger.ActiveJob(p.ReadString(), text, text2, p.ReadString()));
			}
			if (_pendingCancellationList != text + "|" + text2)
			{
				yield break;
			}
			Action<IReadOnlyList<MultiplayerIssuedLedger.ActiveJob>>? onCancellationList = _onCancellationList;
			_onCancellationList = null;
			_pendingCancellationList = string.Empty;
			onCancellationList?.Invoke(list);
			break;
		}
		case 1:
			OrderBook.AskSoon();
			localPlayer.Message(MessageHud.MessageType.Center, RefusalReason.Speaker(_cancellingTrader) + ": " + (p.ReadBool() ? "Fine, I'll strike it from my ledger. The coins stay with me, and so does the wait for a new one." : "I can't cancel that - it's already settled or on its way."));
			break;
		}
		yield return null;
	}

	private static void RegisterCheckPlayer()
	{
		_checkPlayer = NetworkManager.Instance.AddRPC("CheckPlayer", ServerCheckPlayer, ClientCheckPlayer);
	}

	internal static string RequestCheckPlayer(string query)
	{
		if (_checkPlayer == null || ZNet.instance == null)
		{
			return Tr.T("ImmersiveTrader network is not ready.");
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)0);
		zPackage.Write(query);
		if (!SendServer(_checkPlayer, zPackage))
		{
			return Tr.T("Could not contact the server.");
		}
		return Tr.T("Asking the server...");
	}

	internal static string RequestClear(string kind, string query, string trader)
	{
		if (_checkPlayer == null || ZNet.instance == null)
		{
			return Tr.T("ImmersiveTrader network is not ready.");
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)2);
		zPackage.Write(kind);
		zPackage.Write(query);
		zPackage.Write(trader);
		if (!SendServer(_checkPlayer, zPackage))
		{
			return Tr.T("Could not contact the server.");
		}
		return Tr.T("Asking the server...");
	}

	internal static string RequestStateBackup(string command, string backupName, bool confirm)
	{
		if (_checkPlayer == null || ZNet.instance == null)
		{
			return Tr.T("ImmersiveTrader network is not ready.");
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)3);
		zPackage.Write(command);
		zPackage.Write(backupName);
		zPackage.Write(confirm);
		if (!SendServer(_checkPlayer, zPackage))
		{
			return Tr.T("Could not contact the server.");
		}
		return Tr.T("Asking the server...");
	}

	internal static string RequestReputation(string action, string trader, int points, string query, long self)
	{
		if (_checkPlayer == null || ZNet.instance == null)
		{
			return Tr.T("ImmersiveTrader network is not ready.");
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)4);
		zPackage.Write(action);
		zPackage.Write(trader);
		zPackage.Write(points);
		zPackage.Write(query);
		zPackage.Write(self);
		if (!SendServer(_checkPlayer, zPackage))
		{
			return Tr.T("Could not contact the server.");
		}
		return Tr.T("Asking the server...");
	}

	internal static string RequestReset(string kind, string query)
	{
		if (_checkPlayer == null || ZNet.instance == null)
		{
			return Tr.T("ImmersiveTrader network is not ready.");
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)6);
		zPackage.Write(kind);
		zPackage.Write(query);
		if (!SendServer(_checkPlayer, zPackage))
		{
			return Tr.T("Could not contact the server.");
		}
		return Tr.T("Asking the server...");
	}

	private static IEnumerator ServerCheckPlayer(long sender, ZPackage package)
	{
		if (!IsServerAuthority)
		{
			yield break;
		}
		byte b = package.ReadByte();
		if (b != 0 && b != 2 && b != 3 && b != 4 && b != 6)
		{
			yield break;
		}
		List<string> list;
		if (!IsPeerAdmin(sender))
		{
			list = new List<string> { Tr.T("ImmersiveTrader: server administrator privileges are required.") };
		}
		else
		{
			switch (b)
			{
			case 4:
			{
				string action = package.ReadString();
				string trader = package.ReadString();
				int points = package.ReadInt();
				string query2 = package.ReadString();
				list = PlayerCheck.Rep(action, trader, points, query2, package.ReadLong());
				break;
			}
			case 6:
				list = PlayerCheck.Reset(package.ReadString(), package.ReadString());
				break;
			case 3:
			{
				string command = package.ReadString();
				string backupName = package.ReadString();
				list = StateBackup.Handle(command, backupName, package.ReadBool());
				break;
			}
			case 2:
			{
				string kind = package.ReadString();
				string query = package.ReadString();
				list = PlayerCheck.Clear(kind, query, package.ReadString());
				break;
			}
			default:
				list = PlayerCheck.Build(package.ReadString());
				break;
			}
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)1);
		zPackage.Write(list.Count);
		foreach (string item in list)
		{
			zPackage.Write(item);
		}
		_checkPlayer?.SendPackage(sender, zPackage);
		yield return null;
	}

	internal static void BroadcastCooldownsCleared()
	{
		ForgetCooldownAnswers();
		if (_checkPlayer == null || ZNet.instance == null || !IsServerAuthority)
		{
			return;
		}
		foreach (ZNetPeer peer in ZNet.instance.GetPeers())
		{
			if (peer != null && peer.IsReady())
			{
				ZPackage zPackage = new ZPackage();
				zPackage.Write((byte)5);
				_checkPlayer.SendPackage(peer.m_uid, zPackage);
			}
		}
	}

	private static void ForgetCooldownAnswers()
	{
		CooldownCache.Clear();
		CooldownStamp.Clear();
		foreach (string item in AskedAt.Keys.Where((string k) => k.StartsWith("cd|", StringComparison.Ordinal)).ToList())
		{
			AskedAt.Remove(item);
		}
		QuestWindow.ForgetCooldowns();
	}

	private static IEnumerator ClientCheckPlayer(long sender, ZPackage package)
	{
		if (!IsTrustedServerSender(sender))
		{
			yield break;
		}
		switch (package.ReadByte())
		{
		case 5:
			ForgetCooldownAnswers();
			break;
		case 1:
		{
			int num = package.ReadInt();
			for (int i = 0; i < num; i++)
			{
				Console.instance?.Print(package.ReadString());
			}
			yield return null;
			break;
		}
		}
	}

	private static void RegisterContractPossession()
	{
		_contractPossession = NetworkManager.Instance.AddRPC("ContractPossession", ServerContractPossession, ClientContractPossession);
	}

	internal static string[] OwnedContractTokens(Player? player)
	{
		if (!(player == null))
		{
			return (from t in (from t in (from i in player.GetInventory().GetAllItems()
						where ItemOwnership.IsContractOwner(i, player) && ContractMetadata.TryRead(i, out string _, out string _, out int _)
						select i).Select(ContractMetadata.GetAuthorityToken)
					where !string.IsNullOrEmpty(t)
					select t).Concat(OrderStash.WaitingContractTokens(player)).Distinct()
				orderby t
				select t).ToArray();
		}
		return Array.Empty<string>();
	}

	internal static void PublishContractPossession(Player player, string[] tokens)
	{
		if (!(ZNet.instance == null) && !ZNet.instance.IsServer() && _contractPossession != null)
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write(player.GetPlayerID());
			zPackage.Write(tokens.Length);
			foreach (string data in tokens)
			{
				zPackage.Write(data);
			}
			SendServer(_contractPossession, zPackage);
		}
	}

	private static IReadOnlyCollection<string> CarriedContractTokens(long playerId)
	{
		(string, long) key = (WorldScope.Id(), playerId);
		if (!CarriedContracts.TryGetValue(key, out (float, string[]) value))
		{
			return Array.Empty<string>();
		}
		return value.Item2;
	}

	private static float CarriedReportAge(long playerId)
	{
		if (!CarriedContracts.TryGetValue((WorldScope.Id(), playerId), out (float, string[]) value))
		{
			return -1f;
		}
		return Time.realtimeSinceStartup - value.Item1;
	}

	private static void LogUncreditedKill(long playerId, string prefab, IReadOnlyCollection<string> held)
	{
		IReadOnlyList<MultiplayerIssuedLedger.ProgressUpdate> contractProgress = MultiplayerIssuedLedger.GetContractProgress(playerId);
		if (contractProgress.Count != 0 && !contractProgress.Any((MultiplayerIssuedLedger.ProgressUpdate a) => held.Contains(a.Token)))
		{
			float realtimeSinceStartup = Time.realtimeSinceStartup;
			if (!UncreditedLogged.TryGetValue(playerId, out var value) || !(realtimeSinceStartup - value < 30f))
			{
				UncreditedLogged[playerId] = realtimeSinceStartup;
				Plugin.Log.LogWarning(string.Format("Contract kill ({0}) by player {1} not credited: {2} contract(s) in the ledger, none of them reported as carried (last report {3}, {4} token(s) reported).", prefab, playerId, contractProgress.Count, (CarriedReportAge(playerId) < 0f) ? "never" : (CarriedReportAge(playerId).ToString("F0") + " s ago"), held.Count));
			}
		}
	}

	private static IEnumerator ServerContractPossession(long sender, ZPackage package)
	{
		if (!IsServerAuthority)
		{
			yield break;
		}
		long num = package.ReadLong();
		if (FindAuthorizedPlayer(sender, num) == null)
		{
			yield break;
		}
		int num2 = package.ReadInt();
		if (num2 >= 0 && num2 <= 256)
		{
			HashSet<string> hashSet = new HashSet<string>();
			for (int i = 0; i < num2; i++)
			{
				hashSet.Add(package.ReadString());
			}
			MultiplayerIssuedLedger.Adopt(num, hashSet);
			string[] item = (from p in MultiplayerIssuedLedger.GetContractProgress(num)
				select p.Token).Where(hashSet.Contains).ToArray();
			CarriedContracts[(WorldScope.Id(), num)] = (Time.realtimeSinceStartup, item);
			_contractProgress?.SendPackage(sender, BuildContractProgressPackage(MultiplayerIssuedLedger.GetContractProgress(num)));
			yield return null;
		}
	}

	private static IEnumerator ClientContractPossession(long sender, ZPackage package)
	{
		yield break;
	}

	internal static void Register()
	{
		if (_handshake == null)
		{
			_handshake = NetworkManager.Instance.AddRPC("MultiplayerHandshake", ServerHandshake, ClientHandshake);
			_reputation = NetworkManager.Instance.AddRPC("ReputationState", ServerReputation, ClientReputation);
			_cooldown = NetworkManager.Instance.AddRPC("CooldownState", ServerCooldown, ClientCooldown);
			_delivery = NetworkManager.Instance.AddRPC("CargoDelivery", ServerDelivery, ClientDelivery);
			_contractTurnIn = NetworkManager.Instance.AddRPC("ContractTurnIn", ServerContractTurnIn, ClientContractTurnIn);
			_cargoPurchase = NetworkManager.Instance.AddRPC("CargoPurchase", ServerCargoPurchase, ClientCargoPurchase);
			_contractIssue = NetworkManager.Instance.AddRPC("ContractIssue", ServerContractIssue, ClientContractIssue);
			_ordinaryPurchase = NetworkManager.Instance.AddRPC("OrdinaryPurchase", ServerOrdinaryPurchase, ClientOrdinaryPurchase);
			_trustReward = NetworkManager.Instance.AddRPC("TrustReward", ServerTrustReward, ClientTrustReward);
			_contractProgress = NetworkManager.Instance.AddRPC("ContractProgress", ServerContractProgress, ClientContractProgress);
			_bossProgress = NetworkManager.Instance.AddRPC("BossProgress", ServerBossProgress, ClientBossProgress);
			_creatureDeath = NetworkManager.Instance.AddRPC("CreatureDeath", ServerCreatureDeath, ClientCreatureDeath);
			EnsurePassportTicker();
			RegisterStock();
			RegisterDungeonCooldowns();
			RegisterMieteg();
			RegisterLocations();
			RegisterContractPossession();
			RegisterCancellation();
			RegisterCheckPlayer();
			RegisterCooldownResets();
			RegisterOrders();
			Plugin.Log.LogDebug("Multiplayer RPC layer registered.");
		}
	}

	private static long ServerPeerId()
	{
		var net = ZNet.instance;
		if (net == null || net.IsServer() || net.HaveStopped) return 0;
		EnsureSession(net);
		var peer = net.GetServerPeer();
		return peer != null && peer.m_server && peer.IsReady() && peer.m_rpc != null && peer.m_rpc.IsConnected()
			? peer.m_uid : 0;
	}

	private static bool ReadyToTrade(long sender)
	{
		if (!IsServerAuthority || ZNet.instance.HaveStopped || !TradingPeers.TryGetValue(sender, out var accepted)) return false;
		var peer = ZNet.instance.GetPeer(sender);
		return peer != null && peer.IsReady() && ReferenceEquals(peer.m_rpc, accepted) && accepted.IsConnected();
	}

	private static bool SendServer(CustomRPC? rpc, ZPackage package)
	{
		if (rpc == null)
		{
			return false;
		}
		if (_refusedBy != null && _refusedBy == ZNet.instance && rpc != _handshake)
		{
			TellRefused();
			return false;
		}
		if (!TryServerPeer(out var peer))
		{
			return false;
		}
		if ((!_accepted || !_stockReady) &&
			(rpc == _delivery || rpc == _cargoPurchase || rpc == _ordinaryPurchase || rpc == _trustReward ||
			 rpc == _contractIssue || rpc == _contractTurnIn || rpc == _mietegDelivery || rpc == _cancellation))
		{
			Player.m_localPlayer?.Message(MessageHud.MessageType.Center, Tr.T("ImmersiveTrader network is not ready."));
			return false;
		}
		rpc.SendPackage(peer, package);
		return true;
	}

	private static void TellRefused()
	{
		if (!(Time.unscaledTime - _refusedToldAt < 30f))
		{
			_refusedToldAt = Time.unscaledTime;
			Player.m_localPlayer?.Message(MessageHud.MessageType.Center, Tr.F("ImmersiveTrader: this server runs version {0}, you have {1}. Trading, contracts and quests with the server are off until both use the same version.", _refusedServerVersion, Plugin.ModVersion));
		}
	}

	private static bool TryServerPeer(out long peer)
	{
		peer = ServerPeerId();
		if (peer != 0L)
		{
			return true;
		}
		Plugin.Log.LogError("ImmersiveTrader could not resolve the server peer UID; multiplayer request blocked.");
		return false;
	}

	private static void TxLog(string phase, long peer, string kind, string subject, bool ok)
	{
		Plugin.Log.LogInfo($"MP-TX {phase}: peer={peer}, kind={kind}, subject={subject}, ok={ok}");
	}

	private static bool IsTrustedServerSender(long sender)
	{
		long num = ServerPeerId();
		if (num == 0L)
		{
			Plugin.Log.LogError("Server peer UID unavailable; rejecting client-side state mutation RPC.");
			return false;
		}
		if (sender == num)
		{
			return true;
		}
		Plugin.Log.LogWarning($"Rejected client-side RPC from non-server peer {sender}; expected {num}.");
		return false;
	}

	private static string ReputationKey(long playerId, string trader)
	{
		return WorldScope.Id() + "|" + playerId + "|" + trader;
	}

	internal static bool TryGetCachedReputation(Player player, string trader, out int value)
	{
		string key = ReputationKey(player.GetPlayerID(), trader);
		if (!ReputationCache.TryGetValue(key, out value))
		{
			return false;
		}
		if (!ReputationStamp.TryGetValue(key, out var value2) || Time.unscaledTime - value2 > 45f)
		{
			RequestReputation(player, trader);
		}
		return true;
	}

	internal static void CacheReputation(long playerId, string trader, int value)
	{
		string key = ReputationKey(playerId, trader);
		ReputationCache[key] = value;
		ReputationStamp[key] = Time.unscaledTime;
	}

	private static bool AskedRecently(string key)
	{
		float unscaledTime = Time.unscaledTime;
		if (AskedAt.TryGetValue(key, out var value) && unscaledTime - value < 3f)
		{
			return true;
		}
		AskedAt[key] = unscaledTime;
		return false;
	}

	internal static void RequestReputation(Player player, string trader)
	{
		if (_reputation != null && ZRoutedRpc.instance != null && !(ZNet.instance == null) && !ZNet.instance.IsServer() && !AskedRecently("rep|" + ReputationKey(player.GetPlayerID(), trader)))
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)0);
			zPackage.Write(player.GetPlayerID());
			zPackage.Write(trader);
			SendServer(_reputation, zPackage);
		}
	}

	internal static void PushReputation(long peer, long playerId, string trader, int value)
	{
		if (_reputation != null && IsServerAuthority)
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)1);
			zPackage.Write(playerId);
			zPackage.Write(trader);
			zPackage.Write(value);
			_reputation.SendPackage(peer, zPackage);
			PushPassportIfChanged(peer, playerId);
		}
	}

	private static string CooldownKey(long playerId, string trader, string kind, string item)
	{
		return WorldScope.Id() + "|" + playerId + "|" + trader + "|" + kind + "|" + item;
	}

	internal static bool TryGetCachedCooldown(Player player, string trader, string kind, string item, out int days)
	{
		string key = CooldownKey(player.GetPlayerID(), trader, kind, item);
		if (CooldownCache.TryGetValue(key, out days))
		{
			if (!CooldownStamp.TryGetValue(key, out var value) || Time.unscaledTime - value <= 20f)
			{
				return true;
			}
			CooldownCache.Remove(key);
			CooldownStamp.Remove(key);
		}
		days = 0;
		return false;
	}

	internal static void RequestCooldown(Player player, string trader, string kind, string item, double cooldownDays)
	{
		if (_cooldown != null && ZRoutedRpc.instance != null && !(ZNet.instance == null) && !ZNet.instance.IsServer() && !AskedRecently("cd|" + CooldownKey(player.GetPlayerID(), trader, kind, item)))
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)0);
			zPackage.Write(player.GetPlayerID());
			zPackage.Write(trader);
			zPackage.Write(kind);
			zPackage.Write(item);
			zPackage.Write(cooldownDays);
			SendServer(_cooldown, zPackage);
		}
	}

	internal static void InvalidateCooldown(Player player, string trader, string kind, string item)
	{
		string text = CooldownKey(player.GetPlayerID(), trader, kind, item);
		CooldownCache.Remove(text);
		CooldownStamp.Remove(text);
		AskedAt.Remove("cd|" + text);
	}

	private static void PushCooldown(long peer, long playerId, string trader, string kind, string item, int days)
	{
		if (_cooldown != null && IsServerAuthority)
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)1);
			zPackage.Write(playerId);
			zPackage.Write(trader);
			zPackage.Write(kind);
			zPackage.Write(item);
			zPackage.Write(days);
			_cooldown.SendPackage(peer, zPackage);
		}
	}

	internal static bool RequestCargoDelivery(Player player, string targetTraderId, Vector3 targetPosition)
	{
		if (_delivery == null || ZRoutedRpc.instance == null || ZNet.instance == null || ZNet.instance.IsServer())
		{
			return false;
		}
		InventoryTreasureService.CarriedTreasure carriedTreasure = InventoryTreasureService.GetCarried(player).FirstOrDefault((InventoryTreasureService.CarriedTreasure carriedTreasure2) => ItemOwnership.IsContractOwner(carriedTreasure2.Item, player) && carriedTreasure2.SourceTraderId != targetTraderId && RewardRegistry.Rewards.Any((RewardDefinition r) => r.TraderId == targetTraderId && r.TreasureId == carriedTreasure2.TreasureId));
		if (carriedTreasure == null)
		{
			return false;
		}
		TreasureMetadata.TryGetSourcePosition(carriedTreasure.Item, out var x, out var z);
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)0);
		zPackage.Write(player.GetPlayerID());
		zPackage.Write(targetTraderId);
		zPackage.Write(carriedTreasure.SourceTraderId);
		zPackage.Write(carriedTreasure.TreasureId);
		zPackage.Write(carriedTreasure.SourceBiomeTier);
		zPackage.Write(new Vector3(x, 0f, z));
		zPackage.Write(TreasureMetadata.GetAuthorityToken(carriedTreasure.Item));
		return SendServer(_delivery, zPackage);
	}

	internal static bool RequestCargoPurchase(Player player, string sourceTraderId, string treasureId, int price)
	{
		if (_cargoPurchase == null || ZRoutedRpc.instance == null || ZNet.instance == null || ZNet.instance.IsServer())
		{
			return false;
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)0);
		zPackage.Write(player.GetPlayerID());
		zPackage.Write(sourceTraderId);
		zPackage.Write(treasureId);
		zPackage.Write(price);
		return SendServer(_cargoPurchase, zPackage);
	}

	internal static bool RequestTrustReward(Player player, string traderId)
	{
		if (_trustReward == null || ZRoutedRpc.instance == null || ZNet.instance == null || ZNet.instance.IsServer())
		{
			return false;
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)0);
		zPackage.Write(player.GetPlayerID());
		zPackage.Write(traderId);
		return SendServer(_trustReward, zPackage);
	}

	internal static bool RequestOrdinaryPurchase(Player player, string traderId, string itemPrefab)
	{
		if (_ordinaryPurchase == null || ZRoutedRpc.instance == null || ZNet.instance == null || ZNet.instance.IsServer())
		{
			return false;
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)0);
		zPackage.Write(player.GetPlayerID());
		zPackage.Write(traderId);
		zPackage.Write(itemPrefab);
		return SendServer(_ordinaryPurchase, zPackage);
	}

	internal static bool RequestContractIssue(Player player, string sourceTraderId, string contractId)
	{
		if (_contractIssue == null || ZRoutedRpc.instance == null || ZNet.instance == null || ZNet.instance.IsServer())
		{
			return false;
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)0);
		zPackage.Write(player.GetPlayerID());
		zPackage.Write(sourceTraderId);
		zPackage.Write(contractId);
		return SendServer(_contractIssue, zPackage);
	}

	internal static bool RequestContractTurnIn(Player player, string traderId)
	{
		if (_contractTurnIn == null || ZRoutedRpc.instance == null || ZNet.instance == null || ZNet.instance.IsServer())
		{
			return false;
		}
		List<ItemDrop.ItemData> source = player.GetInventory().GetAllItems().Where((ItemDrop.ItemData x) =>
		{
			if (!ItemOwnership.IsContractOwner(x, player))
			{
				return false;
			}
			if (!ContractMetadata.TryRead(x, out string contractId2, out string issuer, out int _) || issuer != traderId)
			{
				return false;
			}
			return TraderActivityRegistry.Activities.Any((TraderActivityDefinition a) => a.Id == contractId2 && a.TraderId == issuer) && !string.IsNullOrEmpty(ContractMetadata.GetAuthorityToken(x));
		})
			.ToList()
			.Where((ItemDrop.ItemData x) =>
			{
				if (ContractMetadata.TryRead(x, out string id, out string _, out int progress2))
				{
					TraderActivityDefinition traderActivityDefinition = TraderActivityRegistry.Activities.FirstOrDefault((TraderActivityDefinition a) => a.Id == id && a.TraderId == traderId);
					if ((object)traderActivityDefinition != null)
					{
						return progress2 >= ContractMetadata.GetRequiredAmount(x, traderActivityDefinition.RequiredAmount);
					}
				}
				return false;
			})
			.ToList();
		bool flag = false;
		foreach (ItemDrop.ItemData item in source.Take(4))
		{
			ContractMetadata.TryRead(item, out string contractId, out string _, out int _);
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)0);
			zPackage.Write(player.GetPlayerID());
			zPackage.Write(traderId);
			zPackage.Write(contractId);
			zPackage.Write(ContractMetadata.GetAuthorityToken(item));
			flag |= SendServer(_contractTurnIn, zPackage);
		}
		return flag;
	}

	internal static void ReportCreatureDeath(string prefab, Vector3 position, bool boss)
	{
		if (!(ZNet.instance == null))
		{
			if (ZNet.instance.IsServer())
			{
				HandleCreatureDeath(prefab, position, boss);
				return;
			}
			ZPackage zPackage = new ZPackage();
			zPackage.Write(prefab);
			zPackage.Write(position);
			zPackage.Write(boss);
			SendServer(_creatureDeath, zPackage);
		}
	}

	private static IEnumerator ServerCreatureDeath(long sender, ZPackage package)
	{
		if (IsServerAuthority)
		{
			string prefab = package.ReadString();
			Vector3 position = package.ReadVector3();
			bool boss = package.ReadBool();
			if (ZNet.instance.GetPeer(sender) != null)
			{
				HandleCreatureDeath(prefab, position, boss);
				yield return null;
			}
		}
	}

	private static IEnumerator ClientCreatureDeath(long sender, ZPackage package)
	{
		yield break;
	}

	private static List<Participant> Participants(Vector3 at, float radius)
	{
		List<Participant> list = new List<Participant>();
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null && !IsDedicatedServer && Vector3.Distance(localPlayer.transform.position, at) <= radius)
		{
			list.Add(new Participant(0L, localPlayer.GetPlayerID(), localPlayer.transform.position, Local: true));
		}
		if (ZNet.instance == null || ZDOMan.instance == null)
		{
			return list;
		}
		foreach (ZNetPeer peer in ZNet.instance.GetPeers())
		{
			if (peer == null || peer.m_characterID.IsNone())
			{
				continue;
			}
			ZDO zDO = ZDOMan.instance.GetZDO(peer.m_characterID);
			if (zDO == null)
			{
				continue;
			}
			long num = zDO.GetLong("playerID", 0L);
			if (num != 0L)
			{
				Vector3 position = zDO.GetPosition();
				if (!(Vector3.Distance(position, at) > radius))
				{
					list.Add(new Participant(peer.m_uid, num, position, Local: false));
				}
			}
		}
		return list;
	}

	internal static void HandleCreatureDeath(string prefab, Vector3 position, bool boss)
	{
		MultiplayerAuthority.RequireServer("creature death credit");
		List<Participant> list = Participants(position, 100f);
		HildirBossLedger.RegisterKill(prefab);
		if (boss && PersonalBossProgression.TryGetBossKey(prefab, out string vanillaKey))
		{
			string text = ProgressionGate.PersonalBossKey(vanillaKey);
			{
				foreach (Participant item in list)
				{
					MultiplayerProgressionLedger.Add(item.PlayerId, text);
					if (item.Local)
					{
						Player localPlayer = Player.m_localPlayer;
						if (localPlayer != null)
						{
							CharacterScope.AddUnique(localPlayer, text);
						}
					}
					else if (_bossProgress != null)
					{
						ZPackage zPackage = new ZPackage();
						zPackage.Write(item.PlayerId);
						zPackage.Write(text);
						_bossProgress.SendPackage(item.Peer, zPackage);
					}
					Plugin.Log.LogInfo($"Personal boss progression granted: playerId={item.PlayerId}, boss={prefab}, key={text}");
				}
				return;
			}
		}
		foreach (Participant item2 in list)
		{
			IReadOnlyCollection<string> readOnlyCollection;
			if (!item2.Local)
			{
				readOnlyCollection = CarriedContractTokens(item2.PlayerId);
			}
			else
			{
				IReadOnlyCollection<string> readOnlyCollection2 = OwnedContractTokens(Player.m_localPlayer);
				readOnlyCollection = readOnlyCollection2;
			}
			IReadOnlyCollection<string> readOnlyCollection3 = readOnlyCollection;
			IReadOnlyList<MultiplayerIssuedLedger.ProgressUpdate> readOnlyList = MultiplayerIssuedLedger.RegisterContractKill(item2.PlayerId, prefab, readOnlyCollection3);
			if (!item2.Local && readOnlyList.Count == 0)
			{
				LogUncreditedKill(item2.PlayerId, prefab, readOnlyCollection3);
			}
			if (item2.Local)
			{
				if (readOnlyList.Count > 0)
				{
					ApplyContractProgress(readOnlyList);
				}
				else if (Player.m_localPlayer != null)
				{
					TraderActivityService.RegisterKillOnPhysicalContracts(Player.m_localPlayer, prefab);
				}
			}
			else if (readOnlyList.Count > 0 && _contractProgress != null)
			{
				_contractProgress.SendPackage(item2.Peer, BuildContractProgressPackage(readOnlyList));
			}
		}
	}

	private static IEnumerator ServerBossProgress(long sender, ZPackage package)
	{
		yield break;
	}

	private static IEnumerator ClientBossProgress(long sender, ZPackage package)
	{
		long num = package.ReadLong();
		string text = package.ReadString();
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null) && localPlayer.GetPlayerID() == num && IsTrustedServerSender(sender))
		{
			if (!CharacterScope.HasUnique(localPlayer, text))
			{
				CharacterScope.AddUnique(localPlayer, text);
				Plugin.Log.LogInfo("Personal boss progression received from server: player=" + localPlayer.GetPlayerName() + ", key=" + text);
			}
			yield return null;
		}
	}

	internal static void RequestContractProgress(Player player)
	{
		if (_contractProgress != null && ZRoutedRpc.instance != null && !(ZNet.instance == null) && !ZNet.instance.IsServer())
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)0);
			zPackage.Write(player.GetPlayerID());
			SendServer(_contractProgress, zPackage);
		}
	}

	private static ZPackage BuildContractProgressPackage(IReadOnlyList<MultiplayerIssuedLedger.ProgressUpdate> updates)
	{
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)1);
		zPackage.Write(updates.Count);
		foreach (MultiplayerIssuedLedger.ProgressUpdate update in updates)
		{
			zPackage.Write(update.Token);
			zPackage.Write(update.Progress);
			zPackage.Write(update.Required);
			zPackage.Write(update.Context ?? string.Empty);
		}
		zPackage.Write(WorldTag.Server() ?? string.Empty);
		return zPackage;
	}

	private static IEnumerator ServerContractProgress(long sender, ZPackage package)
	{
		if (IsServerAuthority && package.ReadByte() == 0)
		{
			long playerId = package.ReadLong();
			RemotePlayer remotePlayer = FindAuthorizedPlayer(sender, playerId);
			if (remotePlayer != null)
			{
				IReadOnlyList<MultiplayerIssuedLedger.ProgressUpdate> contractProgress = MultiplayerIssuedLedger.GetContractProgress(remotePlayer);
				_contractProgress?.SendPackage(sender, BuildContractProgressPackage(contractProgress));
				yield return null;
			}
		}
	}

	private static IEnumerator ClientContractProgress(long sender, ZPackage package)
	{
		if (IsTrustedServerSender(sender) && package.ReadByte() == 1)
		{
			int num = package.ReadInt();
			List<MultiplayerIssuedLedger.ProgressUpdate> list = new List<MultiplayerIssuedLedger.ProgressUpdate>(num);
			for (int i = 0; i < num; i++)
			{
				list.Add(new MultiplayerIssuedLedger.ProgressUpdate(package.ReadString(), package.ReadInt(), package.ReadInt(), package.ReadString()));
			}
			if (package.GetPos() < package.Size())
			{
				WorldTag.SetClient(package.ReadString());
			}
			ContractAnswerAt = Time.time;
			ApplyContractProgress(list);
			yield return null;
		}
	}

	internal static void ApplyContractProgress(IReadOnlyList<MultiplayerIssuedLedger.ProgressUpdate> updates)
	{
		Player player = Player.m_localPlayer;
		if (player == null)
		{
			return;
		}
		foreach (MultiplayerIssuedLedger.ProgressUpdate update in updates)
		{
			ItemDrop.ItemData itemData = player.GetInventory().GetAllItems().FirstOrDefault((ItemDrop.ItemData x) => ItemOwnership.IsContractOwner(x, player) && ContractMetadata.GetAuthorityToken(x) == update.Token);
			if (itemData == null)
			{
				continue;
			}
			int progress = 0;
			ContractMetadata.TryRead(itemData, out string contractId, out string _, out progress);
			ContractMetadata.SetProgress(itemData, update.Progress);
			ContractMetadata.SetContext(itemData, update.Context);
			if (update.Progress > progress)
			{
				TraderActivityDefinition traderActivityDefinition = TraderActivityRegistry.Activities.FirstOrDefault((TraderActivityDefinition x) => x.Id == contractId);
				string text = ((traderActivityDefinition != null) ? ContractTargets.DescribeProgress(traderActivityDefinition.TargetPrefab, update.Context) : string.Empty);
				string text2 = ((text.Length > 0) ? text : $"{update.Progress}/{update.Required}");
				player.Message(MessageHud.MessageType.TopLeft, (traderActivityDefinition?.Title ?? contractId) + ": " + text2);
			}
		}
	}

	internal static void SendHandshake()
	{
		if (_handshake == null || ZRoutedRpc.instance == null || ZNet.instance == null || ZNet.instance.IsServer())
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return;
		}
		EnsureSession(ZNet.instance);
		_retryHandshake = Time.unscaledTime + 10f;
		List<string> list = ProgressionGate.ReportableKeys(localPlayer);
		ZPackage zPackage = new ZPackage();
		zPackage.Write(Plugin.ModVersion);
		zPackage.Write(localPlayer.GetPlayerID());
		zPackage.Write(list.Count);
		foreach (string item in list)
		{
			zPackage.Write(item);
		}
		zPackage.Write(ProtocolVersion);
		_reportedBlind = CharacterScope.State(out string _, out bool _) == WorldScopeRules.Knowledge.Unknown;
		_reportedFor = CharacterScope.ReportedFor();
		zPackage.Write(_reportedFor);
		SendServer(_handshake, zPackage);
	}

	private static bool Compatible(string version, int protocol) =>
		protocol == ProtocolVersion && version == Plugin.ModVersion;

	private static IEnumerator ServerHandshake(long sender, ZPackage package)
	{
		if (!IsServerAuthority) yield break;
		EnsureSession(ZNet.instance);
		var peer = ZNet.instance.GetPeer(sender);
		if (peer == null || !peer.IsReady() || peer.m_rpc == null || !peer.m_rpc.IsConnected()) yield break;
		string text = package.ReadString();
		long num = package.ReadLong();
		int num2 = package.ReadInt();
		if (num2 < 0 || num2 > package.Size() - package.GetPos()) yield break;
		List<string> list = new List<string>(num2);
		for (int i = 0; i < num2; i++)
		{
			list.Add(package.ReadString());
		}
		int num3 = ((package.GetPos() < package.Size()) ? package.ReadInt() : 0);
		string clientScope = ((package.GetPos() < package.Size()) ? package.ReadString() : null);
		bool flag = Compatible(text, num3);
		if (!flag) TradingPeers.Remove(sender);
		if (flag)
		{
			// The character ZDO can arrive after the peer. Wait for the
			// client's retry rather than authenticating an unbound character.
			RemotePlayer remotePlayer = FindAuthorizedPlayer(sender, num);
			if (remotePlayer == null) yield break;
			if (WorldScopeRules.ReportCounts(clientScope, WorldScope.Own(), WorldScope.Keeps()))
				MultiplayerProgressionLedger.Report(remotePlayer.PlayerId, list);
		}
		Plugin.Log.LogInfo(string.Format("Multiplayer handshake from peer {0}: client={1} (protocol {2}), server={3} (protocol {4}), accepted={5}", sender, text, (num3 > 0) ? num3.ToString() : "none", Plugin.ModVersion, ProtocolVersion, flag));
		ZPackage zPackage = new ZPackage();
		zPackage.Write(Plugin.ModVersion);
		zPackage.Write(flag);
		zPackage.Write((int)Plugin.EnhancementOffers.Value);
		zPackage.Write(ProtocolVersion);
		zPackage.Write(WorldScope.Own() ?? string.Empty);
		zPackage.Write(WorldScope.Kind());
		_handshake?.SendPackage(sender, zPackage);
		if (flag)
		{
			TradingPeers[sender] = peer.m_rpc;
			SendCustomStock(sender);
		}
		yield return null;
	}

	private static IEnumerator ClientHandshake(long sender, ZPackage package)
	{
		if (!IsTrustedServerSender(sender))
		{
			yield break;
		}
		string text = package.ReadString();
		bool flag = package.ReadBool();
		int mode = package.ReadInt();
		int num = ((package.GetPos() < package.Size()) ? package.ReadInt() : 0);
		string text2 = ((package.GetPos() < package.Size()) ? package.ReadString() : string.Empty);
		string kind = ((package.GetPos() < package.Size()) ? package.ReadString() : string.Empty);
		flag &= Compatible(text, num);
		Plugin.Log.LogInfo(string.Format("Multiplayer handshake response from peer {0}: server={1} (protocol {2}), client protocol {3}, accepted={4}", sender, text, (num > 0) ? num.ToString() : "none", ProtocolVersion, flag));
		if (!flag)
		{
			Plugin.Log.LogError(string.Format("ImmersiveTrader multiplayer version mismatch: client={0} (protocol {1}), server={2} (protocol {3}). Requests to this server are off.", Plugin.ModVersion, ProtocolVersion, text, (num > 0) ? num.ToString() : "none"));
			_accepted = _stockReady = false;
			_refusedBy = ZNet.instance;
			_refusedServerVersion = text;
			_refusedToldAt = -1000f;
			TellRefused();
			yield break;
		}
		_refusedBy = null;
		_accepted = true;
		EnhancementStock.SetServerMode(mode);
		CharacterScope.Told(text2, kind);
		if (_reportedBlind || WorldScopeRules.ReportAgain(_reportedFor, text2))
		{
			SendHandshake();
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null)
		{
			foreach (TraderDefinition trader in TraderRegistry.Traders)
			{
				RequestReputation(localPlayer, trader.Id);
			}
			StartPassportClaim();
			RequestContractProgress(localPlayer);
			RequestMietegState();
			RequestAdminStatus();
			RequestTraderLocations();
			RequestLayoutCheck();
		}
		yield return null;
	}

	private static IEnumerator ServerReputation(long sender, ZPackage package)
	{
		byte b = package.ReadByte();
		if (!IsServerAuthority)
		{
			yield break;
		}
		switch (b)
		{
		case 3:
			ServerPassportClaim(sender, package);
			break;
		case 0:
		{
			long num = package.ReadLong();
			string trader = package.ReadString();
			RemotePlayer remotePlayer = FindAuthorizedPlayer(sender, num);
			if (remotePlayer == null)
			{
				Plugin.Log.LogWarning($"Rejected reputation query from peer {sender}: player {num} is not present.");
				break;
			}
			int authoritative = TraderReputation.GetAuthoritative(remotePlayer, trader);
			PushReputation(sender, num, trader, authoritative);
			yield return null;
			break;
		}
		}
	}

	private static IEnumerator ClientReputation(long sender, ZPackage package)
	{
		if (!IsTrustedServerSender(sender))
		{
			yield break;
		}
		switch (package.ReadByte())
		{
		case 2:
			ClientPassportPush(package);
			break;
		case 1:
		{
			long num = package.ReadLong();
			string trader = package.ReadString();
			int value = package.ReadInt();
			Player localPlayer = Player.m_localPlayer;
			if (!(localPlayer == null) && localPlayer.GetPlayerID() == num)
			{
				CacheReputation(num, trader, value);
				yield return null;
			}
			break;
		}
		}
	}

	private static IEnumerator ServerCooldown(long sender, ZPackage package)
	{
		if (package.ReadByte() != 0 || !IsServerAuthority)
		{
			yield break;
		}
		long num = package.ReadLong();
		string text = package.ReadString();
		string text2 = package.ReadString();
		string text3 = package.ReadString();
		package.ReadDouble();
		RemotePlayer remotePlayer = FindAuthorizedPlayer(sender, num);
		if (remotePlayer != null)
		{
			double num2 = ActivitySettings.PurchaseDays(text2);
			if (!(num2 < 0.0))
			{
				bool flag = ItemPurchaseCooldown.CanBuyAuthoritative(remotePlayer, text, text2, text3, num2, out var daysRemaining);
				ZPackage zPackage = new ZPackage();
				zPackage.Write((byte)1);
				zPackage.Write(num);
				zPackage.Write(text);
				zPackage.Write(text2);
				zPackage.Write(text3);
				zPackage.Write((!flag) ? daysRemaining : 0);
				_cooldown?.SendPackage(sender, zPackage);
				yield return null;
			}
		}
	}

	private static IEnumerator ClientCooldown(long sender, ZPackage package)
	{
		if (IsTrustedServerSender(sender) && package.ReadByte() == 1)
		{
			long num = package.ReadLong();
			string trader = package.ReadString();
			string kind = package.ReadString();
			string item = package.ReadString();
			int value = package.ReadInt();
			Player localPlayer = Player.m_localPlayer;
			if (!(localPlayer == null) && localPlayer.GetPlayerID() == num)
			{
				string key = CooldownKey(num, trader, kind, item);
				CooldownCache[key] = value;
				CooldownStamp[key] = Time.unscaledTime;
				yield return null;
			}
		}
	}

	private static IEnumerator ServerTrustReward(long sender, ZPackage package)
	{
		if (!ReadyToTrade(sender)) yield break;
		switch (package.ReadByte())
		{
		case 1:
		{
			long playerId = package.ReadLong();
			string id = package.ReadString();
			string text4 = package.ReadString();
			bool flag2 = package.ReadBool();
			RemotePlayer remotePlayer2 = FindAuthorizedPlayer(sender, playerId);
			if (remotePlayer2 != null && MultiplayerTransactionLedger.Consume(sender, remotePlayer2, id, "trust", text4))
			{
				TxLog("commit", sender, "trust", text4, flag2);
				if (flag2)
				{
					TraderTrustReward.MarkClaimedAuthoritative(remotePlayer2, text4);
				}
			}
			break;
		}
		case 0:
		{
			long num = package.ReadLong();
			string text = package.ReadString();
			RemotePlayer remotePlayer = FindAuthorizedPlayer(sender, num);
			List<TraderTrustReward.Gift> list = ((remotePlayer != null) ? TraderTrustReward.ResolveBundleAuthoritative(remotePlayer, text) : new List<TraderTrustReward.Gift>());
			bool quiet = true;
			string text2 = ((list.Count > 0) ? string.Empty : RefusalReason.Trust(remotePlayer?.PlayerId, text, out quiet));
			bool flag = text2.Length == 0;
			string text3 = (flag ? MultiplayerTransactionLedger.Authorize(sender, remotePlayer, "trust", text) : string.Empty);
			if (flag && string.IsNullOrEmpty(text3))
			{
				flag = false;
				text2 = "I've a gift set aside for you, but not yet. Easy - one deal at a time. Give me a moment and ask again.";
				quiet = false;
			}
			TxLog("authorize", sender, "trust", text + (flag ? "" : (" refused: " + text2)), flag);
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)0);
			zPackage.Write(flag);
			zPackage.Write(num);
			zPackage.Write(text3);
			zPackage.Write(text);
			zPackage.Write(flag ? list.Count : 0);
			if (flag)
			{
				foreach (TraderTrustReward.Gift item in list)
				{
					zPackage.Write(item.Prefab);
					zPackage.Write(item.Quantity);
				}
			}
			zPackage.Write(quiet ? string.Empty : text2);
			_trustReward?.SendPackage(sender, zPackage);
			yield return null;
			break;
		}
		}
	}

	private static IEnumerator ClientTrustReward(long sender, ZPackage package)
	{
		if (!IsTrustedServerSender(sender) || package.ReadByte() != 0)
		{
			yield break;
		}
		bool flag = package.ReadBool();
		long num = package.ReadLong();
		string data = package.ReadString();
		string trader = package.ReadString();
		int num2 = package.ReadInt();
		List<(string, int)> list = new List<(string, int)>();
		for (int i = 0; i < num2; i++)
		{
			list.Add((package.ReadString(), package.ReadInt()));
		}
		string text = ((package.GetPos() < package.Size()) ? package.ReadString() : string.Empty);
		string text2 = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == trader)?.Name ?? trader;
		Player localPlayer = Player.m_localPlayer;
		if (!flag && text.Length > 0 && localPlayer != null && localPlayer.GetPlayerID() == num)
		{
			localPlayer.Message(MessageHud.MessageType.Center, text2 + ": " + text);
		}
		bool flag2 = false;
		if (flag && localPlayer != null && localPlayer.GetPlayerID() == num)
		{
			Inventory inventory = localPlayer.GetInventory();
			List<(GameObject, string, int, int)> list2 = new List<(GameObject, string, int, int)>();
			int num3 = 0;
			flag2 = list.Count > 0;
			foreach (var item in list)
			{
				GameObject gameObject = ObjectDB.instance?.GetItemPrefab(item.Item1);
				ItemDrop itemDrop = gameObject?.GetComponent<ItemDrop>();
				if (gameObject == null || itemDrop == null || item.Item2 <= 0)
				{
					flag2 = false;
					break;
				}
				int num4 = Mathf.Max(1, itemDrop.m_itemData.m_shared.m_maxStackSize);
				num3 += (item.Item2 + num4 - 1) / num4;
				list2.Add((gameObject, itemDrop.m_itemData.m_shared.m_name, item.Item2, num4));
			}
			if (flag2 && inventory.GetEmptySlots() < num3)
			{
				flag2 = false;
				localPlayer.Message(MessageHud.MessageType.Center, text2 + ": " + RefusalReason.GiftNoRoom(num3));
			}
			List<(string, int)> list3 = new List<(string, int)>();
			if (flag2)
			{
				foreach (var item2 in list2)
				{
					int num5 = item2.Item3;
					while (num5 > 0)
					{
						int num6 = Mathf.Min(item2.Item4, num5);
						if (!inventory.AddItem(item2.Item1, num6))
						{
							flag2 = false;
							break;
						}
						list3.Add((item2.Item2, num6));
						num5 -= num6;
					}
					if (!flag2)
					{
						break;
					}
				}
			}
			if (!flag2 && list3.Count > 0)
			{
				foreach (var item3 in list3)
				{
					inventory.RemoveItem(item3.Item1, item3.Item2);
				}
				localPlayer.Message(MessageHud.MessageType.Center, text2 + ": My gift won't fit in your pack. Make room and come see me again.");
			}
			if (flag2)
			{
				localPlayer.Message(MessageHud.MessageType.Center, text2 + ": " + RefusalReason.GiftGiven(string.Join(", ", list2.Select(((GameObject prefab, string name, int quantity, int maxStack) r) => $"{r.quantity} x {Localization.instance.Localize(r.name)}"))));
			}
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)1);
		zPackage.Write(num);
		zPackage.Write(data);
		zPackage.Write(trader);
		zPackage.Write(flag2);
		SendServer(_trustReward, zPackage);
		yield return null;
	}

	private static IEnumerator ServerOrdinaryPurchase(long sender, ZPackage package)
	{
		if (!ReadyToTrade(sender)) yield break;
		switch (package.ReadByte())
		{
		case 1:
		{
			long playerId = package.ReadLong();
			string id = package.ReadString();
			string text5 = package.ReadString();
			string text6 = package.ReadString();
			bool flag2 = package.ReadBool();
			RemotePlayer remotePlayer2 = FindAuthorizedPlayer(sender, playerId);
			string subject = text5 + "|" + text6;
			if (remotePlayer2 != null && MultiplayerTransactionLedger.Consume(sender, remotePlayer2, id, "buy", subject))
			{
				TxLog("commit", sender, "buy", subject, flag2);
				if (flag2 && text6.StartsWith("ImmersiveTrader_EnhancementScroll_", StringComparison.Ordinal))
				{
					ItemPurchaseCooldown.MarkBought(remotePlayer2, text5, "scroll", text6);
					PushCooldown(sender, playerId, text5, "scroll", text6, (int)Math.Ceiling(TraderShopRegistry.ScrollCooldownDays));
				}
			}
			break;
		}
		case 0:
		{
			long num = package.ReadLong();
			string text = package.ReadString();
			string text2 = package.ReadString();
			RemotePlayer remotePlayer = FindAuthorizedPlayer(sender, num);
			TraderOfferDefinition traderOfferDefinition = null;
			foreach (TraderOfferDefinition offer in TraderShopRegistry.Offers)
			{
				if (offer.TraderId == text && offer.ItemPrefab == text2)
				{
					traderOfferDefinition = offer;
					break;
				}
			}
			bool mietegHere = text != "legendary_mieteg" || (remotePlayer != null && LegendaryMietegSchedule.IsActiveNear(remotePlayer.Position, 25f));
			int daysRemaining = 0;
			if (remotePlayer != null && text2.StartsWith("ImmersiveTrader_EnhancementScroll_", StringComparison.Ordinal))
			{
				ItemPurchaseCooldown.CanBuyAuthoritative(remotePlayer, text, "scroll", text2, TraderShopRegistry.ScrollCooldownDays, out daysRemaining);
			}
			string text3 = RefusalReason.Purchase(remotePlayer?.PlayerId, traderOfferDefinition, text, text2, mietegHere, daysRemaining);
			bool flag = text3.Length == 0;
			string text4 = (flag ? MultiplayerTransactionLedger.Authorize(sender, remotePlayer, "buy", text + "|" + text2) : string.Empty);
			if (flag && string.IsNullOrEmpty(text4))
			{
				flag = false;
				text3 = "Easy - one deal at a time. Give me a moment and ask again.";
			}
			TxLog("authorize", sender, "buy", text + "|" + text2 + (flag ? "" : (" refused: " + text3)), flag);
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)0);
			zPackage.Write(flag);
			zPackage.Write(num);
			zPackage.Write(text4);
			zPackage.Write(text);
			zPackage.Write(text2);
			zPackage.Write(traderOfferDefinition?.Price ?? 0);
			zPackage.Write(traderOfferDefinition?.Stack ?? 0);
			zPackage.Write(text3);
			_ordinaryPurchase?.SendPackage(sender, zPackage);
			yield return null;
			break;
		}
		}
	}

	private static IEnumerator ClientOrdinaryPurchase(long sender, ZPackage package)
	{
		if (!IsTrustedServerSender(sender) || package.ReadByte() != 0)
		{
			yield break;
		}
		bool flag = package.ReadBool();
		long num = package.ReadLong();
		string data = package.ReadString();
		string trader = package.ReadString();
		string text = package.ReadString();
		int num2 = package.ReadInt();
		int num3 = package.ReadInt();
		string reason = ((package.GetPos() < package.Size()) ? package.ReadString() : string.Empty);
		Player localPlayer = Player.m_localPlayer;
		if (!flag && localPlayer != null && localPlayer.GetPlayerID() == num)
		{
			localPlayer.Message(MessageHud.MessageType.Center, RefusalReason.ForPlayer((trader == "legendary_mieteg") ? "???" : (TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == trader)?.Name ?? trader), reason, Tr.T("Trader refused the purchase (reputation, boss progression, cooldown or limit).")));
		}
		bool flag2 = false;
		if (flag && localPlayer != null && localPlayer.GetPlayerID() == num)
		{
			GameObject gameObject = ObjectDB.instance?.GetItemPrefab(text);
			Inventory inventory = localPlayer.GetInventory();
			string name = (ObjectDB.instance?.GetItemPrefab("Coins")?.GetComponent<ItemDrop>())?.m_itemData?.m_shared?.m_name ?? "$item_coins";
			if (gameObject != null && inventory.CountItems(name) >= num2 && inventory.CanAddItem(gameObject, num3))
			{
				inventory.RemoveItem(name, num2);
				flag2 = inventory.AddItem(gameObject, num3);
				if (!flag2)
				{
					GameObject gameObject2 = ObjectDB.instance?.GetItemPrefab("Coins");
					if (gameObject2 != null)
					{
						inventory.AddItem(gameObject2, num2);
					}
				}
			}
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)1);
		zPackage.Write(num);
		zPackage.Write(data);
		zPackage.Write(trader);
		zPackage.Write(text);
		zPackage.Write(flag2);
		SendServer(_ordinaryPurchase, zPackage);
		yield return null;
	}

	private static IEnumerator ServerContractIssue(long sender, ZPackage package)
	{
		if (!ReadyToTrade(sender)) yield break;
		switch (package.ReadByte())
		{
		case 1:
		{
			long playerId = package.ReadLong();
			string id = package.ReadString();
			string text3 = package.ReadString();
			string text4 = package.ReadString();
			string token = package.ReadString();
			bool flag2 = package.ReadBool();
			RemotePlayer remotePlayer2 = FindAuthorizedPlayer(sender, playerId);
			string subject = text3;
			if (remotePlayer2 != null && MultiplayerTransactionLedger.Consume(sender, remotePlayer2, id, "contract-issue", subject))
			{
				TxLog("commit", sender, "contract-issue", subject, flag2);
				if (flag2 && MultiplayerIssuedLedger.Confirm(remotePlayer2, token, "contract", text3, text4))
				{
					ItemPurchaseCooldown.MarkBought(remotePlayer2, text3, "contract", text4);
					PushCooldown(sender, playerId, text3, "contract", text4, ActivitySettings.HuntingTaskCooldown.Value);
				}
				else
				{
					MultiplayerIssuedLedger.Consume(remotePlayer2, token, "contract", text3, text4);
				}
			}
			break;
		}
		case 0:
		{
			long num = package.ReadLong();
			string requestedTrader = package.ReadString();
			string requestedContract = package.ReadString();
			RemotePlayer remotePlayer = FindAuthorizedPlayer(sender, num);
			TraderDefinition source = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == requestedTrader);
			TraderActivityDefinition traderActivityDefinition = TraderActivityRegistry.Activities.FirstOrDefault((TraderActivityDefinition x) => x.Id == requestedContract && x.TraderId == requestedTrader);
			string text = RefusalReason.Contract(remotePlayer?.PlayerId, source, traderActivityDefinition, requestedTrader, requestedContract);
			bool flag = text.Length == 0;
			int data = (flag ? ContractTargets.Required(traderActivityDefinition, TraderReputation.GetLevel(remotePlayer, requestedTrader)) : 0);
			string text2 = (flag ? MultiplayerTransactionLedger.Authorize(sender, remotePlayer, "contract-issue", requestedTrader) : string.Empty);
			if (flag && string.IsNullOrEmpty(text2))
			{
				flag = false;
				text = "Easy - one deal at a time. Give me a moment and ask again.";
			}
			TxLog("authorize", sender, "contract-issue", requestedTrader + "|" + requestedContract + (flag ? "" : (" refused: " + text)), flag);
			string data2 = (flag ? MultiplayerIssuedLedger.Issue(remotePlayer, "contract", requestedTrader, requestedContract, data.ToString(CultureInfo.InvariantCulture) + "|" + traderActivityDefinition.RewardSkill) : string.Empty);
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)0);
			zPackage.Write(flag);
			zPackage.Write(num);
			zPackage.Write(text2);
			zPackage.Write(data2);
			zPackage.Write(requestedTrader);
			zPackage.Write(requestedContract);
			zPackage.Write(data);
			zPackage.Write(flag ? TraderActivityService.GetWorldDayPublic() : 0);
			zPackage.Write((int)(flag ? traderActivityDefinition.RewardSkill : Skills.SkillType.None));
			zPackage.Write(text);
			_contractIssue?.SendPackage(sender, zPackage);
			yield return null;
			break;
		}
		}
	}

	private static IEnumerator ClientContractIssue(long sender, ZPackage package)
	{
		if (!IsTrustedServerSender(sender) || package.ReadByte() != 0)
		{
			yield break;
		}
		bool flag = package.ReadBool();
		long num = package.ReadLong();
		string data = package.ReadString();
		string text = package.ReadString();
		string trader = package.ReadString();
		string text2 = package.ReadString();
		int requiredAmount = package.ReadInt();
		int issuedDay = package.ReadInt();
		Skills.SkillType rewardSkill = (Skills.SkillType)package.ReadInt();
		string reason = ((package.GetPos() < package.Size()) ? package.ReadString() : string.Empty);
		Player localPlayer = Player.m_localPlayer;
		if (!flag && localPlayer != null && localPlayer.GetPlayerID() == num)
		{
			localPlayer.Message(MessageHud.MessageType.Center, RefusalReason.ForPlayer(TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == trader)?.Name ?? trader, reason, Tr.T("Trader refused the contract (reputation, boss progression, cooldown, limit, or you still hold this contract).")));
		}
		bool data2 = false;
		if (flag && localPlayer != null && localPlayer.GetPlayerID() == num)
		{
			GameObject prefab = ObjectDB.instance?.GetItemPrefab(ContractRegistry.GetPrefabName(text2));
			ItemDrop.ItemData[] before = localPlayer.GetInventory().GetAllItems().ToArray();
			if (prefab != null && localPlayer.GetInventory().CanAddItem(prefab, 1) && localPlayer.GetInventory().AddItem(prefab, 1))
			{
				ItemDrop.ItemData itemData = localPlayer.GetInventory().GetAllItems().FirstOrDefault((ItemDrop.ItemData x) => x.m_dropPrefab != null && x.m_dropPrefab.name.StartsWith(prefab.name) && !Enumerable.Contains(before, x));
				if (itemData != null)
				{
					ContractMetadata.Stamp(itemData, text2, trader, issuedDay, requiredAmount, rare: false, rewardSkill);
					ContractMetadata.SetAuthorityToken(itemData, text);
					ItemOwnership.Stamp(itemData, localPlayer);
					data2 = true;
				}
			}
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)1);
		zPackage.Write(num);
		zPackage.Write(data);
		zPackage.Write(trader);
		zPackage.Write(text2);
		zPackage.Write(text);
		zPackage.Write(data2);
		SendServer(_contractIssue, zPackage);
		yield return null;
	}

	private static IEnumerator ServerCargoPurchase(long sender, ZPackage package)
	{
		if (!ReadyToTrade(sender)) yield break;
		switch (package.ReadByte())
		{
		case 1:
		{
			long playerId = package.ReadLong();
			string id = package.ReadString();
			string trader = package.ReadString();
			string text3 = package.ReadString();
			string token = package.ReadString();
			bool flag2 = package.ReadBool();
			RemotePlayer remotePlayer2 = FindAuthorizedPlayer(sender, playerId);
			string subject = "cargo";
			if (remotePlayer2 != null && MultiplayerTransactionLedger.Consume(sender, remotePlayer2, id, "cargo-buy", subject))
			{
				TxLog("commit", sender, "cargo-buy", subject, flag2);
				if (flag2 && MultiplayerIssuedLedger.Confirm(remotePlayer2, token, "cargo", trader, text3))
				{
					ItemPurchaseCooldown.MarkBought(remotePlayer2, trader, "cargo", text3);
					PushCooldown(sender, playerId, trader, "cargo", text3, ActivitySettings.CargoCooldown.Value);
				}
				else
				{
					MultiplayerIssuedLedger.Consume(remotePlayer2, token, "cargo", trader, text3);
				}
			}
			break;
		}
		case 0:
		{
			long num = package.ReadLong();
			string requestedTrader = package.ReadString();
			string requestedTreasure = package.ReadString();
			package.ReadInt();
			RemotePlayer remotePlayer = FindAuthorizedPlayer(sender, num);
			TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == requestedTrader);
			TreasureDefinition treasureDefinition = TreasureRegistry.Treasures.FirstOrDefault((TreasureDefinition x) => x.Id == requestedTreasure);
			int daysRemaining = 0;
			if (remotePlayer != null && traderDefinition != null && treasureDefinition != null)
			{
				ItemPurchaseCooldown.CanBuyAuthoritative(remotePlayer, requestedTrader, "cargo", requestedTreasure, ActivitySettings.CargoCooldown.Value, out daysRemaining);
			}
			string text = RefusalReason.Cargo(remotePlayer?.PlayerId, traderDefinition, treasureDefinition, requestedTrader, requestedTreasure, daysRemaining);
			bool flag = text.Length == 0;
			string text2 = (flag ? MultiplayerTransactionLedger.Authorize(sender, remotePlayer, "cargo-buy", "cargo") : string.Empty);
			if (flag && string.IsNullOrEmpty(text2))
			{
				flag = false;
				text = "Easy - one deal at a time. Give me a moment and ask again.";
			}
			TxLog("authorize", sender, "cargo-buy", requestedTrader + "|" + requestedTreasure + (flag ? "" : (" refused: " + text)), flag);
			string data = (flag ? MultiplayerIssuedLedger.Issue(remotePlayer, "cargo", requestedTrader, requestedTreasure, FormattableString.Invariant($"{remotePlayer.Position.x:R},{remotePlayer.Position.z:R}")) : string.Empty);
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)0);
			zPackage.Write(flag);
			zPackage.Write(num);
			zPackage.Write(text2);
			zPackage.Write(data);
			zPackage.Write(requestedTrader);
			zPackage.Write(requestedTreasure);
			zPackage.Write(10);
			zPackage.Write(traderDefinition?.BiomeTier ?? 0);
			zPackage.Write(remotePlayer?.Position ?? Vector3.zero);
			zPackage.Write(daysRemaining);
			zPackage.Write(text);
			_cargoPurchase?.SendPackage(sender, zPackage);
			yield return null;
			break;
		}
		}
	}

	private static IEnumerator ClientCargoPurchase(long sender, ZPackage package)
	{
		if (!IsTrustedServerSender(sender) || package.ReadByte() != 0)
		{
			yield break;
		}
		bool flag = package.ReadBool();
		long num = package.ReadLong();
		string data = package.ReadString();
		string text = package.ReadString();
		string trader = package.ReadString();
		string treasureId = package.ReadString();
		int num2 = package.ReadInt();
		int sourceBiomeTier = package.ReadInt();
		Vector3 vector = package.ReadVector3();
		int num3 = package.ReadInt();
		string reason = ((package.GetPos() < package.Size()) ? package.ReadString() : string.Empty);
		Player localPlayer = Player.m_localPlayer;
		if (!flag && localPlayer != null && localPlayer.GetPlayerID() == num)
		{
			TreasureRegistry.Treasures.FirstOrDefault((TreasureDefinition x) => x.Id == treasureId);
			TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == trader);
			localPlayer.Message(MessageHud.MessageType.Center, (num3 > 0) ? ((traderDefinition?.Name ?? trader) + ": " + RefusalReason.ShipmentWait(num3)) : RefusalReason.ForPlayer(traderDefinition?.Name ?? trader, reason, Tr.T("Trader refused the shipment (reputation, boss progression or active limit).")));
		}
		bool data2 = false;
		if (flag && localPlayer != null && localPlayer.GetPlayerID() == num)
		{
			GameObject prefab = ObjectDB.instance?.GetItemPrefab("ImmersiveTrader_" + treasureId);
			GameObject gameObject = ObjectDB.instance?.GetItemPrefab("Coins");
			Inventory inventory = localPlayer.GetInventory();
			if (prefab != null && gameObject != null)
			{
				string name = gameObject.GetComponent<ItemDrop>().m_itemData.m_shared.m_name;
				ItemDrop.ItemData[] before = inventory.GetAllItems().ToArray();
				if (inventory.CountItems(name) >= num2 && inventory.CanAddItem(prefab, 1) && inventory.AddItem(prefab, 1))
				{
					ItemDrop.ItemData itemData = inventory.GetAllItems().LastOrDefault((ItemDrop.ItemData x) => x.m_dropPrefab != null && x.m_dropPrefab.name.StartsWith(prefab.name) && !Enumerable.Contains(before, x));
					if (itemData != null && inventory.CountItems(name) >= num2)
					{
						TreasureMetadata.Stamp(itemData, trader, sourceBiomeTier, vector.x, vector.z);
						TreasureMetadata.SetAuthorityToken(itemData, text);
						ItemOwnership.Stamp(itemData, localPlayer);
						inventory.RemoveItem(name, num2);
						data2 = true;
					}
					else if (itemData != null)
					{
						inventory.RemoveItem(itemData);
					}
				}
			}
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)1);
		zPackage.Write(num);
		zPackage.Write(data);
		zPackage.Write(trader);
		zPackage.Write(treasureId);
		zPackage.Write(text);
		zPackage.Write(data2);
		SendServer(_cargoPurchase, zPackage);
		yield return null;
	}

	private static IEnumerator ServerDelivery(long sender, ZPackage package)
	{
		if (!ReadyToTrade(sender)) yield break;
		switch (package.ReadByte())
		{
		case 1:
		{
			long playerId = package.ReadLong();
			string id = package.ReadString();
			string text4 = package.ReadString();
			string targetTrader = package.ReadString();
			string sourceTrader = package.ReadString();
			string subject = package.ReadString();
			bool flag3 = package.ReadBool();
			RemotePlayer player = FindAuthorizedPlayer(sender, playerId);
			string subject2 = targetTrader + "|" + text4;
			if (player == null || !MultiplayerTransactionLedger.Consume(sender, player, id, "cargo-delivery", subject2))
			{
				break;
			}
			TxLog("commit", sender, "cargo-delivery", subject2, flag3);
			if (!flag3 || !MultiplayerIssuedLedger.Consume(player, text4, "cargo", sourceTrader, subject))
			{
				break;
			}
			TraderDefinition traderDefinition4 = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == sourceTrader);
			TraderDefinition traderDefinition5 = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == targetTrader);
			if (traderDefinition4 != null && traderDefinition5 != null)
			{
				int targetBiomeTier = (ProgressionGate.IsRewardTierUnlocked(player.PlayerId, traderDefinition5.BiomeTier) ? traderDefinition5.BiomeTier : (from x in TraderRegistry.Traders
					where !x.IsLegendary && x.Id != sourceTrader && ProgressionGate.IsRewardTierUnlocked(player.PlayerId, x.BiomeTier)
					orderby x.BiomeTier descending
					select x.BiomeTier).FirstOrDefault());
				int amount = TraderReputation.CargoPoints(traderDefinition4.BiomeTier, targetBiomeTier);
				int value = TraderReputation.Add(player, sourceTrader, amount);
				PushReputation(sender, playerId, sourceTrader, value);
			}
			break;
		}
		case 0:
		{
			long requestedPlayerId = package.ReadLong();
			string targetTraderId = package.ReadString();
			string sourceTraderId = package.ReadString();
			string treasureIdRequested = package.ReadString();
			package.ReadInt();
			package.ReadVector3();
			string text = package.ReadString();
			RemotePlayer remotePlayer = FindAuthorizedPlayer(sender, requestedPlayerId);
			TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == targetTraderId);
			string ownerTraderId = TreasureRegistry.GetOwnerTraderId(treasureIdRequested);
			TraderDefinition traderDefinition2 = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == sourceTraderId);
			int sourceBiomeTier = traderDefinition2?.BiomeTier ?? 0;
			Vector3 position = Vector3.zero;
			bool flag = remotePlayer != null && MultiplayerIssuedLedger.TryGetContext(remotePlayer, text, "cargo", sourceTraderId, treasureIdRequested, out string context) && TryParseOrigin(context, out position);
			bool flag2 = ((remotePlayer != null && traderDefinition != null && traderDefinition2 != null) & flag) && targetTraderId != sourceTraderId && !traderDefinition.IsLegendary && ownerTraderId == sourceTraderId && MultiplayerIssuedLedger.IsValid(remotePlayer, text, "cargo", sourceTraderId, treasureIdRequested);
			List<RewardDefinition> table = RewardRegistry.Rewards;
			RewardDefinition reward = (flag2 ? table.FirstOrDefault((RewardDefinition x) => x.TraderId == targetTraderId && x.TreasureId == treasureIdRequested) : null);
			flag2 = flag2 && reward != null;
			if (flag2 && !ProgressionGate.IsRewardTierUnlocked(requestedPlayerId, traderDefinition.BiomeTier))
			{
				reward = (from x in TraderRegistry.Traders
					where !x.IsLegendary && x.Id != sourceTraderId && ProgressionGate.IsRewardTierUnlocked(requestedPlayerId, x.BiomeTier)
					orderby x.BiomeTier descending, x.Id
					select table.FirstOrDefault((RewardDefinition r) => r.TraderId == x.Id && r.TreasureId == treasureIdRequested)).FirstOrDefault((RewardDefinition x) => x != null);
				flag2 = reward != null;
			}
			string text2;
			if (flag2)
			{
				text2 = string.Empty;
			}
			else if (remotePlayer == null)
			{
				text2 = "The server does not recognise your character. Leave the server and join again.";
			}
			else if (traderDefinition == null || traderDefinition2 == null)
			{
				text2 = Tr.T("Unknown trader.");
			}
			else if (targetTraderId == sourceTraderId)
			{
				text2 = Tr.T("This crate came from me - take it to another trader.");
			}
			else if (traderDefinition.IsLegendary || ownerTraderId != sourceTraderId)
			{
				text2 = "That crate isn't meant for me.";
			}
			else if (MultiplayerIssuedLedger.IsValid(remotePlayer, text, "cargo", sourceTraderId, treasureIdRequested))
			{
				text2 = ((!flag) ? Tr.T("I can't tell where this crate came from, so I can't price the road. Cancel it with the trader who sold it and buy a new one.") : "I've nothing to pay you with for that crate.");
			}
			else
			{
				text2 = Tr.T("The papers on that crate are void - it was called off or lost. Cancel it with the trader who sold it and buy a new one.");
			}
			int data = 0;
			int data2 = 0;
			if (flag2)
			{
				float metres = (traderDefinition.IsLegendary ? 0f : Vector2.Distance(new Vector2(position.x, position.z), new Vector2(remotePlayer.Position.x, remotePlayer.Position.z)));
				TraderDefinition traderDefinition3 = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == reward.TraderId) ?? traderDefinition;
				data = (traderDefinition.IsLegendary ? reward.BaseAmount : RewardScaling.GetRewardAmount(reward.BaseAmount, sourceBiomeTier, traderDefinition3.BiomeTier, metres));
				data2 = TraderReputation.CargoPoints(sourceBiomeTier, traderDefinition3.BiomeTier);
			}
			string text3 = (flag2 ? MultiplayerTransactionLedger.Authorize(sender, remotePlayer, "cargo-delivery", targetTraderId + "|" + text) : string.Empty);
			if (flag2 && string.IsNullOrEmpty(text3))
			{
				flag2 = false;
				text2 = "Easy - one deal at a time. Give me a moment and ask again.";
			}
			TxLog("authorize", sender, "cargo-delivery", targetTraderId + "|" + text + (flag2 ? "" : (" refused: " + text2)), flag2);
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)0);
			zPackage.Write(flag2);
			zPackage.Write(requestedPlayerId);
			zPackage.Write(text3);
			zPackage.Write(text);
			zPackage.Write(targetTraderId);
			zPackage.Write(sourceTraderId);
			zPackage.Write(treasureIdRequested);
			zPackage.Write(reward?.ItemPrefab ?? string.Empty);
			zPackage.Write(data);
			zPackage.Write(data2);
			zPackage.Write(text2);
			_delivery?.SendPackage(sender, zPackage);
			yield return null;
			break;
		}
		}
	}

	private static IEnumerator ClientDelivery(long sender, ZPackage package)
	{
		if (!IsTrustedServerSender(sender) || package.ReadByte() != 0)
		{
			yield break;
		}
		bool flag = package.ReadBool();
		long num = package.ReadLong();
		string data = package.ReadString();
		string authority = package.ReadString();
		string targetTrader = package.ReadString();
		string sourceTrader = package.ReadString();
		string text = package.ReadString();
		string text2 = package.ReadString();
		int num2 = package.ReadInt();
		int num3 = package.ReadInt();
		string reason = ((package.GetPos() < package.Size()) ? package.ReadString() : string.Empty);
		Player localPlayer = Player.m_localPlayer;
		if (!flag && localPlayer != null && localPlayer.GetPlayerID() == num)
		{
			localPlayer.Message(MessageHud.MessageType.Center, RefusalReason.ForPlayer(TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == targetTrader)?.Name ?? targetTrader, reason, Tr.T("Trader refused the delivery (reputation, boss progression, cooldown or limit).")));
		}
		bool flag2 = false;
		if (flag && localPlayer != null && localPlayer.GetPlayerID() == num)
		{
			ItemDrop.ItemData shipment = localPlayer.GetInventory().GetAllItems().FirstOrDefault((ItemDrop.ItemData x) => TreasureMetadata.GetAuthorityToken(x) == authority && TreasureMetadata.TryRead(x, out string sourceTraderId, out int _) && sourceTraderId == sourceTrader);
			GameObject gameObject = ObjectDB.instance?.GetItemPrefab(text2);
			if (shipment != null && gameObject != null && localPlayer.GetInventory().GetEmptySlots() > 0 && localPlayer.GetInventory().CanAddItem(gameObject, num2))
			{
				TreasureMetadata.Snapshot snapshot = TreasureMetadata.Capture(shipment);
				float routeMetres = TraderReactions.RouteMetres(shipment, localPlayer.transform.position);
				int num4 = CountRewardInInventory(localPlayer, gameObject);
				localPlayer.GetInventory().RemoveItem(shipment);
				flag2 = GiveClientReward(localPlayer, gameObject, num2);
				int num5 = CountRewardInInventory(localPlayer, gameObject);
				Plugin.Log.LogInfo($"Cargo payout {sourceTrader}->{targetTrader}: {text2} x{num2}, inventory add={flag2}, counted={num4}->{num5}, player={localPlayer.GetPlayerName()}.");
				if (flag2 && num5 - num4 != num2)
				{
					Plugin.Log.LogWarning($"Cargo payout inventory count mismatch for {text2}: expected +{num2}, observed {num5 - num4}.");
				}
				TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == targetTrader);
				if (flag2)
				{
					TraderTally.Add(localPlayer, "cargo", sourceTrader);
					TraderTally.AddRoute(localPlayer, text, targetTrader);
				}
				if (flag2 && traderDefinition != null && !traderDefinition.IsLegendary)
				{
					float num6 = (PovXp.Active ? PovXp.Pay(PovXp.CargoPercent(num3, routeMetres), travelling: true, text) : 0f);
					string text3 = ((num6 > 0f) ? (", " + Tr.F("+{0:0} XP", num6)) : string.Empty);
					TraderReactions.CargoDelivered(localPlayer, traderDefinition, text, routeMetres, Tr.F("Payment: {0} {1}, sender reputation +{2}{3}", num2, GameText.Localize(gameObject.GetComponent<ItemDrop>()?.m_itemData?.m_shared?.m_name ?? text2), num3, text3 + (ProgressionGate.IsRewardTierUnlocked(localPlayer, traderDefinition.BiomeTier) ? "" : ". Higher-tier payment requires the previous biome boss.")));
				}
				if (!flag2 && localPlayer.GetInventory().AddItem(shipment.m_dropPrefab, 1))
				{
					ItemDrop.ItemData itemData = localPlayer.GetInventory().GetAllItems().LastOrDefault((ItemDrop.ItemData x) => x.m_dropPrefab == shipment.m_dropPrefab && string.IsNullOrEmpty(TreasureMetadata.GetAuthorityToken(x)));
					if (itemData != null)
					{
						TreasureMetadata.Restore(itemData, snapshot);
						TreasureMetadata.SetAuthorityToken(itemData, authority);
					}
				}
			}
			else if (shipment != null && localPlayer.GetInventory().GetEmptySlots() < 1)
			{
				localPlayer.Message(MessageHud.MessageType.Center, RefusalReason.Speaker(targetTrader) + ": Free a spot in your pack for your payment first. Keep the crate until then.");
			}
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)1);
		zPackage.Write(num);
		zPackage.Write(data);
		zPackage.Write(authority);
		zPackage.Write(targetTrader);
		zPackage.Write(sourceTrader);
		zPackage.Write(text);
		zPackage.Write(flag2);
		SendServer(_delivery, zPackage);
		yield return null;
	}

	private static bool TryParseOrigin(string raw, out Vector3 position)
	{
		position = Vector3.zero;
		string[] array = raw.Split(',');
		if (array.Length != 2 || !float.TryParse(array[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || !float.TryParse(array[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2))
		{
			return false;
		}
		position = new Vector3(result, 0f, result2);
		return true;
	}

	private static bool GiveClientReward(Player player, GameObject prefab, int amount)
	{
		int num = amount;
		int a = Mathf.Max(1, prefab.GetComponent<ItemDrop>().m_itemData.m_shared.m_maxStackSize);
		while (num > 0)
		{
			int num2 = Mathf.Min(a, num);
			if (!player.GetInventory().AddItem(prefab, num2))
			{
				return false;
			}
			num -= num2;
		}
		return true;
	}

	private static int CountRewardInInventory(Player player, GameObject prefab)
	{
		return (from x in player.GetInventory().GetAllItems()
			where x.m_dropPrefab != null && x.m_dropPrefab.name == prefab.name
			select x).Sum((ItemDrop.ItemData x) => x.m_stack);
	}

	private static IEnumerator ServerContractTurnIn(long sender, ZPackage package)
	{
		if (!ReadyToTrade(sender)) yield break;
		switch (package.ReadByte())
		{
		case 1:
		{
			long playerId = package.ReadLong();
			string id = package.ReadString();
			string text4 = package.ReadString();
			string subject = package.ReadString();
			string text5 = package.ReadString();
			bool flag2 = package.ReadBool();
			RemotePlayer remotePlayer2 = FindAuthorizedPlayer(sender, playerId);
			string subject2 = text4 + "|" + text5;
			if (remotePlayer2 != null && MultiplayerTransactionLedger.Consume(sender, remotePlayer2, id, "contract-turnin", subject2))
			{
				TxLog("commit", sender, "contract-turnin", subject2, flag2);
				if (flag2 && MultiplayerIssuedLedger.Consume(remotePlayer2, text5, "contract", text4, subject))
				{
					int value = TraderReputation.Add(remotePlayer2, text4, 2);
					PushReputation(sender, playerId, text4, value);
				}
			}
			break;
		}
		case 0:
		{
			long num = package.ReadLong();
			string requestedTrader = package.ReadString();
			string requestedContract = package.ReadString();
			string text = package.ReadString();
			RemotePlayer remotePlayer = FindAuthorizedPlayer(sender, num);
			TraderActivityDefinition traderActivityDefinition = TraderActivityRegistry.Activities.FirstOrDefault((TraderActivityDefinition x) => x.Id == requestedContract && x.TraderId == requestedTrader);
			Skills.SkillType rewardSkill = Skills.SkillType.None;
			bool flag = remotePlayer != null && traderActivityDefinition != null && MultiplayerIssuedLedger.TryGetCompletedContract(remotePlayer, text, requestedTrader, requestedContract, out rewardSkill);
			string text2;
			if (flag)
			{
				text2 = string.Empty;
			}
			else if (remotePlayer == null)
			{
				text2 = "The server does not recognise your character. Leave the server and join again.";
			}
			else if (traderActivityDefinition == null)
			{
				text2 = Tr.T("That's not my job to pay for.");
			}
			else
			{
				text2 = ((!MultiplayerIssuedLedger.IsValid(remotePlayer, text, "contract", requestedTrader, requestedContract)) ? Tr.T("That job ran out or was called off. I can't pay for it any more.") : "The job isn't done yet. Kills only count while my paper is in your pack and you're close to the fight.");
			}
			string text3 = (flag ? MultiplayerTransactionLedger.Authorize(sender, remotePlayer, "contract-turnin", requestedTrader + "|" + text) : string.Empty);
			if (flag && string.IsNullOrEmpty(text3))
			{
				flag = false;
				text2 = "Easy - one deal at a time. Give me a moment and ask again.";
			}
			TxLog("authorize", sender, "contract-turnin", requestedTrader + "|" + text + (flag ? "" : (" refused: " + text2)), flag);
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)0);
			zPackage.Write(flag);
			zPackage.Write(num);
			zPackage.Write(text3);
			zPackage.Write(requestedTrader);
			zPackage.Write(requestedContract);
			zPackage.Write(text);
			zPackage.Write((int)(flag ? rewardSkill : Skills.SkillType.None));
			zPackage.Write(flag ? ((int)traderActivityDefinition.RewardSkillLevels) : 0);
			zPackage.Write(text2);
			_contractTurnIn?.SendPackage(sender, zPackage);
			yield return null;
			break;
		}
		}
	}

	private static IEnumerator ClientContractTurnIn(long sender, ZPackage package)
	{
		if (!IsTrustedServerSender(sender) || package.ReadByte() != 0)
		{
			yield break;
		}
		bool flag = package.ReadBool();
		long num = package.ReadLong();
		string data = package.ReadString();
		string trader = package.ReadString();
		string contractId = package.ReadString();
		string authority = package.ReadString();
		Skills.SkillType skillType = (Skills.SkillType)package.ReadInt();
		int levels = package.ReadInt();
		string reason = ((package.GetPos() < package.Size()) ? package.ReadString() : string.Empty);
		Player player = Player.m_localPlayer;
		if (!flag && player != null && player.GetPlayerID() == num)
		{
			player.Message(MessageHud.MessageType.Center, RefusalReason.ForPlayer(TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == trader)?.Name ?? trader, reason, Tr.T("Trader refused the contract turn-in (reputation, boss progression, cooldown or limit).")));
		}
		bool data2 = false;
		if (flag && player != null && player.GetPlayerID() == num)
		{
			ItemDrop.ItemData itemData = player.GetInventory().GetAllItems().FirstOrDefault((ItemDrop.ItemData x) => ItemOwnership.IsContractOwner(x, player) && ContractMetadata.GetAuthorityToken(x) == authority);
			int num2 = TraderActivityRegistry.Activities.FirstOrDefault((TraderActivityDefinition x) => x.Id == contractId && x.TraderId == trader)?.RewardValue ?? 0;
			float before = 0f;
			float after = 0f;
			if (itemData != null && player.GetInventory().GetEmptySlots() < 1)
			{
				player.Message(MessageHud.MessageType.Center, RefusalReason.Speaker(trader) + ": Free a spot in your pack before you hand that in - your reward needs somewhere to go.");
			}
			else if (itemData != null && num2 > 0 && !ValuableReward.Fits(player, num2))
			{
				player.Message(MessageHud.MessageType.Center, RefusalReason.Speaker(trader) + ": Your pack's too full for the payment. Make room - the job will keep.");
			}
			else if (itemData != null && PovXp.Active)
			{
				player.GetInventory().RemoveItem(itemData);
				data2 = true;
				float num3 = PovXp.Pay(PovXp.ContractPercent(trader), travelling: false, contractId);
				string text = ((num2 > 0) ? (", " + ValuableReward.Grant(player, num2)) : string.Empty);
				TraderReactions.ContractCompleted(player, trader, Tr.F("+{0:0} XP", num3) + text, contractId);
			}
			else if (itemData != null && ContractSkillReward.TryGrant(player, skillType, levels, out before, out after))
			{
				player.GetInventory().RemoveItem(itemData);
				data2 = true;
				string text2 = ((num2 > 0) ? (", " + ValuableReward.Grant(player, num2)) : string.Empty);
				TraderReactions.ContractCompleted(player, trader, $"{skillType} +{after - before:0.#} ({after:0.#}){text2}", contractId);
			}
			else if (itemData != null && before >= 100f)
			{
				TraderOfferDefinition traderOfferDefinition = ContractSkillReward.PickMaxedGift(player, trader, out GameObject prefab);
				if (traderOfferDefinition == null || prefab == null)
				{
					player.Message(MessageHud.MessageType.Center, RefusalReason.Speaker(trader) + ": " + RefusalReason.SkillMaxed(skillType));
				}
				else
				{
					player.GetInventory().RemoveItem(itemData);
					data2 = true;
					string arg = ContractSkillReward.GiveMaxedGift(player, traderOfferDefinition, prefab);
					string arg2 = ((num2 > 0) ? (", " + ValuableReward.Grant(player, num2)) : string.Empty);
					TraderReactions.ContractCompleted(player, trader, $"{skillType} max, {arg}{arg2}", contractId);
				}
			}
			else if (itemData != null)
			{
				player.Message(MessageHud.MessageType.Center, RefusalReason.Speaker(trader) + ": " + RefusalReason.SkillUnavailable(skillType));
			}
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)1);
		zPackage.Write(num);
		zPackage.Write(data);
		zPackage.Write(trader);
		zPackage.Write(contractId);
		zPackage.Write(authority);
		zPackage.Write(data2);
		SendServer(_contractTurnIn, zPackage);
		yield return null;
	}

	private static RemotePlayer? FindAuthorizedPlayer(long sender, long playerId)
	{
		if (ZNet.instance == null || ZDOMan.instance == null)
		{
			return null;
		}
		ZNetPeer peer = ZNet.instance.GetPeer(sender);
		if (peer == null || peer.m_characterID.IsNone())
		{
			Plugin.Log.LogWarning($"Rejected RPC: peer {sender} has no character.");
			return null;
		}
		ZDO zDO = ZDOMan.instance.GetZDO(peer.m_characterID);
		if (zDO == null)
		{
			Plugin.Log.LogWarning($"Rejected RPC: character ZDO of peer {sender} not found.");
			return null;
		}
		long owner = zDO.GetOwner();
		long num = zDO.GetLong("playerID", 0L);
		if (owner != sender || num == 0L || num != playerId)
		{
			Plugin.Log.LogWarning($"Rejected RPC identity mismatch: sender={sender}, owner={owner}, zdoPlayer={num}, claimed={playerId}");
			return null;
		}
		return new RemotePlayer
		{
			Peer = sender,
			PlayerId = num,
			Name = zDO.GetString("playerName", peer.m_playerName ?? string.Empty),
			Position = zDO.GetPosition()
		};
	}

	private static void RegisterDungeonCooldowns()
	{
		_dungeonCooldowns = NetworkManager.Instance.AddRPC("DungeonCooldowns", ServerDungeonCooldowns, ClientDungeonCooldowns);
	}

	internal static void SyncDungeonCooldowns(Player player, List<KeyValuePair<string, int>> mine)
	{
		if (IsServerAuthority)
		{
			foreach (KeyValuePair<string, int> item in mine)
			{
				DungeonCooldownMirror.Merge(player.GetPlayerID(), item.Key, item.Value);
			}
			{
				foreach (KeyValuePair<string, int> item2 in DungeonCooldownMirror.Of(player.GetPlayerID(), TraderDungeonApi.Groups()))
				{
					TraderDungeonApi.Adopt(player, item2.Key, item2.Value);
				}
				return;
			}
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)0);
		zPackage.Write(player.GetPlayerID());
		zPackage.Write(mine.Count);
		foreach (KeyValuePair<string, int> item3 in mine)
		{
			zPackage.Write(item3.Key);
			zPackage.Write(item3.Value);
		}
		SendServer(_dungeonCooldowns, zPackage);
	}

	internal static void SetDungeonCooldown(Player player, string group, int day)
	{
		if (IsServerAuthority)
		{
			DungeonCooldownMirror.Set(player.GetPlayerID(), group, day);
			return;
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)1);
		zPackage.Write(player.GetPlayerID());
		zPackage.Write(group);
		zPackage.Write(day);
		SendServer(_dungeonCooldowns, zPackage);
	}

	private static IEnumerator ServerDungeonCooldowns(long sender, ZPackage package)
	{
		byte b = package.ReadByte();
		if (!IsServerAuthority || (b != 0 && b != 1))
		{
			yield break;
		}
		long num = package.ReadLong();
		if (FindAuthorizedPlayer(sender, num) == null)
		{
			yield break;
		}
		HashSet<string> hashSet = new HashSet<string>(TraderDungeonApi.Groups());
		if (b == 1)
		{
			string text = package.ReadString();
			int day = package.ReadInt();
			if (hashSet.Contains(text))
			{
				DungeonCooldownMirror.Set(num, text, day);
			}
			yield break;
		}
		int num2 = package.ReadInt();
		for (int i = 0; i < num2 && i < 64; i++)
		{
			string text2 = package.ReadString();
			int day2 = package.ReadInt();
			if (hashSet.Contains(text2))
			{
				DungeonCooldownMirror.Merge(num, text2, day2);
			}
		}
		List<KeyValuePair<string, int>> list = DungeonCooldownMirror.Of(num, hashSet);
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)2);
		zPackage.Write(num);
		zPackage.Write(list.Count);
		foreach (KeyValuePair<string, int> item in list)
		{
			zPackage.Write(item.Key);
			zPackage.Write(item.Value);
		}
		_dungeonCooldowns?.SendPackage(sender, zPackage);
		yield return null;
	}

	private static IEnumerator ClientDungeonCooldowns(long sender, ZPackage package)
	{
		if (!IsTrustedServerSender(sender) || package.ReadByte() != 2)
		{
			yield break;
		}
		long num = package.ReadLong();
		int num2 = package.ReadInt();
		Player localPlayer = Player.m_localPlayer;
		for (int i = 0; i < num2 && i < 64; i++)
		{
			string text = package.ReadString();
			int day = package.ReadInt();
			if (localPlayer != null && localPlayer.GetPlayerID() == num)
			{
				TraderDungeonApi.Adopt(localPlayer, text, day);
			}
		}
		yield return null;
	}

	private static void RegisterLocations()
	{
		RegisterCampEdits();
		_traderLocations = NetworkManager.Instance.AddRPC("TraderLocations", ServerTraderLocations, ClientTraderLocations);
		_layoutCheck = NetworkManager.Instance.AddRPC("LayoutCheck", ServerLayoutCheck, ClientLayoutCheck);
		_campGeneration = NetworkManager.Instance.AddRPC("ExistingWorldCampGeneration", ServerCampGeneration, ClientCampGeneration);
		_adminStatus = NetworkManager.Instance.AddRPC("AdminStatus", ServerAdminStatus, ClientAdminStatus);
		_mietegAdmin = NetworkManager.Instance.AddRPC("MietegAdmin", ServerMietegAdmin, ClientMietegAdmin);
	}

	internal static bool RequestAdminStatus()
	{
		if (_adminStatus == null || ZNet.instance == null || ZNet.instance.IsServer())
		{
			return false;
		}
		if (_adminSession != ZNet.instance)
		{
			_adminSession = ZNet.instance;
			_adminKnown = false;
			_adminGranted = false;
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)0);
		return SendServer(_adminStatus, zPackage);
	}

	private static IEnumerator ServerAdminStatus(long sender, ZPackage package)
	{
		if (IsServerAuthority && package.ReadByte() == 0)
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)1);
			zPackage.Write(IsPeerAdmin(sender));
			_adminStatus?.SendPackage(sender, zPackage);
			yield return null;
		}
	}

	private static bool IsPeerAdmin(long sender)
	{
		return Admin.IsPeer(sender);
	}

	internal static string RequestMietegAdmin(bool relocate)
	{
		if (_mietegAdmin == null || ZNet.instance == null)
		{
			return Tr.T("ImmersiveTrader network is not ready.");
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)(relocate ? 2 : 0));
		if (!SendServer(_mietegAdmin, zPackage))
		{
			return Tr.T("Could not contact the server.");
		}
		return Tr.T("Request sent to the server; the answer will appear in the console.");
	}

	private static IEnumerator ServerMietegAdmin(long sender, ZPackage package)
	{
		if (!IsServerAuthority)
		{
			yield break;
		}
		byte b = package.ReadByte();
		if (b != 0 && b != 2)
		{
			yield break;
		}
		List<string> list = new List<string>();
		if (!IsPeerAdmin(sender))
		{
			list.Add("ImmersiveTrader: server administrator privileges are required.");
		}
		else if (b == 0)
		{
			int num = 0;
			foreach (KeyValuePair<string, Vector3> item in LegendaryMietegSchedule.GeneratedSites())
			{
				list.Add($"{item.Key} at {item.Value.x:0},{item.Value.z:0}");
				num++;
			}
			list.Add($"{num} generated sites; chance per site {((num > 1) ? (100f / (float)(num - 1)) : 100f):0.#}%.");
		}
		else
		{
			bool flag = LegendaryMietegSchedule.Relocate(LegendaryMietegSchedule.CurrentDay(), LegendaryMietegSchedule.ServerState()?.Site);
			LegendaryMietegSchedule.State state = LegendaryMietegSchedule.ServerState();
			list.Add((flag && state != null) ? $"Mieteg moved: {state.Site} at {state.Position.x:0},{state.Position.z:0}, stays until day {state.EndDay} (exclusive)." : "No generated Mieteg sites.");
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)1);
		zPackage.Write(list.Count);
		foreach (string item2 in list)
		{
			zPackage.Write(item2);
		}
		_mietegAdmin?.SendPackage(sender, zPackage);
		yield return null;
	}

	private static IEnumerator ClientMietegAdmin(long sender, ZPackage package)
	{
		if (IsTrustedServerSender(sender) && package.ReadByte() == 1)
		{
			int num = package.ReadInt();
			for (int i = 0; i < num; i++)
			{
				Console.instance?.Print(package.ReadString());
			}
			yield return null;
		}
	}

	private static IEnumerator ClientAdminStatus(long sender, ZPackage package)
	{
		if (IsTrustedServerSender(sender) && package.ReadByte() == 1)
		{
			_adminSession = ZNet.instance;
			_adminGranted = package.ReadBool();
			_adminKnown = true;
			Plugin.Log.LogDebug("Server administrator rights for 'it' commands: " + (_adminGranted ? "granted" : "not granted") + ".");
			yield return null;
		}
	}

	internal static string RequestCampGeneration(bool statusOnly)
	{
		if (IsServerAuthority)
		{
			return (statusOnly ? ExistingWorldCampGeneration.Status() : ExistingWorldCampGeneration.Start((string message) =>
			{
				Console.instance?.Print(message);
			})) + "\n" + DungeonRun.PlotsReport(!statusOnly);
		}
		if (_campGeneration == null || ZNet.instance == null)
		{
			return Tr.T("ImmersiveTrader network is not ready.");
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)(statusOnly ? 2 : 3));
		if (!SendServer(_campGeneration, zPackage))
		{
			return Tr.T("Could not contact the server.");
		}
		return Tr.T("Request sent to the server; the result will appear in the console.");
	}

	internal static string RequestPlayerInfo(bool list)
	{
		if (IsServerAuthority)
		{
			if (!list)
			{
				return ExistingWorldCampGeneration.PlayerCounts();
			}
			return ExistingWorldCampGeneration.PlayerTraders();
		}
		if (_campGeneration == null || ZNet.instance == null)
		{
			return Tr.T("ImmersiveTrader network is not ready.");
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)(list ? 7 : 6));
		if (!SendServer(_campGeneration, zPackage))
		{
			return Tr.T("Could not contact the server.");
		}
		return string.Empty;
	}

	internal static void RequestCampPlacement(string traderId)
	{
		if (_campGeneration != null && !(ZNet.instance == null) && !ZNet.instance.IsServer())
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)5);
			zPackage.Write(traderId);
			SendServer(_campGeneration, zPackage);
		}
	}

	internal static string RequestCampClear()
	{
		if (IsServerAuthority)
		{
			return CampVegetationClearing.SweepLoaded();
		}
		if (_campGeneration == null || ZNet.instance == null)
		{
			return Tr.T("ImmersiveTrader network is not ready.");
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)4);
		if (!SendServer(_campGeneration, zPackage))
		{
			return Tr.T("Could not contact the server.");
		}
		return Tr.T("Request sent to the server; the result will appear in the console.");
	}

	private static IEnumerator ServerCampGeneration(long sender, ZPackage package)
	{
		if (!IsServerAuthority)
		{
			yield break;
		}
		byte b = package.ReadByte();
		switch (b)
		{
		case 6:
		case 7:
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)2);
			zPackage.Write((b == 7) ? ExistingWorldCampGeneration.PlayerTraders() : ExistingWorldCampGeneration.PlayerCounts());
			_campGeneration?.SendPackage(sender, zPackage);
			break;
		}
		case 5:
		{
			string traderId = package.ReadString();
			CampWatchdog.ServerRequest(sender, traderId);
			break;
		}
		case 2:
		case 3:
		case 4:
		{
			if (!IsPeerAdmin(sender))
			{
				ReplyCampGeneration(sender, Tr.T("ImmersiveTrader: server administrator privileges are required."));
				break;
			}
			string message = b switch
			{
				2 => ExistingWorldCampGeneration.Status(),
				4 => CampVegetationClearing.SweepLoaded(),
				_ => ExistingWorldCampGeneration.Start((string message2) =>
				{
					ReplyCampGeneration(sender, message2);
				}),
			};
			ReplyCampGeneration(sender, message);
			if (b != 4)
			{
				ReplyCampGeneration(sender, DungeonRun.PlotsReport(b != 2));
			}
			yield return null;
			break;
		}
		}
	}

	private static void ReplyCampGeneration(long recipient, string message)
	{
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)1);
		zPackage.Write(message);
		_campGeneration?.SendPackage(recipient, zPackage);
	}

	private static IEnumerator ClientCampGeneration(long sender, ZPackage package)
	{
		if (!IsTrustedServerSender(sender))
		{
			yield break;
		}
		byte b = package.ReadByte();
		if (b == 1 || b == 2)
		{
			string text = package.ReadString();
			Console.instance?.Print(text);
			if (b == 1)
			{
				Player.m_localPlayer?.Message(MessageHud.MessageType.Center, text);
			}
			yield return null;
		}
	}

	internal static void BroadcastTraderLocations()
	{
		if (!IsServerAuthority || _traderLocations == null)
		{
			return;
		}
		Dictionary<string, Vector3> dictionary = TraderLocationDirectory.FromWorld();
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)1);
		zPackage.Write(dictionary.Count);
		foreach (KeyValuePair<string, Vector3> item in dictionary)
		{
			zPackage.Write(item.Key);
			zPackage.Write(item.Value);
		}
		_traderLocations.SendPackage(0L, zPackage);
	}

	internal static void RequestLayoutCheck()
	{
		if (_layoutCheck != null && !(ZNet.instance == null) && !ZNet.instance.IsServer())
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)0);
			bool received = CampBlueprintConfig.ServerLayout != null && NoticeBoardConfig.ServerLayout != null;
			zPackage.Write(received ? LayoutFingerprint.Compute() : 0);
			zPackage.Write(received);
			SendServer(_layoutCheck, zPackage);
		}
	}

	private static IEnumerator ServerLayoutCheck(long sender, ZPackage package)
	{
		if (ReadyToTrade(sender) && package.ReadByte() == 0)
		{
			int fingerprint = package.ReadInt();
			bool received = package.GetPos() < package.Size() && package.ReadBool();
			EnsureHostLayoutFiles();
			bool unchanged = received && fingerprint == LayoutFingerprint.Compute();
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)1);
			zPackage.Write(unchanged);
			if (!unchanged)
			{
				zPackage.Write(File.Exists(CampBlueprintConfig.FilePath) ? File.ReadAllText(CampBlueprintConfig.FilePath) : string.Empty);
				zPackage.Write(File.Exists(NoticeBoardConfig.FilePath) ? File.ReadAllText(NoticeBoardConfig.FilePath) : string.Empty);
			}
			_layoutCheck?.SendPackage(sender, zPackage);
			yield return null;
		}
	}

	private static void EnsureHostLayoutFiles()
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(CampBlueprintConfig.FilePath));
			if (!File.Exists(CampBlueprintConfig.FilePath))
			{
				File.WriteAllText(CampBlueprintConfig.FilePath, "# ImmersiveTrader - trader camp layout (template to paste into)\r\n# format 15\r\n#\r\n# Everything is relative to the camp centre, in metres: x = right, z = forward, rotY in degrees.\r\n#\r\n#   building ; trader ; blueprint ; x ; z ; rotY ; margin\r\n#       blueprint = file name without extension from BepInEx/config/ImmersiveTrader/blueprints\r\n#                   (.vbuild from valheimians.com or .blueprint from PlanBuild)\r\n#       x, z      = where the CENTRE of the building's footprint goes, or auto = moved so that the\r\n#                   trader spot ('inside' / 'front') is the camp centre\r\n#       rotY      = turn in degrees, or water = entrance turned towards the nearest water\r\n#       margin    = flat dirt ground around the building before the terrain slopes gently away,\r\n#                   or none = leave the terrain as it is\r\n#       options (optional, any order):\r\n#         base=11         ground level in the blueprint file (default y 0; foundations go below)\r\n#         crop=60         keep only pieces within 60 m of the centre (very large builds)\r\n#         entrance=x z    the entrance in the blueprint file's coordinates (when it has no outer door);\r\n#         entrance=x z dx dz   ... and the direction out of it (x, z), e.g. -1 0 = out towards -x\r\n#         step=5 side=2   trader spot this far from the entrance / off to the side\r\n#         board=7.5 5     board this far out from the entrance / aside (default 7.5 5)\r\n#         floor=5         an inside trader stands on a floor this high above the ground\r\n#         cut=5           leave out everything below this height of the file (a cellar)\r\n#         exclude=x1 z1 x2 z2   leave out everything inside this rectangle of the file\r\n#         foundation      extend the lowest stone walls 4 m down into the ground\r\n#         fence=stake_wall      a fence around the building with a gap at the entrance\r\n#         fence=a@h+b@h   several pieces per fence segment at these heights (Midka-like yard fence)\r\n#         remove=x1 z1 x2 z2 y1 y2   leave out everything inside this box of the file (one roof, one bench)\r\n#         settle          every separate building goes down onto the ground (a village built on hills)\r\n#         paths           grass stays: dirt only under each building, paved paths between them\r\n#         greenery        vines on the outer walls of the building (a forest house)\r\n#         nature=none     leave out the blueprint's own trees, stones and bushes\r\n#         (crop keeps whole buildings: those whose centre lies within the distance)\r\n#   trader ; trader ; inside | front\r\n#       inside = on a floor 5+ m in from the entrance, facing it; front = step m out from the entrance\r\n#       (the entrance is the building's outer door, or its outermost stairs when it has no door)\r\n#   trader ; trader ; seat ; prefab\r\n#       seated on that seat piece of the building (a chair, a bench, piece_bathtub), with its animation\r\n#       optional: ; x ; z  (the seat of that prefab nearest to it) and ; pull=0.4 (the seat moved back first)\r\n#   decor ; trader ; prefab ; x ; z ; rotY [; scale]\r\n#       an extra piece (a rock, a bush, a tree) on the camp ground, in the blueprint file's coordinates\r\n#   caravan ; trader ; file ; x ; y ; z ; rotY      or      caravan ; trader ; x ; z ; rotY\r\n#       where the trader's Lox caravan stands: it camp caravan (stand there, look\r\n#       where its head should point); file = blueprint coordinates, else the camp's own frame\r\n#   board ; trader ; file ; x ; y ; z ; rotY\r\n#       exact board spot in file coordinates (it camp board: stand there, look where readers will stand)\r\n#   trader ; trader ; file ; x ; y ; z ; rotY\r\n#       exact spot in the blueprint file's coordinates, the same in every world: stand there and\r\n#       type  it camp trader  (it camp drop  leaves out the building you stand next to)\r\n#   trader ; trader ; x ; y ; z ; rotY\r\n#       exact spot; y = height above the camp ground, or auto = on the floor found there\r\n#   board ; trader ; door\r\n#       beside the path in front of the entrance, facing out\r\n#   board ; trader ; near\r\n#       beside the door nearest to the trader (a trader standing in a village square)\r\n#   altitude ; trader ; min ; max\r\n#       height above the water where the camp may be generated (e.g. low / high mountain slopes)\r\n#   area ; trader ; edge | median | everywhere\r\n#       where in its biome the camp may be generated (edge = the border of the biome)\r\n#   board ; trader ; x ; z ; rotY\r\n#       exact spot (default without a board line: in front of the trader)\r\n#   skip ; trader ; prefab, prefab, ...\r\n#       blueprint pieces left out of this trader's buildings (e.g. a stone floor: dirt instead)\r\n#\r\n# Buildings are local visuals: nothing is saved into the world, they cannot be damaged, built on\r\n# or looted, and doors are left out so doorways stay open. Terrain levelling, the no-build area and\r\n# the camp size apply to camps generated after the change (a new world shows everything).\r\n# Preview anywhere:  it blueprint build <name>     Rebuild camps after editing:  it camps refresh\r\n# Lines starting with # are ignored. Decimal separator: dot or comma.\r\n\r\n\r\n# Current saved positions; moved together with their original houses.\r\nbuilding ; midka ; meadows-home ; auto ; auto ; 0 ; 4 ; step=5\r\ntrader   ; midka ; inside\r\nboard    ; midka ; door\r\ncaravan  ; midka ; file ; 3.61 ; 0 ; -5.64 ; 286.55\r\nskip     ; midka ; piece_chest_wood, piece_xmastree\r\nbuilding ; troldad ; arty-mtippi ; auto ; auto ; 0 ; 3 ; step=5.5 ; side=2.5\r\ntrader   ; troldad ; front\r\nboard    ; troldad ; file ; 9.13 ; 0 ; 15.34 ; 20.9\r\ncaravan  ; troldad ; file ; 16.94 ; 0 ; 6.35 ; 23.19\r\nbuilding ; encek ; death-mountain ; auto ; auto ; water ; none ; base=4 ; entrance=-9.5 5 ; step=3 ; side=2.5 ; board=2 6\r\ntrader   ; encek ; file ; -51.09 ; 21.67 ; 10.18 ; 296.19 ; base=front\r\nboard    ; encek ; file ; -8.08 ; 2.74 ; -13.25 ; 124.84\r\ncaravan  ; encek ; file ; -3.12 ; 3.75 ; 7.81 ; 160.39\r\naltitude ; encek ; 0.5 ; 3.5\r\narea     ; encek ; edge\r\nbuilding ; hrothgar ; forteca ; auto ; auto ; 0 ; 3 ; base=6.5 ; cut=5 ; foundation ; entrance=28.1 26.1 -1 0 ; step=6 ; side=2.5 ; board=10.5 3\r\ntrader   ; hrothgar ; file ; 30.95 ; 6.61 ; 26.13 ; 266.5\r\nboard    ; hrothgar ; file ; 26.18 ; 6.5 ; 14.87 ; 269.5\r\ncaravan  ; hrothgar ; file ; 23.06 ; 6.5 ; 38.3 ; 222.1\r\naltitude ; hrothgar ; 60 ; 100\r\nbuilding ; ylva_frost ; mountainfob ; auto ; auto ; 0 ; 3 ; step=5\r\ntrader   ; ylva_frost ; inside\r\nboard    ; ylva_frost ; door\r\nskip     ; ylva_frost ; piece_chest_wood, piece_chest_barrel\r\naltitude ; ylva_frost ; 110 ; 165\r\nbuilding ; bjarki_goldtooth ; fantasyhouse ; 1.1 ; -1.35 ; 0 ; 4\r\ntrader   ; bjarki_goldtooth ; seat ; piece_chair03 ; -16.95 ; 0.05 ; pull=0.4\r\nboard    ; bjarki_goldtooth ; file ; -1.17 ; 0 ; 9.42 ; 134.45\r\ncaravan  ; bjarki_goldtooth ; file ; -3.3 ; 0 ; -12.23 ; 68.75\r\nbuilding ; ragnar_turnipson ; plains-house ; auto ; auto ; 0 ; 4 ; step=5\r\ntrader   ; ragnar_turnipson ; seat ; piece_bathtub\r\nboard    ; ragnar_turnipson ; file ; 6.83 ; 0 ; -0.58 ; 315.55\r\ncaravan  ; ragnar_turnipson ; file ; 13.48 ; 0 ; 6.83 ; 245.55\r\nwagon    ; midka ; file ; -1.95 ; 0 ; 15.89 ; 188.35\r\nwagon    ; troldad ; file ; 15.11 ; 0.11 ; -3.58 ; 2.85\r\nwagon    ; bjarki_goldtooth ; file ; -9.91 ; 0 ; -18.12 ; 38.95\r\nwagon    ; ragnar_turnipson ; file ; 27.62 ; 0 ; 6.96 ; 283.8\r\nwagon    ; ylva_frost ; file ; -18.93 ; 0 ; -3.3 ; 131.1\r\nwagon    ; hrothgar ; file ; 17.45 ; 6.5 ; 16.07 ; 312.15\r\nskip ; hrothgar ; rune_floor_bal, stone_floor_triangle_bal, stone_platform_bal, vigvisir_floor_bal\r\nbuilding ; rudy_warg ; gumdrop-v2 ; auto ; auto ; 0 ; 8 ; foundation ; step=6\r\ntrader ; rudy_warg ; file ; -0.78 ; 4.22 ; 14.28 ; 187.35 ; base=front\r\nboard ; rudy_warg ; file ; -6.42 ; 0 ; -1.99 ; 214.45\r\nskip ; rudy_warg ; piece_chest_wood, piece_chest_barrel\r\nbuilding ; grelka ; sorcerer-tower ; auto ; auto ; 0 ; 4 ; foundation ; step=5\r\ntrader ; grelka ; file ; 0 ; 0.89 ; -1.35 ; 31.79\r\nboard ; grelka ; file ; 8.24 ; 0 ; 0.52 ; 43.39\r\nwagon ; grelka ; file ; -7.64 ; 0 ; 5.82 ; 70.84\r\ncaravan ; grelka ; file ; -8.39 ; 0 ; 12.42 ; 103.69\r\nwagon ; rudy_warg ; file ; 10.43 ; 0 ; -1.06 ; 241.15\r\ncaravan ; rudy_warg ; file ; -11.81 ; 0 ; 4.72 ; 175.95\r\n# camps coastal revision 20260929\r\nbuilding ; grimvald ; small-lighthouse ; 0 ; 0 ; water ; none ; entrance=3.15 -1.28 0.924 -0.383 ; step=3\r\ntrader ; grimvald ; file ; 0.89 ; 0.46 ; 1.24 ; 150.11 ; base=front\r\nboard ; grimvald ; file ; 0.23 ; -0.49 ; -6.03 ; 140.56\r\ncaravan ; grimvald ; file ; 4.85 ; -0.32 ; 5.34 ; 153.91\r\naltitude ; grimvald ; 1 ; 3\r\nbuilding ; cmok ; gjall-hunter-keep ; 0 ; 0 ; 0 ; 4 ; base=-0.1 ; entrance=-7.9 -4.49 0.924 0.383 ; step=5\r\ntrader ; cmok ; file ; -14.4 ; 11.29 ; -5.84 ; 258.69 ; base=front\r\nboard ; cmok ; door\r\nbuilding ; spalony_zenek ; ashen-spire ; 0 ; 0 ; 0 ; 4 ; base=-1.5 ; entrance=-12.6 5.5 -0.924 0.383 ; step=5\r\ntrader ; spalony_zenek ; inside\r\nboard ; spalony_zenek ; file ; -8.18 ; -2.29 ; 9.03 ; 325.41\r\ncaravan ; spalony_zenek ; file ; -13.68 ; -2.5 ; -5.01 ; 341.31\r\nbuilding ; skjold_cinderborn ; barber-shop ; 0 ; 0 ; 0 ; 4 ; base=-0.5 ; entrance=-0.33 -0.47 0.707 0.707\r\ntrader ; skjold_cinderborn ; file ; -7.12 ; 10.93 ; -3.98 ; 183.1 ; base=front\r\nboard ; skjold_cinderborn ; file ; 3 ; -0.5 ; -2 ; 45\r\ncaravan ; skjold_cinderborn ; file ; -9.46 ; -0.5 ; 4.09 ; 109.6\r\nskip ; skjold_cinderborn ; piece_barber, wood_floor, fire_pit_iron\r\nbuilding ; mokra_dzika ; home-on-stilts-dock ; 0 ; 0 ; 0 ; none ; base=0.8 ; entrance=6 0 0 -1\r\ntrader ; mokra_dzika ; seat ; piece_throne01\r\nboard ; mokra_dzika ; file ; 6.28 ; 1.05 ; -2.48 ; 151.3\r\ncaravan ; mokra_dzika ; file ; 20.77 ; 1.05 ; 3.36 ; 231.6\r\n# camps land-and-cellar revision 20260930\r\n# camps mokra-water revision 20260930\r\n");
			}
			if (!File.Exists(NoticeBoardConfig.FilePath))
			{
				File.WriteAllText(NoticeBoardConfig.FilePath, "# ImmersiveTrader - notice boards next to the traders (template to paste into)\r\n# format 9\r\n#\r\n# Each [Biome] section builds the board of every trader in that biome from vanilla prefabs.\r\n# One line per part:   prefab ; x ; y ; z ; rotY ; scale\r\n#   prefab = a prefab name, or several separated by | (the first one this game knows is used)\r\n#   x, z   = where the CENTRE of the part goes (x = right, z = towards the reader), metres\r\n#   y      = where the BOTTOM of the part goes (0 = standing on the ground at that spot)\r\n#   rotY   = rotation in degrees\r\n#   scale  = 1.2 (whole part) or 1x1.35x1 (width x height x depth of the prefab);\r\n#            a value ending in m is a size in metres: 1x3.4mx1 = exactly 3.4 m tall\r\n# Bushes and small trees round a board are not listed here: they are those of the biome the board stands on.\r\n# The trader's contracts are pinned automatically onto the front of the board inside the\r\n# [Placement] notes area; the header text is written onto the part at the header point.\r\n# A camp can move its board with a board line in ImmersiveTrader-camps.cfg.\r\n# Find prefab names in the game console (F5):   it board prefabs darkwood\r\n# Apply changes: restart the game.\r\n# Lines starting with # are ignored. Decimal separator: dot or comma.\r\n\r\n[Placement]\r\n# where the board stands in every trader camp: offset ; x ; y ; z ; rotY  (relative to the trader)\r\noffset ; -0.5 ; 0 ; 3.6 ; 180\r\n# notes area on the board face: notes ; centre x ; centre y ; width ; height\r\nnotes  ; 0 ; 2.05 ; 3.1 ; 2.0\r\n# carved header: header ; centre x ; centre y ; text\r\nheader ; 0 ; 4.13 ; Board\r\n\r\n[Meadows]\r\n# posts, two-plank board in a frame, thatch ridge roof, header sign, explorer table 1 m in front\r\nwood_pole2       ; -1.75 ; 0    ; 0     ; 0 ; 1x3.4mx1\r\nwood_pole2       ;  1.75 ; 0    ; 0     ; 0 ; 1x3.4mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_beam        ;  0    ; 3.2  ; 0.08  ; 0 ; 3.7mx1x1\r\nwood_beam        ;  0    ; 0.85 ; 0.08  ; 0 ; 3.7mx1x1\r\nwood_roof_top    ;  0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n\r\n[Black Forest]\r\n# stone base, core-wood posts and vines\r\n# lower ; m = the board stands that much lower: every part with y above 0, the notes and the header\r\nlower ; 0.5\r\nstone_wall_1x1   ; -1.75 ; 0    ; 0     ; 0 ; 0.55mx0.45mx0.55m\r\nstone_wall_1x1   ;  1.75 ; 0    ; 0     ; 0 ; 0.55mx0.45mx0.55m\r\nstone_wall_1x1   ;  0    ; 0    ; -0.05 ; 0 ; 3.0mx0.35mx0.45m\r\nwood_pole_log    ; -1.75 ; 0.4  ; 0     ; 0 ; 1x3.0mx1\r\nwood_pole_log    ;  1.75 ; 0.4  ; 0     ; 0 ; 1x3.0mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_beam        ;  0    ; 3.2  ; 0.08  ; 0 ; 3.7mx1x1\r\nwood_beam        ;  0    ; 0.85 ; 0.08  ; 0 ; 3.7mx1x1\r\nwood_roof_top    ;  0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nvines            ; -1.7  ; 0.4  ; 0.15  ; 0 ; 0.9mx2.8mx1\r\nvines            ;  1.7  ; 0.4  ; 0.15  ; 0 ; 0.9mx2.8mx1\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n\r\n[Swamp]\r\n# iron-bound frame from here on, darker roof, swamp overgrowth\r\nwoodiron_pole    ; -1.75 ; 0    ; 0     ; 0 ; 1x3.4mx1\r\nwoodiron_pole    ;  1.75 ; 0    ; 0     ; 0 ; 1x3.4mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwoodiron_beam    ;  0    ; 3.2  ; 0.08  ; 0 ; 3.7mx1x1\r\nwoodiron_beam    ;  0    ; 0.85 ; 0.08  ; 0 ; 3.7mx1x1\r\ndarkwood_roof_top ; 0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nvines            ; -1.7  ; 0    ; 0.15  ; 0 ; 0.9mx3.0mx1\r\nvines            ;  1.7  ; 0    ; 0.15  ; 0 ; 0.9mx3.0mx1\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n\r\n[Mountains]\r\n# stone feet around log posts standing on the ground (each part follows the ground under it), log beams,\r\n# side braces 1 m further out and 1 m lower, each on its own stone block\r\nstone_wall_1x1   ; -1.75 ; 0    ; 0     ; 0 ; 0.6mx0.45mx0.6m\r\nstone_wall_1x1   ;  1.75 ; 0    ; 0     ; 0 ; 0.6mx0.45mx0.6m\r\nwood_pole_log ; -1.75 ; 0 ; 0 ; 0 ; 1x3.4mx1\r\nwood_pole_log ;  1.75 ; 0 ; 0 ; 0 ; 1x3.4mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_log_4x0.5|wood_beam ; 0 ; 3.2  ; 0.08 ; 0 ; 3.8mx0.35mx1\r\nwood_wall_log_4x0.5|wood_beam ; 0 ; 0.8  ; 0.08 ; 0 ; 3.8mx0.35mx1\r\nwood_log_45|wood_beam_45 ; -3.25 ; -0.6 ; 0 ; 0   ; 1\r\nwood_log_45|wood_beam_45 ;  3.25 ; -0.6 ; 0 ; 180 ; 1\r\nstone_wall_1x1   ; -4.0  ; 0    ; 0     ; 0 ; 0.7mx0.45mx0.7m\r\nstone_wall_1x1   ;  4.0  ; 0    ; 0     ; 0 ; 0.7mx0.45mx0.7m\r\ndarkwood_roof_top ; 0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n\r\n[Plains]\r\nwoodiron_pole    ; -1.75 ; 0    ; 0     ; 0 ; 1x3.4mx1\r\nwoodiron_pole    ;  1.75 ; 0    ; 0     ; 0 ; 1x3.4mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwoodiron_beam    ;  0    ; 3.2  ; 0.08  ; 0 ; 3.7mx1x1\r\nwoodiron_beam    ;  0    ; 0.85 ; 0.08  ; 0 ; 3.7mx1x1\r\nwood_roof_top    ;  0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n\r\n[Mistlands]\r\n# iron-bound wood frame like the Plains board\r\nstone_wall_1x1   ; -1.75 ; 0    ; 0     ; 0 ; 0.6mx0.45mx0.6m\r\nstone_wall_1x1   ;  1.75 ; 0    ; 0     ; 0 ; 0.6mx0.45mx0.6m\r\nwoodiron_pole ; -1.75 ; 0.4 ; 0 ; 0 ; 1x3.0mx1\r\nwoodiron_pole ;  1.75 ; 0.4 ; 0 ; 0 ; 1x3.0mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwoodiron_beam ; 0 ; 3.2  ; 0.08 ; 0 ; 3.7mx1x1\r\nwoodiron_beam ; 0 ; 0.85 ; 0.08 ; 0 ; 3.7mx1x1\r\ndarkwood_roof_top ; 0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n\r\n[Ashlands]\r\nstone_wall_1x1   ; -1.75 ; 0    ; 0     ; 0 ; 0.6mx0.45mx0.6m\r\nstone_wall_1x1   ;  1.75 ; 0    ; 0     ; 0 ; 0.6mx0.45mx0.6m\r\nwoodiron_pole ; -1.75 ; 0.4 ; 0 ; 0 ; 1x3.0mx1\r\nwoodiron_pole ;  1.75 ; 0.4 ; 0 ; 0 ; 1x3.0mx1\r\nwood_wall_half   ;  0    ; 0.95 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwood_wall_half   ;  0    ; 2.05 ; -0.04 ; 0 ; 3.3mx1.1mx1\r\nwoodiron_beam ; 0 ; 3.2  ; 0.08 ; 0 ; 3.7mx1x1\r\nwoodiron_beam ; 0 ; 0.85 ; 0.08 ; 0 ; 3.7mx1x1\r\ndarkwood_roof_top ; 0    ; 3.32 ; 0     ; 0 ; 3.9mx0.6mx1.4m\r\nsign             ;  0    ; 3.92 ; 0     ; 0 ; 1.5mx0.42mx1\r\npiece_cartographytable ; 0 ; 0 ; 1.7  ; 0 ; 1\r\n");
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("The host's camp/board layout files could not be written: " + ex.Message);
		}
	}

	private static IEnumerator ClientLayoutCheck(long sender, ZPackage package)
	{
		if (!IsTrustedServerSender(sender) || package.ReadByte() != 1)
		{
			yield break;
		}
		if (package.ReadBool())
		{
			Plugin.Log.LogDebug("Camp and board layout matches the host.");
			yield break;
		}
		string text = package.ReadString();
		string text2 = package.ReadString();
		if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(text2))
		{
			Plugin.Log.LogWarning("Host camp/board layout is unavailable; cannot synchronize this client.");
			yield break;
		}
		try
		{
			// The server's layout is session state. Neither local files nor
			// their persistent mirrors are destinations for received data.
			CampBlueprintConfig.ServerLayout = text;
			NoticeBoardConfig.ServerLayout = text2;
			TraderCampBlueprint.RebuildAll();
			TraderNoticeBoard.RebuildAll();
			Plugin.Log.LogInfo("Camp and board layout synchronized from the host and rebuilt.");
			Player.m_localPlayer?.Message(MessageHud.MessageType.Center, Tr.T("ImmersiveTrader: camp layout synchronized with the server."));
		}
		catch (Exception arg)
		{
			Plugin.Log.LogError($"Could not synchronize host camp layout: {arg}");
			Player.m_localPlayer?.Message(MessageHud.MessageType.Center, Tr.T("ImmersiveTrader: camp sync failed; check the log."));
		}
		yield return null;
	}

	internal static void RequestTraderLocations()
	{
		if (_traderLocations != null && !(ZNet.instance == null) && !ZNet.instance.IsServer())
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)0);
			SendServer(_traderLocations, zPackage);
		}
	}

	private static IEnumerator ServerTraderLocations(long sender, ZPackage package)
	{
		if (!IsServerAuthority || package.ReadByte() != 0)
		{
			yield break;
		}
		Dictionary<string, Vector3> dictionary = TraderLocationDirectory.FromWorld();
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)1);
		zPackage.Write(dictionary.Count);
		foreach (KeyValuePair<string, Vector3> item in dictionary)
		{
			zPackage.Write(item.Key);
			zPackage.Write(item.Value);
		}
		_traderLocations?.SendPackage(sender, zPackage);
		yield return null;
	}

	private static IEnumerator ClientTraderLocations(long sender, ZPackage package)
	{
		if (IsTrustedServerSender(sender) && package.ReadByte() == 1)
		{
			int num = package.ReadInt();
			Dictionary<string, Vector3> dictionary = new Dictionary<string, Vector3>(StringComparer.OrdinalIgnoreCase);
			for (int i = 0; i < num; i++)
			{
				string key = package.ReadString();
				dictionary[key] = package.ReadVector3();
			}
			TraderLocationDirectory.SetFromServer(dictionary);
			Plugin.Log.LogDebug($"Trader locations received from the server: {num}.");
			yield return null;
		}
	}

	private static void RegisterMieteg()
	{
		_mietegState = NetworkManager.Instance.AddRPC("MietegState", ServerMietegState, ClientMietegState);
		_mietegDelivery = NetworkManager.Instance.AddRPC("MietegDelivery", ServerMietegDelivery, ClientMietegDelivery);
	}

	internal static void RequestMietegState()
	{
		if (_mietegState != null && !(ZNet.instance == null) && !ZNet.instance.IsServer())
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)0);
			SendServer(_mietegState, zPackage);
		}
	}

	internal static void BroadcastMietegState(LegendaryMietegSchedule.State? state)
	{
		if (_mietegState == null || !IsServerAuthority || ZNet.instance == null)
		{
			return;
		}
		foreach (ZNetPeer peer in ZNet.instance.GetPeers())
		{
			if (peer != null && peer.m_uid != 0L)
			{
				_mietegState.SendPackage(peer.m_uid, StatePackage(state));
			}
		}
	}

	private static ZPackage StatePackage(LegendaryMietegSchedule.State? state)
	{
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)1);
		LegendaryMietegSchedule.Write(zPackage, state);
		return zPackage;
	}

	private static IEnumerator ServerMietegState(long sender, ZPackage package)
	{
		if (IsServerAuthority && package.ReadByte() == 0)
		{
			_mietegState?.SendPackage(sender, StatePackage(LegendaryMietegSchedule.ServerState()));
			yield return null;
		}
	}

	private static IEnumerator ClientMietegState(long sender, ZPackage package)
	{
		if (IsTrustedServerSender(sender) && package.ReadByte() == 1)
		{
			LegendaryMietegSchedule.ApplyClientState(LegendaryMietegSchedule.Read(package));
			yield return null;
		}
	}

	internal static bool RequestMietegDelivery(Player player, InventoryTreasureService.CarriedTreasure carried)
	{
		if (_mietegDelivery == null || ZNet.instance == null || ZNet.instance.IsServer())
		{
			return false;
		}
		string authorityToken = TreasureMetadata.GetAuthorityToken(carried.Item);
		if (string.IsNullOrEmpty(authorityToken))
		{
			player.Message(MessageHud.MessageType.Center, Tr.T("???: This shipment is not registered."));
			return true;
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)0);
		zPackage.Write(player.GetPlayerID());
		zPackage.Write(authorityToken);
		zPackage.Write(carried.SourceTraderId);
		zPackage.Write(carried.TreasureId);
		if (!SendServer(_mietegDelivery, zPackage))
		{
			player.Message(MessageHud.MessageType.Center, Tr.T("???: The road to the server is closed."));
		}
		return true;
	}

	private static IEnumerator ServerMietegDelivery(long sender, ZPackage package)
	{
		if (!ReadyToTrade(sender)) yield break;
		switch (package.ReadByte())
		{
		case 1:
		{
			long playerId = package.ReadLong();
			string id = package.ReadString();
			string text5 = package.ReadString();
			string text6 = package.ReadString();
			string text7 = package.ReadString();
			bool flag2 = package.ReadBool();
			RemotePlayer remotePlayer = FindAuthorizedPlayer(sender, playerId);
			if (remotePlayer != null && MultiplayerTransactionLedger.Consume(sender, remotePlayer, id, "mieteg-delivery", text5))
			{
				TxLog("commit", sender, "mieteg-delivery", text6 + "|" + text7, flag2);
				if (flag2 && MultiplayerIssuedLedger.Consume(remotePlayer, text5, "cargo", text6, text7))
				{
					PushReputation(sender, playerId, text6, TraderReputation.Add(remotePlayer, text6, 10));
					PushReputation(sender, playerId, "legendary_mieteg", TraderReputation.Add(remotePlayer, "legendary_mieteg", 4));
				}
			}
			break;
		}
		case 0:
		{
			long num = package.ReadLong();
			string text = package.ReadString();
			string sourceTrader = package.ReadString();
			string text2 = package.ReadString();
			RemotePlayer requested = FindAuthorizedPlayer(sender, num);
			string text3 = string.Empty;
			List<LegendaryCargo.Payment> list = new List<LegendaryCargo.Payment>();
			TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == sourceTrader);
			LegendaryMietegSchedule.State state;
			string context;
			Vector3 position;
			if (requested == null)
			{
				text3 = Tr.T("Who are you?");
			}
			else if (!LegendaryMietegSchedule.TryGetActive(out state) || !LegendaryMietegSchedule.IsActiveNear(requested.Position, 25f))
			{
				text3 = Tr.T("Not here. Not now.");
			}
			else if (traderDefinition == null || TreasureRegistry.GetOwnerTraderId(text2) != sourceTrader || !MultiplayerIssuedLedger.IsValid(requested, text, "cargo", sourceTrader, text2) || !MultiplayerIssuedLedger.TryGetContext(requested, text, "cargo", sourceTrader, text2, out context) || !LegendaryCargo.TryParseOrigin(context, out position))
			{
				text3 = Tr.T("These papers are false.");
			}
			else
			{
				list = LegendaryCargo.BuildPlan((TraderDefinition t) => ProgressionGate.CanAccessTrader(requested.PlayerId, t), text2, sourceTrader, traderDefinition.BiomeTier, position, state.Position);
				if (list.Count == 0)
				{
					text3 = Tr.T("Nothing I hold is meant for you yet. Return when you are stronger.");
				}
			}
			bool flag = text3.Length == 0;
			string text4 = (flag ? MultiplayerTransactionLedger.Authorize(sender, requested, "mieteg-delivery", text) : string.Empty);
			if (flag && string.IsNullOrEmpty(text4))
			{
				flag = false;
				text3 = Tr.T("Too many deals at once.");
			}
			TxLog("authorize", sender, "mieteg-delivery", sourceTrader + "|" + text2 + (flag ? "" : (" refused: " + text3)), flag);
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)0);
			zPackage.Write(flag);
			zPackage.Write(num);
			zPackage.Write(text4);
			zPackage.Write(text);
			zPackage.Write(sourceTrader);
			zPackage.Write(text2);
			zPackage.Write(text3);
			zPackage.Write(list.Count);
			foreach (LegendaryCargo.Payment item in list)
			{
				zPackage.Write(item.Prefab);
				zPackage.Write(item.Amount);
			}
			_mietegDelivery?.SendPackage(sender, zPackage);
			yield return null;
			break;
		}
		}
	}

	private static IEnumerator ClientMietegDelivery(long sender, ZPackage package)
	{
		if (!IsTrustedServerSender(sender) || package.ReadByte() != 0)
		{
			yield break;
		}
		bool flag = package.ReadBool();
		long num = package.ReadLong();
		string data = package.ReadString();
		string token = package.ReadString();
		string text = package.ReadString();
		string text2 = package.ReadString();
		string text3 = package.ReadString();
		int num2 = package.ReadInt();
		List<LegendaryCargo.Payment> list = new List<LegendaryCargo.Payment>(num2);
		for (int i = 0; i < num2; i++)
		{
			list.Add(new LegendaryCargo.Payment(package.ReadString(), package.ReadInt()));
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.GetPlayerID() != num)
		{
			yield break;
		}
		if (!flag)
		{
			localPlayer.Message(MessageHud.MessageType.Center, "???: " + text3);
			yield break;
		}
		bool flag2 = false;
		float xp = 0f;
		ItemDrop.ItemData itemData = localPlayer.GetInventory().GetAllItems().FirstOrDefault((ItemDrop.ItemData item) => TreasureMetadata.GetAuthorityToken(item) == token);
		bool flag3 = false;
		float x = 0f;
		float z = 0f;
		if (itemData != null)
		{
			flag3 = TreasureMetadata.TryGetSourcePosition(itemData, out x, out z);
		}
		string failure;
		if (itemData == null)
		{
			localPlayer.Message(MessageHud.MessageType.Center, Tr.T("???: Where is the shipment?"));
		}
		else if (!LegendaryCargo.Pay(localPlayer, itemData, list, out failure))
		{
			localPlayer.Message(MessageHud.MessageType.Center, "???: " + failure);
		}
		else
		{
			flag2 = true;
			TraderTally.Add(localPlayer, "cargo", text);
			TraderTally.Add(localPlayer, "cargo", "legendary_mieteg");
			if (flag3 && PovXp.Active && LegendaryMietegSchedule.TryGetActive(out LegendaryMietegSchedule.State state))
			{
				xp = PovXp.Pay(PovXp.CargoPercent(10, LegendaryCargo.Route(new Vector3(x, 0f, z), state.Position)), travelling: true, text2);
			}
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write((byte)1);
		zPackage.Write(num);
		zPackage.Write(data);
		zPackage.Write(token);
		zPackage.Write(text);
		zPackage.Write(text2);
		zPackage.Write(flag2);
		SendServer(_mietegDelivery, zPackage);
		if (flag2)
		{
			TryGetCachedReputation(localPlayer, "legendary_mieteg", out var value);
			LegendaryCargo.ShowPaid(localPlayer, list, value + 4, xp);
		}
		yield return null;
	}

	private static void RegisterOrders()
	{
		_orders = NetworkManager.Instance.AddRPC("IssuedOrders", ServerOrders, ClientOrders);
	}

	internal static void RequestOrders(Player player)
	{
		if (_orders != null && !IsServerAuthority)
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)0);
			zPackage.Write(player.GetPlayerID());
			SendServer(_orders, zPackage);
		}
	}

	internal static void ReportOrderLost(string token, string kind)
	{
		if (!string.IsNullOrEmpty(token))
		{
			if (IsServerAuthority)
			{
				MultiplayerIssuedLedger.Lose(token, kind);
			}
			else if (_orders != null)
			{
				ZPackage zPackage = new ZPackage();
				zPackage.Write((byte)2);
				zPackage.Write(token);
				zPackage.Write(kind);
				SendServer(_orders, zPackage);
			}
		}
	}

	private static IEnumerator ServerOrders(long sender, ZPackage p)
	{
		if (!IsServerAuthority)
		{
			yield break;
		}
		switch (p.ReadByte())
		{
		case 0:
		{
			long num = p.ReadLong();
			if (FindAuthorizedPlayer(sender, num) == null)
			{
				yield break;
			}
			IReadOnlyList<MultiplayerIssuedLedger.Order> readOnlyList = MultiplayerIssuedLedger.ActiveOrders(num);
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)1);
			zPackage.Write(num);
			zPackage.Write(readOnlyList.Count);
			foreach (MultiplayerIssuedLedger.Order item in readOnlyList)
			{
				zPackage.Write(item.Token);
				zPackage.Write(item.Kind);
				zPackage.Write(item.Trader);
				zPackage.Write(item.Subject);
				zPackage.Write(item.IssuedAt);
				zPackage.Write(item.Progress);
				zPackage.Write(item.Required);
			}
			zPackage.Write(WorldTag.Server() ?? string.Empty);
			_orders?.SendPackage(sender, zPackage);
			break;
		}
		case 2:
		{
			string token = p.ReadString();
			string text = p.ReadString();
			if (ZNet.instance.GetPeer(sender) != null && (text == "contract" || text == "cargo"))
			{
				MultiplayerIssuedLedger.Lose(token, text);
			}
			break;
		}
		}
		yield return null;
	}

	private static IEnumerator ClientOrders(long sender, ZPackage p)
	{
		if (!IsTrustedServerSender(sender) || p.ReadByte() != 1)
		{
			yield break;
		}
		long num = p.ReadLong();
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.GetPlayerID() != num)
		{
			yield break;
		}
		int num2 = p.ReadInt();
		if (num2 >= 0 && num2 <= 512)
		{
			List<MultiplayerIssuedLedger.Order> list = new List<MultiplayerIssuedLedger.Order>(num2);
			for (int i = 0; i < num2; i++)
			{
				list.Add(new MultiplayerIssuedLedger.Order(p.ReadString(), p.ReadString(), p.ReadString(), p.ReadString(), p.ReadDouble(), p.ReadInt(), p.ReadInt()));
			}
			if (p.GetPos() < p.Size())
			{
				WorldTag.SetClient(p.ReadString());
			}
			OrderBook.Replace(list, (ZNet.instance != null) ? ZNet.instance.GetTimeSeconds() : 0.0);
			ContractExpiry.Soon();
			yield return null;
		}
	}

	internal static string[] ReportedOrderTokens(Player? player)
	{
		if (player == null)
		{
			return Array.Empty<string>();
		}
		HashSet<string> hashSet = new HashSet<string>(OwnedContractTokens(player));
		foreach (ItemDrop.ItemData allItem in player.GetInventory().GetAllItems())
		{
			if (ItemOwnership.IsContractOwner(allItem, player) && InventoryTreasureService.TryGetTreasureId(allItem, out string _))
			{
				string authorityToken = TreasureMetadata.GetAuthorityToken(allItem);
				if (!string.IsNullOrEmpty(authorityToken))
				{
					hashSet.Add(authorityToken);
				}
			}
		}
		return hashSet.OrderBy((string t) => t, StringComparer.Ordinal).ToArray();
	}

	internal static HashSet<string> CarriedOrderTokens(Player player)
	{
		HashSet<string> hashSet = new HashSet<string>();
		foreach (ItemDrop.ItemData allItem in player.GetInventory().GetAllItems())
		{
			if (ItemOwnership.IsContractOwner(allItem, player))
			{
				string text = (ContractMetadata.TryRead(allItem, out string _, out string _, out int _) ? ContractMetadata.GetAuthorityToken(allItem) : TreasureMetadata.GetAuthorityToken(allItem));
				if (!string.IsNullOrEmpty(text))
				{
					hashSet.Add(text);
				}
			}
		}
		return hashSet;
	}

	private static void EnsurePassportTicker()
	{
		if (!(_passportTicker != null))
		{
			GameObject gameObject = new GameObject("IT passports");
			UnityEngine.Object.DontDestroyOnLoad(gameObject);
			_passportTicker = gameObject.AddComponent<PassportTicker>();
		}
	}

	private static void PushPassportIfChanged(long peer, long playerId, bool force = false)
	{
		if (_reputation == null || !IsServerAuthority)
		{
			return;
		}
		int num = TraderReputation.Version(playerId);
		(long, long) key = (peer, playerId);
		if (!force && PassportSent.TryGetValue(key, out var value) && value == num)
		{
			return;
		}
		string text = PassportService.Issue(playerId);
		if (text != null)
		{
			if (PassportSent.Count > 400)
			{
				PassportSent.Clear();
			}
			PassportSent[key] = num;
			ZPackage zPackage = new ZPackage();
			zPackage.Write((byte)2);
			zPackage.Write(playerId);
			zPackage.Write(text);
			_reputation.SendPackage(peer, zPackage);
		}
	}

	private static void ServerPassportClaim(long sender, ZPackage package)
	{
		float unscaledTime = Time.unscaledTime;
		if (PassportClaimAt.TryGetValue(sender, out var value) && unscaledTime - value < 2f)
		{
			return;
		}
		if (PassportClaimAt.Count > 200)
		{
			PassportClaimAt.Clear();
		}
		PassportClaimAt[sender] = unscaledTime;
		long num = package.ReadLong();
		int num2 = package.ReadInt();
		if (num2 < 0 || num2 > 40)
		{
			return;
		}
		List<string> list = new List<string>(num2);
		for (int i = 0; i < num2; i++)
		{
			string text = package.ReadString();
			if (text.Length <= 4000)
			{
				list.Add(text);
			}
		}
		if (FindAuthorizedPlayer(sender, num) == null)
		{
			return;
		}
		PassportService.ClaimResult claimResult = PassportService.Process(num, list);
		if (claimResult.Deferred)
		{
			return;
		}
		foreach (var item in claimResult.Changed)
		{
			PushReputation(sender, num, item.Trader, item.After);
		}
		PushPassportIfChanged(sender, num, claimResult.Changed.Count == 0);
		Plugin.Log.LogInfo($"Passports: player {num} showed {claimResult.Seen} passport(s): {claimResult.ViaSecret} signed by this server, {claimResult.ViaWorld} by the world signature (recovery), {claimResult.Rejected} not valid or not theirs; {claimResult.Changed.Count} reputation(s) raised.");
	}

	private static void ClientPassportPush(ZPackage package)
	{
		long num = package.ReadLong();
		string blob = package.ReadString();
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null) && localPlayer.GetPlayerID() == num)
		{
			PassportStore.Store(localPlayer, blob);
			_passportAcked = true;
		}
	}

	private static void StartPassportClaim()
	{
		_passportClaimFor = ZNet.instance;
		_passportAcked = false;
		_passportAttempts = 0;
		EnsurePassportTicker();
	}

	private static void RegisterStock()
	{
		_enhancementStock = NetworkManager.Instance.AddRPC("EnhancementStock", IgnoreStockRequest, ClientStock);
		_customStock = NetworkManager.Instance.AddRPC("CustomStock", IgnoreStockRequest, ClientCustomStock);
	}

	internal static void SendCustomStock(long target)
	{
		if (!IsServerAuthority || _customStock == null)
		{
			return;
		}
		IReadOnlyList<TraderOfferDefinition> active = CustomStock.Active;
		ZPackage zPackage = new ZPackage();
		zPackage.Write(active.Count);
		foreach (TraderOfferDefinition item in active)
		{
			zPackage.Write(item.TraderId);
			zPackage.Write(item.ItemPrefab);
			zPackage.Write(item.Price);
			zPackage.Write(item.Stack);
			zPackage.Write(item.RequiredTier);
			zPackage.Write(item.Label);
			zPackage.Write(item.RequiredReputationLevel);
		}
		IReadOnlyDictionary<string, int> active2 = CustomPrices.Active;
		zPackage.Write(active2.Count);
		foreach (KeyValuePair<string, int> item2 in active2)
		{
			zPackage.Write(item2.Key);
			zPackage.Write(item2.Value);
		}
		_customStock.SendPackage(target, zPackage);
	}

	internal static void BroadcastCustomStock()
	{
		SendCustomStock(0L);
	}

	private static IEnumerator ClientCustomStock(long sender, ZPackage package)
	{
		if (!IsTrustedServerSender(sender))
		{
			yield break;
		}
		_stockReady = false;
		int num = package.ReadInt();
		if (num < 0 || num > 1000)
		{
			yield break;
		}
		List<TraderOfferDefinition> list = new List<TraderOfferDefinition>(num);
		for (int i = 0; i < num; i++)
		{
			string traderId = package.ReadString();
			string itemPrefab = package.ReadString();
			int price = package.ReadInt();
			int stack = package.ReadInt();
			int requiredTier = package.ReadInt();
			string label = package.ReadString();
			int requiredReputationLevel = package.ReadInt();
			if (price is < 1 or > 100000 || stack is < 1 or > 999 || requiredReputationLevel is < 1 or > 5) yield break;
			list.Add(new TraderOfferDefinition(traderId, itemPrefab, price, stack, requiredTier, label, requiredReputationLevel));
		}
		// Both sections are mandatory. A truncated reply cannot replace
		// server-specific prices with the base prices.
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		if (package.Size() - package.GetPos() < sizeof(int)) yield break;
		int count = package.ReadInt();
		if (count < 0 || count > 1000) yield break;
		for (int j = 0; j < count; j++)
		{
			string key = package.ReadString();
			int price = package.ReadInt();
			if (price is < 1 or > 100000 || dictionary.ContainsKey(key)) yield break;
			dictionary.Add(key, price);
		}
		if (package.GetPos() != package.Size()) yield break;
		CustomStock.SetSynced(list);
		CustomPrices.SetSynced(dictionary);
		_stockReady = true;
	}

	[HarmonyPatch(typeof(ZNet), "OnDestroy")]
	private static class SessionEnd
	{
		private static void Prefix(ZNet __instance)
		{
			if (ReferenceEquals(__instance, _session)) EnsureSession(null);
		}
	}

	internal static void EnsureSession(ZNet? net)
	{
		// Unity destroyed objects compare equal to null. Compare references
		// so even a disconnect straight to the menu clears the old session.
		if (ReferenceEquals(_session, net)) return;
		_session = net;
		TradingPeers.Clear();
		MultiplayerTransactionLedger.ResetSession();
		_retryHandshake = 0;
		_accepted = _stockReady = false;
		_refusedBy = _adminSession = _passportClaimFor = null;
		_adminGranted = _adminKnown = _passportAcked = _reportedBlind = false;
		_passportAttempts = 0;
		_onCancellationList = null;
		_pendingCancellationList = _cancellingTrader = _reportedFor = _refusedServerVersion = string.Empty;
		ContractAnswerAt = -100f;
		CarriedContracts.Clear();
		UncreditedLogged.Clear();
		ReputationCache.Clear();
		ReputationStamp.Clear();
		AskedAt.Clear();
		CooldownCache.Clear();
		CooldownStamp.Clear();
		PassportSent.Clear();
		PassportClaimAt.Clear();
		_nextStockCheck = 0;
		_lastStockMode = null;
		EnhancementStock.ResetServerMode();
		CustomStock.ResetSynced();
		CustomPrices.ResetSynced();
		CampBlueprintConfig.ServerLayout = NoticeBoardConfig.ServerLayout = null;
		CampBlueprintConfig.Reload();
		NoticeBoardConfig.Reload();
		CampEdits.Reload();
	}

	internal static void TickStock()
	{
		EnsureSession(ZNet.instance);
		if ((!_accepted || !_stockReady) && _retryHandshake > 0 && _refusedBy == null &&
			Time.unscaledTime >= _retryHandshake && ZNet.instance != null && !ZNet.instance.IsServer() &&
			!ZNet.instance.HaveStopped && Player.m_localPlayer != null)
		{
			_retryHandshake = Time.unscaledTime + 10f;
			Plugin.Log.LogWarning(Tr.T("ImmersiveTrader network is not ready."));
			SendHandshake();
		}
		if (IsServerAuthority && !(Time.unscaledTime < _nextStockCheck))
		{
			_nextStockCheck = Time.unscaledTime + 1f;
			EnhancementStockMode value = Plugin.EnhancementOffers.Value;
			if (_lastStockMode != value)
			{
				_lastStockMode = value;
				ZPackage zPackage = new ZPackage();
				zPackage.Write((int)value);
				_enhancementStock?.SendPackage(0L, zPackage);
			}
		}
	}

	private static IEnumerator IgnoreStockRequest(long sender, ZPackage package)
	{
		yield break;
	}

	private static IEnumerator ClientStock(long sender, ZPackage package)
	{
		if (IsTrustedServerSender(sender))
		{
			EnhancementStock.SetServerMode(package.ReadInt());
		}
		yield break;
	}
}
