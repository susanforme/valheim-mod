using System;
using System.Linq;
using ImmersiveTrader.Models;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Components;

public sealed class TraderFireflies : MonoBehaviour
{
	private const int Count = 40;

	private const float ShowDistance = 100f;

	private const float SizeMin = 0.045f;

	private const float SizeMax = 0.08f;

	private const float HeightMin = 0.35f;

	private const float HeightMax = 2.6f;

	private const float Margin = 4f;

	private ParticleSystem? _system;

	private Material? _material;

	private Texture2D? _texture;

	private ParticleSystem.Particle[]? _particles;

	private float _nextCheck;

	private float _nextRefresh;

	private float _target;

	private float _level;

	private Vector3 _centre;

	private float _radius = 14f;

	private bool _forest;

	private bool _biomeKnown;

	private uint _random = 2463534242u;

	private static int _groundMask;

	private void Update()
	{
		if (Time.time >= _nextCheck)
		{
			_nextCheck = Time.time + 1f;
			_target = (Wanted() ? 1f : 0f);
		}
		if (_system == null && _target <= 0f)
		{
			return;
		}
		_level = Mathf.MoveTowards(_level, _target, Time.deltaTime / 1.5f);
		if (_system == null)
		{
			if (!Build())
			{
				enabled = false;
				return;
			}
			Seed();
			_system.Play();
			_nextRefresh = Time.time + 2f;
		}
		Visible(_level);
		if (_level <= 0f && _target <= 0f)
		{
			Clear();
		}
		else if (Time.time >= _nextRefresh)
		{
			_nextRefresh = Time.time + 2f;
			Refresh();
		}
	}

	private void OnDisable()
	{
		Clear();
	}

	private void OnDestroy()
	{
		Clear();
	}

	private void Clear()
	{
		if (_system != null)
		{
			UnityEngine.Object.Destroy(_system.gameObject);
		}
		if (_material != null)
		{
			UnityEngine.Object.Destroy(_material);
		}
		if (_texture != null)
		{
			UnityEngine.Object.Destroy(_texture);
		}
		_system = null;
		_material = null;
		_texture = null;
	}

