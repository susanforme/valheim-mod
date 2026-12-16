using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal sealed class QuestBeacon : MonoBehaviour
{
	internal float Phase;

	internal Light Lamp;

	internal float Base = 2.2f;

	internal Transform Up;

	private readonly List<Material> mats = new List<Material>();

	private readonly List<Color> bases = new List<Color>();

	private void LateUpdate()
	{
		if ((bool)Up)
		{
			Up.rotation = Quaternion.identity;
		}
	}

	internal void Add(Material m, Color c)
	{
		mats.Add(m);
		bases.Add(c);
	}

	private void Update()
	{
		float num = 0.82f + 0.18f * Mathf.Sin(Time.time * 2.1f + Phase);
		if ((bool)Lamp)
		{
			Lamp.intensity = Base * num;
		}
		for (int i = 0; i < mats.Count; i++)
		{
			if ((bool)mats[i])
			{
				mats[i].color = new Color(bases[i].r, bases[i].g, bases[i].b, bases[i].a * num);
			}
		}
	}
}
