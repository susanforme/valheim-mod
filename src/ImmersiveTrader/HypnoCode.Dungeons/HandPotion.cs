using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class HandPotion
{
	private struct Potion
	{
		internal string Effect;

		internal Color Light;

		internal float Range;

		internal float Intensity;
	}

	internal struct Spec
	{
		internal float Radius;

		internal float Tall;

		internal float Speed0;

		internal float Speed1;

		internal float Life0;

		internal float Life1;

		internal float Rate;

		internal float Width;

		internal float SparkRate;

		internal float SparkSpeed;

		internal float SparkSize;

		internal bool SparkWorld;

		internal float GlowSize;

		internal float GlowBoost;

		internal float GlowCap;
	}

	private static readonly Dictionary<string, Potion> Potions = new Dictionary<string, Potion>
	{
		{
			"health",
			new Potion
			{
				Effect = "vfx_Potion_health_medium",
				Light = new Color(0.96f, 0.0091f, 0.092f),
				Range = 4f,
				Intensity = 2f
			}
		},
		{
			"stamina",
			new Potion
			{
				Effect = "vfx_Potion_stamina_medium",
				Light = new Color(0.96f, 0.85f, 0.0078f),
				Range = 4f,
				Intensity = 2f
			}
		},
		{
			"eitr",
			new Potion
			{
				Effect = "vfx_Potion_eitr_minor",
				Light = new Color(0.93f, 0.34f, 1f),
				Range = 6f,
				Intensity = 2.5f
			}
		},
		{
			"frost",
			new Potion
			{
				Effect = "fx_Potion_frostresist",
				Light = new Color(0.69f, 0.97f, 1f),
				Range = 4f,
				Intensity = 2f
			}
		},
		{
			"fire",
			new Potion
			{
				Effect = "fx_Potion_fireresist",
				Light = new Color(1f, 0.51f, 0f),
				Range = 4f,
				Intensity = 2f
			}
		}
	};

	internal static readonly Spec Hand = new Spec
	{
		Radius = 0.08f,
		Tall = 1.5f,
		Speed0 = 0.4f,
		Speed1 = 0.75f,
		Life0 = 1.1f,
		Life1 = 1.6f,
		Rate = 26f,
		Width = 0.016f,
		SparkRate = 9f,
		SparkWorld = true,
		GlowSize = 0.8f,
		GlowBoost = 2.6f,
		GlowCap = 0.5f
	};

	internal static readonly Spec Chest = new Spec
	{
		Radius = 0.3f,
		Tall = 1.45f,
		Speed0 = 0.3f,
		Speed1 = 0.55f,
		Life0 = 1.5f,
		Life1 = 2.2f,
		Rate = 11f,
		Width = 0.018f,
		SparkRate = 4f,
		SparkWorld = false,
		GlowSize = 1.1f,
		GlowBoost = 1.4f,
		GlowCap = 0.22f
	};

	internal static readonly Spec Rested = new Spec
	{
		Radius = 0.1f,
		Tall = 1.4f,
		Speed0 = 0.25f,
		Speed1 = 0.45f,
		Life0 = 1.4f,
		Life1 = 2f,
		Rate = 9f,
		Width = 0.018f,
		SparkRate = 4f,
		SparkWorld = true,
		GlowSize = 0.8f,
		GlowBoost = 1.4f,
		GlowCap = 0.25f
	};

	internal static bool Has(string look)
	{
		return Potions.ContainsKey(look);
	}

	internal static Light Build(Transform anchor, string look, out float intensity)
	{
		if (!Potions.TryGetValue(look, out var potion))
		{
			throw new InvalidOperationException("no potion look '" + look + "'");
		}
		ParticleSystem swirl = null;
		FxKit.Try(look, "swirl", () =>
		{
			swirl = Swirl(potion.Effect, anchor, Hand, null);
		});
		FxKit.Try(look, "sparks", () =>
		{
			Sparks(potion.Effect, anchor, Hand, null);
		});
		FxKit.Try(look, "glow", () =>
		{
			Glow(potion.Effect, anchor, Hand, null);
		});
		Color wake = ((swirl != null) ? swirl.main.startColor.color : Color.white);
		FxKit.Try(look, "wake", () =>
		{
			FxKit.Wirek(anchor, FxKit.SoftRibbons(), FxKit.Soft(wake, 0.85f), 2, 0.07f, 0f, 6f, 0.5f, 0.02f, 0f, 0f);
		});
		intensity = potion.Intensity * 0.75f;
		GameObject gameObject = new GameObject("TD hand light");
		gameObject.transform.SetParent(anchor, worldPositionStays: false);
		gameObject.transform.localPosition = Vector3.zero;
		Light light = gameObject.AddComponent<Light>();
		light.type = LightType.Point;
		light.color = potion.Light;
		light.range = potion.Range * 0.75f;
		light.intensity = intensity;
		light.shadows = LightShadows.None;
		return light;
	}

	internal static ParticleSystem Clone(string effect, string material, string node, Transform anchor)
	{
		ParticleSystem particleSystem = Fx.CloneSystem(effect, material, node);
		if (particleSystem == null)
		{
			throw new InvalidOperationException("the game's " + effect + " has no system '" + node + "' drawn with " + material);
		}
		particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		Transform transform = particleSystem.transform;
		transform.SetParent(anchor, worldPositionStays: false);
		transform.localPosition = Vector3.zero;
		transform.localRotation = Quaternion.identity;
		transform.localScale = Vector3.one;
		ParticleSystem.MainModule main = particleSystem.main;
		main.loop = true;
		main.playOnAwake = false;
		main.prewarm = false;
		main.startDelay = 0f;
		main.scalingMode = ParticleSystemScalingMode.Local;
		return particleSystem;
	}

	internal static void Ball(ParticleSystem ps, float radius, float tall)
	{
		ParticleSystem.ShapeModule shape = ps.shape;
		shape.enabled = true;
		shape.shapeType = ParticleSystemShapeType.Sphere;
		shape.radius = radius;
		shape.radiusThickness = 1f;
		shape.position = Vector3.zero;
		shape.rotation = Vector3.zero;
		shape.scale = new Vector3(1f, tall, 1f);
	}

	internal static void Opacity(ParticleSystem ps, float factor, float cap)
	{
		ParticleSystem.MainModule main = ps.main;
		Color color = main.startColor.color;
		color.a = Mathf.Min(cap, color.a * factor);
		main.startColor = color;
	}

	internal static void Pure(ParticleSystem ps)
	{
		ParticleSystem.ColorOverLifetimeModule colorOverLifetime = ps.colorOverLifetime;
		colorOverLifetime.enabled = true;
		Gradient gradient = new Gradient();
		gradient.SetKeys(new GradientColorKey[2]
		{
			new GradientColorKey(Color.white, 0f),
			new GradientColorKey(Color.white, 1f)
		}, new GradientAlphaKey[4]
		{
			new GradientAlphaKey(0f, 0f),
			new GradientAlphaKey(1f, 0.032f),
			new GradientAlphaKey(0.97f, 0.47f),
			new GradientAlphaKey(0f, 1f)
		});
		colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);
	}

	internal static ParticleSystem Swirl(string effect, Transform anchor, Spec s, Color? tint)
	{
		ParticleSystem particleSystem = Clone(effect, "ashrain_cinder", "trails", anchor);
		ParticleSystem.MainModule main = particleSystem.main;
		main.simulationSpace = ParticleSystemSimulationSpace.Local;
		main.startLifetime = new ParticleSystem.MinMaxCurve(s.Life0, s.Life1);
		main.startSpeed = new ParticleSystem.MinMaxCurve(s.Speed0, s.Speed1);
		main.startSize = s.Width;
		main.maxParticles = 250;
		if (tint.HasValue)
		{
			main.startColor = new Color(tint.Value.r, tint.Value.g, tint.Value.b, 1f);
			Pure(particleSystem);
		}
		ParticleSystem.EmissionModule emission = particleSystem.emission;
		emission.enabled = true;
		emission.rateOverTime = s.Rate;
		emission.rateOverDistance = 0f;
		emission.SetBursts(new ParticleSystem.Burst[0]);
		Ball(particleSystem, s.Radius, s.Tall);
		ParticleSystem.TrailModule trails = particleSystem.trails;
		trails.minVertexDistance = 0.01f;
		particleSystem.Play(withChildren: true);
		return particleSystem;
	}

	internal static void Sparks(string effect, Transform anchor, Spec s, Color? tint)
	{
		ParticleSystem particleSystem = Clone(effect, "gnista", "flakes", anchor);
		ParticleSystem.MainModule main = particleSystem.main;
		main.simulationSpace = (s.SparkWorld ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local);
		main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.5f);
		float num = ((s.SparkSpeed > 0f) ? s.SparkSpeed : 1f);
		main.startSpeed = new ParticleSystem.MinMaxCurve(0.12f * num, 0.4f * num);
		main.startSize = ((s.SparkSize > 0f) ? s.SparkSize : Mathf.Lerp(0.024f, 0.032f, Mathf.InverseLerp(0.08f, 0.3f, s.Radius)));
		main.maxParticles = 120;
		if (tint.HasValue)
		{
			main.startColor = new Color(tint.Value.r, tint.Value.g, tint.Value.b, 0.85f);
		}
		else
		{
			Opacity(particleSystem, 1.6f, 1f);
		}
		ParticleSystem.EmissionModule emission = particleSystem.emission;
		emission.enabled = true;
		emission.rateOverTime = s.SparkRate;
		emission.rateOverDistance = 0f;
		emission.SetBursts(new ParticleSystem.Burst[0]);
		Ball(particleSystem, s.Radius * 1.25f, 1.4f);
		particleSystem.Play(withChildren: true);
	}

	internal static void Glow(string effect, Transform anchor, Spec s, Color? tint, bool steady = false)
	{
		ParticleSystem particleSystem = Clone(effect, "light_glow", "flare", anchor);
		ParticleSystem.MainModule main = particleSystem.main;
		main.simulationSpace = ParticleSystemSimulationSpace.Local;
		main.duration = 1.9f;
		main.startLifetime = 1.9f;
		main.maxParticles = 4;
		main.startSize = s.GlowSize;
		if (tint.HasValue)
		{
			Color value = tint.Value;
			value.a = Mathf.Min(s.GlowCap, main.startColor.color.a * s.GlowBoost);
			main.startColor = value;
		}
		else
		{
			Opacity(particleSystem, s.GlowBoost, s.GlowCap);
		}
		ParticleSystemRenderer component = particleSystem.GetComponent<ParticleSystemRenderer>();
		if (component != null)
		{
			component.maxParticleSize = 0.35f;
		}
		if (steady)
		{
			Color color = particleSystem.main.startColor.color;
			Px.Steady(particleSystem);
			main = particleSystem.main;
			color.a *= 0.75f;
			main.startColor = color;
			main.startSize = s.GlowSize;
		}
		particleSystem.Play(withChildren: true);
	}
}
