using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Dungeons;

internal static class Px
{
	internal static Color Hdr(float hue, float saturation, float value)
	{
		return Color.HSVToRGB(Mathf.Repeat(hue, 1f), Mathf.Clamp01(saturation), value, hdr: true);
	}

	internal static ParticleSystem Emitter(Transform parent, string name, Material material, ParticleSystemRenderMode mode = ParticleSystemRenderMode.Billboard, float maxSize = 0.06f)
	{
		if (material == null)
		{
			throw new InvalidOperationException("the game's material for " + name + " was not found");
		}
		GameObject gameObject = new GameObject("TD " + name);
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		ParticleSystem particleSystem = gameObject.AddComponent<ParticleSystem>();
		particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		ParticleSystem.MainModule main = particleSystem.main;
		main.loop = true;
		main.duration = 1f;
		main.playOnAwake = false;
		main.prewarm = false;
		main.gravityModifier = 0f;
		main.scalingMode = ParticleSystemScalingMode.Local;
		main.startRotation = 0f;
		main.startColor = Color.white;
		ParticleSystemRenderer component = gameObject.GetComponent<ParticleSystemRenderer>();
		component.sharedMaterial = material;
		component.renderMode = mode;
		component.shadowCastingMode = ShadowCastingMode.Off;
		component.receiveShadows = false;
		component.minParticleSize = 0f;
		component.maxParticleSize = maxSize;
		return particleSystem;
	}

	internal static void Configure(ParticleSystem ps, bool world, float life0, float life1, float speed0, float speed1, float size0, float size1, float rate, int max)
	{
		ParticleSystem.MainModule main = ps.main;
		main.simulationSpace = (world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local);
		main.startLifetime = new ParticleSystem.MinMaxCurve(life0, life1);
		main.startSpeed = new ParticleSystem.MinMaxCurve(speed0, speed1);
		main.startSize = new ParticleSystem.MinMaxCurve(size0, size1);
		main.maxParticles = max;
		ParticleSystem.EmissionModule emission = ps.emission;
		emission.enabled = true;
		emission.rateOverTime = rate;
		emission.rateOverDistance = 0f;
		emission.SetBursts(new ParticleSystem.Burst[0]);
	}

