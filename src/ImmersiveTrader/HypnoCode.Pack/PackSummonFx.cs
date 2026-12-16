using System;
using System.Collections.Generic;
using HypnoCode.Dungeons;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Pack;

internal sealed class PackSummonFx : MonoBehaviour
{
	private const float MistSeconds = 1.5f;

	private static readonly Dictionary<long, PackSummonFx> live = new Dictionary<long, PackSummonFx>();

	private readonly List<Action<float>> ticks = new List<Action<float>>();

	private readonly List<ParticleSystem> sparks = new List<ParticleSystem>();

	private readonly List<ParticleSystem> flares = new List<ParticleSystem>();

	private readonly List<Light> scrollLights = new List<Light>();

	private readonly List<float> scrollIntensity = new List<float>();

	private Transform scroll;

	private Light lamp;

	private long token;

	private float age;

	private float radius;

	private float height;

	private float seconds;

	private Color colour;

	private string donor;

	private bool burst;

	private bool placing;

	private static Color Colour(string donor)
	{
		return donor switch
		{
			"Boar" => new Color(1f, 0.48f, 0.08f),
			"Wolf" => new Color(0.4f, 0.75f, 1f),
			"Lox" => new Color(1f, 0.76f, 0.18f),
			_ => new Color(0.95f, 0.06f, 0.16f),
		};
	}

	internal static void Show(long token, PackKind kind, Vector3 at, float seconds, bool placing)
	{
		if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
		{
			Stop(token);
			GameObject go = new GameObject("TD juki summon");
			go.transform.position = at;
			PackSummonFx fx = go.AddComponent<PackSummonFx>();
			fx.token = token;
			fx.seconds = seconds;
			fx.placing = placing;
			fx.donor = kind.Donor;
			fx.colour = Colour(kind.Donor);
			ref float reference = ref fx.radius;
			float num;
			if (kind.Donor == "Boar")
			{
				num = 1f;
			}
			else if (kind.Donor == "Wolf")
			{
				num = 1.4f;
			}
			else
			{
				num = ((kind.Donor == "Lox") ? 3f : 2.4f);
			}
			reference = num;
			ref float reference2 = ref fx.height;
			float num2;
			if (kind.Donor == "Boar")
			{
				num2 = 1.3f;
			}
			else if (kind.Donor == "Wolf")
			{
				num2 = 1.7f;
			}
			else
			{
				num2 = ((kind.Donor == "Lox") ? 3.4f : 3f);
			}
			reference2 = num2;
			live[token] = fx;
			if (placing)
			{
				fx.scroll = new GameObject("TD summon scroll").transform;
				fx.scroll.SetParent(go.transform, worldPositionStays: false);
			}
			FxKit.Try("juki summon", "points", fx.Points);
			FxKit.Try("juki summon", "light", () =>
			{
				fx.lamp = Px.Lamp(go.transform, fx.colour, fx.radius * 3.5f, 1.6f, Vector3.up * fx.height * 0.5f, fx.ticks);
			});
			if (placing)
			{
				FxKit.Try("juki summon", "scroll", fx.Scroll);
			}
		}
	}

	internal static void Stop(long token)
	{
		if (live.TryGetValue(token, out var value))
		{
			live.Remove(token);
			if (value != null)
			{
				UnityEngine.Object.Destroy(value.gameObject);
			}
		}
	}

	private void OnDestroy()
	{
		if (live.TryGetValue(token, out var value) && value == this)
		{
			live.Remove(token);
		}
	}

	private void LateUpdate()
	{
		age += Time.deltaTime;
		for (int i = 0; i < ticks.Count; i++)
		{
			try
			{
				ticks[i](age);
			}
			catch (Exception)
			{
				ticks.RemoveAt(i);
				i--;
			}
		}
		if (!burst && age >= seconds)
		{
			burst = true;
			foreach (ParticleSystem spark in sparks)
			{
				if (spark != null)
				{
					spark.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
				}
			}
			foreach (ParticleSystem flare in flares)
			{
				if (flare != null)
				{
					flare.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
				}
			}
			EndScroll();
			FxKit.Try("juki summon", "mist", Mist);
		}
		if (burst)
		{
			float num = Mathf.Clamp01(1f - (age - seconds) / 1.5f);
			if (lamp != null)
			{
				lamp.intensity = 1.6f * num;
			}
			for (int j = 0; j < scrollLights.Count; j++)
			{
				if (scrollLights[j] != null)
				{
					scrollLights[j].intensity = scrollIntensity[j] * num;
				}
			}
		}
		if (age >= seconds + 1.5f + 0.5f)
		{
			UnityEngine.Object.Destroy(gameObject);
		}
	}

	private void Scroll()
	{
		if (!(scroll == null))
		{
			PackSummonScroll.Build(donor, scroll, radius, height, ticks);
			Light[] componentsInChildren = scroll.GetComponentsInChildren<Light>(includeInactive: true);
			foreach (Light light in componentsInChildren)
			{
				scrollLights.Add(light);
				scrollIntensity.Add(light.intensity);
			}
		}
	}

