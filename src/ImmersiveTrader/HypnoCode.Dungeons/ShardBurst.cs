using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Dungeons;

internal sealed class ShardBurst : MonoBehaviour
{
	private sealed class Chunk
	{
		internal Transform T;

		internal Vector3 Start;

		internal Vector3 Launch;

		internal Vector3 Land;

		internal Vector3 Velocity;

		internal Vector3 Spin;

		internal Vector3 Last;

		internal float Fly;

		internal float Scale;

		internal float Ground;

		internal float RestAt = -1f;

		internal float Core;

		internal float Spark;

		internal int Hops;

		internal bool Down;

		internal bool Started;

		internal ParticleSystem Streaks;

		internal ParticleSystem Ribbons;
	}

	private const float Gravity = 1f;

	private static readonly Color Hot = new Color(0.9f, 1f, 1f);

	private static readonly Color Cyan = new Color(0.15f, 0.8f, 1f);

	private static readonly Color Blue = new Color(0f, 0.35f, 1f);

	private readonly List<Chunk> chunks = new List<Chunk>();

	private Vector3 at;

	private float warn;

	private float born;

	private float gravity;

	private float flash;

	private bool shook;

	private Light lamp;

	private ParticleSystem core;

	private ParticleSystem sparks;

	private ParticleSystem puffs;

	private ParticleSystem haze;

	internal static void Spawn(Vector3 at, float seconds, int count)
	{
		GameObject gameObject = new GameObject("TD shards");
		gameObject.transform.position = at;
		ShardBurst shardBurst = gameObject.AddComponent<ShardBurst>();
		shardBurst.at = at;
		shardBurst.warn = Mathf.Max(0.4f, seconds);
		shardBurst.born = Time.time;
		try
		{
			shardBurst.Begin(Mathf.Max(2, count));
		}
		catch (Exception ex)
		{
			Host.Log.LogWarning("IT dung shards: " + ex);
		}
		UnityEngine.Object.Destroy(gameObject, shardBurst.warn + 4f);
	}

	private static ParticleSystem Vortex(Transform parent, string name, string material, float radius, float rate, float lifeMin, float lifeMax, float sizeMin, float sizeMax, float orbitMin, float orbitMax, float radial, float noise, Color tint)
	{
		ParticleSystem particleSystem = Fx.CloneSystem("fx_aspect_death", material, name);
		if (particleSystem == null)
		{
			Host.Log.LogWarning("IT dung shards: no '" + name + "' (" + material + ") in fx_aspect_death.");
			return null;
		}
		particleSystem.transform.SetParent(parent, worldPositionStays: false);
		particleSystem.transform.localPosition = Vector3.zero;
		particleSystem.transform.localRotation = Quaternion.identity;
		particleSystem.transform.localScale = Vector3.one;
		particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		ParticleSystem.MainModule main = particleSystem.main;
		main.loop = true;
		main.duration = 1f;
		main.playOnAwake = false;
		main.prewarm = false;
		main.gravityModifier = 0f;
		main.maxParticles = 300;
		main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
		main.startSpeed = 0f;
		main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
		main.startColor = tint;
		main.simulationSpace = ParticleSystemSimulationSpace.Local;
		ParticleSystem.EmissionModule emission = particleSystem.emission;
		emission.enabled = true;
		emission.rateOverTime = rate;
		emission.SetBursts(new ParticleSystem.Burst[0]);
		ParticleSystem.ShapeModule shape = particleSystem.shape;
		shape.enabled = true;
		shape.shapeType = ParticleSystemShapeType.Sphere;
		shape.radius = radius;
		shape.radiusThickness = 1f;
		ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = particleSystem.velocityOverLifetime;
		velocityOverLifetime.enabled = true;
		velocityOverLifetime.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
		velocityOverLifetime.orbitalY = new ParticleSystem.MinMaxCurve(orbitMin, orbitMax);
		velocityOverLifetime.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
		velocityOverLifetime.radial = new ParticleSystem.MinMaxCurve(radial);
		ParticleSystem.NoiseModule noise2 = particleSystem.noise;
		noise2.enabled = noise > 0f;
		if (noise > 0f)
		{
			noise2.strength = new ParticleSystem.MinMaxCurve(noise);
		}
		particleSystem.Play(withChildren: false);
		return particleSystem;
	}

