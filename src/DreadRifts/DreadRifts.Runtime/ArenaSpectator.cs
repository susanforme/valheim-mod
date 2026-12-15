using System;
using System.Linq;
using DreadRifts.Core;
using HarmonyLib;
using UnityEngine;

namespace DreadRifts.Runtime;

internal static class ArenaSpectator
{
	[HarmonyPatch(typeof(GameCamera), "UpdateCamera")]
	private static class Camera
	{
		private static bool Prefix(GameCamera __instance)
		{
			if (!Active)
			{
				return true;
			}
			RiftClient client = Client;
			Player[] array = (from p in Player.GetAllPlayers()
				where (bool)p && p != Player.m_localPlayer && !p.IsDead() && !p.IsTeleporting() && client.Run.Members.Any((Member m) => m.PlayerId == p.GetPlayerID() && m.Present && m.Connected && !m.Dead)
				orderby p.GetPlayerID()
				select p).ToArray();
			int num = Array.FindIndex(array, (Player p) => p.GetPlayerID() == targetId);
			if (num < 0)
			{
				num = 0;
			}
			if (array.Length > 1 && !Menu.IsVisible() && !client.MenuOpen && !Console.IsVisible() && (!Chat.instance || !Chat.instance.HasFocus()))
			{
				if (Input.GetKeyDown(KeyCode.RightArrow))
				{
					num = (num + 1) % array.Length;
				}
				if (Input.GetKeyDown(KeyCode.LeftArrow))
				{
					num = (num + array.Length - 1) % array.Length;
				}
			}
			Vector3 vector = Vector3.back;
			if (array.Length != 0)
			{
				Player obj = array[num];
				targetId = obj.GetPlayerID();
				TargetName = client.Run.Members.First((Member m) => m.PlayerId == targetId).Name;
				lastFocus = obj.transform.position;
				vector = -obj.transform.forward;
			}
			else
			{
				targetId = 0L;
				TargetName = "⟦dr_text_223⟧";
			}
			Vector3 vector2 = lastFocus + Vector3.up * 1.7f;
			Vector3 vector3 = vector2 + vector * 8f + Vector3.up * 4f;
			int mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");
			Vector3 vector4 = vector3 - vector2;
			if (Physics.SphereCast(vector2, 0.25f, vector4.normalized, out var hitInfo, vector4.magnitude, mask, QueryTriggerInteraction.Ignore))
			{
				vector3 = vector2 + vector4.normalized * Mathf.Max(0.5f, hitInfo.distance - 0.3f);
			}
			__instance.transform.position = Vector3.Lerp(__instance.transform.position, vector3, 1f - Mathf.Exp(-5f * Time.unscaledDeltaTime));
			__instance.transform.rotation = Quaternion.LookRotation(vector2 - __instance.transform.position, Vector3.up);
			if ((bool)ZNet.instance)
			{
				ZNet.instance.SetReferencePosition(lastFocus);
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(Hud), "UpdateBlackScreen")]
	private static class DeathScreen
	{
		private static bool Prefix(Hud __instance)
		{
			if (!Active)
			{
				return true;
			}
			CanvasGroup canvasGroup = AccessTools.Field(typeof(Hud), "m_loadingScreen").GetValue(__instance) as CanvasGroup;
			if ((bool)canvasGroup)
			{
				canvasGroup.alpha = 0f;
				canvasGroup.gameObject.SetActive(value: false);
			}
			return false;
		}
	}

	private static bool witnessedDeath;
	private static bool requestedRespawn;
	private static string runId = "";
	private static Vector3 lastFocus;
	private static long targetId;
	public static string TargetName { get; private set; } = "";
	private static RiftClient Client
	{
		get
		{
			if (!Plugin.Instance)
			{
				return null;
			}
			return Plugin.Instance.Client;
		}
	}

	public static bool Active
	{
		get
		{
			RiftClient client = Client;
			if (client != null && client.InTrial && (bool)Game.instance && !Game.instance.IsShuttingDown() && (witnessedDeath || Client.Own.Dead))
			{
				if ((bool)Player.m_localPlayer)
				{
					return Player.m_localPlayer.IsDead();
				}
				return true;
			}
			return false;
		}
	}

	public static void Begin(Player player)
	{
		witnessedDeath = true;
		requestedRespawn = false;
		targetId = 0L;
		runId = Client.Run.Id;
		lastFocus = player.transform.position;
		TargetName = "";
	}

	public static void Reset()
	{
		witnessedDeath = false;
		requestedRespawn = false;
		targetId = 0L;
		runId = "";
		TargetName = "";
	}

	public static void Tick()
	{
		RiftClient client = Client;
		if (client == null || !client.InTrial)
		{
			Reset();
			return;
		}
		if (runId != client.Run.Id)
		{
			Reset();
			runId = client.Run.Id;
			if (client.Run.Checkpoint != null)
			{
				lastFocus = RiftWire.Vec(client.Run.Checkpoint);
			}
		}
		if ((bool)Player.m_localPlayer && !Player.m_localPlayer.IsDead())
		{
			witnessedDeath = false;
			requestedRespawn = false;
			TargetName = "";
		}
		else if (Active && client.Own.Dead && client.ServerNow >= client.Own.RespawnAtMs && !requestedRespawn && client.Run.HasCheckpoint)
		{
			requestedRespawn = true;
			if (Game.instance.IsInvoking("_RequestRespawn") || !Game.instance.WaitingForRespawn())
			{
				Game.instance.RequestRespawn(0f, afterDeath: true);
			}
		}
	}
}
