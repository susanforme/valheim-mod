// Adapted from Azumatt Recycle_N_Reclaim 1.4.5. See Modules.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using AllInOne.Reclaim;
using ServerSync;
using UnityEngine;
using YamlDotNet.Serialization;

namespace AllInOne;

internal static partial class ReclaimModule
{
	internal const string Resources = "AllInOne.Reclaim.Resources.";
	internal static readonly Dictionary<string, HashSet<string>> predefinedGroups = new();
	internal static Root yamlData;
	private static CustomSyncedValue<string> rules;
	private static bool rulesValid;
	private static bool refreshPanel;
	private static string rulesPath;
	private static DateTime lastWrite;
	private static float nextCheck;
	private static Player activePlayer;
	private sealed class Connection { internal int Serial; }
	private static readonly ConditionalWeakTable<ZRpc, Connection> peers = new();
	private static ZNet network;
	private static float nextPeerCheck;
	private static Action pending;
	private static int sequence;
	private static float expires;

	internal static string Localize(string key, params string[] words) =>
		Localization.instance.Localize(key, words);

	private static string ExampleRules()
	{
		using var stream = typeof(ReclaimModule).Assembly.GetManifestResourceStream(Resources + "Example.yml");
		if (stream == null) return null;
		using var reader = new StreamReader(stream);
		return string.Format(reader.ReadToEnd(),
			Loc.Comment("reclaim.example.groups"),
			Loc.Comment("reclaim.example.prefabs"),
			Loc.Comment("reclaim.example.items"),
			Loc.Comment("reclaim.example.builtins"),
			Loc.Comment("reclaim.example.materials"),
			Loc.Comment("reclaim.example.inventory"),
			Loc.Comment("reclaim.example.reclaiming"),
			Loc.Comment("reclaim.example.rates"),
			Loc.Comment("reclaim.example.containers"));
	}

	private static void BindRules()
	{
		rulesPath = Path.Combine(Path.GetDirectoryName(Settings.File.ConfigFilePath), "Anonymous.AllInOne.Reclaim.yml");
		rules = new CustomSyncedValue<string>(Settings.Sync, "Reclaim.Exclusions", "");
		rules.ValueChanged += ApplyRules;
	}

