using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace EpicLoot.MagicItemEffects;

public class FrostwalkerSnow : MonoBehaviour
{
	private const string SourcePrefab = "vfx_Freezing";

	private const string SourceMaterial = "snow_flake";

	private const float SpawnHalfWidth = 1.6f;

	private const float SpawnLow = 0.4f;

	private const float SpawnHigh = 2.8f;

	private const float RatePerSecond = 6f;

	private const float RatePerMetre = 0.6f;

	private const float Lifetime = 8f;

	private const float FallSpeed = 0.75f;

	private const float Gravity = 0.03f;

	private const int MaxFlakes = 96;

	private static Material _material;

	private static bool _materialMissing;

	private static GameObject _templateRoot;

	private static GameObject _template;

	private Player _player;

	private ParticleSystem _emitter;

	private bool _active;

	private void Awake()
	{
		_player = GetComponent<Player>();
	}

	private void Update()
	{
		bool flag = HasSet();
		if (flag == _active)
		{
			return;
		}
		if (flag)
		{
			if (_emitter == null)
			{
				_emitter = BuildEmitter();
			}
			if (_emitter == null)
			{
				return;
			}
			_emitter.Play();
		}
		else if (_emitter != null)
		{
			_emitter.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
		}
		_active = flag;
	}

	private bool HasSet()
	{
		if (_player == null)
		{
			return false;
		}
		if ((object)_player == Player.m_localPlayer)
		{
			return Frostwalker.LocalPlayerHasSet;
		}
		return ((((Character)_player).m_nview != null) ? ((Character)_player).m_nview.GetZDO() : null)?.GetBool(Frostwalker.SnowZdoHash) ?? false;
	}

	private ParticleSystem BuildEmitter()
	{
		GameObject template = GetTemplate();
		if (template == null)
		{
			return null;
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(template, transform, worldPositionStays: false);
		gameObject.name = template.name;
		return gameObject.GetComponent<ParticleSystem>();
	}

	internal static void Prewarm()
	{
		GetTemplate();
	}

	private static GameObject GetTemplate()
	{
		if (_template != null)
		{
			return _template;
		}
		Material material = GetMaterial();
		if (material == null)
		{
			return null;
		}
		if (_templateRoot == null)
		{
			_templateRoot = new GameObject("EL_FrostwalkerSnowTemplate");
			_templateRoot.SetActive(value: false);
			UnityEngine.Object.DontDestroyOnLoad(_templateRoot);
		}
		GameObject gameObject = new GameObject("EL_FrostwalkerSnow");
		gameObject.layer = LayerMask.NameToLayer("effect");
		gameObject.transform.SetParent(_templateRoot.transform, worldPositionStays: false);
		ParticleSystem particleSystem = gameObject.AddComponent<ParticleSystem>();
		ParticleSystem.MainModule main = particleSystem.main;
		main.duration = 5f;
		main.loop = true;
		main.playOnAwake = false;
		main.simulationSpace = ParticleSystemSimulationSpace.World;
		main.scalingMode = ParticleSystemScalingMode.Local;
		main.startLifetime = 8f;
		main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.15f);
		main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.08f);
		main.startRotation = new ParticleSystem.MinMaxCurve(0f, UnityEngine.Mathf.PI * 2f);
		main.startColor = Color.white;
		main.gravityModifier = 0.03f;
		main.maxParticles = 96;
		ParticleSystem.EmissionModule emission = particleSystem.emission;
		emission.enabled = true;
		emission.rateOverTime = 6f;
		emission.rateOverDistance = 0.6f;
		ParticleSystem.ShapeModule shape = particleSystem.shape;
		shape.enabled = true;
		shape.shapeType = ParticleSystemShapeType.Box;
		shape.position = new Vector3(0f, 1.6f, 0f);
		shape.scale = new Vector3(3.2f, 2.3999999f, 3.2f);
		shape.randomDirectionAmount = 1f;
		ParticleSystem.LimitVelocityOverLifetimeModule limitVelocityOverLifetime = particleSystem.limitVelocityOverLifetime;
		limitVelocityOverLifetime.enabled = true;
		limitVelocityOverLifetime.limit = 0.75f;
		limitVelocityOverLifetime.dampen = 0.5f;
		Gradient gradient = new Gradient();
		gradient.SetKeys(new GradientColorKey[2]
		{
			new GradientColorKey(Color.white, 0f),
			new GradientColorKey(Color.white, 1f)
		}, new GradientAlphaKey[4]
		{
			new GradientAlphaKey(0f, 0f),
			new GradientAlphaKey(1f, 0.08f),
			new GradientAlphaKey(1f, 0.75f),
			new GradientAlphaKey(0f, 1f)
		});
		ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particleSystem.colorOverLifetime;
		colorOverLifetime.enabled = true;
		colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);
		ParticleSystem.CollisionModule collision = particleSystem.collision;
		collision.enabled = true;
		collision.type = ParticleSystemCollisionType.World;
		collision.mode = ParticleSystemCollisionMode.Collision3D;
		collision.collidesWith = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle", "Water");
		collision.quality = ParticleSystemCollisionQuality.Medium;
		collision.dampen = 1f;
		collision.bounce = 0f;
		collision.lifetimeLoss = 0f;
		collision.radiusScale = 0.5f;
		ParticleSystemRenderer component = gameObject.GetComponent<ParticleSystemRenderer>();
		component.sharedMaterial = material;
		component.renderMode = ParticleSystemRenderMode.Billboard;
		component.shadowCastingMode = ShadowCastingMode.Off;
		component.receiveShadows = false;
		_template = gameObject;
		return _template;
	}

	private static Material GetMaterial()
	{
		if (_material != null)
		{
			return _material;
		}
		if (_materialMissing || ZNetScene.instance == null)
		{
			return null;
		}
		GameObject prefab = ZNetScene.instance.GetPrefab("vfx_Freezing");
		if (prefab != null)
		{
			ParticleSystemRenderer[] componentsInChildren = prefab.GetComponentsInChildren<ParticleSystemRenderer>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				Material sharedMaterial = componentsInChildren[i].sharedMaterial;
				if (sharedMaterial != null && sharedMaterial.name.StartsWith("snow_flake"))
				{
					_material = sharedMaterial;
					return _material;
				}
			}
		}
		_materialMissing = true;
		EpicLoot.LogWarning("[Frostwalker] could not find the 'snow_flake' material on 'vfx_Freezing'; the snow will not display.");
		return null;
	}
}
