using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Dungeons;

public sealed class HandFlames : MonoBehaviour
{
	private sealed class Hand
	{
		internal Transform Bone;

		internal Vector3 Local;

		internal GameObject Anchor;

		internal Light Glow;

		internal Transform Flare;

		internal float Seed;
	}

	internal CrHandVfx Config;

	private readonly List<Hand> hands = new List<Hand>();

	private static readonly Color Hot = new Color(0.88f, 1f, 1f);

	private static readonly Color Cyan = new Color(0.12f, 0.85f, 1f);

	private static readonly Color Blue = new Color(0f, 0.38f, 1f);

	private static readonly Color Deep = new Color(0f, 0.15f, 0.85f);

	private static Transform Deepest(Transform root, string name)
	{
		if (root.name == name)
		{
			return root;
		}
		for (int i = 0; i < root.childCount; i++)
		{
			Transform transform = Deepest(root.GetChild(i), name);
			if (transform != null)
			{
				return transform;
			}
		}
		return null;
	}

	private void Start()
	{
		Character componentInParent = GetComponentInParent<Character>();
		if (componentInParent != null && Creatures.Registered.TryGetValue(componentInParent.name.Replace("(Clone)", ""), out var value) && value.Def != null)
		{
			Config = value.Def.HandVfx;
		}
		if (Config == null || Config.Bones == null)
		{
			return;
		}
		string[] bones = Config.Bones;
		foreach (string text in bones)
		{
			Transform transform = Deepest(base.transform, text);
			if (transform == null)
			{
				Host.Log.LogWarning("IT dung hand flames: no bone '" + text + "' in " + name);
				continue;
			}
			Transform parent = transform.parent;
			Vector3 vector = ((parent != null) ? (transform.position - parent.position).normalized : (-transform.up));
			Hand hand = new Hand
			{
				Bone = transform,
				Seed = UnityEngine.Random.value * 50f
			};
			hand.Local = transform.InverseTransformPoint(transform.position + vector * Config.Along * Mathf.Max(0.0001f, transform.lossyScale.x));
			hand.Anchor = new GameObject("TD hand fire " + text);
			hand.Anchor.transform.position = transform.TransformPoint(hand.Local);
			try
			{
				Build(hand);
			}
			catch (Exception ex)
			{
				Host.Log.LogWarning("IT dung hand flames on " + text + ": " + ex);
			}
			hands.Add(hand);
		}
	}

