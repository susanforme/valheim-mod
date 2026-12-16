using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader.Roots;

public sealed class RnrInsectProducer : MonoBehaviour
{
	public bool Flies;

	public float Radius = 3f;

	internal bool ClockReady;

	internal bool WasAllowed;

	private static readonly HashSet<RnrInsectProducer> Active = new HashSet<RnrInsectProducer>();

	private void OnEnable()
	{
		Active.Add(this);
		ClockReady = false;
	}

	private void OnDisable()
	{
		Active.Remove(this);
		ClockReady = false;
	}

	internal static void Nearby(Terminal terminal)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer)
		{
			terminal.AddString("Enter a world first.");
			return;
		}
		int num = 0;
		foreach (RnrInsectProducer item in Active)
		{
			if ((bool)item && !((item.transform.position - localPlayer.transform.position).sqrMagnitude > 400f))
			{
				ZNetView component = item.GetComponent<ZNetView>();
				if ((bool)component && component.IsValid())
				{
					ZDO zDO = component.GetZDO();
					terminal.AddString((item.Flies ? "Potted Flytrap" : "Mosquito Trap") + ": " + zDO.GetInt(ZDOVars.s_level) + "/4; " + item.Progress() + "; " + (item.Blocked() ?? "Working") + "; " + (component.IsOwner() ? "owner" : "remote owner"));
					num++;
				}
			}
		}
		if (num == 0)
		{
			terminal.AddString("No traps within 20 m.");
		}
	}

	internal string Progress()
	{
		ZNetView component = GetComponent<ZNetView>();
		if (!component || !component.IsValid())
		{
			return "Waiting for world";
		}
		ZDO zDO = component.GetZDO();
		if (zDO.GetInt(ZDOVars.s_level) >= 4)
		{
			return "Storage full";
		}
		float num = Mathf.Clamp(zDO.GetFloat(ZDOVars.s_product), 0f, 1200f);
		int num2 = Mathf.CeilToInt(1200f - num);
		return "Next " + (Flies ? "Fly" : "Needle") + ": " + Mathf.FloorToInt(num * 100f / 1200f) + "% (" + (num2 / 60).ToString("00") + ":" + (num2 % 60).ToString("00") + " active time left)";
	}

	public string Blocked()
	{
		if (EnvMan.IsWet())
		{
			if (!Flies)
			{
				return "Mosquitoes do not fly in the rain.";
			}
			return "Flies do not fly in the rain.";
		}
		float num = Math.Max(0.1f, (Flies ? RootsModule.FlytrapSpacing : RootsModule.MosquitoSpacing).Value);
		foreach (RnrInsectProducer item in Active)
		{
			if ((bool)item && !(item == this) && item.Flies == Flies)
			{
				ZNetView component = item.GetComponent<ZNetView>();
				if ((bool)component && component.IsValid() && (item.transform.position - transform.position).sqrMagnitude < num * num)
				{
					return Flies ? "Flytrap planters are too close together." : "Mosquito traps are too close together.";
				}
			}
		}
		return null;
	}
}
