using DataCodec = ValheimCommon.Storage.DataCodec;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DreadRifts.Core;
using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace DreadRifts.Runtime;

internal sealed class RiftWire
{
	private readonly CustomRPC rpc;
	public static long Now => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
	public RiftWire()
	{
		rpc = NetworkManager.Instance.AddRPC("DreadRifts.v1", ReceiveServer, ReceiveClient);
	}

	public void Request(RiftRequest request)
	{
		if (ZRoutedRpc.instance != null && (ZNet.instance.IsServer() || (ZNet.instance.GetServerPeer() != null && ZNet.instance.GetServerPeer().IsReady())))
		{
			if (request.Id.Length == 0)
			{
				request.Id = Guid.NewGuid().ToString("N");
			}
			if (ZNet.instance.IsServer())
			{
				Plugin.Instance.Server.Receive(ZNet.GetUID(), request);
			}
			else
			{
				rpc.SendPackage(ZNet.instance.GetServerPeer().m_uid, Pack(request));
			}
		}
	}

	public void Reply(long peer, RiftReply reply)
	{
		if (!Plugin.Instance.Server.DeferReply(() =>
		{
			DeliverReply(peer, reply);
		}))
		{
			DeliverReply(peer, reply);
		}
	}

	private void DeliverReply(long peer, RiftReply reply)
	{
		reply.ServerTimeMs = Now;
		if (peer == ZNet.GetUID())
		{
			Plugin.Instance.Client.Receive(reply);
		}
		else
		{
			rpc.SendPackage(peer, Pack(reply));
		}
	}

	private IEnumerator ReceiveServer(long sender, ZPackage package)
	{
		if ((bool)ZNet.instance && ZNet.instance.IsServer())
		{
			RiftRequest riftRequest = null;
			try
			{
				riftRequest = Read<RiftRequest>(package);
			}
			catch (Exception ex)
			{
				Plugin.Instance.LogInfo("⟦dr_error_123⟧" + ex.Message);
			}
			if (riftRequest != null)
			{
				Plugin.Instance.Server.Receive(sender, riftRequest);
			}
		}
		yield break;
	}

	private IEnumerator ReceiveClient(long sender, ZPackage package)
	{
		if ((bool)ZNet.instance && ZNet.instance.GetServerPeer() != null && sender == ZNet.instance.GetServerPeer().m_uid)
		{
			try
			{
				Plugin.Instance.Client.Receive(Read<RiftReply>(package));
			}
			catch (Exception error)
			{
				Plugin.Instance.Fail(error);
			}
		}
		yield break;
	}

	private static ZPackage Pack<T>(T value)
	{
		ZPackage zPackage = new ZPackage();
		zPackage.Write(DataCodec.Encode(value));
		return zPackage;
	}

	private static T Read<T>(ZPackage package)
	{
		if (package.Size() > 8388608)
		{
			throw new InvalidOperationException("⟦dr_error_124⟧");
		}
		return DataCodec.Decode<T>(package.ReadString(), "⟦dr_error_087⟧") ?? throw new InvalidOperationException("⟦dr_error_125⟧");
	}

	public static Position Pos(Vector3 value)
	{
		return new Position(value.x, value.y, value.z);
	}

	public static Vector3 Vec(Position value)
	{
		return new Vector3(value.X, value.Y, value.Z);
	}

	public static string Identity(ZDO zdo)
	{
		return zdo.m_uid.UserID + "/" + zdo.m_uid.ID;
	}

	public static string GateIdentity(ZDO zdo)
	{
		return zdo.GetString("dr_gate_id", Identity(zdo));
	}

	public static IEnumerable<ZDO> NetworkObjects()
	{
		return ((Dictionary<ZDOID, ZDO>)AccessTools.Field(typeof(ZDOMan), "m_objectsByID").GetValue(ZDOMan.instance)).Values;
	}

	internal static void NearbyObjects(Vector3 point, List<ZDO> buffer)
	{
		buffer.Clear();
		ZDOMan.instance.FindSectorObjects(ZoneSystem.GetZone(point), new SimulationDistance(1, 0, classic: true), buffer);
	}

	public static ZDO FindGate(string id)
	{
		ZDO zDO = NetworkObjects().FirstOrDefault((ZDO x) => x.GetPrefab() == "DreadRifts_Gate".GetStableHashCode() && x.GetString("dr_gate_id") == id);
		if (zDO != null)
		{
			return zDO;
		}
		ZDO zDO2 = Find(id);
		if (zDO2 == null || zDO2.GetPrefab() != "DreadRifts_Gate".GetStableHashCode())
		{
			return null;
		}
		return zDO2;
	}

	public static ZDO Find(string identity)
	{
		if (string.IsNullOrEmpty(identity) || ZDOMan.instance == null)
		{
			return null;
		}
		string[] array = identity.Split('/');
		if (array.Length != 2 || !long.TryParse(array[0], out var result) || !uint.TryParse(array[1], out var result2))
		{
			return null;
		}
		return ZDOMan.instance.GetZDO(new ZDOID(result, result2));
	}
}
