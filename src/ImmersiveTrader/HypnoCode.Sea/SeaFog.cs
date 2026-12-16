using System;
using HypnoCode.Dungeons;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Sea;

internal sealed class SeaFog
{
	private GameObject root;

	private ParticleSystem system;

	private ParticleSystem.Particle[] buffer;

	private float next;

	private const float Alpha = 0.55f;

	internal static SeaFog Create(Vector3 at)
	{
		SeaFog seaFog = new SeaFog();
		ParticleSystem particleSystem = Fx.CloneSystem("vfx_ocean_clouds", "swamp_mist") ?? Fx.CloneSystem("vfx_swamp_mist", "mist");
		if (particleSystem == null)
		{
			SeaLog.Limited("sea.fog", "events: the game's mist effect was not found: no fog.");
			return seaFog;
		}
		seaFog.root = new GameObject("Sea fog");
		seaFog.root.transform.position = new Vector3(at.x, SeaWater.Level, at.z);
		particleSystem.transform.SetParent(seaFog.root.transform, worldPositionStays: false);
		particleSystem.transform.localPosition = Vector3.zero;
		particleSystem.transform.localRotation = Quaternion.identity;
		particleSystem.transform.localScale = Vector3.one;
		particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		ParticleSystem.MainModule main = particleSystem.main;
		main.loop = true;
		main.prewarm = true;
		main.simulationSpace = ParticleSystemSimulationSpace.Local;
		main.scalingMode = ParticleSystemScalingMode.Local;
		main.startSize = new ParticleSystem.MinMaxCurve(16f, 30f);
		main.startLifetime = new ParticleSystem.MinMaxCurve(14f, 22f);
		main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
		main.startRotation = new ParticleSystem.MinMaxCurve(0f, MathF.PI * 2f);
		main.maxParticles = 700;
		main.startColor = new Color(0.72f, 0.75f, 0.78f, 0.55f);
		ParticleSystem.ShapeModule shape = particleSystem.shape;
		shape.enabled = true;
		shape.shapeType = ParticleSystemShapeType.Box;
		shape.position = new Vector3(0f, 5f, 0f);
		shape.rotation = Vector3.zero;
		shape.scale = new Vector3(170f, 8f, 170f);
		ParticleSystem.EmissionModule emission = particleSystem.emission;
		emission.enabled = true;
		emission.rateOverTime = 34f;
		ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = particleSystem.velocityOverLifetime;
		velocityOverLifetime.enabled = false;
		ParticleSystemRenderer component = particleSystem.GetComponent<ParticleSystemRenderer>();
		if (component != null)
		{
			component.maxParticleSize = 3f;
			component.shadowCastingMode = ShadowCastingMode.Off;
			component.receiveShadows = false;
		}
		particleSystem.Play(withChildren: true);
		seaFog.system = particleSystem;
		return seaFog;
	}

	internal void Fade(float strength)
	{
		if (!(system == null) && !(Time.time < next))
		{
			next = Time.time + 0.1f;
			if (buffer == null)
			{
				buffer = new ParticleSystem.Particle[system.main.maxParticles];
			}
			int particles = system.GetParticles(buffer);
			byte a = (byte)Mathf.RoundToInt(140.25f * strength);
			for (int i = 0; i < particles; i++)
			{
				Color32 startColor = buffer[i].startColor;
				startColor.a = a;
				buffer[i].startColor = startColor;
			}
			system.SetParticles(buffer, particles);
		}
	}

	internal void Destroy()
	{
		if (root != null)
		{
			UnityEngine.Object.Destroy(root);
		}
	}
}
