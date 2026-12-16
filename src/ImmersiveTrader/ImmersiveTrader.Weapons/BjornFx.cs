using System;
using System.Collections.Generic;
using HypnoCode.Dungeons;
using UnityEngine;

namespace ImmersiveTrader.Weapons;

internal static class BjornFx
{
	private sealed class Fader : MonoBehaviour
	{
		private Light lamp;

		private float start;

		private float length;

		private float age;

		internal void Run(Light l, float intensity, float seconds)
		{
			lamp = l;
			start = intensity;
			length = seconds;
		}

		private void Update()
		{
			age += Time.deltaTime;
			if (!(lamp == null))
			{
				float num = Mathf.Clamp01(1f - age / length);
				lamp.intensity = start * num * num;
			}
		}
	}

	internal sealed class Ticker : MonoBehaviour
	{
		private List<Action<float>> ticks = new List<Action<float>>();

		internal void Set(List<Action<float>> list)
		{
			ticks = list;
		}

		private void Update()
		{
			float time = Time.time;
			for (int i = 0; i < ticks.Count; i++)
			{
				ticks[i](time);
			}
		}
	}

	private static readonly Vector3 SkullCentre;

	internal static Gradient Alpha()
	{
		return HandFlames.Ramp(0f, Color.white, 0.9f, 0.22f, Color.white, 0.8f, 1f, Color.white, 0f);
	}

	internal static Gradient Core(string kind)
	{
		if (kind == "wisp")
		{
			return WeaponKit.Ramp(new Color(1.7f, 2.2f, 1.2f), new Color(0.45f, 1.5f, 0.25f));
		}
		return WeaponKit.Ramp(new Color(1.8f, 1.9f, 2.4f), new Color(0.4f, 0.7f, 2f));
	}

	internal static Gradient Edge(string kind)
	{
		if (kind == "wisp")
		{
			return WeaponKit.Ramp(new Color(0.35f, 1.6f, 0.2f), new Color(0.02f, 0.45f, 0.05f));
		}
		return WeaponKit.Ramp(new Color(0.5f, 0.9f, 2.2f), new Color(0.05f, 0.2f, 0.8f));
	}

	internal static Color Tint(string kind)
	{
		if (kind == "wisp")
		{
			return new Color(0.45f, 1f, 0.3f);
		}
		return new Color(0.55f, 0.75f, 1f);
	}

	internal static ParticleSystem Flame(Transform parent, Gradient core, Gradient edge)
	{
		ParticleSystem particleSystem = Fx.CloneSystem("SwordDyrnwyn", "flameball_flipbook_gradient", "Burny vfx") ?? Fx.CloneSystem("fx_Torch_Basic", "flameball_flipbook_gradient");
		if (particleSystem == null)
		{
			return null;
		}
		for (int num = particleSystem.transform.childCount - 1; num >= 0; num--)
		{
			UnityEngine.Object.DestroyImmediate(particleSystem.transform.GetChild(num).gameObject);
		}
		particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		ParticleSystemRenderer component = particleSystem.GetComponent<ParticleSystemRenderer>();
		if (component != null)
		{
			component.renderMode = ParticleSystemRenderMode.Billboard;
			component.velocityScale = 0f;
			component.lengthScale = 1f;
			component.alignment = ParticleSystemRenderSpace.View;
		}
		ParticleSystem.EmissionModule emission = particleSystem.emission;
		emission.rateOverDistance = 0f;
		particleSystem.transform.SetParent(parent, worldPositionStays: false);
		particleSystem.transform.localPosition = Vector3.zero;
		particleSystem.transform.localRotation = Quaternion.identity;
		particleSystem.transform.localScale = Vector3.one;
		ParticleSystem.CustomDataModule customData = particleSystem.customData;
		customData.enabled = true;
		customData.SetMode(ParticleSystemCustomData.Custom1, ParticleSystemCustomDataMode.Color);
		customData.SetColor(ParticleSystemCustomData.Custom1, new ParticleSystem.MinMaxGradient(core));
		customData.SetMode(ParticleSystemCustomData.Custom2, ParticleSystemCustomDataMode.Color);
		customData.SetColor(ParticleSystemCustomData.Custom2, new ParticleSystem.MinMaxGradient(edge));
		return particleSystem;
	}

