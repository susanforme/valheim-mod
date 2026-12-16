using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class WispSwarm : MonoBehaviour
{
	private sealed class One
	{
		public Transform T;

		public Vector3 Rate;

		public Vector3 Phase;

		public Vector3 Amp;

		public float Tilt;
	}

	private readonly List<One> flyers = new List<One>();

	internal static void Make(Transform root, Vector3 at, Dictionary<string, string> info)
	{
		GameObject gameObject = new GameObject(Host.Id("TD_Wisps"));
		gameObject.transform.SetParent(root, worldPositionStays: false);
		gameObject.transform.localPosition = at;
		WispSwarm wispSwarm = gameObject.AddComponent<WispSwarm>();
		float num = Info.Num(info, "r", 2.2f);
		float num2 = Info.Num(info, "h", 1.4f);
		float num3 = Mathf.Clamp(Info.Num(info, "thin", 1f), 0.05f, 1f);
		float num4 = Info.Num(info, "tilt", 1f);
		System.Random rng = new System.Random(Mathf.RoundToInt(at.x * 131f + at.z * 31f + at.y * 7f));
		Func<float, float, float> func = (float a, float b) => a + (float)rng.NextDouble() * (b - a);
		KeyValuePair<string, string>[] array = new KeyValuePair<string, string>[4]
		{
			new KeyValuePair<string, string>("blue", "Wisp"),
			new KeyValuePair<string, string>("red", "staff_clusterbombstaff_splinter_projectile"),
			new KeyValuePair<string, string>("green", "staff_greenroots_projectile"),
			new KeyValuePair<string, string>("orb", "fx_Torch_Blue")
		};
		for (int num5 = 0; num5 < array.Length; num5++)
		{
			KeyValuePair<string, string> keyValuePair = array[num5];
			int num6 = Mathf.Clamp((int)Info.Num(info, keyValuePair.Key), 0, (keyValuePair.Key == "orb") ? 24 : 8);
			for (int num7 = 0; num7 < num6; num7++)
			{
				string value = keyValuePair.Value;
				Vector3 position = gameObject.transform.position;
				float scale;
				if (keyValuePair.Key == "orb")
				{
					scale = Info.Num(info, "sc", 3f);
				}
				else
				{
					scale = ((keyValuePair.Key == "blue") ? 1f : 0.9f);
				}
				GameObject gameObject2 = Vfx.Visual(value, position, scale);
				if (gameObject2 == null)
				{
					continue;
				}
				gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: true);
				if (num3 < 1f)
				{
					ParticleSystem[] componentsInChildren = gameObject2.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
					for (int num8 = 0; num8 < componentsInChildren.Length; num8++)
					{
						ParticleSystem.EmissionModule emission = componentsInChildren[num8].emission;
						ParticleSystem.MinMaxCurve rateOverTime = emission.rateOverTime;
						if (rateOverTime.mode == ParticleSystemCurveMode.Constant)
						{
							emission.rateOverTime = rateOverTime.constant * num3;
						}
					}
				}
				wispSwarm.flyers.Add(new One
				{
					T = gameObject2.transform,
					Rate = new Vector3(func(0.5f, 1.1f) * ((rng.Next(2) == 0) ? 1f : (-1f)), func(0.6f, 1.4f), func(0.5f, 1.1f) * ((rng.Next(2) == 0) ? 1f : (-1f))),
					Phase = new Vector3(func(0f, 6.28f), func(0f, 6.28f), func(0f, 6.28f)),
					Amp = new Vector3(num * func(0.7f, 1f), num2 * func(0.5f, 1f), num * func(0.7f, 1f)),
					Tilt = func(-0.5f, 0.5f) * num4
				});
			}
		}
	}

	private void Update()
	{
		if (flyers.Count == 0)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null && (localPlayer.transform.position - transform.position).sqrMagnitude > 6400f)
		{
			return;
		}
		float time = Time.time;
		foreach (One flyer in flyers)
		{
			if (!(flyer.T == null))
			{
				Vector3 localPosition = new Vector3(flyer.Amp.x * Mathf.Cos(flyer.Rate.x * time + flyer.Phase.x), flyer.Amp.y * Mathf.Sin(flyer.Rate.y * time + flyer.Phase.y) + flyer.Tilt * flyer.Amp.x * Mathf.Sin(flyer.Rate.x * time + flyer.Phase.x), flyer.Amp.z * Mathf.Sin(flyer.Rate.z * time + flyer.Phase.z));
				flyer.T.localPosition = localPosition;
			}
		}
	}
}