	private void Build(Hand h)
	{
		float scale = Config.Scale;
		Transform parent = h.Anchor.transform;
		string material = "flameball_flipbook_gradient";
		ParticleSystem particleSystem = Layer("fx_fenring_frost_hand", material, parent);
		if (particleSystem != null)
		{
			Setup(particleSystem, 0.42f * scale, 0.45f, 0.75f, 28f, 0.14f * scale, 0.9f * scale, local: true, Ramp(0f, Hot, 0.9f, 0.18f, Cyan, 0.8f, 1f, Blue, 0f), 0f, 0.15f, 0.5f, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0.15f)));
		}
		ParticleSystem particleSystem2 = Layer("fx_fenring_frost_hand", material, parent);
		if (particleSystem2 != null)
		{
			Setup(particleSystem2, 0.8f * scale, 0.9f, 1.4f, 13f, 0.22f * scale, 0.55f * scale, local: false, Ramp(0f, Blue, 0.5f, 0.2f, Blue, 0.5f, 1f, Deep, 0f), 0f, 0.2f, 0.9f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.35f, 1f), new Keyframe(1f, 0.5f)));
		}
		ParticleSystem particleSystem3 = Layer("fx_fenring_frost_hand", "pixel_unlit", parent);
		if (particleSystem3 != null)
		{
			Setup(particleSystem3, 0.05f * scale, 0.7f, 1.3f, 32f, 0.24f * scale, 0.6f * scale, local: false, Ramp(0f, Hot, 1f, 0.3f, Cyan, 0.9f, 1f, Blue, 0f), 0.2f, 1.1f, 1f, null);
		}
		ParticleSystem particleSystem4 = Layer("fx_fenring_frost_hand", "pixel_unlit", parent);
		if (particleSystem4 != null)
		{
			Setup(particleSystem4, 0.04f * scale, 0.9f, 1.4f, 7f, 0.12f * scale, 0.5f * scale, local: false, Ramp(0f, Hot, 1f, 0.2f, Cyan, 1f, 1f, Cyan, 0f), 0.4f, 1f, 1.5f, null);
			Material material2 = Fx.Borrow("fx_JotunWitch_LightningBolt_Charge", "fireworks_trail");
			ParticleSystemRenderer component = particleSystem4.GetComponent<ParticleSystemRenderer>();
			ParticleSystem.TrailModule trails = particleSystem4.trails;
			trails.enabled = true;
			trails.mode = ParticleSystemTrailMode.PerParticle;
			trails.ratio = 1f;
			trails.lifetime = new ParticleSystem.MinMaxCurve(0.4f);
			trails.minVertexDistance = 0.04f;
			trails.worldSpace = true;
			trails.dieWithParticles = true;
			trails.sizeAffectsWidth = false;
			trails.inheritParticleColor = false;
			trails.widthOverTrail = new ParticleSystem.MinMaxCurve(0.08f * scale, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));
			trails.colorOverLifetime = new ParticleSystem.MinMaxGradient(Ramp(0f, Hot, 0.9f, 0.5f, Cyan, 0.7f, 1f, Blue, 0f));
			if (material2 != null && component != null)
			{
				component.trailMaterial = material2;
			}
		}
		ParticleSystem particleSystem5 = Layer("fx_DvergerMage_Fire_start", "light_glow", parent);
		if (particleSystem5 != null)
		{
			particleSystem5.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ParticleSystem.MainModule main = particleSystem5.main;
			main.loop = true;
			main.duration = 1f;
			main.playOnAwake = false;
			main.maxParticles = 1;
			main.startLifetime = 1000f;
			main.startSpeed = 0f;
			main.startSize3D = false;
			main.startSize = 1.15f * scale;
			main.startColor = new Color(0.25f, 0.8f, 1f, 0.42f);
			main.simulationSpace = ParticleSystemSimulationSpace.Local;
			main.scalingMode = ParticleSystemScalingMode.Hierarchy;
			main.gravityModifier = 0f;
			main.startRotation = 0f;
			ParticleSystem.EmissionModule emission = particleSystem5.emission;
			emission.enabled = true;
			emission.rateOverTime = 0f;
			emission.SetBursts(new ParticleSystem.Burst[1]
			{
				new ParticleSystem.Burst(0f, 1)
			});
			Plain(particleSystem5);
			ParticleSystem.ShapeModule shape = particleSystem5.shape;
			shape.enabled = false;
			particleSystem5.Play(withChildren: false);
			h.Flare = particleSystem5.transform;
		}
		if (Config.Light)
		{
			GameObject gameObject = new GameObject("light");
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			h.Glow = gameObject.AddComponent<Light>();
			h.Glow.type = LightType.Point;
			h.Glow.color = new Color(0.3f, 0.82f, 1f);
			h.Glow.range = 5.5f * scale;
			h.Glow.intensity = 1.7f;
			h.Glow.shadows = LightShadows.None;
		}
	}

	internal static ParticleSystem Layer(string effect, string material, Transform parent)
	{
		ParticleSystem particleSystem = Fx.CloneSystem(effect, material);
		if (particleSystem == null)
		{
			Host.Log.LogWarning("IT dung hand flames: no system with material '" + material + "' in " + effect + ".");
			return null;
		}
		particleSystem.transform.SetParent(parent, worldPositionStays: false);
		particleSystem.transform.localPosition = Vector3.zero;
		particleSystem.transform.localRotation = Quaternion.identity;
		particleSystem.transform.localScale = Vector3.one;
		return particleSystem;
	}

	internal static Gradient Ramp(float t0, Color c0, float a0, float t1, Color c1, float a1, float t2, Color c2, float a2)
	{
		Gradient gradient = new Gradient();
		gradient.SetKeys(new GradientColorKey[3]
		{
			new GradientColorKey(c0, t0),
			new GradientColorKey(c1, t1),
			new GradientColorKey(c2, t2)
		}, new GradientAlphaKey[4]
		{
			new GradientAlphaKey(0f, 0f),
			new GradientAlphaKey(a0, Mathf.Max(0.05f, t1 * 0.5f)),
			new GradientAlphaKey(a1, Mathf.Max(0.2f, t1 + (1f - t1) * 0.3f)),
			new GradientAlphaKey(a2, 1f)
		});
		return gradient;
	}

	internal static void Plain(ParticleSystem ps)
	{
		ParticleSystem.SubEmittersModule subEmitters = ps.subEmitters;
		subEmitters.enabled = false;
		ParticleSystem.LimitVelocityOverLifetimeModule limitVelocityOverLifetime = ps.limitVelocityOverLifetime;
		limitVelocityOverLifetime.enabled = false;
		ParticleSystem.ForceOverLifetimeModule forceOverLifetime = ps.forceOverLifetime;
		forceOverLifetime.enabled = false;
		ParticleSystem.InheritVelocityModule inheritVelocity = ps.inheritVelocity;
		inheritVelocity.enabled = false;
		ParticleSystem.CollisionModule collision = ps.collision;
		collision.enabled = false;
		ParticleSystem.LightsModule lights = ps.lights;
		lights.enabled = false;
		ParticleSystem.RotationOverLifetimeModule rotationOverLifetime = ps.rotationOverLifetime;
		rotationOverLifetime.enabled = false;
		ParticleSystem.ColorBySpeedModule colorBySpeed = ps.colorBySpeed;
		colorBySpeed.enabled = false;
		ParticleSystem.TrailModule trails = ps.trails;
		trails.enabled = false;
		ParticleSystemRenderer component = ps.GetComponent<ParticleSystemRenderer>();
		if (component != null)
		{
			component.maxParticleSize = 3f;
			component.minParticleSize = 0f;
			component.shadowCastingMode = ShadowCastingMode.Off;
			component.receiveShadows = false;
		}
	}

	internal static void Setup(ParticleSystem ps, float size, float lifeMin, float lifeMax, float rate, float radius, float rise, bool local, Gradient colour, float speedMin, float speedMax, float noise, AnimationCurve sizeOver)
	{
		ps.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		Plain(ps);
		ParticleSystem.MainModule main = ps.main;
		main.loop = true;
		main.duration = 1f;
		main.playOnAwake = false;
		main.prewarm = false;
		main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
		main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
		main.startSize3D = false;
		main.startSize = new ParticleSystem.MinMaxCurve(size * 0.8f, size * 1.2f);
		main.startRotation3D = false;
		main.startRotation = new ParticleSystem.MinMaxCurve(0f, MathF.PI * 2f);
		main.startColor = Color.white;
		main.gravityModifier = 0f;
		main.maxParticles = 400;
		main.simulationSpace = ((!local) ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local);
		main.scalingMode = ParticleSystemScalingMode.Hierarchy;
		ParticleSystem.EmissionModule emission = ps.emission;
		emission.enabled = true;
		emission.rateOverTime = rate;
		emission.SetBursts(new ParticleSystem.Burst[0]);
		ParticleSystem.ShapeModule shape = ps.shape;
		shape.enabled = true;
		shape.shapeType = ParticleSystemShapeType.Sphere;
		shape.radius = radius;
		shape.radiusThickness = 1f;
		shape.position = Vector3.zero;
		shape.rotation = Vector3.zero;
		shape.scale = Vector3.one;
		ParticleSystem.ColorOverLifetimeModule colorOverLifetime = ps.colorOverLifetime;
		colorOverLifetime.enabled = true;
		colorOverLifetime.color = new ParticleSystem.MinMaxGradient(colour);
		ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = ps.sizeOverLifetime;
		sizeOverLifetime.enabled = sizeOver != null;
		if (sizeOver != null)
		{
			sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeOver);
		}
		ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = ps.velocityOverLifetime;
		velocityOverLifetime.enabled = true;
		velocityOverLifetime.space = ParticleSystemSimulationSpace.World;
		velocityOverLifetime.x = new ParticleSystem.MinMaxCurve(0f);
		velocityOverLifetime.y = new ParticleSystem.MinMaxCurve(rise);
		velocityOverLifetime.z = new ParticleSystem.MinMaxCurve(0f);
		ParticleSystem.NoiseModule noise2 = ps.noise;
		noise2.enabled = noise > 0f;
		noise2.strength = new ParticleSystem.MinMaxCurve(noise * 0.6f);
		noise2.frequency = 1.1f;
		noise2.scrollSpeed = 0.6f;
		noise2.damping = true;
		ps.Play(withChildren: false);
	}

	private void LateUpdate()
	{
		foreach (Hand hand in hands)
		{
			if (!(hand.Bone == null) && !(hand.Anchor == null))
			{
				hand.Anchor.transform.SetPositionAndRotation(hand.Bone.TransformPoint(hand.Local), Quaternion.identity);
				float num = Time.time + hand.Seed;
				if (hand.Glow != null)
				{
					hand.Glow.intensity = 1.7f * (0.8f + 0.2f * Mathf.PerlinNoise(num * 9f, hand.Seed));
				}
				if (hand.Flare != null)
				{
					hand.Flare.localScale = Vector3.one * (1f + 0.14f * Mathf.Sin(num * 5.2f) + 0.06f * Mathf.Sin(num * 13f));
				}
			}
		}
	}

	private void OnDestroy()
	{
		foreach (Hand hand in hands)
		{
			if (hand.Anchor != null)
			{
				UnityEngine.Object.Destroy(hand.Anchor);
			}
		}
	}
}