	internal static void Fade(ParticleSystem ps, float fadeIn, float fadeOut)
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
			new GradientAlphaKey(1f, Mathf.Clamp(fadeIn, 0.02f, 0.45f)),
			new GradientAlphaKey(1f, 1f - Mathf.Clamp(fadeOut, 0.02f, 0.5f)),
			new GradientAlphaKey(0f, 1f)
		});
		colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);
	}

	internal static void Grow(ParticleSystem ps, float a, float b, float c)
	{
		ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = ps.sizeOverLifetime;
		sizeOverLifetime.enabled = true;
		sizeOverLifetime.separateAxes = false;
		sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, a), new Keyframe(0.5f, b), new Keyframe(1f, c)));
	}

	internal static void Drift(ParticleSystem ps, float rise)
	{
		ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = ps.velocityOverLifetime;
		velocityOverLifetime.enabled = true;
		velocityOverLifetime.space = ParticleSystemSimulationSpace.World;
		velocityOverLifetime.x = 0f;
		velocityOverLifetime.y = rise;
		velocityOverLifetime.z = 0f;
	}

	internal static void Wander(ParticleSystem ps, float strength, float frequency)
	{
		ParticleSystem.NoiseModule noise = ps.noise;
		noise.enabled = true;
		noise.strength = strength;
		noise.frequency = frequency;
		noise.scrollSpeed = 0.5f;
		noise.damping = true;
		noise.quality = ParticleSystemNoiseQuality.Medium;
	}

	internal static void Steady(ParticleSystem ps)
	{
		ps.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		ParticleSystem.MainModule main = ps.main;
		main.loop = false;
		main.prewarm = false;
		main.startDelay = 0f;
		main.duration = 1f;
		main.startLifetime = 100000f;
		main.maxParticles = 1;
		main.startRotation = 0f;
		main.startSpeed = 0f;
		ParticleSystem.EmissionModule emission = ps.emission;
		emission.enabled = true;
		emission.rateOverTime = 0f;
		emission.rateOverDistance = 0f;
		emission.SetBursts(new ParticleSystem.Burst[1]
		{
			new ParticleSystem.Burst(0f, 1)
		});
		ParticleSystem.ShapeModule shape = ps.shape;
		shape.enabled = false;
		ParticleSystem.ColorOverLifetimeModule colorOverLifetime = ps.colorOverLifetime;
		colorOverLifetime.enabled = false;
		ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = ps.sizeOverLifetime;
		sizeOverLifetime.enabled = false;
		ParticleSystem.ColorBySpeedModule colorBySpeed = ps.colorBySpeed;
		colorBySpeed.enabled = false;
		ParticleSystem.SizeBySpeedModule sizeBySpeed = ps.sizeBySpeed;
		sizeBySpeed.enabled = false;
		ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = ps.velocityOverLifetime;
		velocityOverLifetime.enabled = false;
		ParticleSystem.ForceOverLifetimeModule forceOverLifetime = ps.forceOverLifetime;
		forceOverLifetime.enabled = false;
		ParticleSystem.RotationOverLifetimeModule rotationOverLifetime = ps.rotationOverLifetime;
		rotationOverLifetime.enabled = false;
		ParticleSystem.NoiseModule noise = ps.noise;
		noise.enabled = false;
		ParticleSystem.TextureSheetAnimationModule textureSheetAnimation = ps.textureSheetAnimation;
		textureSheetAnimation.enabled = false;
		ParticleSystem.LightsModule lights = ps.lights;
		lights.enabled = false;
	}

	internal static ParticleSystem Flare(Transform parent, Color color, float size, Vector3 at, string name, List<Action<float>> ticks, bool flat = false, bool steady = false)
	{
		ParticleSystem particleSystem = Fx.CloneSystem("fx_Torch_Basic", "light_glow", "flare");
		if (particleSystem == null)
		{
			throw new InvalidOperationException("the game's flare (fx_Torch_Basic) was not found");
		}
		particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		Transform t = particleSystem.transform;
		t.name = "TD " + name;
		t.SetParent(parent, worldPositionStays: false);
		t.localPosition = at;
		t.localRotation = Quaternion.identity;
		t.localScale = Vector3.one;
		ParticleSystem.MainModule main = particleSystem.main;
		main.startColor = color;
		main.startSize = size;
		main.simulationSpace = ParticleSystemSimulationSpace.Local;
		main.scalingMode = ParticleSystemScalingMode.Local;
		ParticleSystemRenderer component = particleSystem.GetComponent<ParticleSystemRenderer>();
		if (component != null)
		{
			component.maxParticleSize = (flat ? 0.6f : 0.35f);
			if (flat)
			{
				component.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
			}
		}
		if (steady)
		{
			Steady(particleSystem);
			main = particleSystem.main;
			main.startColor = color;
			main.startSize = size;
		}
		particleSystem.Play(withChildren: true);
		if (steady)
		{
			return particleSystem;
		}
		float seed = UnityEngine.Random.value * 50f;
		ticks.Add((float time) =>
		{
			if (t != null)
			{
				t.localScale = Vector3.one * (0.9f + 0.2f * Mathf.PerlinNoise(time * 1.2f, seed));
			}
		});
		return particleSystem;
	}

	internal static Light Lamp(Transform parent, Color color, float range, float intensity, Vector3 at, List<Action<float>> ticks, bool steady = false)
	{
		GameObject gameObject = new GameObject("TD look light");
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = at;
		Light lamp = gameObject.AddComponent<Light>();
		lamp.type = LightType.Point;
		lamp.color = color;
		lamp.range = range;
		lamp.intensity = intensity;
		lamp.shadows = LightShadows.None;
		if (steady)
		{
			return lamp;
		}
		float seed = UnityEngine.Random.value * 50f;
		ticks.Add((float time) =>
		{
			if (lamp != null)
			{
				lamp.intensity = intensity * (0.92f + 0.14f * Mathf.PerlinNoise(time * 2.5f, seed));
			}
		});
		return lamp;
	}
}