	private static void Billboard(ParticleSystem ps)
	{
		ParticleSystemRenderer particleSystemRenderer = ((ps != null) ? ps.GetComponent<ParticleSystemRenderer>() : null);
		if (particleSystemRenderer != null)
		{
			particleSystemRenderer.renderMode = ParticleSystemRenderMode.Billboard;
		}
	}

	private void Begin(int count)
	{
		gravity = Physics.gravity.magnitude * 1f;
		Material material = null;
		Mesh mesh = Fx.BorrowMesh("vfx_MarbleDestroyed", "blackmarble_item", out var found) ?? Fx.BorrowMesh("vfx_RockDestroyed_marble", "blackmarble", out found);
		if (mesh == null || found == null)
		{
			Host.Log.LogWarning("IT dung shards: the game's marble chunk (vfx_MarbleDestroyed) was not found, only the glow flies.");
		}
		else
		{
			material = new Material(found);
			if (material.HasProperty("_Color"))
			{
				material.SetColor("_Color", material.GetColor("_Color") * new Color(0.72f, 0.86f, 1.05f, 1f));
			}
			if (material.HasProperty("_EmissionColor"))
			{
				material.EnableKeyword("_EMISSION");
				material.SetColor("_EmissionColor", new Color(0.05f, 0.26f, 0.6f));
			}
		}
		Transform parent = transform;
		core = HandFlames.Layer("fx_DvergerMage_Fire_start", "light_glow", parent);
		if (core != null)
		{
			HandFlames.Setup(core, 0.8f, 0.14f, 0.24f, 0f, 0.05f, 0f, local: false, HandFlames.Ramp(0f, Hot, 0.95f, 0.35f, Cyan, 0.6f, 1f, Blue, 0f), 0f, 0f, 0f, null);
			Billboard(core);
		}
		sparks = HandFlames.Layer("fx_fenring_frost_hand", "pixel_unlit", parent);
		if (sparks != null)
		{
			HandFlames.Setup(sparks, 0.07f, 0.3f, 0.65f, 0f, 0.05f, -0.8f, local: false, HandFlames.Ramp(0f, Hot, 1f, 0.3f, Cyan, 0.9f, 1f, Blue, 0f), 0f, 0f, 0.4f, null);
		}
		puffs = HandFlames.Layer("fx_fenring_frost_hand", "flameball_flipbook_gradient", parent);
		if (puffs != null)
		{
			HandFlames.Setup(puffs, 0.9f, 0.5f, 0.8f, 0f, 0.05f, 1.1f, local: false, HandFlames.Ramp(0f, Hot, 0.95f, 0.2f, Cyan, 0.8f, 1f, Blue, 0f), 0f, 0f, 0.5f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.4f)));
		}
		haze = HandFlames.Layer("fx_DvergerMage_Fire_start", "light_glow", parent);
		if (haze != null)
		{
			HandFlames.Setup(haze, 2.4f, 0.3f, 0.5f, 0f, 0.05f, 0f, local: false, HandFlames.Ramp(0f, Cyan, 0.55f, 0.3f, Cyan, 0.4f, 1f, Blue, 0f), 0f, 0f, 0f, null);
		}
		GameObject gameObject = new GameObject("light");
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		lamp = gameObject.AddComponent<Light>();
		lamp.type = LightType.Point;
		lamp.color = new Color(0.3f, 0.8f, 1f);
		lamp.range = 10f;
		lamp.intensity = 0f;
		lamp.shadows = LightShadows.None;
		int mask = LayerMask.GetMask("Default", "static_solid", "terrain", "piece");
		float num = UnityEngine.Random.Range(0f, 360f);
		for (int i = 0; i < count; i++)
		{
			Chunk chunk = new Chunk();
			chunk.Scale = UnityEngine.Random.Range(0.55f, 1.05f);
			Vector2 vector = UnityEngine.Random.insideUnitCircle * 1.1f;
			Vector3 vector2 = at + new Vector3(vector.x, 0f, vector.y);
			chunk.Ground = (Physics.Raycast(vector2 + Vector3.up * 25f, Vector3.down, out var hitInfo, 60f, mask) ? hitInfo.point.y : at.y);
			vector2.y = chunk.Ground + 0.14f * chunk.Scale;
			float num2 = num + ((float)i + UnityEngine.Random.Range(0.1f, 0.9f)) * 360f / (float)count;
			float num3 = UnityEngine.Random.Range(10f, 45f);
			float num4 = UnityEngine.Random.Range(12f, 19f);
			Vector3 vector3 = vector2;
			for (int j = 0; j < 5; j++)
			{
				float f = num2 * (MathF.PI / 180f);
				float f2 = num3 * (MathF.PI / 180f);
				vector3 = vector2 + new Vector3(Mathf.Cos(f) * Mathf.Cos(f2), Mathf.Sin(f2), Mathf.Sin(f) * Mathf.Cos(f2)) * num4;
				if (!Physics.Linecast(vector3, vector2 + Vector3.up * 0.4f, mask))
				{
					break;
				}
				num3 = Mathf.Min(75f, num3 + 14f);
			}
			chunk.Fly = warn * UnityEngine.Random.Range(0.86f, 1f);
			chunk.Start = vector3;
			chunk.Land = vector2;
			chunk.Launch = (vector2 - vector3) / chunk.Fly + Vector3.up * (0.5f * gravity * chunk.Fly);
			chunk.Spin = UnityEngine.Random.onUnitSphere * UnityEngine.Random.Range(160f, 420f);
			GameObject gameObject2 = new GameObject("TD chunk");
			gameObject2.transform.SetParent(parent, worldPositionStays: false);
			gameObject2.transform.position = vector3;
			gameObject2.transform.rotation = UnityEngine.Random.rotation;
			gameObject2.transform.localScale = new Vector3(chunk.Scale, chunk.Scale * UnityEngine.Random.Range(0.8f, 1.2f), chunk.Scale);
			if (mesh != null && material != null)
			{
				gameObject2.AddComponent<MeshFilter>().sharedMesh = mesh;
				MeshRenderer meshRenderer = gameObject2.AddComponent<MeshRenderer>();
				meshRenderer.sharedMaterial = material;
				meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
			}
			chunk.T = gameObject2.transform;
			chunk.Streaks = Vortex(parent, "Fire Vortex", "coldball", 1.15f, 45f, 0.45f, 0.65f, 0.07f, 0.13f, -12f, -6f, -1.5f, 0f, new Color(0.6f, 0.9f, 1f, 1f));
			chunk.Ribbons = Vortex(parent, "Magic Swirls", "flameball_flipbook_gradient", 1f, 18f, 0.5f, 0.7f, 0.07f, 0.12f, -14f, -8f, -1.3f, 0.25f, Color.white);
			if (chunk.Ribbons != null)
			{
				ParticleSystem.ColorOverLifetimeModule colorOverLifetime = chunk.Ribbons.colorOverLifetime;
				colorOverLifetime.enabled = true;
				colorOverLifetime.color = new ParticleSystem.MinMaxGradient(HandFlames.Ramp(0f, Hot, 0.95f, 0.4f, Cyan, 0.8f, 1f, Blue, 0f));
			}
			if (chunk.Streaks != null)
			{
				chunk.Streaks.transform.position = vector3;
			}
			if (chunk.Ribbons != null)
			{
				chunk.Ribbons.transform.position = vector3;
			}
			chunks.Add(chunk);
		}
	}

	private static void Along(ParticleSystem ps, Vector3 a, Vector3 b, ref float owed, float perSecond, float dt, float scatter, float drift)
	{
		if (!(ps == null))
		{
			owed += perSecond * dt;
			int num = (int)owed;
			owed -= num;
			ParticleSystem.EmitParams emitParams = default;
			for (int i = 0; i < num; i++)
			{
				emitParams.position = Vector3.Lerp(a, b, UnityEngine.Random.value) + UnityEngine.Random.insideUnitSphere * scatter;
				emitParams.velocity = UnityEngine.Random.insideUnitSphere * drift;
				ps.Emit(emitParams, 1);
			}
		}
	}

	private static void Spray(ParticleSystem ps, Vector3 at, int n, float speedMin, float speedMax, float scatter)
	{
		if (!(ps == null))
		{
			ParticleSystem.EmitParams emitParams = default;
			for (int i = 0; i < n; i++)
			{
				Vector3 onUnitSphere = UnityEngine.Random.onUnitSphere;
				onUnitSphere.y = Mathf.Abs(onUnitSphere.y);
				emitParams.position = at + UnityEngine.Random.insideUnitSphere * scatter;
				emitParams.velocity = onUnitSphere * UnityEngine.Random.Range(speedMin, speedMax);
				ps.Emit(emitParams, 1);
			}
		}
	}

	private void Impact(Chunk c, Vector3 p)
	{
		c.Down = true;
		c.Hops = 1;
		c.Velocity = new Vector3(UnityEngine.Random.Range(-1.6f, 1.6f), UnityEngine.Random.Range(2.2f, 3.6f), UnityEngine.Random.Range(-1.6f, 1.6f));
		c.Spin *= 0.5f;
		Vector3 position = new Vector3(p.x, c.Ground + 0.15f, p.z);
		Spray(core, position, 2, 0f, 0.4f, 0.1f);
		Spray(haze, position, 1, 0f, 0.2f, 0.05f);
		Spray(puffs, position, 2, 0.8f, 2.6f, 0.2f);
		Spray(sparks, position, 30, 3f, 9f, 0.1f);
		ParticleSystem[] array = new ParticleSystem[2] { c.Streaks, c.Ribbons };
		foreach (ParticleSystem particleSystem in array)
		{
			if (particleSystem != null)
			{
				particleSystem.transform.position = position;
				particleSystem.Stop(withChildren: false, ParticleSystemStopBehavior.StopEmitting);
			}
		}
		flash = Mathf.Min(7f, flash + 3.5f);
		if (!shook)
		{
			shook = true;
			Fx.Shake(at, 30f, 0.1f);
		}
	}

	private void Update()
	{
		float num = Time.time - born;
		float deltaTime = Time.deltaTime;
		int num2 = 0;
		Vector3 zero = Vector3.zero;
		foreach (Chunk chunk in chunks)
		{
			if (chunk.T == null)
			{
				continue;
			}
			if (!chunk.Down)
			{
				float num3 = Mathf.Min(num, chunk.Fly);
				Vector3 vector = chunk.Start + chunk.Launch * num3 + Vector3.down * (0.5f * gravity * num3 * num3);
				chunk.T.position = vector;
				chunk.T.Rotate(chunk.Spin * deltaTime, Space.World);
				Vector3 a = (chunk.Started ? chunk.Last : vector);
				chunk.Started = true;
				chunk.Last = vector;
				if (chunk.Streaks != null)
				{
					chunk.Streaks.transform.position = vector;
				}
				if (chunk.Ribbons != null)
				{
					chunk.Ribbons.transform.position = vector;
				}
				Along(core, a, vector, ref chunk.Core, 60f, deltaTime, 0.04f, 0.1f);
				Along(sparks, a, vector, ref chunk.Spark, 80f, deltaTime, 0.1f, 0.9f);
				zero += vector;
				num2++;
				if (num >= chunk.Fly)
				{
					Impact(chunk, vector);
				}
			}
			else if (chunk.RestAt < 0f)
			{
				chunk.Velocity += Vector3.down * gravity * deltaTime;
				chunk.T.position += chunk.Velocity * deltaTime;
				chunk.T.Rotate(chunk.Spin * deltaTime, Space.World);
				float num4 = chunk.Ground + 0.14f * chunk.Scale;
				if (chunk.Velocity.y < 0f && chunk.T.position.y <= num4)
				{
					if (chunk.Hops > 0)
					{
						chunk.Hops--;
						chunk.Velocity = new Vector3(chunk.Velocity.x * 0.4f, (0f - chunk.Velocity.y) * 0.3f, chunk.Velocity.z * 0.4f);
						chunk.T.position = new Vector3(chunk.T.position.x, num4, chunk.T.position.z);
					}
					else
					{
						chunk.RestAt = Time.time;
						chunk.T.position = new Vector3(chunk.T.position.x, num4, chunk.T.position.z);
					}
				}
			}
			else
			{
				float num5 = Time.time - chunk.RestAt;
				if (num5 > 0.9f)
				{
					chunk.T.localScale *= Mathf.Clamp01(1f - (num5 - 0.9f) * deltaTime * 5f);
				}
				if (num5 > 1.5f)
				{
					UnityEngine.Object.Destroy(chunk.T.gameObject);
					chunk.T = null;
				}
			}
		}
		if (lamp != null)
		{
			flash = Mathf.Max(0f, flash - 14f * deltaTime);
			lamp.transform.position = ((num2 > 0) ? (zero / num2) : (at + Vector3.up * 0.6f));
			lamp.intensity = ((num2 > 0) ? 1.4f : 0f) + flash;
		}
	}
}
