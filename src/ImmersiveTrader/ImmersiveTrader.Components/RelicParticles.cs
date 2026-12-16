using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Components;

internal static class RelicParticles
{
	internal static GameObject Attach(Transform model, GameObject template, Color tint, bool core, Bounds bounds)
	{
		GameObject gameObject = new GameObject(core ? "CoreHealthOrbit" : "ShardSparks");
		gameObject.transform.SetParent(model, worldPositionStays: false);
		gameObject.transform.localPosition = bounds.center;
		gameObject.SetActive(value: false);
		RelicParticleMaterials relicParticleMaterials = gameObject.AddComponent<RelicParticleMaterials>();
		int num = 0;
		ParticleSystem[] componentsInChildren = template.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		foreach (ParticleSystem particleSystem in componentsInChildren)
		{
			string text = particleSystem.name.ToLowerInvariant();
			bool flag = text.Contains("trail");
			if (core && !flag && !text.Contains("flake"))
			{
				continue;
			}
			if (!core && num > 0)
			{
				break;
			}
			GameObject gameObject2 = UnityEngine.Object.Instantiate(particleSystem.gameObject, gameObject.transform, worldPositionStays: false);
			string name;
			if (core)
			{
				name = (flag ? "HealthTrails" : "HealthFlakes");
			}
			else
			{
				name = "Sparks";
			}
			gameObject2.name = name;
			gameObject2.transform.localPosition = Vector3.zero;
			gameObject2.transform.localRotation = Quaternion.identity;
			gameObject2.transform.localScale = Vector3.one;
			MonoBehaviour[] componentsInChildren2 = gameObject2.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
			for (int j = 0; j < componentsInChildren2.Length; j++)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChildren2[j]);
			}
			AudioSource[] componentsInChildren3 = gameObject2.GetComponentsInChildren<AudioSource>(includeInactive: true);
			for (int j = 0; j < componentsInChildren3.Length; j++)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChildren3[j]);
			}
			Light[] componentsInChildren4 = gameObject2.GetComponentsInChildren<Light>(includeInactive: true);
			for (int j = 0; j < componentsInChildren4.Length; j++)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChildren4[j]);
			}
			Collider[] componentsInChildren5 = gameObject2.GetComponentsInChildren<Collider>(includeInactive: true);
			for (int j = 0; j < componentsInChildren5.Length; j++)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChildren5[j]);
			}
			Rigidbody[] componentsInChildren6 = gameObject2.GetComponentsInChildren<Rigidbody>(includeInactive: true);
			for (int j = 0; j < componentsInChildren6.Length; j++)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChildren6[j]);
			}
			ParticleSystem[] componentsInChildren7 = gameObject2.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
			foreach (ParticleSystem obj in componentsInChildren7)
			{
				obj.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
				Configure(obj, tint, core, flag, bounds);
				ParticleSystemRenderer component = obj.GetComponent<ParticleSystemRenderer>();
				if (!component)
				{
					continue;
				}
				component.enabled = true;
				component.shadowCastingMode = ShadowCastingMode.Off;
				component.receiveShadows = false;
				Material[] sharedMaterials = component.sharedMaterials;
				string[] array;
				for (int k = 0; k < sharedMaterials.Length; k++)
				{
					if (!sharedMaterials[k])
					{
						continue;
					}
					sharedMaterials[k] = new Material(sharedMaterials[k]);
					relicParticleMaterials.All.Add(sharedMaterials[k]);
					array = new string[3] { "_Color", "_TintColor", "_EmissionColor" };
					foreach (string name2 in array)
					{
						if (sharedMaterials[k].HasProperty(name2))
						{
							sharedMaterials[k].SetColor(name2, Color.white);
						}
					}
				}
				component.sharedMaterials = sharedMaterials;
				if (!component.trailMaterial)
				{
					continue;
				}
				Material material = new Material(component.trailMaterial);
				relicParticleMaterials.All.Add(material);
				array = new string[3] { "_Color", "_TintColor", "_EmissionColor" };
				foreach (string name3 in array)
				{
					if (material.HasProperty(name3))
					{
						material.SetColor(name3, Color.white);
					}
				}
				component.trailMaterial = material;
			}
			gameObject2.SetActive(value: true);
			num++;
		}
		if (num == 0)
		{
			UnityEngine.Object.DestroyImmediate(gameObject);
			throw new InvalidOperationException("No suitable native particles in " + template.name);
		}
		gameObject.SetActive(value: true);
		componentsInChildren = gameObject.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].Play(withChildren: false);
		}
		return gameObject;
	}

	internal static void Configure(ParticleSystem system, Color tint, bool core, bool trail, Bounds bounds)
	{
		ParticleSystem.MainModule main = system.main;
		main.loop = true;
		main.prewarm = false;
		main.playOnAwake = true;
		main.duration = 1f;
		main.startDelay = 0f;
		main.stopAction = ParticleSystemStopAction.None;
		main.simulationSpace = ParticleSystemSimulationSpace.Local;
		main.scalingMode = ParticleSystemScalingMode.Local;
		main.startColor = tint;
		main.startLifetime = (core ? 0.65f : 0.28f);
		main.startSpeed = (core ? ((ParticleSystem.MinMaxCurve)0f) : new ParticleSystem.MinMaxCurve(0.06f, 0.18f));
		main.startSize3D = false;
		main.startSize = (core ? new ParticleSystem.MinMaxCurve(0.012f, 0.022f) : new ParticleSystem.MinMaxCurve(0.006f, 0.012f));
		main.gravityModifier = (core ? 0f : 0.08f);
		main.maxParticles = (core ? 32 : 16);
		main.cullingMode = ParticleSystemCullingMode.PauseAndCatchup;
		ParticleSystem.EmissionModule emission = system.emission;
		emission.enabled = true;
		emission.SetBursts(Array.Empty<ParticleSystem.Burst>());
		float num;
		if (core)
		{
			num = (trail ? 18f : 8f);
		}
		else
		{
			num = 12f;
		}
		emission.rateOverTime = num;
		emission.rateOverDistance = 0f;
		ParticleSystem.ShapeModule shape = system.shape;
		shape.enabled = true;
		shape.position = Vector3.zero;
		shape.rotation = Vector3.zero;
		shape.scale = Vector3.one;
		shape.shapeType = ((!core) ? ParticleSystemShapeType.Box : ParticleSystemShapeType.Sphere);
		shape.radius = Mathf.Max(bounds.extents.x, bounds.extents.y, bounds.extents.z) + 0.035f;
		shape.radiusThickness = 0f;
		if (!core)
		{
			shape.scale = bounds.size * 0.8f;
		}
		ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = system.velocityOverLifetime;
		velocityOverLifetime.enabled = core;
		velocityOverLifetime.space = ParticleSystemSimulationSpace.Local;
		velocityOverLifetime.x = 0f;
		velocityOverLifetime.y = 0f;
		velocityOverLifetime.z = 0f;
		velocityOverLifetime.orbitalX = (core ? 0.35f : 0f);
		velocityOverLifetime.orbitalY = (core ? 2.5f : 0f);
		velocityOverLifetime.orbitalZ = 0f;
		velocityOverLifetime.orbitalOffsetX = 0f;
		velocityOverLifetime.orbitalOffsetY = 0f;
		velocityOverLifetime.orbitalOffsetZ = 0f;
		velocityOverLifetime.radial = 0f;
		velocityOverLifetime.speedModifier = 1f;
		ParticleSystem.ForceOverLifetimeModule forceOverLifetime = system.forceOverLifetime;
		forceOverLifetime.enabled = false;
		ParticleSystem.NoiseModule noise = system.noise;
		noise.enabled = false;
		ParticleSystem.LimitVelocityOverLifetimeModule limitVelocityOverLifetime = system.limitVelocityOverLifetime;
		limitVelocityOverLifetime.enabled = false;
		ParticleSystem.CollisionModule collision = system.collision;
		collision.enabled = false;
		ParticleSystem.ExternalForcesModule externalForces = system.externalForces;
		externalForces.enabled = false;
		ParticleSystem.SubEmittersModule subEmitters = system.subEmitters;
		subEmitters.enabled = false;
		ParticleSystem.ColorBySpeedModule colorBySpeed = system.colorBySpeed;
		colorBySpeed.enabled = false;
		ParticleSystem.SizeBySpeedModule sizeBySpeed = system.sizeBySpeed;
		sizeBySpeed.enabled = false;
		ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = system.sizeOverLifetime;
		sizeOverLifetime.enabled = false;
		ParticleSystem.InheritVelocityModule inheritVelocity = system.inheritVelocity;
		inheritVelocity.enabled = false;
		ParticleSystem.ColorOverLifetimeModule colorOverLifetime = system.colorOverLifetime;
		colorOverLifetime.enabled = true;
		Gradient gradient = new Gradient();
		gradient.SetKeys(new GradientColorKey[2]
		{
			new GradientColorKey(Color.white, 0f),
			new GradientColorKey(Color.white, 1f)
		}, new GradientAlphaKey[3]
		{
			new GradientAlphaKey(0f, 0f),
			new GradientAlphaKey(1f, 0.12f),
			new GradientAlphaKey(0f, 1f)
		});
		colorOverLifetime.color = gradient;
		ParticleSystem.TrailModule trails = system.trails;
		if (trails.enabled)
		{
			trails.worldSpace = false;
			trails.lifetime = 0.18f;
			trails.minVertexDistance = 0.005f;
			trails.inheritParticleColor = true;
			trails.colorOverLifetime = Color.white;
			trails.colorOverTrail = gradient;
			trails.widthOverTrail = 0.4f;
		}
	}
}
