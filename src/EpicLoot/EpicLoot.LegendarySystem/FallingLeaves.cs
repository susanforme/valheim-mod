using System;
using EpicLoot.MagicItemEffects;
using UnityEngine;
using UnityEngine.Rendering;

namespace EpicLoot.LegendarySystem;

internal static class FallingLeaves
{
	internal const string Name = "FallingLeaves";

	private const string Source = "Beech1/leaf_particles";

	private const float Height = 2.05f;

	private const float Radius = 0.9f;

	private const float Thickness = 0.4f;

	private const float RatePerSecond = 5f;

	private const float RatePerMetre = 0.5f;

	private const int MaxLeaves = 40;

	private const float Gravity = 0.05f;

	private const float FallSpeed = 0.7f;

	private const float WindMultiplier = 0.4f;

	internal static GameObject Build(Transform holder, Color color, Color color2, float density)
	{
		Transform transform = WeaponAuraKit.FindSource("Beech1/leaf_particles", "SetVisuals");
		ParticleSystem particleSystem = ((transform != null) ? transform.GetComponent<ParticleSystem>() : null);
		if (particleSystem == null)
		{
			return null;
		}
		ParticleSystem particleSystem2 = WeaponAuraKit.CopySystem(particleSystem, holder, "EL_SetAura_FallingLeaves");
		GameObject gameObject = particleSystem2.gameObject;
		gameObject.layer = LayerMask.NameToLayer("effect");
		ParticleSystem.MainModule main = particleSystem2.main;
		main.simulationSpace = ParticleSystemSimulationSpace.World;
		main.scalingMode = ParticleSystemScalingMode.Local;
		main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 4.5f);
		main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.1f);
		main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.18f);
		main.startRotation = new ParticleSystem.MinMaxCurve(0f, UnityEngine.Mathf.PI * 2f);
		main.startColor = new ParticleSystem.MinMaxGradient(color, color2);
		main.gravityModifier = 0.05f;
		main.maxParticles = Mathf.CeilToInt(40f * density);
		ParticleSystem.EmissionModule emission = particleSystem2.emission;
		emission.enabled = true;
		emission.rateOverTime = 5f * density;
		emission.rateOverDistance = 0.5f * density;
		emission.burstCount = 0;
		ParticleSystem.ShapeModule shape = particleSystem2.shape;
		shape.enabled = true;
		shape.shapeType = ParticleSystemShapeType.Sphere;
		shape.radius = 0.9f;
		shape.radiusThickness = 1f;
		shape.position = new Vector3(0f, 2.05f, 0f);
		shape.rotation = Vector3.zero;
		shape.scale = new Vector3(1f, 0.4f, 1f);
		ParticleSystem.RotationOverLifetimeModule rotationOverLifetime = particleSystem2.rotationOverLifetime;
		rotationOverLifetime.enabled = true;
		rotationOverLifetime.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);
		ParticleSystem.LimitVelocityOverLifetimeModule limitVelocityOverLifetime = particleSystem2.limitVelocityOverLifetime;
		limitVelocityOverLifetime.enabled = true;
		limitVelocityOverLifetime.limit = 0.7f;
		limitVelocityOverLifetime.dampen = 0.3f;
		ParticleSystem.ForceOverLifetimeModule forceOverLifetime = particleSystem2.forceOverLifetime;
		forceOverLifetime.enabled = true;
		forceOverLifetime.space = ParticleSystemSimulationSpace.World;
		ParticleSystemRenderer component = gameObject.GetComponent<ParticleSystemRenderer>();
		component.shadowCastingMode = ShadowCastingMode.Off;
		component.receiveShadows = false;
		GlobalWind globalWind = gameObject.AddComponent<GlobalWind>();
		globalWind.m_particleVelocity = false;
		globalWind.m_particleForce = true;
		globalWind.m_multiplier = 0.4f;
		return gameObject;
	}
}
