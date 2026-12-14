using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using UnityEngine;
using ItemType = ItemDrop.ItemData.ItemType;

namespace AllInOne;

internal static partial class Wardrobe
{
	internal enum Slot { Helmet, Chest, Legs, Cape }
	internal readonly record struct Look(int Prefab, int Variant)
	{
		internal bool Active => Prefab != 0 || Variant == -1;
	}

	private enum Message : byte { Set, Update, Snapshot, Declined }
	private const int LookBytes = sizeof(int) * 2;
	private const int OutfitBytes = 4 * LookBytes;
	private const int EntryBytes = sizeof(long) + sizeof(uint) + OutfitBytes;
	private const int MaxOutfits = 1024;
	private sealed class Connection
	{
		internal ZDOID Character = ZDOID.None;
		internal float NextRequest, NextSnapshot;
	}

	private static readonly ItemType[] ItemTypes = { ItemType.Helmet, ItemType.Chest, ItemType.Legs, ItemType.Shoulder };
	private static readonly Look[] DefaultLooks = new Look[4];
	private static readonly Dictionary<ZDOID, Look[]> Outfits = new();
	private static readonly Dictionary<ZRpc, Connection> Connections = new();
	private static readonly List<ZRpc> Disconnected = new();
	private static ZNet session;
	private static ZDOID localCharacter = ZDOID.None;
	private static Look[] lastSent;
	private static bool receivedSnapshot;
	private static bool wasEnabled;
	private static float nextPoll, nextSnapshot;
	private static ConfigEntry<bool> enabled;
	private static ConfigEntry<KeyboardShortcut> key;

	internal static bool Enabled => enabled?.Value == true && Settings.Ready;

	internal static void Bind()
	{
		string title = Loc.T("wardrobe.title");
		enabled = Settings.Module("ExtraSlots - Appearance", "Enable wardrobe", true, title,
			Loc.T("wardrobe.enabled"), Loc.T("wardrobe.enabled.help"));
		key = Settings.Module("ExtraSlots - Appearance", "Wardrobe key", new KeyboardShortcut(KeyCode.F11, KeyCode.LeftShift),
			title, Loc.T("wardrobe.key"), Loc.T("wardrobe.key.help"), local: true);
	}

	internal static void Reset()
	{
		CloseWindow();
		Connections.Clear();
		Disconnected.Clear();
		ClearOutfits();
		wasEnabled = false;
		session = null;
		nextPoll = nextSnapshot = 0f;
	}

	private static void ClearOutfits()
	{
		Outfits.Clear();
		localCharacter = ZDOID.None;
		lastSent = null;
		receivedSnapshot = false;
	}

	internal static void Tick()
	{
		var net = ZNet.instance;
		if (!net)
		{
			if (!ReferenceEquals(session, null)) Reset();
			return;
		}
		if (!ReferenceEquals(session, net)) { Reset(); session = net; }
		bool active = Enabled;
		if (wasEnabled && !active)
		{
			ClearOutfits();
			CloseWindow();
		}
		wasEnabled = active;
		if (Time.unscaledTime < nextPoll) return;
		nextPoll = Time.unscaledTime + .25f;
		RegisterConnections(net);
		if (!active || Settings.Dedicated) return;

		var player = Player.m_localPlayer;
		if (!player || player.IsDead() || !player.m_nview || !player.m_nview.IsValid() || !player.m_nview.IsOwner()) return;
		ZDOID id = player.GetZDOID();
		if (id != localCharacter)
		{
			if (net.IsServer() && !localCharacter.IsNone()) Publish(localCharacter, DefaultLooks);
			localCharacter = id;
			lastSent = null;
		}
		var looks = ReadSaved(player);
		if (net.IsServer())
		{
			Publish(id, looks);
			return;
		}
		var rpc = net.GetServerPeer()?.m_rpc;
		if (rpc == null || !Connections.ContainsKey(rpc) || Same(looks, lastSent) &&
			(receivedSnapshot || Time.unscaledTime < nextSnapshot)) return;
		var packet = Packet(Message.Set);
		packet.Write(!receivedSnapshot);
		WriteLooks(packet, looks);
		Send(rpc, packet);
		lastSent = looks;
		nextSnapshot = Time.unscaledTime + 1.5f;
	}

