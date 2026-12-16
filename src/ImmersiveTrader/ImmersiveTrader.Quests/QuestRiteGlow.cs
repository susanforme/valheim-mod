using System;
using HypnoCode.Dungeons;
using ImmersiveTrader.Components;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Quests;

internal sealed class QuestRiteGlow : MonoBehaviour
{
	private const float PerSecond = 14f;

	private const float Near = 0.8f;

	private const float Wide = 1.8f;

	private const float Low = 0.2f;

	private const float High = 2.6f;

	private const float RibbonRadius = 1.2f;

	private const float RibbonTop = 2.4f;

	private const float RibbonTurn = 3f;

	private const float RibbonSeconds = 0.7f;

	private const float RibbonWidth = 0.056f;

	private const int PerColour = 300;

	private const float Slowing = 1.5f;

	private const float FlashSize = 6f;

	private const float FlashSeconds = 0.8f;

	private const float FlashLight = 3.5f;

	private const float FlashReach = 12f;

	private static readonly Color Pink = new Color(1f, 0.42f, 0.72f);

	private static readonly Color White = new Color(1f, 1f, 1f);

	private static readonly Color Blue = new Color(0.55f, 0.8f, 1f);

	private ParticleSystem motes;

	private ParticleSystem burst;

	private ParticleSystem core;

	private Material material;

	private Texture2D dot;

	private GameObject ribbons;

	private Light lamp;

	private ParticleSystem.Particle[] flying;

	private float owed;

	private float flashed = -100f;

	private bool idle = true;

	private bool failed;

	private bool noRibbons;

	internal bool Idle
	{
		set
		{
			if (idle != value)
			{
				idle = value;
				if (!idle && (bool)motes)
				{
					motes.Clear();
				}
			}
		}
	}

	private bool Ready()
	{
		if ((bool)motes)
		{
			return true;
		}
		if (failed || !ZNetScene.instance)
		{
			return false;
		}
		Material material = TraderFireflies.FindParticleMaterial("Thistle");
		if (!material)
		{
			failed = true;
			ImmersiveTrader.Plugin.Log.Check("The statue's motes: no particle material.");
			return false;
		}
		this.material = new Material(material)
		{
			name = "IT rite mote"
		};
		dot = TraderFireflies.SoftDot();
		this.material.mainTexture = dot;
		this.material.mainTextureScale = Vector2.one;
		this.material.mainTextureOffset = Vector2.zero;
		if (this.material.HasProperty("_TintColor"))
		{
			this.material.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
		}
		ParticleSystem.MinMaxGradient shades = new ParticleSystem.MinMaxGradient(TraderFireflies.Brightness(late: false), TraderFireflies.Brightness(late: true));
		motes = Make("motes", 120, shades);
		ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = motes.velocityOverLifetime;
		velocityOverLifetime.enabled = true;
		velocityOverLifetime.space = ParticleSystemSimulationSpace.Local;
		velocityOverLifetime.x = new ParticleSystem.MinMaxCurve(0f, 0f);
		velocityOverLifetime.y = new ParticleSystem.MinMaxCurve(-0.05f, 0.2f);
		velocityOverLifetime.z = new ParticleSystem.MinMaxCurve(0f, 0f);
		velocityOverLifetime.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
		velocityOverLifetime.orbitalY = new ParticleSystem.MinMaxCurve(0.6f, 1.5f);
		velocityOverLifetime.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
		ParticleSystem.NoiseModule noise = motes.noise;
		noise.enabled = true;
		noise.strength = 0.25f;
		noise.frequency = 0.6f;
		burst = Make("burst", 900, Fading(0.6f));
		core = Make("flash", 1, Fading(0f));
		core.GetComponent<ParticleSystemRenderer>().maxParticleSize = 4f;
		return true;
	}

	private static Gradient Fading(float holds)
	{
		Gradient gradient = new Gradient();
		gradient.SetKeys(new GradientColorKey[2]
		{
			new GradientColorKey(Color.white, 0f),
			new GradientColorKey(Color.white, 1f)
		}, new GradientAlphaKey[3]
		{
			new GradientAlphaKey(1f, 0f),
			new GradientAlphaKey(1f, holds),
			new GradientAlphaKey(0f, 1f)
		});
		return gradient;
	}

	private ParticleSystem Make(string name, int most, ParticleSystem.MinMaxGradient shades)
	{
		GameObject gameObject = new GameObject(name);
		gameObject.transform.SetParent(transform, worldPositionStays: false);
		ParticleSystem particleSystem = gameObject.AddComponent<ParticleSystem>();
		particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		ParticleSystem.MainModule main = particleSystem.main;
		main.loop = true;
		main.playOnAwake = false;
		main.simulationSpace = ParticleSystemSimulationSpace.Local;
		main.maxParticles = most;
		main.startSpeed = 0f;
		main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
		ParticleSystem.EmissionModule emission = particleSystem.emission;
		emission.enabled = false;
		ParticleSystem.ShapeModule shape = particleSystem.shape;
		shape.enabled = false;
		ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particleSystem.colorOverLifetime;
		colorOverLifetime.enabled = true;
		colorOverLifetime.color = shades;
		ParticleSystemRenderer component = gameObject.GetComponent<ParticleSystemRenderer>();
		component.sharedMaterial = material;
		component.shadowCastingMode = ShadowCastingMode.Off;
		component.receiveShadows = false;
		particleSystem.Play();
		return particleSystem;
	}

