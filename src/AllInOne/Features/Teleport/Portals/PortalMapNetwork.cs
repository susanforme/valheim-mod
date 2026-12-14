// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using Splatform;
using UnityEngine;

namespace AllInOne;

internal static class PortalMapNetwork
{
	private static ZRoutedRpc _registered;

	private static readonly Dictionary<long, float> LastRequest = new Dictionary<long, float>();

	internal static void Poll()
	{
		if (_registered != ZRoutedRpc.instance)
		{
			_registered = ZRoutedRpc.instance;
			LastRequest.Clear();
			if (_registered != null)
			{
				_registered.Register<ZPackage>(NetworkProtocol.PortalRequest, OnRequest);
				_registered.Register<ZPackage>(NetworkProtocol.PortalReply, OnReply);
			}
		}
	}

	internal static void Request(string session, int serial, ZDOID source, ZDOID destination)
	{
		Poll();
		if (_registered != null)
		{
			ZPackage zPackage = NetworkProtocol.CreatePacket();
			zPackage.Write(session);
			zPackage.Write(serial);
			zPackage.Write(source);
			zPackage.Write(destination);
			_registered.InvokeRoutedRPC(NetworkProtocol.PortalRequest, zPackage);
		}
	}

	internal static TeleportWorld Prefab(ZDO zdo)
	{
		if (zdo == null || !zdo.IsValid() || Game.instance == null || ZNetScene.instance == null || !Game.instance.PortalPrefabHash.Contains(zdo.GetPrefab()))
		{
			return null;
		}
		GameObject prefab = ZNetScene.instance.GetPrefab(zdo.GetPrefab());
		if (!(prefab == null))
		{
			return prefab.GetComponent<TeleportWorld>();
		}
		return null;
	}