	private static void RegisterConnections(ZNet net)
	{
		foreach (var peer in net.GetPeers())
		{
			var rpc = peer.m_rpc;
			if (rpc == null || !peer.IsReady() || !net.IsServer() && !peer.m_server || Connections.ContainsKey(rpc)) continue;
			Connections.Add(rpc, new Connection());
			rpc.Register<ZPackage>(NetworkProtocol.Wardrobe, Receive);
		}
		Disconnected.Clear();
		foreach (var pair in Connections)
		{
			var peer = net.GetPeer(pair.Key);
			if (peer == null || !peer.IsReady() || !pair.Key.IsConnected()) Disconnected.Add(pair.Key);
			if (net.IsServer() && !pair.Value.Character.IsNone() && (peer == null || !peer.IsReady() ||
				!pair.Key.IsConnected() || peer.m_characterID != pair.Value.Character))
			{
				Publish(pair.Value.Character, DefaultLooks);
				pair.Value.Character = ZDOID.None;
			}
		}
		foreach (var rpc in Disconnected) Connections.Remove(rpc);
	}

	private static ZPackage Packet(Message message)
	{
		var packet = NetworkProtocol.CreatePacket();
		packet.Write((byte)message);
		return packet;
	}

	private static void Send(ZRpc rpc, ZPackage packet)
	{
		if (rpc.IsConnected()) rpc.Invoke(NetworkProtocol.Wardrobe, packet);
	}

	private static bool Same(Look[] a, Look[] b) => b != null && a[0] == b[0] && a[1] == b[1] && a[2] == b[2] && a[3] == b[3];

	private static bool UpdateOutfit(ZDOID id, Look[] looks)
	{
		if (id.IsNone()) return false;
		if (Same(looks, DefaultLooks)) return Outfits.Remove(id);
		if (Outfits.TryGetValue(id, out var current) && Same(looks, current)) return false;
		Outfits[id] = looks;
		return true;
	}

	private static void Publish(ZDOID id, Look[] looks)
	{
		if (!UpdateOutfit(id, looks)) return;
		var packet = Packet(Message.Update);
		packet.Write(id);
		WriteLooks(packet, looks);
		foreach (var rpc in Connections.Keys) Send(rpc, packet);
	}

	private static void Receive(ZRpc rpc, ZPackage packet)
	{
		var net = ZNet.instance;
		if (!net || !Enabled || !Connections.TryGetValue(rpc, out var connection) || packet == null ||
			packet.Size() > 65536 || !NetworkProtocol.TryReadHeader(packet) || packet.GetPos() == packet.Size()) return;
		var message = (Message)packet.ReadByte();
		if (net.IsServer())
		{
			if (message != Message.Set || packet.Size() - packet.GetPos() != sizeof(bool) + OutfitBytes ||
				Time.unscaledTime < connection.NextRequest) return;
			connection.NextRequest = Time.unscaledTime + .2f;
			var peer = net.GetPeer(rpc);
			if (peer == null || !peer.IsReady() || peer.m_characterID.IsNone() || !ObjectDB.instance) return;
			var character = ZDOMan.instance?.GetZDO(peer.m_characterID);
			if (character == null || !character.IsValid() || character.GetOwner() != peer.m_uid ||
				character.GetFloat(ZDOVars.s_health, 1f) <= 0f) return;
			bool snapshot = packet.ReadBool();
			var looks = ReadLooks(packet, out bool valid);
			if (!valid) { Send(rpc, Packet(Message.Declined)); return; }
			connection.Character = peer.m_characterID;
			Publish(connection.Character, looks);
			if (snapshot && Time.unscaledTime >= connection.NextSnapshot)
			{
				connection.NextSnapshot = Time.unscaledTime + 1f;
				SendSnapshot(rpc);
			}
			return;
		}
		if (rpc != net.GetServerPeer()?.m_rpc) return;
		if (message == Message.Update && packet.Size() - packet.GetPos() == EntryBytes)
		{
			var id = packet.ReadZDOID();
			UpdateOutfit(id, ReadLooks(packet, out _));
		}
		else if (message == Message.Snapshot && packet.Size() - packet.GetPos() >= sizeof(int))
		{
			int count = packet.ReadInt();
			if (count < 0 || count > MaxOutfits || packet.Size() - packet.GetPos() != count * EntryBytes) return;
			Outfits.Clear();
			for (int i = 0; i < count; i++)
			{
				var id = packet.ReadZDOID();
				UpdateOutfit(id, ReadLooks(packet, out _));
			}
			receivedSnapshot = true;
		}
		else if (message == Message.Declined && packet.GetPos() == packet.Size())
		{
			receivedSnapshot = true;
			Player.m_localPlayer?.Message(MessageHud.MessageType.Center, Loc.T("wardrobe.declined"));
		}
	}