	private void Ribbons(bool shown)
	{
		if (!ribbons)
		{
			if (shown && !noRibbons && (bool)ZNetScene.instance)
			{
				GameObject gameObject = new GameObject("ribbons");
				gameObject.transform.SetParent(transform, worldPositionStays: false);
				try
				{
					Gradient gradient = FxKit.Soft(Pink, 0.9f);
					Gradient gradient2 = FxKit.Soft(White, 0.9f);
					FxKit.Wirek(gameObject.transform, FxKit.SoftRibbons(), new Gradient[6] { gradient, gradient2, gradient, gradient2, gradient, gradient2 }, 1.2f, 1.2f, 3f, 0.7f, 0.056f, 0f, 1.2f);
					ribbons = gameObject;
				}
				catch (Exception ex)
				{
					noRibbons = true;
					UnityEngine.Object.Destroy(gameObject);
					ImmersiveTrader.Plugin.Log.Check("The statue's ribbons: " + ex.Message);
				}
			}
		}
		else
		{
			if (ribbons.activeSelf == shown)
			{
				return;
			}
			ribbons.SetActive(shown);
			if (shown)
			{
				TrailRenderer[] componentsInChildren = ribbons.GetComponentsInChildren<TrailRenderer>();
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					componentsInChildren[i].Clear();
				}
			}
		}
	}

	private void Update()
	{
		Flashing();
		Player localPlayer = Player.m_localPlayer;
		bool flag = idle && (bool)localPlayer && (localPlayer.transform.position - transform.position).sqrMagnitude <= 6400f;
		Ribbons(flag);
		if (flag && Ready())
		{
			owed += Time.deltaTime * 14f;
			while (owed >= 1f)
			{
				float f = UnityEngine.Random.value * MathF.PI * 2f;
				float num = UnityEngine.Random.Range(0.8f, 1.8f);
				ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
				{
					position = new Vector3(Mathf.Cos(f) * num, UnityEngine.Random.Range(0.2f, 2.6f), Mathf.Sin(f) * num),
					velocity = Vector3.zero,
					startLifetime = UnityEngine.Random.Range(3f, 5f),
					startSize = UnityEngine.Random.Range(0.07f, 0.14f),
					startColor = Pink
				};
				motes.Emit(emitParams, 1);
				owed--;
			}
		}
	}

	private void Flashing()
	{
		float num = Time.time - flashed;
		if ((bool)lamp)
		{
			if (num >= 0.8f)
			{
				UnityEngine.Object.Destroy(lamp.gameObject);
				lamp = null;
			}
			else
			{
				lamp.intensity = 3.5f * (1f - num / 0.8f);
			}
		}
		if (!(num > 3.2f) && (bool)burst)
		{
			if (flying == null)
			{
				flying = new ParticleSystem.Particle[900];
			}
			int particles = burst.GetParticles(flying);
			float num2 = Mathf.Exp(-1.5f * Time.deltaTime);
			for (int i = 0; i < particles; i++)
			{
				flying[i].velocity *= num2;
			}
			burst.SetParticles(flying, particles);
		}
	}

	internal void Burst()
	{
		if (!Ready())
		{
			return;
		}
		flashed = Time.time;
		Vector3 vector = new Vector3(0f, 1.2f, 0f);
		Color[] array = new Color[3] { Pink, White, Blue };
		foreach (Color color in array)
		{
			for (int j = 0; j < 300; j++)
			{
				Vector3 onUnitSphere = UnityEngine.Random.onUnitSphere;
				onUnitSphere.y = Mathf.Abs(onUnitSphere.y);
				ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
				{
					position = vector,
					velocity = onUnitSphere * UnityEngine.Random.Range(7f, 16f),
					startLifetime = UnityEngine.Random.Range(2f, 3f),
					startSize = UnityEngine.Random.Range(0.25f, 0.7f),
					startColor = color
				};
				burst.Emit(emitParams, 1);
			}
		}
		core.Emit(new ParticleSystem.EmitParams
		{
			position = vector,
			velocity = Vector3.zero,
			startLifetime = 0.8f,
			startSize = 6f,
			startColor = new Color(1f, 0.86f, 0.94f)
		}, 1);
		if (!lamp)
		{
			GameObject gameObject = new GameObject("flash light");
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			gameObject.transform.localPosition = vector;
			lamp = gameObject.AddComponent<Light>();
			lamp.type = LightType.Point;
			lamp.color = new Color(1f, 0.72f, 0.86f);
			lamp.range = 12f;
			lamp.shadows = LightShadows.None;
		}
		lamp.intensity = 3.5f;
	}

	private void OnDestroy()
	{
		if ((bool)material)
		{
			UnityEngine.Object.Destroy(material);
		}
		if ((bool)dot)
		{
			UnityEngine.Object.Destroy(dot);
		}
	}
}