	private static Gradient Sparks(string kind)
	{
		if (kind == "wisp")
		{
			return HandFlames.Ramp(0f, new Color(0.95f, 1f, 0.8f), 1f, 0.3f, new Color(0.5f, 1f, 0.3f), 0.9f, 1f, new Color(0.1f, 0.5f, 0.05f), 0f);
		}
		return HandFlames.Ramp(0f, Color.white, 1f, 0.25f, new Color(0.6f, 0.8f, 1f), 1f, 1f, new Color(0.2f, 0.3f, 1f), 0f);
	}

	private static void Try(string what, Action build)
	{
		try
		{
			build();
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Bjorn staff effect '" + what + "': " + ex.Message);
		}
	}

	internal static void Aura(string kind, Transform at, List<Action<float>> ticks)
	{
		Color tint = Tint(kind);
		Try("light", () =>
		{
			Px.Lamp(at, tint, (kind == "storm") ? 7f : 6.5f, (kind == "wisp") ? 1.5f : 1.8f, SkullCentre, ticks);
		});
		Try("glow", () =>
		{
			Px.Flare(at, new Color(tint.r, tint.g, tint.b, 0.22f), 0.75f, SkullCentre, "bjorn glow", ticks);
		});
		if (kind == "wisp")
		{
			Try("flame", () =>
			{
				ParticleSystem particleSystem = Flame(at, Core(kind), Edge(kind));
				if (!(particleSystem == null))
				{
					particleSystem.transform.localPosition = SkullCentre;
					HandFlames.Setup(particleSystem, 0.4f, 0.35f, 0.7f, 20f, 0.09f, 0.5f, local: false, Alpha(), 0f, 0.1f, 0.7f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.15f)));
				}
			});
			for (int num = 0; num < 3; num++)
			{
				int k = num;
				Try("orbit " + k, () =>
				{
					Transform wisp = new GameObject("TD bjorn orbit " + k).transform;
					wisp.SetParent(at, worldPositionStays: false);
					ParticleSystem particleSystem = Flame(wisp, Core(kind), Edge(kind));
					if (particleSystem != null)
					{
						HandFlames.Setup(particleSystem, 0.075f, 0.18f, 0.32f, 26f, 0.008f, 0.15f, local: true, Alpha(), 0f, 0.03f, 0.3f, new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.1f)));
					}
					ParticleSystem particleSystem2 = HandFlames.Layer("fx_fenring_frost_hand", "pixel_unlit", wisp);
					if (particleSystem2 != null)
					{
						HandFlames.Setup(particleSystem2, 0.012f, 0.35f, 0.7f, 12f, 0.015f, 0.15f, local: true, Sparks(kind), 0.03f, 0.3f, 0.45f, null);
					}
					float radius = 0.24f + 0.045f * (float)k;
					float speed = (4.5f + 1.3f * (float)k) * ((k % 2 == 0) ? 1f : (-1f));
					float phase = (float)k * 2.1f;
					float tilt = 25f * (float)(k - 1);
					ticks.Add((float t) =>
					{
						if (!(wisp == null))
						{
							float num2 = t * speed + phase;
							Vector3 vector = new Vector3(Mathf.Cos(num2) * radius, 0.045f * Mathf.Sin(num2 * 1.7f), Mathf.Sin(num2) * radius);
							wisp.localPosition = SkullCentre + Quaternion.Euler(tilt, 0f, tilt * 0.5f) * vector;
						}
					});
				});
			}
			return;
		}
		Try("sparks", () =>
		{
			ParticleSystem particleSystem = Px.Emitter(at, "storm sparks", WeaponKit.Pixel());
			Px.Configure(particleSystem, world: true, 0.25f, 0.55f, 0.7f, 2.2f, 0.018f, 0.045f, 44f, 160);
			particleSystem.transform.localPosition = SkullCentre;
			ParticleSystem.ShapeModule shape = particleSystem.shape;
			shape.enabled = true;
			shape.shapeType = ParticleSystemShapeType.Sphere;
			shape.radius = 0.135f;
			shape.radiusThickness = 1f;
			ParticleSystem.MainModule main = particleSystem.main;
			main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.6f, 0.8f, 1f, 1f), Color.white);
			Px.Fade(particleSystem, 0.05f, 0.5f);
			Px.Wander(particleSystem, 0.5f, 3f);
			particleSystem.Play(withChildren: true);
		});
		Try("core", () =>
		{
			ParticleSystem particleSystem = Flame(at, Core(kind), Edge(kind));
			if (!(particleSystem == null))
			{
				particleSystem.transform.localPosition = SkullCentre;
				HandFlames.Setup(particleSystem, 0.3f, 0.15f, 0.3f, 14f, 0.06f, 0.1f, local: false, Alpha(), 0f, 0.2f, 1.2f, new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.1f)));
			}
		});
	}

	internal static void Ground(string preset, Transform root, float scale = 1f)
	{
		switch (preset)
		{
		case "wispflight":
			WispFlight(root, 1f);
			break;
		case "wisppiece":
			WispFlight(root, 0.55f);
			break;
		case "wisphit":
			WispBurst(root, scale);
			break;
		case "greenpatch":
			GreenFire(root, 3f, 7f);
			break;
		case "stormhit":
			StormBurst(root);
			break;
		}
	}

	private static void Flash(Transform at, Color color, float range, float intensity, float seconds, Vector3 local)
	{
		GameObject gameObject = new GameObject("TD bjorn flash");
		gameObject.transform.SetParent(at, worldPositionStays: false);
		gameObject.transform.localPosition = local;
		Light light = gameObject.AddComponent<Light>();
		light.type = LightType.Point;
		light.color = color;
		light.range = range;
		light.intensity = intensity;
		light.shadows = LightShadows.None;
		gameObject.AddComponent<Fader>().Run(light, intensity, seconds);
	}

	private static ParticleSystem.MinMaxGradient RainbowRandom()
	{
		Gradient gradient = new Gradient();
		gradient.SetKeys(new GradientColorKey[6]
		{
			new GradientColorKey(new Color(1f, 0.2f, 0.2f), 0f),
			new GradientColorKey(new Color(1f, 0.8f, 0.1f), 0.2f),
			new GradientColorKey(new Color(0.3f, 1f, 0.3f), 0.4f),
			new GradientColorKey(new Color(0.2f, 0.9f, 1f), 0.6f),
			new GradientColorKey(new Color(0.4f, 0.4f, 1f), 0.8f),
			new GradientColorKey(new Color(0.9f, 0.3f, 1f), 1f)
		}, new GradientAlphaKey[2]
		{
			new GradientAlphaKey(1f, 0f),
			new GradientAlphaKey(1f, 1f)
		});
		ParticleSystem.MinMaxGradient result = new ParticleSystem.MinMaxGradient(gradient);
		result.mode = ParticleSystemGradientMode.RandomColor;
		return result;
	}

	private static void WispFlight(Transform root, float k)
	{
		List<Action<float>> ticks = new List<Action<float>>();
		Color tint = Tint("wisp");
		Try("wisp light", () =>
		{
			Px.Lamp(root, tint, 2.2f * k, 0.6f, Vector3.zero, ticks, steady: true);
		});
		Try("wisp gas", () =>
		{
			ScrollFx.ToxicSmoke(root, 0.12f * k, 34f, 0.4f * k, 0.75f * k, world: false);
		});
		Try("wisp rainbow", () =>
		{
			BjornGas.Orbit(root, 6, 0.38f * k, 0.04f, 0.2f, ticks);
		});
		if (ticks.Count > 0)
		{
			root.gameObject.AddComponent<Ticker>().Set(ticks);
		}
	}

	private static void WispBurst(Transform root, float k)
	{
		Try("wisp burst rainbow", () =>
		{
			ParticleSystem particleSystem = Px.Emitter(root, "wisp burst rainbow", WeaponKit.Pixel(), ParticleSystemRenderMode.Billboard, 0.2f);
			Px.Configure(particleSystem, world: true, 0.6f, 1.2f, 2f * k, 7f * k, 0.04f * k, 0.1f * k, 0f, 240);
			ParticleSystem.ShapeModule shape = particleSystem.shape;
			shape.enabled = true;
			shape.shapeType = ParticleSystemShapeType.Sphere;
			shape.radius = 0.3f * k;
			shape.radiusThickness = 1f;
			ParticleSystem.MainModule main = particleSystem.main;
			main.loop = false;
			main.duration = 0.2f;
			main.gravityModifier = 0.5f;
			main.startColor = RainbowRandom();
			particleSystem.emission.SetBursts(new ParticleSystem.Burst[1]
			{
				new ParticleSystem.Burst(0f, (short)Mathf.RoundToInt(100f * k))
			});
			Px.Fade(particleSystem, 0.05f, 0.5f);
			particleSystem.Play(withChildren: true);
		});
		Flash(root, new Color(0.5f, 1f, 0.5f), 5f * k, 1.5f * k, 0.5f, new Vector3(0f, 0.5f, 0f));
	}

	private static void GreenFire(Transform root, float radius, float seconds)
	{
		List<Action<float>> ticks = new List<Action<float>>();
		Try("gas cloud", () =>
		{
			BjornGas.Cloud(root, radius, 0.55f, seconds - 1.5f, ticks);
		});
		Try("gas balls", () =>
		{
			BjornGas.Rising(root, 14, radius * 0.85f, 3.2f, 0.04f, 0.2f, ticks);
		});
		Try("gas light", () =>
		{
			Px.Lamp(root, new Color(0.45f, 1f, 0.3f), radius * 2f, 0.4f, new Vector3(0f, 0.7f, 0f), ticks, steady: true);
		});
		if (ticks.Count > 0)
		{
			root.gameObject.AddComponent<Ticker>().Set(ticks);
		}
	}

	internal static void StormBurst(Transform root)
	{
		Try("storm sparks", () =>
		{
			ParticleSystem particleSystem = Px.Emitter(root, "storm burst", WeaponKit.Pixel());
			Px.Configure(particleSystem, world: true, 0.4f, 1f, 4f, 16f, 0.03f, 0.09f, 0f, 420);
			ParticleSystem.ShapeModule shape = particleSystem.shape;
			shape.enabled = true;
			shape.shapeType = ParticleSystemShapeType.Sphere;
			shape.radius = 0.3f;
			shape.radiusThickness = 1f;
			ParticleSystem.MainModule main = particleSystem.main;
			main.loop = false;
			main.duration = 0.2f;
			main.gravityModifier = 0.4f;
			main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.6f, 0.8f, 1f, 1f), Color.white);
			particleSystem.emission.SetBursts(new ParticleSystem.Burst[1]
			{
				new ParticleSystem.Burst(0f, 260)
			});
			Px.Fade(particleSystem, 0.03f, 0.6f);
			Px.Wander(particleSystem, 0.8f, 4f);
			particleSystem.Play(withChildren: true);
		});
		Try("storm flame", () =>
		{
			ParticleSystem particleSystem = Flame(root, Core("storm"), Edge("storm"));
			if (!(particleSystem == null))
			{
				HandFlames.Setup(particleSystem, 1.6f, 0.2f, 0.4f, 0f, 0.25f, 0.2f, local: false, Alpha(), 2f, 7f, 1.5f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.1f)));
				particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
				ParticleSystem.MainModule main = particleSystem.main;
				main.loop = false;
				main.duration = 0.15f;
				ParticleSystem.EmissionModule emission = particleSystem.emission;
				emission.rateOverTime = 0f;
				emission.SetBursts(new ParticleSystem.Burst[1]
				{
					new ParticleSystem.Burst(0f, 34)
				});
				particleSystem.Clear(withChildren: true);
				particleSystem.Play(withChildren: true);
			}
		});
		Try("storm core", () =>
		{
			ParticleSystem particleSystem = Flame(root, Core("storm"), Edge("storm"));
			if (!(particleSystem == null))
			{
				HandFlames.Setup(particleSystem, 3.2f, 0.18f, 0.3f, 0f, 0.1f, 0.2f, local: false, Alpha(), 0f, 0.5f, 0.4f, new AnimationCurve(new Keyframe(0f, 0.3f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0.2f)));
				particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
				ParticleSystem.MainModule main = particleSystem.main;
				main.loop = false;
				main.duration = 0.1f;
				ParticleSystem.EmissionModule emission = particleSystem.emission;
				emission.rateOverTime = 0f;
				emission.SetBursts(new ParticleSystem.Burst[1]
				{
					new ParticleSystem.Burst(0f, 4)
				});
				particleSystem.Clear(withChildren: true);
				particleSystem.Play(withChildren: true);
			}
		});
		Try("storm shock", () =>
		{
			ParticleSystem particleSystem = Px.Emitter(root, "storm shock", WeaponKit.Disc() ?? WeaponKit.Pixel(), ParticleSystemRenderMode.HorizontalBillboard, 1f);
			particleSystem.transform.localPosition = new Vector3(0f, 0.15f, 0f);
			Px.Configure(particleSystem, world: false, 0.5f, 0.5f, 0f, 0f, 1f, 1f, 0f, 4);
			ParticleSystem.MainModule main = particleSystem.main;
			main.loop = false;
			main.duration = 0.1f;
			main.startColor = new Color(0.75f, 0.88f, 1f, 0.85f);
			particleSystem.emission.SetBursts(new ParticleSystem.Burst[1]
			{
				new ParticleSystem.Burst(0f, 1)
			});
			ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = particleSystem.sizeOverLifetime;
			sizeOverLifetime.enabled = true;
			sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(6f, new AnimationCurve(new Keyframe(0f, 0.08f), new Keyframe(0.35f, 0.7f), new Keyframe(1f, 1f)));
			Px.Fade(particleSystem, 0.05f, 0.7f);
			particleSystem.Play(withChildren: true);
		});
		root.gameObject.AddComponent<BjornBolts>();
		List<Action<float>> ticks = new List<Action<float>>();
		Try("strike glow", () =>
		{
			Px.Flare(root, new Color(1f, 0.3f, 0.4f, 0.55f), 4.5f, new Vector3(0f, 0.5f, 0f), "storm strike glow", ticks);
		});
		Try("strike ground", () =>
		{
			Px.Flare(root, new Color(1f, 0.35f, 0.45f, 0.5f), 4.5f, new Vector3(0f, 0.12f, 0f), "storm strike ground", ticks, flat: true);
		});
		Try("strike rings", () =>
		{
			ParticleSystem particleSystem = Px.Emitter(root, "storm rings", WeaponKit.Disc() ?? WeaponKit.Pixel(), ParticleSystemRenderMode.Billboard, 0.2f);
			particleSystem.transform.localPosition = new Vector3(0f, 0.3f, 0f);
			particleSystem.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
			Px.Configure(particleSystem, world: true, 0.5f, 0.6f, 7.5f, 9f, 0.05f, 0.09f, 0f, 260);
			ParticleSystem.ShapeModule shape = particleSystem.shape;
			shape.enabled = true;
			shape.shapeType = ParticleSystemShapeType.Circle;
			shape.radius = 0.15f;
			shape.radiusThickness = 0f;
			shape.arc = 360f;
			ParticleSystem.MainModule main = particleSystem.main;
			main.loop = false;
			main.duration = 0.4f;
			main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.25f, 0.35f, 0.95f), new Color(1f, 0.6f, 0.65f, 0.95f));
			particleSystem.emission.SetBursts(new ParticleSystem.Burst[2]
			{
				new ParticleSystem.Burst(0f, 80),
				new ParticleSystem.Burst(0.22f, 80)
			});
			Px.Fade(particleSystem, 0.1f, 0.6f);
			particleSystem.Play(withChildren: true);
		});
		Flash(root, new Color(1f, 0.55f, 0.6f), 4.5f, 12f, 0.6f, new Vector3(0f, 0.6f, 0f));
		if (ticks.Count > 0)
		{
			root.gameObject.AddComponent<Ticker>().Set(ticks);
		}
	}

	static BjornFx()
	{
		SkullCentre = new Vector3(0f, -0.105f, 0f);
	}
}
