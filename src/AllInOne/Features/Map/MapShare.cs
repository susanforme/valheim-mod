// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class MapShare
{
	private const float SendEvery = 5f;

	private static readonly List<int> Pending = new List<int>();

	private static float _nextSend;

	private static int _lastPeers = -1;

	private static bool _sentFull;

	private static AccessTools.FieldRef<Minimap, BitArray> _exploredRef;

	private static AccessTools.FieldRef<Minimap, Texture2D> _fogRef;

	internal static bool Enabled
	{
		get
		{
			if (Settings.Ready && AllInOnePlugin.MapShare != null)
			{
				return AllInOnePlugin.MapShare.Value;
			}
			return false;
		}
	}

	private static void EnsureRefs()
	{
		if (_exploredRef == null)
		{
			_exploredRef = AccessTools.FieldRefAccess<Minimap, BitArray>("m_explored");
			_fogRef = AccessTools.FieldRefAccess<Minimap, Texture2D>("m_fogTexture");
		}
	}

	internal static void OnExplored(int x, int y)
	{
		if (Enabled && !(Minimap.instance == null))
		{
			Pending.Add(y * Minimap.instance.m_textureSize + x);
		}
	}

	internal static void Reset()
	{
		Pending.Clear();
		_lastPeers = -1;
		_sentFull = false;
		_nextSend = 0;
	}

	internal static void Poll()
	{
		if (!Enabled || !PeerSession.Current)
		{
			Reset();
			return;
		}
		if (Time.time < _nextSend) return;
		_nextSend = Time.time + SendEvery;
		int count = ZNet.instance.GetPlayerList().Count;
		bool joined = count > _lastPeers;
		_lastPeers = count;
		if (count <= 1)
		{
			_sentFull = false;
			Pending.Clear();
			return;
		}
		if (!_sentFull || joined)
		{
			_sentFull = SendFull();
			Pending.Clear();
			return;
		}
		if (Pending.Count == 0) return;
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(MapShareChannel.Delta);
		packet.Write(Pending.Count);
		foreach (int index in Pending) packet.Write(index);
		if (!MapShareChannel.Send(packet)) _sentFull = false;
		Pending.Clear();
	}

	private static bool SendFull()
	{
		EnsureRefs();
		var explored = _exploredRef(Minimap.instance);
		if (explored == null) return false;
		byte[] bytes = new byte[(explored.Length + 7) / 8];
		explored.CopyTo(bytes, 0);
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(MapShareChannel.Full);
		packet.Write(explored.Length);
		packet.Write(MapShareChannel.Compress(bytes));
		return MapShareChannel.Send(packet);
	}

	internal static void Apply(ZPackage packet, byte kind, int count)
	{
		var map = Minimap.instance;
		if (!map || !Player.m_localPlayer) return;
		EnsureRefs();
		var explored = _exploredRef(map);
		var fog = _fogRef(map);
		if (explored == null || !fog) return;
		bool changed = false;
		if (kind == MapShareChannel.Delta)
		{
			for (int i = 0; i < count; i++)
				changed |= Mark(explored, fog, map.m_textureSize, packet.ReadInt());
		}
		else
		{
			if (count != explored.Length) return;
			var bytes = MapShareChannel.Decode(packet.ReadByteArray(), (explored.Length + 7) / 8);
			if (bytes == null) return;
			for (int i = 0; i < bytes.Length; i++)
			{
				if (bytes[i] == 0) continue;
				for (int bit = 0; bit < 8; bit++)
					if ((bytes[i] & (1 << bit)) != 0)
						changed |= Mark(explored, fog, map.m_textureSize, i * 8 + bit);
			}
		}
		if (changed) fog.Apply();
	}

	private static bool Mark(BitArray explored, Texture2D fog, int size, int index)
	{
		if (index < 0 || index >= explored.Length)
		{
			return false;
		}
		if (explored[index])
		{
			return false;
		}
		int x = index % size;
		int y = index / size;
		Color pixel = fog.GetPixel(x, y);
		pixel.r = 0f;
		fog.SetPixel(x, y, pixel);
		explored[index] = true;
		return true;
	}
}

[HarmonyPatch(typeof(Minimap), "Explore", new Type[]
{
	typeof(int),
	typeof(int)
})]
internal static class Patch_Minimap_Explore_Share
{
	private static void Postfix(int x, int y, bool __result)
	{
		if (__result)
		{
			MapShare.OnExplored(x, y);
		}
	}
}
