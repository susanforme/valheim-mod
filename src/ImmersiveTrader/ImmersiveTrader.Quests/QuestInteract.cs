using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal sealed class QuestInteract : MonoBehaviour, Hoverable, Interactable
{
	internal string Title;

	internal string Prompt;

	internal Func<Player, bool> Action;

	private const float Reach = 3f;

	private const float Facing = 30f;

	private static readonly MethodInfo TakeInput = AccessTools.Method(typeof(Player), "TakeInput");

	private float asked = -1f;

	private float pressed = -1f;

	public string GetHoverText()
	{
		return Localization.instance.Localize(Title + "\n[<color=yellow><b>$KEY_Use</b></color>] " + Prompt);
	}

	public string GetHoverName()
	{
		return Title;
	}

	public float GetHoverOffset()
	{
		return 0.8f;
	}

	public bool Interact(Humanoid user, bool hold, bool alt)
	{
		if (hold || !(user is Player arg) || Action == null)
		{
			return false;
		}
		asked = Time.time;
		return Action(arg);
	}

	public bool UseItem(Humanoid user, ItemDrop.ItemData item)
	{
		return false;
	}

	private void Start()
	{
		QuestMarkers.ForInteract(this);
	}

	private void Update()
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer || localPlayer.IsDead() || Action == null)
		{
			return;
		}
		float num = Utils.DistanceXZ(localPlayer.transform.position, transform.position);
		if (num > 3f || Mathf.Abs(localPlayer.transform.position.y - transform.position.y) > 4f)
		{
			pressed = -1f;
		}
		else if (pressed < 0f)
		{
			if (Meant(localPlayer))
			{
				pressed = Time.time;
			}
		}
		else if (!(Time.time - pressed < 0.3f))
		{
			bool flag = asked < pressed - 0.05f;
			pressed = -1f;
			if (flag)
			{
				Plugin.Instance.LoggerGarden("Quest thing '" + Title + "': [E] was pressed " + num.ToString("F1") + " m from it and the game never asked it; the thing does its task by itself.");
				QuestTrouble.KeyTaken(Title);
				asked = Time.time;
				Action(localPlayer);
			}
		}
	}

	private bool Meant(Player player)
	{
		if ((!ZInput.GetButtonDown("Use") && !ZInput.GetButtonDown("JoyUse")) || Hud.InRadial() || !QuestKey.Clear)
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
		Vector3 to = transform.position - mainCamera.transform.position;
		if (!(to.sqrMagnitude < 0.01f))
		{
			return Vector3.Angle(mainCamera.transform.forward, to) <= 30f;
		}
		return true;
	}

	private void OnDestroy()
	{
		QuestMarkers.Released(this);
	}
}
