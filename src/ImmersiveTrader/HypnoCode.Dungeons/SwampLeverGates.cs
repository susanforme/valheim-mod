using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class SwampLeverGates
{
	private const string Request = "itdung_OpenSwampLeverGate";

	private const string Ack = "itdung_SwampLeverGateOpened";

	private static readonly string[] Gates = new string[3] { "e1", "e2", "e3" };

	private static readonly string[] Levers = new string[3] { "wlever", "nlever", "slever" };

	private static readonly Vector3[] SwitchPositions = new Vector3[3]
	{
		new Vector3(-74f, 6.4f, 19.33f),
		new Vector3(6f, 1.5f, 145.17f),
		new Vector3(1.5f, 0.85f, -52f)
	};

	private static ZRoutedRpc network;

	private static bool patchedDoors;

	private static ZDOID currentRoom;

	private static int currentEpoch;

	private static int confirmed;

	private static float nextCheck;

	private static bool IsSwamp(ZDO room)
	{
		if (room != null && room.GetPrefab() == "itdung_room".GetStableHashCode())
		{
			return room.GetString("tdr_name") == "d_swamp";
		}
		return false;
	}

	private static void Register()
	{
		if (network == ZRoutedRpc.instance)
		{
			return;
		}
		network = ZRoutedRpc.instance;
		confirmed = 0;
		currentRoom = ZDOID.None;
		nextCheck = 0f;
		if (network != null)
		{
			if (!patchedDoors)
			{
				new Harmony("p0kahontazz.immersivetrader.swampdoors").Patch(AccessTools.Method(typeof(Door), "SetState"), null, new HarmonyMethod(typeof(SwampLeverGates), "ApplyOpenPose"));
				patchedDoors = true;
			}
			network.Register<ZDOID, int, int>("itdung_OpenSwampLeverGate", OnRequest);
			network.Register<ZDOID, int, int>("itdung_SwampLeverGateOpened", OnAck);
		}
	}

	private static void Track(ZDO room, int epoch)
	{
		if (!(currentRoom == room.m_uid) || currentEpoch != epoch)
		{
			currentRoom = room.m_uid;
			currentEpoch = epoch;
			confirmed = 0;
		}
	}

	internal static bool Pull(ZDO room, string gate)
	{
		if (!IsSwamp(room))
		{
			return false;
		}
		int num = Array.IndexOf(Gates, gate);
		if (num < 0)
		{
			return false;
		}
		Register();
		int epoch = room.GetInt("tdm_epoch");
		Track(room, epoch);
		ZDOMan.instance.ForceSendZDO(room.m_uid);
		Send(room, epoch, num);
		return true;
	}

	private static void Send(ZDO room, int epoch, int index)
	{
		if (network != null)
		{
			network.InvokeRoutedRPC("itdung_OpenSwampLeverGate", room.m_uid, epoch, index);
		}
	}

	internal static void Tick(string prefix)
	{
		if (prefix != "itdung_")
		{
			return;
		}
		Register();
		if (network == null || ZDOMan.instance == null || Time.unscaledTime < nextCheck)
		{
			return;
		}
		nextCheck = Time.unscaledTime + 0.5f;
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || !localPlayer.m_customData.TryGetValue("itdung_run", out var value) || !ParseId(value, out var id))
		{
			return;
		}
		ZDO zDO = ZDOMan.instance.GetZDO(id);
		if (!IsSwamp(zDO))
		{
			return;
		}
		int epoch = zDO.GetInt("tdm_epoch");
		Track(zDO, epoch);
		for (int i = 0; i < Gates.Length; i++)
		{
			if ((confirmed & (1 << i)) == 0 && zDO.GetInt(LeverKey(epoch, i)) == 1)
			{
				Send(zDO, epoch, i);
			}
		}
	}

	private static string LeverKey(int epoch, int index)
	{
		return "tdm" + epoch + "_" + Levers[index] + "_done";
	}

	private static bool ParseId(string text, out ZDOID id)
	{
		id = ZDOID.None;
		if (string.IsNullOrEmpty(text))
		{
			return false;
		}
		string[] array = text.Split(':');
		if (array.Length != 2 || !long.TryParse(array[0], out var result) || !uint.TryParse(array[1], out var result2))
		{
			return false;
		}
		id = new ZDOID(result, result2);
		return id != ZDOID.None;
	}

	private static void OnRequest(long sender, ZDOID id, int epoch, int index)
	{
		if (ZNet.instance == null || !ZNet.instance.IsServer() || ZDOMan.instance == null || index < 0 || index >= Gates.Length)
		{
			return;
		}
		ZDO zDO = ZDOMan.instance.GetZDO(id);
		if (!IsSwamp(zDO) || zDO.GetInt("tdm_epoch") != epoch)
		{
			return;
		}
		if (zDO.GetInt(LeverKey(epoch, index)) != 1)
		{
			ZNetPeer peer = ZNet.instance.GetPeer(sender);
			if (zDO.GetOwner() != sender || peer == null || (zDO.GetPosition() + zDO.GetRotation() * SwitchPositions[index] - peer.m_refPos).sqrMagnitude > 64f)
			{
				return;
			}
		}
		ZDO zDO2 = FindGate(zDO, epoch, index);
		if (zDO2 != null)
		{
			if (!zDO2.GetBool("it_swamp_lever_open") || zDO2.GetBool("itd_locked") || zDO2.GetInt(ZDOVars.s_state) == 0)
			{
				zDO2.SetOwner(ZDOMan.GetSessionID());
				zDO2.Set("itd_locked", value: false);
				zDO2.Set("it_swamp_lever_open", value: true);
				zDO2.Set(ZDOVars.s_state, 1);
				ZDOMan.instance.ForceSendZDO(zDO2.m_uid);
				string[] array = new string[6]
				{
					"IT swamp: ",
					Levers[index],
					" opened ",
					Gates[index],
					" in room ",
					null
				};
				ZDOID zDOID = id;
				array[5] = zDOID.ToString();
				ZLog.Log(string.Concat(array));
			}
			network.InvokeRoutedRPC(sender, "itdung_SwampLeverGateOpened", id, epoch, index);
		}
	}

	private static void ApplyOpenPose(int state, ZNetView ___m_nview, Animator ___m_animator)
	{
		if (state == 0 || ___m_nview == null || !___m_nview.IsValid() || !___m_nview.GetZDO().GetBool("it_swamp_lever_open") || ___m_animator == null || !___m_animator.isActiveAndEnabled)
		{
			return;
		}
		for (int i = 0; i < 24; i++)
		{
			if (!___m_animator.IsInTransition(0) && ___m_animator.GetCurrentAnimatorStateInfo(0).IsTag("open"))
			{
				break;
			}
			___m_animator.Update(0.25f);
		}
	}

	private static ZDO FindGate(ZDO room, int epoch, int index)
	{
		int stableHashCode = "iron_grate".GetStableHashCode();
		Vector3 vector = new Vector3(20f + 12f * (float)index, 4.96f, -2f);
		Vector3 vector2 = room.GetPosition() + room.GetRotation() * vector;
		string name = "tdm" + epoch + "_" + Gates[index] + "_gate";
		if (ParseId(room.GetString(name), out var id))
		{
			ZDO zDO = ZDOMan.instance.GetZDO(id);
			if (Matches(zDO, stableHashCode, vector2))
			{
				return zDO;
			}
		}
		List<ZDO> list = new List<ZDO>();
		ZDOMan.instance.FindSectorObjects(ZoneSystem.GetZone(vector2), new SimulationDistance(1, 0, classic: true), list);
		ZDO zDO2 = null;
		foreach (ZDO item in list)
		{
			if (Matches(item, stableHashCode, vector2))
			{
				if (zDO2 != null)
				{
					return null;
				}
				zDO2 = item;
			}
		}
		return zDO2;
	}

	private static bool Matches(ZDO gate, int hash, Vector3 expected)
	{
		if (gate != null && gate.GetPrefab() == hash && gate.GetLong(ZDOVars.s_creator, 0L) == 0L)
		{
			return (gate.GetPosition() - expected).sqrMagnitude < 0.09f;
		}
		return false;
	}

	private static void OnAck(long sender, ZDOID room, int epoch, int index)
	{
		if (!(ZNet.instance == null) && index >= 0 && index < Gates.Length && !(room != currentRoom) && epoch == currentEpoch)
		{
			long num;
			if (ZNet.instance.IsServer())
			{
				num = ZDOMan.GetSessionID();
			}
			else
			{
				num = ((ZNet.instance.GetServerPeer() == null) ? 0 : ZNet.instance.GetServerPeer().m_uid);
			}
			if (sender == num)
			{
				confirmed |= 1 << index;
			}
		}
	}
}
