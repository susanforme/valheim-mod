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

	private const byte KindDelta = 1;

	private const byte KindFull = 2;

	private static readonly List<int> Pending = new List<int>();

	private static ZRoutedRpc _registeredOn;

	private static float _nextSend;

	private static int _lastPeers = -1;

	private static bool _sentFull;

	private static AccessTools.FieldRef<Minimap, BitArray> _exploredRef;

	private static AccessTools.FieldRef<Minimap, Texture2D> _fogRef;

	internal static bool Enabled
	{
		get
		{
			if (AllInOnePlugin.MapShare != null)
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

	internal static void Poll()
	{
		if (ZRoutedRpc.instance == null || ZNet.instance == null || Minimap.instance == null || Player.m_localPlayer == null)
		{
			Pending.Clear();
			_lastPeers = -1;
			_sentFull = false;
			return;
		}
		if (_registeredOn != ZRoutedRpc.instance)
		{
			_registeredOn = ZRoutedRpc.instance;
			ZRoutedRpc.instance.Register<ZPackage>(NetworkProtocol.MapShare, OnReceive);
		}
		if (!Enabled)
		{
			Pending.Clear();
		}
		else
		{
			if (Time.time < _nextSend)
			{
				return;
			}
			_nextSend = Time.time + 5f;
			int count = ZNet.instance.GetPlayerList().Count;
			bool flag = count > _lastPeers && _lastPeers >= 0;
			_lastPeers = count;
			if (count <= 1)
			{
				Pending.Clear();
			}
			else if (!_sentFull || flag)
			{
				_sentFull = true;
				Pending.Clear();
				SendFull();
			}
			else if (Pending.Count != 0)
			{
				ZPackage zPackage = NetworkProtocol.CreatePacket();
				zPackage.Write(KindDelta);
				zPackage.Write(Pending.Count);
				for (int i = 0; i < Pending.Count; i++)
				{
					zPackage.Write(Pending[i]);
				}
				Pending.Clear();
				ZRoutedRpc.instance.InvokeRoutedRPC(0L, NetworkProtocol.MapShare, zPackage);
			}
		}
	}

	private static void SendFull()
	{
		EnsureRefs();
		BitArray bitArray = _exploredRef(Minimap.instance);
		if (bitArray != null)
		{
			byte[] array = new byte[(bitArray.Length + 7) / 8];
			bitArray.CopyTo(array, 0);
			ZPackage zPackage = NetworkProtocol.CreatePacket();
			zPackage.Write(KindFull);
			zPackage.Write(bitArray.Length);
			zPackage.Write(Utils.Compress(array));
			ZRoutedRpc.instance.InvokeRoutedRPC(0L, NetworkProtocol.MapShare, zPackage);
		}
	}

	private static void OnReceive(long sender, ZPackage pkg)
	{
		if (!Enabled || Minimap.instance == null || sender == ZNet.GetUID() || !NetworkProtocol.TryReadHeader(pkg))
		{
			return;
		}
		EnsureRefs();
		BitArray bitArray = _exploredRef(Minimap.instance);
		Texture2D texture2D = _fogRef(Minimap.instance);
		if (bitArray == null || texture2D == null)
		{
			return;
		}
		int textureSize = Minimap.instance.m_textureSize;
		int num = 0;
		try
		{
			switch (pkg.ReadByte())
			{
			case KindDelta:
			{
				int num4 = pkg.ReadInt();
				for (int j = 0; j < num4; j++)
				{
					if (Mark(bitArray, texture2D, textureSize, pkg.ReadInt()))
					{
						num++;
					}
				}
				break;
			}
			case KindFull:
			{
				int num2 = pkg.ReadInt();
				byte[] bytes = Utils.Decompress(pkg.ReadByteArray());
				if (num2 != bitArray.Length)
				{
					return;
				}
				BitArray bitArray2 = new BitArray(bytes);
				int num3 = Mathf.Min(num2, bitArray2.Length);
				for (int i = 0; i < num3; i++)
				{
					if (bitArray2[i] && Mark(bitArray, texture2D, textureSize, i))
					{
						num++;
					}
				}
				break;
			}
			}
		}
		catch (Exception ex)
		{
			AllInOnePlugin.Log.LogWarning("Map share: bad packet from " + sender + ": " + ex.Message);
			return;
		}
		if (num > 0)
		{
			texture2D.Apply();
		}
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
