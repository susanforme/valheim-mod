using System.Linq;
using UnityEngine;

namespace DreadRifts.Runtime;

internal sealed class RiftEffects : MonoBehaviour
{
	private sealed class Particle
	{
		public ParticleSystem System;
		public float TimeRate;
		public float DistanceRate;
		public int Maximum;
	}

	private Particle[] particles;
	private Light[] lights;
	private float[] brightness;
	private float previous = float.NaN;
	private void Start()
	{
		particles = (from x in GetComponentsInChildren<ParticleSystem>(includeInactive: true)
			where !x.GetComponentInParent<ArenaPortals>()
			select new Particle
			{
				System = x,
				TimeRate = x.emission.rateOverTimeMultiplier,
				DistanceRate = x.emission.rateOverDistanceMultiplier,
				Maximum = x.main.maxParticles
			}).ToArray();
		lights = (from x in GetComponentsInChildren<Light>(includeInactive: true)
			where !x.GetComponentInParent<ArenaPortals>() && !x.GetComponentInParent<ArenaTransition>()
			select x).ToArray();
		brightness = lights.Select((Light x) => x.intensity).ToArray();
		Update();
	}

	private void Update()
	{
		if (particles == null || !Plugin.Instance)
		{
			return;
		}
		float value = Plugin.Instance.EffectsIntensity.Value;
		if (Mathf.Approximately(value, previous))
		{
			return;
		}
		previous = value;
		Particle[] array = particles;
		foreach (Particle particle in array)
		{
			if ((bool)particle.System)
			{
				ParticleSystem.EmissionModule emission = particle.System.emission;
				emission.rateOverTimeMultiplier = particle.TimeRate * value;
				emission.rateOverDistanceMultiplier = particle.DistanceRate * value;
				ParticleSystem.MainModule main = particle.System.main;
				main.maxParticles = Mathf.RoundToInt((float)particle.Maximum * value);
				if (value == 0f)
				{
					particle.System.Clear();
				}
			}
		}
		for (int j = 0; j < lights.Length; j++)
		{
			if ((bool)lights[j])
			{
				lights[j].intensity = brightness[j] * value;
			}
		}
	}
}