	private bool Wanted()
	{
		if (!Plugin.FirefliesEnabled.Value)
		{
			return false;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return false;
		}
		if ((localPlayer.transform.position - transform.position).sqrMagnitude > 10000f)
		{
			return false;
		}
		if (EnvMan.instance == null || !EnvMan.IsNight())
		{
			return false;
		}
		if (EnvMan.IsWet() || EnvMan.IsFreezing())
		{
			return false;
		}
		if (localPlayer.InShelter() || localPlayer.InInterior())
		{
			return false;
		}
		if (!_biomeKnown)
		{
			string id = GetComponent<TraderNpc>()?.TraderId;
			TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == id);
			if (traderDefinition == null)
			{
				return false;
			}
			_biomeKnown = true;
			_forest = traderDefinition.Biome == Tr.N("Black Forest");
		}
		if (!TraderSafeZone.TryNearest(transform.position, 60f, out _centre, out _radius))
		{
			_centre = transform.position;
			_radius = 14f;
		}
		return true;
	}

	private bool Build()
	{
		Material material = FindParticleMaterial("Thistle") ?? FindParticleMaterial("FireFlies");
		if (material == null)
		{
			return false;
		}
		_material = new Material(material)
		{
			name = "ImmersiveTrader Firefly"
		};
		_texture = SoftDot();
		string[] array = new string[2] { "_MainTex", "_BaseMap" };
		foreach (string text in array)
		{
			if (_material.HasProperty(text))
			{
				_material.SetTexture(text, _texture);
			}
		}
		array = new string[2] { "_MainTex_ST", "_BaseMap_ST" };
		foreach (string text2 in array)
		{
			if (_material.HasProperty(text2))
			{
				_material.SetVector(text2, new Vector4(1f, 1f, 0f, 0f));
			}
		}
		GameObject gameObject = new GameObject("ImmersiveTrader_Fireflies");
		_system = gameObject.AddComponent<ParticleSystem>();
		_system.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		ParticleSystem.MainModule main = _system.main;
		main.loop = false;
		main.playOnAwake = false;
		main.simulationSpace = ParticleSystemSimulationSpace.World;
		main.maxParticles = 64;
		main.startLifetime = 18f;
		main.startSpeed = 0f;
		main.startSize = 0.08f;
		main.startColor = Color.white;
		ParticleSystem.EmissionModule emission = _system.emission;
		emission.enabled = false;
		ParticleSystem.ShapeModule shape = _system.shape;
		shape.enabled = false;
		ParticleSystem.ColorOverLifetimeModule colorOverLifetime = _system.colorOverLifetime;
		colorOverLifetime.enabled = true;
		colorOverLifetime.color = new ParticleSystem.MinMaxGradient(Brightness(late: false), Brightness(late: true));
		ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = _system.velocityOverLifetime;
		velocityOverLifetime.enabled = true;
		velocityOverLifetime.space = ParticleSystemSimulationSpace.World;
		velocityOverLifetime.x = new ParticleSystem.MinMaxCurve(0f, 0f);
		velocityOverLifetime.y = new ParticleSystem.MinMaxCurve(0.004f, 0.014f);
		velocityOverLifetime.z = new ParticleSystem.MinMaxCurve(0f, 0f);
		ParticleSystemRenderer component = gameObject.GetComponent<ParticleSystemRenderer>();
		component.renderMode = ParticleSystemRenderMode.Billboard;
		component.sharedMaterial = _material;
		component.shadowCastingMode = ShadowCastingMode.Off;
		component.receiveShadows = false;
		component.allowRoll = false;
		return true;
	}

	internal static Material? FindParticleMaterial(string prefabName)
	{
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(prefabName) : null);
		if (gameObject == null)
		{
			return null;
		}
		ParticleSystemRenderer[] componentsInChildren = gameObject.GetComponentsInChildren<ParticleSystemRenderer>(includeInactive: true);
		foreach (ParticleSystemRenderer particleSystemRenderer in componentsInChildren)
		{
			if (particleSystemRenderer.sharedMaterial != null && particleSystemRenderer.sharedMaterial.shader != null)
			{
				return particleSystemRenderer.sharedMaterial;
			}
		}
		return null;
	}

	internal static Texture2D SoftDot()
	{
		Texture2D texture2D = new Texture2D(32, 32, TextureFormat.RGBA32, mipChain: true)
		{
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Bilinear,
			name = "ImmersiveTrader Firefly Dot"
		};
		Color32[] array = new Color32[1024];
		float num = 16f;
		for (int i = 0; i < 32; i++)
		{
			for (int j = 0; j < 32; j++)
			{
				float num2 = ((float)j + 0.5f - num) / num;
				float num3 = ((float)i + 0.5f - num) / num;
				float num4 = Mathf.Clamp01((Mathf.Clamp01(Mathf.Sqrt(num2 * num2 + num3 * num3)) - 0.18f) / 0.82f);
				float num5 = Mathf.Pow(1f - num4, 2.4f);
				byte b = (byte)Mathf.RoundToInt(Mathf.Lerp(0.55f, 1f, num5) * 255f);
				array[i * 32 + j] = new Color32(b, b, b, (byte)Mathf.RoundToInt(num5 * 255f));
			}
		}
		texture2D.SetPixels32(array);
		texture2D.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		return texture2D;
	}

	internal static Gradient Brightness(bool late)
	{
		Gradient gradient = new Gradient();
		gradient.SetKeys(new GradientColorKey[2]
		{
			new GradientColorKey(Color.white, 0f),
			new GradientColorKey(Color.white, 1f)
		}, new GradientAlphaKey[6]
		{
			new GradientAlphaKey(0f, 0f),
			new GradientAlphaKey(0.86f, late ? 0.26f : 0.16f),
			new GradientAlphaKey(0.96f, late ? 0.54f : 0.42f),
			new GradientAlphaKey(0.9f, late ? 0.8f : 0.7f),
			new GradientAlphaKey(0.72f, late ? 0.9f : 0.82f),
			new GradientAlphaKey(0f, 1f)
		});
		return gradient;
	}

	private void Visible(float level)
	{
		if (_material == null)
		{
			return;
		}
		Color value = new Color(1f, 1f, 1f, level);
		string[] array = new string[3] { "_Color", "_TintColor", "_BaseColor" };
		foreach (string text in array)
		{
			if (_material.HasProperty(text))
			{
				_material.SetColor(text, value);
			}
		}
	}

	private void Seed()
	{
		if (_particles == null)
		{
			_particles = new ParticleSystem.Particle[40];
		}
		int num = 0;
		for (int i = 0; i < 40; i++)
		{
			if (TryCreate(out _particles[num]))
			{
				num++;
			}
		}
		_system.SetParticles(_particles, num);
	}

	private void Refresh()
	{
		if (_system == null)
		{
			return;
		}
		if (_particles == null)
		{
			_particles = new ParticleSystem.Particle[40];
		}
		int particles = _system.GetParticles(_particles);
		float num = (_radius + 4f) * 1.2f;
		for (int i = 0; i < particles; i++)
		{
			Vector3 vector = _particles[i].position - _centre;
			vector.y = 0f;
			if (vector.sqrMagnitude > num * num && TryCreate(out var particle))
			{
				_particles[i] = particle;
			}
		}
		int num2 = particles;
		for (int j = particles; j < 40; j++)
		{
			if (TryCreate(out _particles[num2]))
			{
				num2++;
			}
		}
		_system.SetParticles(_particles, num2);
	}

	private bool TryCreate(out ParticleSystem.Particle particle)
	{
		particle = default;
		if (_groundMask == 0)
		{
			_groundMask = LayerMask.GetMask("Default", "static_solid", "terrain", "Default_small", "piece", "piece_nonsolid", "vehicle");
		}
		int num = LayerMask.NameToLayer("terrain");
		for (int i = 0; i < 3; i++)
		{
			float f = Next() * MathF.PI * 2f;
			float num2 = Mathf.Sqrt(Next()) * (_radius + 4f);
			Vector3 position = new Vector3(_centre.x + Mathf.Cos(f) * num2, _centre.y, _centre.z + Mathf.Sin(f) * num2);
			if (Physics.Raycast(new Vector3(position.x, _centre.y + 40f, position.z), Vector3.down, out var hitInfo, 80f, _groundMask, QueryTriggerInteraction.Ignore) && hitInfo.collider.gameObject.layer == num && !(Mathf.Abs(hitInfo.point.y - _centre.y) > 6f))
			{
				position.y = hitInfo.point.y + Mathf.Lerp(0.35f, 2.6f, Next());
				float num3 = Mathf.Lerp(10f, 18f, Next());
				float a = 0.85f * Mathf.Lerp(0.55f, 1f, Next());
				Color color = (_forest ? new Color(0.8f, 0.95f, 0.42f) : new Color(1f, 0.84f, 0.42f));
				float num4 = Next() * 2f - 1f;
				particle.position = position;
				particle.velocity = new Vector3(Mathf.Lerp(-0.08f, 0.08f, Next()), Mathf.Lerp(-0.025f, 0.035f, Next()), Mathf.Lerp(-0.08f, 0.08f, Next()));
				particle.startLifetime = num3;
				particle.remainingLifetime = num3;
				particle.startSize = Mathf.Lerp(0.045f, 0.08f, Next());
				particle.startColor = new Color(color.r, Mathf.Clamp01(color.g + num4 * 0.05f), Mathf.Clamp01(color.b + num4 * 0.1f), a);
				particle.randomSeed = (uint)(Next() * 4.294967E+09f);
				return true;
			}
		}
		return false;
	}

	private float Next()
	{
		_random ^= _random << 13;
		_random ^= _random >> 17;
		_random ^= _random << 5;
		return (float)(_random & 0xFFFFFF) / 16777215f;
	}
}