	internal static void Start(GameObject owner)
	{
		try
		{
			if (!File.Exists(rulesPath))
				File.WriteAllText(rulesPath, ExampleRules());
			ReloadRules();
		}
		catch (Exception ex)
		{
			Log.LogError(Loc.T("reclaim.rules.waiting", rulesPath, ex.Message));
		}
		if (Settings.Dedicated) return;
		HasEpicLoot = EpicLoot.IsLoaded();
		HasAuga = AugaBridge.IsLoaded();
		var texture = Disposal.LoadTextureFromResources("trashingborder.png");
		InventoryGridUpdateGuiPatch.border = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.zero);
		var button = owner.AddComponent<ContainerRecyclingButtonHolder>();
		button.OnRecycleAllTriggered += RecycleContainer;
		RecyclingTabButtonHolder = owner.AddComponent<StationRecyclingTabHolder>();
	}

	private static Root ParseRules(string content)
	{
		var result = new DeserializerBuilder().Build().Deserialize<Root>(content);
		if (result == null) throw new InvalidDataException(Loc.T("reclaim.rules.empty"));
		result.Containers ??= new Dictionary<string, Exclusions>();
		result.Groups ??= new Dictionary<string, List<string>>();
		result.Reclaiming ??= new Reclaiming();
		result.Inventory ??= new Exclusions();
		if (result.Reclaiming.RecycleRates?.Values.Any(value => float.IsInfinity(value) || float.IsNaN(value)) == true)
			throw new InvalidDataException(Loc.T("reclaim.rules.rate"));
		if (result.Groups.Values.Any(list => list == null) || result.Containers.Values.Any(entry => entry == null))
			throw new InvalidDataException(Loc.T("reclaim.rules.group"));
		return result;
	}

	private static void ReloadRules()
	{
		var stamp = File.GetLastWriteTimeUtc(rulesPath);
		var text = File.ReadAllText(rulesPath);
		ParseRules(text); // Only publish complete, valid files. A failed hot reload retains the last valid rule set.
		rules.AssignLocalValue(text);
		lastWrite = stamp;
	}

	internal static void ResetGroups()
	{
		predefinedGroups.Clear();
		ApplyRules();
	}

	private static void ApplyRules()
	{
		rulesValid = false;
		try
		{
			var updated = ParseRules(rules.Value);
			foreach (var group in predefinedGroups)
				updated.Groups[group.Key] = group.Value.ToList();
			yamlData = updated;
			rulesValid = true;
			refreshPanel = true;
		}
		catch (Exception ex)
		{
			yamlData = new Root { Groups = new(), Containers = new(), Reclaiming = new(), Inventory = new() };
			Log.LogError(Loc.T("reclaim.rules.invalid", ex.Message));
		}
	}

	private static void RecycleContainer()
	{
		var gui = InventoryGui.instance;
		if (!ContainerActive || gui == null || !gui.IsContainerOpen() || gui.m_dragItem != null) return;
		var box = gui.m_currentContainer;
		if (box == null) return;
		if (!CanWrite(box.GetInventory()))
		{
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, Localize("$allinone_reclaim_busy"));
			return;
		}
		Reclaimer.RecycleInventoryForAllRecipes(box.GetInventory(), GroupUtils.GetPrefabName(box.transform.name), Player.m_localPlayer);
	}

	internal static bool CanWrite(Inventory inventory)
	{
		if (!Available || inventory == null) return false;
		var player = Player.m_localPlayer;
		if (player.IsDead() || player.IsTeleporting()) return false;
		if (inventory == player.GetInventory()) return true;
		var gui = InventoryGui.instance;
		var box = gui != null ? gui.m_currentContainer : null;
		return box != null && gui.IsContainerOpen() && box.GetInventory() == inventory && box.IsOwner() &&
			box.CheckAccess(player.GetPlayerID()) && (!box.m_checkGuardStone || PrivateArea.CheckAccess(box.transform.position, 0, false));
	}

	internal static void Tick()
	{
		if (!ReferenceEquals(network, ZNet.instance) || !ReferenceEquals(activePlayer, Player.m_localPlayer))
		{
			pending = null;
			activePlayer = Player.m_localPlayer;
			RecycleUndoManager.Clear();
			UserConfig.ResetAllTrashing();
			network = ZNet.instance;
			nextPeerCheck = 0;
		}
		if (network && Time.unscaledTime >= nextPeerCheck)
		{
			nextPeerCheck = Time.unscaledTime + 0.5f;
			foreach (var peer in network.GetPeers())
			{
				var rpc = peer.m_rpc;
				if (rpc == null || !peer.IsReady() || (!network.IsServer() && !peer.m_server) ||
					peers.TryGetValue(rpc, out _)) continue;
				peers.Add(rpc, new Connection());
				rpc.Register<ZPackage>(NetworkProtocol.ReclaimAdmin, OnAuthority);
			}
		}
		if (!Settings.Dedicated && pending != null && (Time.unscaledTime > expires || !InventoryGui.IsVisible())) pending = null;
		if (!Settings.Dedicated && InRecycleTab && !TabActive && InventoryGui.instance != null)
		{
			InventoryGui.instance.m_craftTimer = -1f;
			InventoryGui.instance.OnTabCraftPressed();
		}
		if (!Settings.Dedicated && refreshPanel && TabActive)
		{
			refreshPanel = false;
			if (InRecycleTab && InventoryGui.instance != null)
			{
				InventoryGui.instance.m_craftTimer = -1f;
				RecyclingTabButtonHolder.UpdateRecyclingList();
				InventoryGui.instance.SetRecipe(-1, false);
			}
		}
		if (Time.unscaledTime < nextCheck) return;
		nextCheck = Time.unscaledTime + 1f;
		if (!Settings.Dedicated)
		{
			if (RecyclingTabButtonHolder && InventoryGui.instance && InventoryGui.IsVisible() && activePlayer != null)
			{
				var station = activePlayer.GetCurrentCraftingStation();
				RecyclingTabButtonHolder.SetActive(station || activePlayer.NoCostCheat());
			}
		}
		if (Settings.Remote || !File.Exists(rulesPath)) return;
		var stamp = File.GetLastWriteTimeUtc(rulesPath);
		if (stamp == lastWrite || (DateTime.UtcNow - stamp).TotalSeconds < 1) return;
		try { ReloadRules(); }
		catch (Exception ex)
		{
			lastWrite = stamp;
			Log.LogWarning(Loc.T("reclaim.rules.reload", rulesPath, ex.Message));
		}
	}

	// Only a real server response for the current selection can unlock a restricted disposal.
	internal static void AuthorizeDiscard(Action discard)
	{
		if (!InventoryActive || pending != null) return;
		if (!Settings.Remote)
		{
			discard();
			return;
		}
		var server = network?.GetServerPeer()?.m_rpc;
		if (server == null || !peers.TryGetValue(server, out _)) return;
		pending = discard;
		expires = Time.unscaledTime + 5f;
		var request = NetworkProtocol.CreatePacket();
		request.Write(++sequence);
		server.Invoke(NetworkProtocol.ReclaimAdmin, request);
	}

	private static void OnAuthority(ZRpc rpc, ZPackage packet)
	{
		if (!network || !ReferenceEquals(network, ZNet.instance) || !peers.TryGetValue(rpc, out var state) ||
			!NetworkProtocol.TryReadHeader(packet)) return;
		var isServer = ZNet.instance.IsServer();
		if (packet.Size() - packet.GetPos() != (isServer ? 4 : 5)) return;
		var id = packet.ReadInt();
		if (isServer)
		{
			var peer = network.GetPeer(rpc);
			if (peer == null || !peer.IsReady() || peer.m_characterID.IsNone()) return;
			if (id <= state.Serial) return;
			state.Serial = id;
			var host = rpc.GetSocket().GetHostName();
			var allowed = rulesValid && discardInvEnabled.Value.IsOn() &&
				(lockToAdmin.Value.IsOff() || network.IsAdmin(host));
			var reply = NetworkProtocol.CreatePacket();
			reply.Write(id);
			reply.Write(allowed);
			rpc.Invoke(NetworkProtocol.ReclaimAdmin, reply);
			return;
		}
		if (network.GetServerPeer()?.m_rpc != rpc || id != sequence || pending == null) return;
		var action = pending;
		pending = null;
		if (!InventoryActive || activePlayer != Player.m_localPlayer || Time.unscaledTime > expires || !InventoryGui.IsVisible()) return;
		if (packet.ReadBool()) action();
		else activePlayer.Message(MessageHud.MessageType.Center, Localize("$allinone_reclaim_denied"));
	}
}