	internal static string WorldBlock()
	{
		if (Game.m_noMap || ZoneSystem.instance == null)
		{
			return "$msg_blocked";
		}
		if (ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoPortals))
		{
			return "$msg_blocked";
		}
		if (ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoBossPortals) && ((RandEventSystem.instance != null && RandEventSystem.instance.GetBossEvent() != null) || (ZoneSystem.instance.GetGlobalKey(GlobalKeys.killed_surtling, out float value) && value > 0f)))
		{
			return "$msg_blockedbyboss";
		}
		return null;
	}

	internal static string CleanTag(string tag)
	{
		tag = (tag ?? "").RemoveRichTextTags().Replace('\n', ' ').Replace('\r', ' ');
		if (tag.Length <= 64)
		{
			return tag;
		}
		return tag.Substring(0, (char.IsHighSurrogate(tag[63]) && char.IsLowSurrogate(tag[64])) ? 63 : 64);
	}

	internal static string FilterTag(string tag, string authorId)
	{
		try
		{
			PlatformUserID userId = (string.IsNullOrEmpty(authorId) ? PlatformUserID.None : new PlatformUserID(authorId));
			return CleanTag(CensorShittyWords.FilterUGC(CleanTag(tag), UGCType.Text, userId, 0L));
		}
		catch (Exception)
		{
			return "";
		}
	}

	private static PortalMapEntry Entry(ZDO zdo)
	{
		if (Prefab(zdo) == null)
		{
			return null;
		}
		Vector3 position = zdo.GetPosition();
		Quaternion rotation = zdo.GetRotation();
		if (!PortalMapPolicy.Near(position.x, position.y, position.z, 100000f) || !PortalMapPolicy.Finite(rotation.x) || !PortalMapPolicy.Finite(rotation.y) || !PortalMapPolicy.Finite(rotation.z) || !PortalMapPolicy.Finite(rotation.w))
		{
			return null;
		}
		string tag = CleanTag(zdo.GetString(ZDOVars.s_tag));
		string text = zdo.GetString(ZDOVars.s_tagauthor);
		if (text.Length > 128)
		{
			text = "";
		}
		return new PortalMapEntry
		{
			Id = zdo.m_uid,
			Position = position,
			Rotation = rotation,
			Prefab = zdo.GetPrefab(),
			Tag = tag,
			Author = text
		};
	}

	internal static void WriteEntry(ZPackage packet, PortalMapEntry entry)
	{
		packet.Write(entry.Id);
		packet.Write(entry.Position);
		packet.Write(entry.Rotation);
		packet.Write(entry.Prefab);
		packet.Write(entry.Tag);
		packet.Write(entry.Author);
	}

	internal static PortalMapEntry ReadEntry(ZPackage packet)
	{
		return new PortalMapEntry
		{
			Id = packet.ReadZDOID(),
			Position = packet.ReadVector3(),
			Rotation = packet.ReadQuaternion(),
			Prefab = packet.ReadInt(),
			Tag = packet.ReadString(),
			Author = packet.ReadString()
		};
	}

	private static void OnRequest(long sender, ZPackage packet)
	{
		if (ZNet.instance == null || !ZNet.instance.IsServer() || ZDOMan.instance == null || !NetworkProtocol.TryReadHeader(packet) || packet.Size() > 256)
		{
			return;
		}
		ZNetPeer peer = ZNet.instance.GetPeer(sender);
		Player localPlayer = Player.m_localPlayer;
		bool flag = sender == ZNet.GetUID() && localPlayer != null;
		if (!flag && (peer == null || !peer.IsReady()))
		{
			return;
		}
		try
		{
			string text = packet.ReadString();
			int num = packet.ReadInt();
			ZDOID zDOID = packet.ReadZDOID();
			ZDOID zDOID2 = packet.ReadZDOID();
			if (text.Length != 32 || num < 1 || (LastRequest.TryGetValue(sender, out var value) && Time.unscaledTime - value < 0.25f))
			{
				return;
			}
			LastRequest[sender] = Time.unscaledTime;
			if (LastRequest.Count > ZNet.instance.GetPeers().Count + 8)
			{
				LastRequest.Clear();
			}
			ZDO zDO = ZDOMan.instance.GetZDO(zDOID);
			TeleportWorld teleportWorld = Prefab(zDO);
			ZDO zDO2 = (flag ? null : ZDOMan.instance.GetZDO(peer.m_characterID));
			Vector3 vector = (flag ? localPlayer.transform.position : (zDO2?.GetPosition() ?? new Vector3(float.NaN, 0f, 0f)));
			Vector3 vector2 = ((zDO == null) ? new Vector3(float.NaN, 0f, 0f) : (vector - zDO.GetPosition()));
			bool flag2 = WorldBlock() == null && teleportWorld != null && PortalMapPolicy.Near(vector2.x, vector2.y, vector2.z, PortalMapPolicy.SourceRange(teleportWorld.m_activationRange));
			List<PortalMapEntry> list = new List<PortalMapEntry>();
			if (flag2 && zDOID2.IsNone())
			{
				foreach (ZDO portal in ZDOMan.instance.GetPortalList())
				{
					PortalMapEntry portalMapEntry = Entry(portal);
					if (portalMapEntry != null && !(portalMapEntry.Id == zDOID))
					{
						list.Add(portalMapEntry);
						if (list.Count > 8192)
						{
							flag2 = false;
							list.Clear();
							break;
						}
					}
				}
			}
			else if (flag2)
			{
				PortalMapEntry portalMapEntry2 = ((zDOID2 == zDOID) ? null : Entry(ZDOMan.instance.GetZDO(zDOID2)));
				flag2 = portalMapEntry2 != null;
				if (flag2)
				{
					list.Add(portalMapEntry2);
				}
			}
			ZPackage zPackage = NetworkProtocol.CreatePacket();
			zPackage.Write(text);
			zPackage.Write(num);
			zPackage.Write(flag2);
			zPackage.Write(list.Count);
			foreach (PortalMapEntry item in list)
			{
				WriteEntry(zPackage, item);
			}
			_registered.InvokeRoutedRPC(sender, NetworkProtocol.PortalReply, zPackage);
		}
		catch (Exception)
		{
		}
	}

	private static void OnReply(long sender, ZPackage packet)
	{
		if (ZNet.instance == null || !NetworkProtocol.TryReadHeader(packet) || packet.Size() > 8388608)
		{
			return;
		}
		ZNetPeer peer = ZNet.instance.GetPeer(sender);
		if ((!ZNet.instance.IsServer() || sender != ZNet.GetUID()) && (peer == null || !peer.m_server))
		{
			return;
		}
		try
		{
			string session = packet.ReadString();
			int serial = packet.ReadInt();
			if (!PortalMap.Accepts(session, serial))
			{
				return;
			}
			bool valid = packet.ReadBool();
			int num = packet.ReadInt();
			if (num < 0 || num > 8192)
			{
				return;
			}
			List<PortalMapEntry> list = new List<PortalMapEntry>(num);
			HashSet<ZDOID> hashSet = new HashSet<ZDOID>();
			for (int i = 0; i < num; i++)
			{
				PortalMapEntry portalMapEntry = ReadEntry(packet);
				if (portalMapEntry.Id.IsNone() || !hashSet.Add(portalMapEntry.Id) || portalMapEntry.Tag.Length > 64 || portalMapEntry.Author.Length > 128 || !PortalMapPolicy.Near(portalMapEntry.Position.x, portalMapEntry.Position.y, portalMapEntry.Position.z, 100000f))
				{
					return;
				}
				list.Add(portalMapEntry);
			}
			PortalMap.Receive(valid, list);
		}
		catch (Exception)
		{
		}
	}
}