	private void EndScroll()
	{
		if (!(scroll == null))
		{
			ParticleSystem[] componentsInChildren = scroll.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			}
			TrailRenderer[] componentsInChildren2 = scroll.GetComponentsInChildren<TrailRenderer>(includeInactive: true);
			foreach (TrailRenderer obj in componentsInChildren2)
			{
				obj.emitting = false;
				obj.Clear();
			}
		}
	}

	private void Points()
	{
		float[] reach = new float[3] { 0.92f, 1.08f, 1f };
		float[] centre = new float[3] { 0.45f, 0.35f, 0.6f };
		float[] range = new float[3] { 0.42f, 0.3f, 0.38f };
		float[] climb = new float[3] { 1.1f, 1.55f, 0.85f };
		float[] speed = new float[3] { 6.4f, -7.6f, 5.6f };
		Gradient ramp = HandFlames.Ramp(0f, Color.Lerp(colour, Color.white, 0.65f), 1f, 0.3f, colour, 0.9f, 1f, colour * 0.45f, 0f);
		for (int i = 0; i < reach.Length; i++)
		{
			int k = i;
			Transform point = new GameObject("TD summon point " + k).transform;
			point.SetParent(transform, worldPositionStays: false);
			float phase = (float)k * 2.09f;
			Func<float, Vector3> spot = (float t) =>
			{
				float f = t * speed[k] + phase;
				float num = radius * reach[k] * (1f + 0.1f * Mathf.Sin(t * 2.7f + phase));
				return new Vector3(Mathf.Cos(f) * num, height * (centre[k] + range[k] * Mathf.Sin(t * climb[k] + phase * 1.3f)), Mathf.Sin(f) * num);
			};
			point.localPosition = spot(0f);
			FxKit.Try("juki summon", "glow " + k, () =>
			{
				flares.Add(Px.Flare(point, new Color(colour.r, colour.g, colour.b, 0.3f), 0.2f * radius, Vector3.zero, "summon point glow", ticks, flat: false, steady: true));
			});
			FxKit.Try("juki summon", "sparks " + k, () =>
			{
				ParticleSystem particleSystem = HandFlames.Layer("fx_fenring_frost_hand", "pixel_unlit", point);
				if (!(particleSystem == null))
				{
					HandFlames.Setup(particleSystem, 0.02f + 0.016f * radius, 0.35f, 0.7f, 140f, 0.015f * radius, 0.08f, local: false, ramp, 0f, 0.12f, 0.4f, null);
					sparks.Add(particleSystem);
				}
			});
			ticks.Add((float t) =>
			{
				if (!(point == null) && !burst)
				{
					point.localPosition = spot(t);
				}
			});
			if (!placing || !(donor == "Asksvin") || !(scroll != null))
			{
				continue;
			}
			Transform holder = new GameObject("TD summon embers " + k).transform;
			holder.SetParent(scroll, worldPositionStays: false);
			holder.position = point.position;
			ticks.Add((float t) =>
			{
				if (holder != null && point != null && !burst)
				{
					holder.position = point.position;
					holder.rotation = Quaternion.identity;
				}
			});
			FxKit.Try("juki summon", "embers " + k, () =>
			{
				BladeRig.CreateVirtual(holder, new string[4] { "crimson", "goldtips", "goldembers", "goldribbons" }, 0.9f, 0.3f, local: false);
			});
		}
	}

	private void Mist()
	{
		ParticleSystem particleSystem = HandPotion.Clone("vfx_Poison", "poison", "smoke_world", transform);
		particleSystem.transform.localPosition = Vector3.up * height * 0.5f;
		HandFlames.Plain(particleSystem);
		ParticleSystem.MainModule main = particleSystem.main;
		main.loop = false;
		main.duration = 1.5f;
		main.simulationSpace = ParticleSystemSimulationSpace.Local;
		main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.5f);
		main.startSpeed = new ParticleSystem.MinMaxCurve(radius * 1.3f, radius * 2.6f);
		main.startSize = new ParticleSystem.MinMaxCurve(radius * 0.4f, radius * 0.75f);
		main.startColor = new ParticleSystem.MinMaxGradient(new Color(colour.r, colour.g, colour.b, 0.5f), new Color(Mathf.Lerp(colour.r, 1f, 0.5f), Mathf.Lerp(colour.g, 1f, 0.5f), Mathf.Lerp(colour.b, 1f, 0.5f), 0.4f));
		main.maxParticles = 80;
		main.gravityModifier = 0f;
		ParticleSystem.EmissionModule emission = particleSystem.emission;
		emission.enabled = true;
		emission.rateOverTime = 0f;
		emission.rateOverDistance = 0f;
		emission.SetBursts(new ParticleSystem.Burst[1]
		{
			new ParticleSystem.Burst(0f, 56)
		});
		HandPotion.Ball(particleSystem, radius * 0.35f, 1f);
		HandPotion.Pure(particleSystem);
		ParticleSystem.LimitVelocityOverLifetimeModule limitVelocityOverLifetime = particleSystem.limitVelocityOverLifetime;
		limitVelocityOverLifetime.enabled = true;
		limitVelocityOverLifetime.limit = radius * 0.5f;
		limitVelocityOverLifetime.dampen = 0.06f;
		ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = particleSystem.velocityOverLifetime;
		velocityOverLifetime.enabled = false;
		ParticleSystem.NoiseModule noise = particleSystem.noise;
		noise.enabled = false;
		Px.Grow(particleSystem, 0.6f, 1f, 1.4f);
		particleSystem.Play(withChildren: true);
	}
}
