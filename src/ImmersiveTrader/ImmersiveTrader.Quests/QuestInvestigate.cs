using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal sealed class QuestInvestigate : MonoBehaviour, Hoverable, Interactable
{
	internal const float Seconds = 2f;

	internal const float Reach = 2f;

	private const float Moved = 0.25f;

	private const float Speed = 0.6f;

	private const float Carried = 1.5f;

	private const float Facing = 30f;

	internal Action? Done;

	internal QuestDef? Quest;

	internal float Duration = 2f;

	internal bool Locks;

	internal string? Label;

	internal float Near = 2f;

	internal bool Hands;

	internal Func<bool>? Ready;

	internal Vector3 Centre;

	private static QuestInvestigate? running;

	private static float since;

	private static Vector3 kneltAt;

	private static bool struck;

	private const float HandsEvery = 1f;

	private static float nextHands;

	private float began = -1f;

	private float pressed = -1f;

	private static readonly MethodInfo? StopEmote = AccessTools.Method(typeof(Player), "StopEmote");

	private static readonly MethodInfo? TakeInput = AccessTools.Method(typeof(Player), "TakeInput");

	internal static float RunningDuration
	{
		get
		{
			if (!running)
			{
				return 2f;
			}
			return running.Duration;
		}
	}

	internal static bool Running(out float progress)
	{
		progress = (running ? Mathf.Clamp01((Time.time - since) / running.Duration) : 0f);
		return running;
	}

	internal static bool Held(Player player)
	{
		if ((bool)running && running.Locks)
		{
			return player == Player.m_localPlayer;
		}
		return false;
	}

	internal static bool Holds(Character character)
	{
		if ((bool)running)
		{
			return character == Player.m_localPlayer;
		}
		return false;
	}

	internal static void Struck()
	{
		if ((bool)running)
		{
			struck = true;
		}
	}

	private float Nearest(Vector3 from, out Vector3 at)
	{
		float num = float.MaxValue;
		at = base.transform.TransformPoint(Centre);
		foreach (Transform item in base.transform)
		{
			if (!(item.name != "paw"))
			{
				float num2 = Utils.DistanceXZ(from, item.position);
				if (num2 < num)
				{
					num = num2;
					at = item.position;
				}
			}
		}
		if (!(num < float.MaxValue))
		{
			return Utils.DistanceXZ(from, at);
		}
		return num;
	}

	private bool InReach(Player? player)
	{
		Vector3 at;
		if (player != null && (bool)player)
		{
			return Nearest(player.transform.position, out at) <= Near;
		}
		return false;
	}

	public string GetHoverText()
	{
		if (!(running == this) && InReach(Player.m_localPlayer))
		{
			return Localization.instance.Localize("[<color=yellow><b>$KEY_Use</b></color>] " + (Label ?? Tr.T("Investigate")));
		}
		return "";
	}

	public string GetHoverName()
	{
		return Label ?? Tr.T("Investigate");
	}

	public float GetHoverOffset()
	{
		return 0.8f;
	}

	public bool Interact(Humanoid user, bool hold, bool alt)
	{
		if (hold || Done == null || (bool)running || !(user is Player player) || player != Player.m_localPlayer || !InReach(player))
		{
			return false;
		}
		if (Ready != null && !Ready())
		{
			return false;
		}
		Vector3 vector = transform.TransformPoint(Centre) - player.transform.position;
		vector.y = 0f;
		if (vector.sqrMagnitude > 0.01f)
		{
			Quaternion rotation = Quaternion.LookRotation(vector.normalized);
			player.transform.rotation = rotation;
			Rigidbody component = player.GetComponent<Rigidbody>();
			if ((bool)component)
			{
				component.rotation = rotation;
			}
		}
		try
		{
			player.StartEmote("kneel");
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Investigate: the kneeling could not be started (" + ex.Message + "); going on without it.");
		}
		running = this;
		since = (began = Time.time);
		nextHands = since + 1f;
		kneltAt = player.transform.position;
		struck = false;
		return false;
	}

	public bool UseItem(Humanoid user, ItemDrop.ItemData item)
	{
		return false;
	}

	private void Update()
	{
		Player localPlayer = Player.m_localPlayer;
		if (running == this)
		{
			if ((bool)localPlayer && !localPlayer.IsDead() && !struck)
			{
				bool num;
				if (!Locks)
				{
					if ((localPlayer.transform.position - kneltAt).sqrMagnitude > 0.0625f)
					{
						goto IL_0099;
					}
					num = localPlayer.GetVelocity().magnitude > 0.6f;
				}
				else
				{
					num = (localPlayer.transform.position - kneltAt).sqrMagnitude > 2.25f;
				}
				if (!num)
				{
					if (Time.time - since >= Duration)
					{
						Finish();
					}
					else
					{
						if (!Hands || !(Time.time >= nextHands))
						{
							return;
						}
						nextHands = Time.time + 1f;
						try
						{
							ZSyncAnimation component = localPlayer.GetComponent<ZSyncAnimation>();
							if ((bool)component)
							{
								component.SetTrigger("interact");
							}
							return;
						}
						catch (Exception)
						{
							return;
						}
					}
					return;
				}
			}
			goto IL_0099;
		}
		if (!localPlayer || localPlayer.IsDead() || Done == null || (bool)running)
		{
			return;
		}
		float d = Nearest(localPlayer.transform.position, out var at);
		if (pressed < 0f)
		{
			if (Meant(localPlayer, at, d))
			{
				pressed = Time.time;
			}
		}
		else if (!(Time.time - pressed < 0.3f))
		{
			bool flag = began < pressed - 0.05f;
			pressed = -1f;
			if (flag)
			{
				Plugin.Instance.LoggerGarden("Investigate: [E] was pressed " + d.ToString("F1") + " m from a trace" + ((Quest != null) ? (" of " + Quest.Id) : "") + " and nothing began; the looking begins by itself.");
				QuestTrouble.KeyTaken("a trace" + ((Quest != null) ? (" of " + Quest.Id) : ""));
				Interact(localPlayer, hold: false, alt: false);
			}
		}
		return;
		IL_0099:
		Break(localPlayer);
	}

	private bool Meant(Player player, Vector3 at, float d)
	{
		if (d > Near || (!ZInput.GetButtonDown("Use") && !ZInput.GetButtonDown("JoyUse")) || Hud.InRadial() || !QuestKey.Clear)
		{
			return false;
		}
		try
		{
			if (TakeInput != null && !(bool)TakeInput.Invoke(player, null))
			{
				return false;
			}
		}
		catch (Exception)
		{
		}
		GameObject hoverObject = player.GetHoverObject();
		if ((bool)hoverObject)
		{
			if (!(hoverObject == gameObject))
			{
				return hoverObject.transform.IsChildOf(transform);
			}
			return true;
		}
		Camera mainCamera = Utils.GetMainCamera();
		if (!mainCamera)
		{
			return true;
		}
		Vector3 to = at - mainCamera.transform.position;
		if (!(to.sqrMagnitude < 0.01f))
		{
			return Vector3.Angle(mainCamera.transform.forward, to) <= 30f;
		}
		return true;
	}

	private void Finish()
	{
		if (running == this)
		{
			running = null;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null && (bool)localPlayer && !localPlayer.IsDead())
		{
			StopEmote?.Invoke(localPlayer, null);
		}
		Action? done = Done;
		Done = null;
		done?.Invoke();
	}

	private void OnDisable()
	{
		if (running == this)
		{
			Break(Player.m_localPlayer);
		}
	}

	private static void Break(Player? player)
	{
		running = null;
		struck = false;
		if (player != null && (bool)player && !player.IsDead())
		{
			StopEmote?.Invoke(player, null);
		}
	}
}
