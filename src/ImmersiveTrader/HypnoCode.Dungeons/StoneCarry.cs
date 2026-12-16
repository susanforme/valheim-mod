using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class StoneCarry
{
	private sealed class Loose : MonoBehaviour
	{
		private float born;

		private float fall;

		private bool falling = true;

		internal static void Make(Vector3 world, string prefab)
		{
			GameObject go = new GameObject("DroppedStone");
			go.transform.position = world + Vector3.up * 0.8f;
			GameObject gameObject = Scenery.Decor(prefab, go.transform, new Vector3(0f, 0.25f, 0f), Quaternion.identity, Vector3.one * 1.3f);
			if (gameObject != null)
			{
				Scenery.NoFx(gameObject);
			}
			Use.On(Scenery.Body("DroppedStoneUse", go.transform, new Vector3(0f, 0.4f, 0f), new Vector3(1.3f, 0.9f, 1.3f), "piece"), Host.T("Stone"), () => Host.T("Pick up the stone"), (Humanoid user) =>
			{
				if (!Pick(user, prefab))
				{
					return false;
				}
				UnityEngine.Object.Destroy(go);
				return true;
			});
			go.AddComponent<Loose>().born = Time.time;
		}

		private void Update()
		{
			if (Time.time - born > 600f)
			{
				UnityEngine.Object.Destroy(gameObject);
			}
			else
			{
				if (!falling)
				{
					return;
				}
				fall += 9.81f * Time.deltaTime;
				float num = fall * Time.deltaTime;
				if (Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out var hitInfo, num + 0.3f, LayerMask.GetMask("Default", "static_solid", "piece", "terrain", "Default_small"), QueryTriggerInteraction.Ignore))
				{
					transform.position = hitInfo.point;
					falling = false;
					Fx.Play("sfx_rock_destroyed", hitInfo.point, Quaternion.identity, 3f, 0.6f);
					return;
				}
				transform.position += Vector3.down * num;
				if (Time.time - born > 20f)
				{
					falling = false;
				}
			}
		}
	}

	private sealed class Ticker : MonoBehaviour
	{
		private static Ticker instance;

		internal static void Ensure()
		{
			if (!(instance != null))
			{
				GameObject gameObject = new GameObject("IT dung stone carry");
				UnityEngine.Object.DontDestroyOnLoad(gameObject);
				instance = gameObject.AddComponent<Ticker>();
			}
		}

		private void Update()
		{
			if (Active)
			{
				Player localPlayer = Player.m_localPlayer;
				if (localPlayer == null)
				{
					Active = false;
				}
				else if (localPlayer.IsDead() || localPlayer.IsTeleporting() || localPlayer.transform.position.y < 2500f)
				{
					Drop(localPlayer, message: false);
				}
				else
				{
					localPlayer.HideHandItems(onlyRightHand: false, animation: false);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "GetEquipmentMovementModifier")]
	internal static class SlowDown
	{
		private static void Postfix(Player __instance, ref float __result)
		{
			if (Active && __instance == Player.m_localPlayer)
			{
				__result -= 0.35f;
			}
		}
	}

	[HarmonyPatch(typeof(Player), "SetControls")]
	internal static class NoRun
	{
		private static void Prefix(Player __instance, ref bool run)
		{
			if (Active && !(__instance != Player.m_localPlayer) && run)
			{
				run = false;
				Drop(__instance, message: true);
			}
		}
	}

	internal static bool Active;

	private static GameObject held;

	private static string heldPrefab = "Catapult_ammo";

	private static readonly MethodInfo showHands = AccessTools.Method(typeof(Humanoid), "ShowHandItems");

	internal const float Slow = 0.35f;

	internal static bool Pick(Humanoid user, string prefab = "Catapult_ammo", string label = "stone ball")
	{
		Player player = user as Player;
		if (player == null || player != Player.m_localPlayer)
		{
			return false;
		}
		if (Active)
		{
			player.Message(MessageHud.MessageType.Center, Host.T("You already carry one."));
			return true;
		}
		Active = true;
		heldPrefab = prefab;
		player.HideHandItems();
		held = Scenery.Decor(prefab, player.transform, new Vector3(0f, 1.15f, 0.62f), Quaternion.identity, Vector3.one * 1.3f);
		if (held != null)
		{
			Scenery.NoFx(held);
		}
		Ticker.Ensure();
		player.Message(MessageHud.MessageType.Center, Host.F("You take a {0}. It is heavy: you cannot run with it.", Host.T(label)));
		return true;
	}

	internal static bool Consume()
	{
		if (!Active)
		{
			return false;
		}
		Clear(Player.m_localPlayer);
		return true;
	}

	internal static void Drop(Player player, bool message)
	{
		if (!Active)
		{
			return;
		}
		Vector3 vector = ((player != null) ? (player.transform.position + player.transform.forward * 0.6f) : Vector3.zero);
		string prefab = heldPrefab;
		Clear(player);
		if (player != null)
		{
			Loose.Make(vector + Vector3.up * 0.3f, prefab);
			if (message)
			{
				player.Message(MessageHud.MessageType.Center, Host.T("The stone slips out of your hands."));
			}
		}
	}

	private static void Clear(Player player)
	{
		Active = false;
		if (held != null)
		{
			UnityEngine.Object.Destroy(held);
		}
		held = null;
		if (player != null && showHands != null)
		{
			try
			{
				showHands.Invoke(player, new object[2] { false, true });
			}
			catch (Exception)
			{
			}
		}
	}
}
