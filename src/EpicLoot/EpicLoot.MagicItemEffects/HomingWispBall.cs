using System;
using System.Collections.Generic;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public class HomingWispBall : MonoBehaviour
{
	private const float FlySpeed = 30f;

	private const float FlySnap = 6f;

	private const float HoverHeight = 0.8f;

	private const float BobAmplitude = 0.15f;

	private const float BobRate = 2.5f;

	private const float HomeRadius = 0.4f;

	private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

	private static readonly int BaseColor = Shader.PropertyToID("_Color");

	private static readonly string[] HiddenParts = new string[2] { "effects/flame/energy (1)", "effects/flame/embers" };

	private Character _target;

	private Player _home;

	private bool _returning;

	private Color _color;

	private ParticleSystem[] _systems;

	private Light[] _lights;

	private float _bobPhase;

	private readonly Dictionary<ParticleSystem, float> _alphas = new Dictionary<ParticleSystem, float>();

	private readonly Dictionary<Material, float> _emissions = new Dictionary<Material, float>();

	private readonly HashSet<Material> _tintable = new HashSet<Material>();

	private readonly List<Material> _materialCopies = new List<Material>();

	private void Awake()
	{
		string[] hiddenParts = HiddenParts;
		foreach (string n in hiddenParts)
		{
			Transform transform = base.transform.Find(n);
			if (transform != null)
			{
				transform.gameObject.SetActive(value: false);
			}
		}
		_systems = GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		_lights = GetComponentsInChildren<Light>(includeInactive: true);
		_bobPhase = UnityEngine.Random.Range(0f, UnityEngine.Mathf.PI * 2f);
		ParticleSystem[] systems = _systems;
		foreach (ParticleSystem particleSystem in systems)
		{
			ParticleSystem.MinMaxGradient startColor = particleSystem.main.startColor;
			_alphas[particleSystem] = ((startColor.mode == ParticleSystemGradientMode.TwoColors) ? startColor.colorMax.a : startColor.color.a);
		}
		Renderer[] componentsInChildren = GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			Material[] materials = renderer.materials;
			_materialCopies.AddRange(materials);
			Material[] array = materials;
			foreach (Material material in array)
			{
				if (material.HasProperty(EmissionColor))
				{
					Color color = material.GetColor(EmissionColor);
					_emissions[material] = Mathf.Max(color.r, color.g, color.b);
				}
				if (!(renderer is ParticleSystemRenderer) && material.HasProperty(BaseColor))
				{
					_tintable.Add(material);
				}
			}
		}
	}

	internal void SetGoal(Character target, Color color)
	{
		_target = target;
		_returning = false;
		if (color != _color)
		{
			_color = color;
			Tint(color);
		}
	}

	internal void ReturnHome(Player home)
	{
		_target = null;
		_home = home;
		_returning = true;
	}

	private void Update()
	{
		Vector3 vector;
		if (_target != null && !_target.IsDead())
		{
			float num = 0.15f * Mathf.Sin(Time.time * 2.5f + _bobPhase);
			vector = HomingMissile.TopPoint(_target) + Vector3.up * (0.8f + num);
		}
		else
		{
			if (!_returning || !(_home != null))
			{
				Hide();
				return;
			}
			vector = _home.GetCenterPoint();
		}
		float num2 = Vector3.Distance(transform.position, vector);
		float maxDistanceDelta = (30f + num2 * 6f) * Time.deltaTime;
		transform.position = Vector3.MoveTowards(transform.position, vector, maxDistanceDelta);
		if (_returning && num2 < 0.4f)
		{
			Hide();
		}
	}

	private void Hide()
	{
		_target = null;
		_home = null;
		_returning = false;
		gameObject.SetActive(value: false);
	}

	private void OnDestroy()
	{
		foreach (Material materialCopy in _materialCopies)
		{
			UnityEngine.Object.Destroy(materialCopy);
		}
		_materialCopies.Clear();
	}

	private void Tint(Color color)
	{
		Color color2 = Color.Lerp(color, Color.white, 0.35f);
		ParticleSystem[] systems = _systems;
		foreach (ParticleSystem particleSystem in systems)
		{
			float a = (_alphas.TryGetValue(particleSystem, out var value) ? value : 1f);
			Color color3 = color;
			Color max = color2;
			color3.a = a;
			max.a = a;
			ParticleSystem.MainModule main = particleSystem.main;
			main.startColor = new ParticleSystem.MinMaxGradient(color3, max);
			RecolorLiveParticles(particleSystem, color3);
		}
		Light[] lights = _lights;
		for (int i = 0; i < lights.Length; i++)
		{
			lights[i].color = color;
		}
		foreach (KeyValuePair<Material, float> emission in _emissions)
		{
			emission.Key.SetColor(EmissionColor, color * emission.Value);
		}
		foreach (Material item in _tintable)
		{
			item.SetColor(BaseColor, color);
		}
	}

	private static void RecolorLiveParticles(ParticleSystem system, Color tint)
	{
		int particleCount = system.particleCount;
		if (particleCount != 0)
		{
			ParticleSystem.Particle[] array = new ParticleSystem.Particle[particleCount];
			int particles = system.GetParticles(array);
			for (int i = 0; i < particles; i++)
			{
				array[i].startColor = tint;
			}
			system.SetParticles(array, particles);
		}
	}
}