	private static void SendSnapshot(ZRpc rpc)
	{
		var packet = Packet(Message.Snapshot);
		packet.Write(Math.Min(Outfits.Count, MaxOutfits));
		int sent = 0;
		foreach (var pair in Outfits)
		{
			if (sent++ == MaxOutfits) break;
			packet.Write(pair.Key);
			WriteLooks(packet, pair.Value);
		}
		Send(rpc, packet);
	}

	private static void WriteLooks(ZPackage packet, Look[] looks)
	{
		foreach (var look in looks) { packet.Write(look.Prefab); packet.Write(look.Variant); }
	}

	private static Look[] ReadLooks(ZPackage packet, out bool valid)
	{
		var looks = new Look[DefaultLooks.Length];
		valid = true;
		for (int i = 0; i < looks.Length; i++)
		{
			var look = new Look(packet.ReadInt(), packet.ReadInt());
			if (IsValid((Slot)i, look)) looks[i] = look;
			else valid = false;
		}
		return looks;
	}

	private static bool IsValid(Slot slot, Look look)
	{
		if (look.Prefab == 0) return look.Variant is 0 or -1;
		var drop = ObjectDB.instance?.GetItemPrefab(look.Prefab)?.GetComponent<ItemDrop>();
		var data = drop ? drop.m_itemData?.m_shared : null;
		return data != null && data.m_itemType == ItemTypes[(int)slot] && look.Variant >= 0 && look.Variant < VariantCount(slot, data);
	}

	private static int VariantCount(Slot slot, ItemDrop.ItemData.SharedData data) =>
		slot == Slot.Cape ? Mathf.Max(1, Mathf.Min(data.m_variants, data.m_icons?.Length ?? 0)) : 1;

	private static string[] ReadSavedNames(Player player)
	{
		if (player.m_customData.TryGetValue(SaveKeys.Wardrobe, out string saved) ||
			player.m_customData.TryGetValue(SaveKeys.LegacyWardrobe, out saved))
		{
			var parts = saved.Split('|');
			if (parts.Length == DefaultLooks.Length) return parts;
		}
		return new string[DefaultLooks.Length];
	}

	private static Look[] ReadSaved(Player player)
	{
		var parts = ReadSavedNames(player);
		var looks = new Look[parts.Length];
		for (int i = 0; i < parts.Length; i++)
		{
			string name = parts[i];
			if (string.IsNullOrEmpty(name)) continue;
			if (name == "-") { looks[i] = new Look(0, -1); continue; }
			int variant = 0;
			int marker = name.LastIndexOf('#');
			if (marker >= 0 && int.TryParse(name.Substring(marker + 1), NumberStyles.None, CultureInfo.InvariantCulture, out variant))
				name = name.Substring(0, marker);
			var look = new Look(name.GetStableHashCode(), variant);
			if (IsValid((Slot)i, look)) looks[i] = look;
		}
		return looks;
	}

	private static void Save(Player player, Slot slot, Look look)
	{
		if (!Enabled || !player || player != Player.m_localPlayer || !player.m_nview || !player.m_nview.IsValid() ||
			!player.m_nview.IsOwner() || !IsValid(slot, look)) return;
		var parts = ReadSavedNames(player);
		var prefab = look.Prefab == 0 ? null : ObjectDB.instance.GetItemPrefab(look.Prefab);
		parts[(int)slot] = prefab ? prefab.name : look.Variant < 0 ? "-" : "";
		if (prefab && look.Variant > 0) parts[(int)slot] += "#" + look.Variant.ToString(CultureInfo.InvariantCulture);
		player.m_customData[SaveKeys.Wardrobe] = string.Join("|", parts);
	}

	internal static bool TryGetVisual(VisEquipment equipment, Slot slot, out Look look)
	{
		look = default;
		if (!Enabled || !equipment.m_isPlayer || equipment.m_isArmorStand || !equipment.m_nview || !equipment.m_nview.IsValid() ||
			!Outfits.TryGetValue(equipment.m_nview.GetZDO().m_uid, out var outfit)) return false;
		look = outfit[(int)slot];
		return look.Active;
	}
}
