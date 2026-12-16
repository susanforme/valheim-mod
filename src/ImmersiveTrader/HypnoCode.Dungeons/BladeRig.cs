using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Dungeons;

internal sealed class BladeRig : MonoBehaviour
{
	internal string Look = "";

	private Blade blade;

	private float L = 1f;

	private float G = 0.1f;

	private float K = 1f;

	private readonly List<Action<float>> ticks = new List<Action<float>>();

	private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();

	private readonly List<GameObject> shells = new List<GameObject>();

	private readonly List<TrailRenderer> trails = new List<TrailRenderer>();

	private Vector3 lastPosition;

	private bool hasLast;

	private bool iceDots = true;

	private bool iceGlow = true;

	private bool virtualBlade;

	private static bool forceLocal;

	private bool Hand
	{
		get
		{
			if (virtualBlade)
			{
				return !forceLocal;
			}
			return false;
		}
	}

	internal static void Create(Transform weapon, string look)
	{
		GameObject gameObject = new GameObject(WeaponVfx.RigName);
		gameObject.transform.SetParent(weapon, worldPositionStays: false);
		BladeRig bladeRig = gameObject.AddComponent<BladeRig>();
		bladeRig.Look = look;
		try
		{
			Blade blade = Blade.Measure(weapon);
			if (blade == null)
			{
				Host.Log.LogWarning("WeaponVfx " + look + ": no solid mesh on " + weapon.name + ".");
				return;
			}
			gameObject.transform.localPosition = blade.Origin;
			gameObject.transform.localRotation = blade.Rotation;
			Vector3 lossyScale = weapon.lossyScale;
			gameObject.transform.localScale = new Vector3((Mathf.Abs(lossyScale.x) > 0.0001f) ? (1f / lossyScale.x) : 1f, (Mathf.Abs(lossyScale.y) > 0.0001f) ? (1f / lossyScale.y) : 1f, (Mathf.Abs(lossyScale.z) > 0.0001f) ? (1f / lossyScale.z) : 1f);
			bladeRig.blade = blade;
			bladeRig.L = blade.Length;
			bladeRig.G = blade.Girth;
			bladeRig.K = Mathf.Clamp(blade.Length / 1.2f, 0.45f, 2f);
			bladeRig.Build(weapon);
			Host.DungLog log = Host.Log;
			string[] array = new string[12]
			{
				"WeaponVfx ", look, " on ", weapon.name, ": long axis ", null, null, null, null, null,
				null, null
			};
			Vector3 axis = blade.Axis;
			array[5] = axis.ToString();
			array[6] = ", length ";
			array[7] = blade.Length.ToString("0.00");
			array[8] = " m, girth ";
			array[9] = blade.Girth.ToString("0.00");
			array[10] = " m";
			array[11] = (blade.FromTrail ? " (from the swing trail)." : ".");
			log.LogInfo(string.Concat(array));
		}
		catch (Exception ex)
		{
			Host.Log.LogWarning("WeaponVfx " + look + " on " + weapon.name + ": " + ex);
		}
	}

	internal static BladeRig CreateVirtual(Transform parent, string[] looks, float length, float girth, bool local = true)
	{
		GameObject gameObject = new GameObject(WeaponVfx.RigName + " (hand)");
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = Vector3.zero;
		gameObject.transform.localRotation = Quaternion.FromToRotation(Vector3.forward, Vector3.up);
		gameObject.transform.localScale = Vector3.one;
		BladeRig bladeRig = gameObject.AddComponent<BladeRig>();
		bladeRig.virtualBlade = true;
		bladeRig.blade = new Blade
		{
			Axis = Vector3.forward,
			Origin = Vector3.zero,
			Rotation = Quaternion.identity,
			Length = length,
			Girth = girth,
			FromTrail = false
		};
		bladeRig.L = length;
		bladeRig.G = girth;
		bladeRig.K = Mathf.Clamp(length / 1.2f, 0.45f, 2f);
		forceLocal = local;
		try
		{
			foreach (string look in looks)
			{
				bladeRig.Look = look;
				bladeRig.Build(parent);
			}
		}
		catch (Exception ex)
		{
			Host.Log.LogWarning("WeaponVfx " + string.Join("+", looks) + " on a hand or a foot: " + ex);
		}
		finally
		{
			forceLocal = false;
			bladeRig.Look = string.Join("+", looks);
		}
		return bladeRig;
	}

	private void Build(Transform weapon)
	{
		string look = Look;
		if (look == null)
		{
			return;
		}
		switch (look.Length)
		{
		case 7:
			switch (look[3])
			{
			case 'n':
				if (look == "rainbow")
				{
					Rainbow(weapon);
				}
				break;
			case 'm':
				if (look == "crimson")
				{
					Crimson(weapon);
				}
				break;
			case 'd':
				if (look == "icedots")
				{
					iceGlow = false;
					Ice(weapon);
				}
				break;
			case 'g':
				if (look == "iceglow")
				{
					iceDots = false;
					Ice(weapon);
				}
				break;
			}
			break;
		case 11:
			switch (look[0])
			{
			case 'b':
				if (look == "blueribbons")
				{
					BlueRibbons();
				}
				break;
			case 'g':
				if (look == "goldribbons")
				{
					GoldRibbons();
				}
				break;
			}
			break;
		case 4:
			if (look == "gold")
			{
				Gold(weapon);
			}
			break;
		case 3:
			if (look == "ice")
			{
				Ice(weapon);
			}
			break;
		case 5:
			if (look == "green")
			{
				Green(weapon);
			}
			break;
		case 8:
			if (look == "goldtips")
			{
				GoldTips();
			}
			break;
		case 10:
			if (look == "goldembers")
			{
				GoldEmbers();
			}
			break;
		case 6:
		case 9:
			break;
		}
	}

	private void LateUpdate()
	{
		float time = Time.time;
		for (int i = 0; i < ticks.Count; i++)
		{
			try
			{
				ticks[i](time);
			}
			catch (Exception)
			{
				ticks.RemoveAt(i);
				i--;
			}
		}
		if (trails.Count <= 0)
		{
			return;
		}
		Vector3 position = transform.position;
		if (hasLast && (position - lastPosition).sqrMagnitude > 9f)
		{
			foreach (TrailRenderer trail in trails)
			{
				if (trail != null)
				{
					trail.Clear();
				}
			}
		}
		lastPosition = position;
		hasLast = true;
	}

	private void OnDestroy()
	{
		foreach (GameObject shell in shells)
		{
			if (shell != null)
			{
				UnityEngine.Object.Destroy(shell);
			}
		}
		foreach (UnityEngine.Object item in owned)
		{
			if (item != null)
			{
				UnityEngine.Object.Destroy(item);
			}
		}
	}

	private void Try(string what, Action build)
	{
		try
		{
			build();
		}
		catch (Exception ex)
		{
			Host.Log.LogWarning("WeaponVfx " + Look + " / " + what + ": " + ex);
		}
	}

	private static Material Need(Material material, string what)
	{
		if (material == null)
		{
			throw new InvalidOperationException("the game's material for " + what + " was not found");
		}
		return material;
	}

	private static Color Hdr(float hue, float saturation, float value)
	{
		return Color.HSVToRGB(Mathf.Repeat(hue, 1f), Mathf.Clamp01(saturation), value, hdr: true);
	}

	private static float Hue(float t, float phase)
	{
		return 0.54f + 0.31f * Mathf.Sin(t * 0.55f + phase);
	}

	private ParticleSystem Emitter(string name, Material material, ParticleSystemRenderMode mode = ParticleSystemRenderMode.Billboard)
	{
		GameObject gameObject = new GameObject("TD " + name);
		gameObject.transform.SetParent(transform, worldPositionStays: false);
		ParticleSystem particleSystem = gameObject.AddComponent<ParticleSystem>();
		particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		ParticleSystem.MainModule main = particleSystem.main;
		main.loop = true;
		main.duration = 1f;
		main.playOnAwake = false;
		main.prewarm = false;
		main.gravityModifier = 0f;
		main.scalingMode = ParticleSystemScalingMode.Hierarchy;
		main.startRotation = 0f;
		main.startColor = Color.white;
		ParticleSystemRenderer component = gameObject.GetComponent<ParticleSystemRenderer>();
		component.sharedMaterial = material;
		component.renderMode = mode;
		component.shadowCastingMode = ShadowCastingMode.Off;
		component.receiveShadows = false;
		component.minParticleSize = 0f;
		component.maxParticleSize = 3f;
		return particleSystem;
	}

	private static void Configure(ParticleSystem ps, bool world, float life0, float life1, float speed0, float speed1, float size0, float size1, float rate, float perMetre, int max)
	{
		ParticleSystem.MainModule main = ps.main;
		main.simulationSpace = ((world && !forceLocal) ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local);
		main.startLifetime = new ParticleSystem.MinMaxCurve(life0, life1);
		main.startSpeed = new ParticleSystem.MinMaxCurve(speed0, speed1);
		main.startSize = new ParticleSystem.MinMaxCurve(size0, size1);
		main.maxParticles = max;
		ParticleSystem.EmissionModule emission = ps.emission;
		emission.enabled = true;
		emission.rateOverTime = rate;
		emission.rateOverDistance = perMetre;
		emission.SetBursts(new ParticleSystem.Burst[0]);
	}

	private static void BoxShape(ParticleSystem ps, Vector3 size, bool randomDirection)
	{
		ParticleSystem.ShapeModule shape = ps.shape;
		shape.enabled = true;
		shape.shapeType = ParticleSystemShapeType.Box;
		shape.position = Vector3.zero;
		shape.rotation = Vector3.zero;
		shape.scale = size;
		shape.randomDirectionAmount = (randomDirection ? 1f : 0f);
		shape.sphericalDirectionAmount = 0f;
		shape.alignToDirection = false;
	}

	private static void NoShape(ParticleSystem ps)
	{
		ParticleSystem.ShapeModule shape = ps.shape;
		shape.enabled = false;
	}

	private static void Fade(ParticleSystem ps, float fadeIn, float fadeOut)
	{
		ParticleSystem.ColorOverLifetimeModule colorOverLifetime = ps.colorOverLifetime;
		colorOverLifetime.enabled = true;
		Gradient gradient = new Gradient();
		gradient.SetKeys(new GradientColorKey[2]
		{
			new GradientColorKey(Color.white, 0f),
			new GradientColorKey(Color.white, 1f)
		}, new GradientAlphaKey[4]
		{
			new GradientAlphaKey(0f, 0f),
			new GradientAlphaKey(1f, Mathf.Clamp(fadeIn, 0.02f, 0.45f)),
			new GradientAlphaKey(1f, 1f - Mathf.Clamp(fadeOut, 0.02f, 0.5f)),
			new GradientAlphaKey(0f, 1f)
		});
		colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);
	}

	private static void Grow(ParticleSystem ps, float a, float b, float c)
	{
		ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = ps.sizeOverLifetime;
		sizeOverLifetime.enabled = true;
		sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, a), new Keyframe(0.5f, b), new Keyframe(1f, c)));
	}

	private static void Drift(ParticleSystem ps, float rise)
	{
		ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = ps.velocityOverLifetime;
		velocityOverLifetime.enabled = true;
		velocityOverLifetime.space = ParticleSystemSimulationSpace.World;
		velocityOverLifetime.x = 0f;
		velocityOverLifetime.y = rise;
		velocityOverLifetime.z = 0f;
	}

	private static void Wander(ParticleSystem ps, float strength, float frequency)
	{
		ParticleSystem.NoiseModule noise = ps.noise;
		noise.enabled = true;
		noise.strength = strength;
		noise.frequency = frequency;
		noise.scrollSpeed = 0.5f;
		noise.damping = true;
		noise.quality = ParticleSystemNoiseQuality.Medium;
	}

	private ParticleSystem Flame(Gradient core, Gradient edge, float from, float to, float width)
	{
		ParticleSystem particleSystem = Fx.CloneSystem("SwordDyrnwyn", "flameball_flipbook_gradient", "Burny vfx");
		if (particleSystem == null)
		{
			particleSystem = Fx.CloneSystem("fx_Torch_Basic", "flameball_flipbook_gradient");
		}
		if (particleSystem == null)
		{
			throw new InvalidOperationException("the game's flame (SwordDyrnwyn / fx_Torch_Basic) was not found");
		}
		for (int num = particleSystem.transform.childCount - 1; num >= 0; num--)
		{
			UnityEngine.Object.DestroyImmediate(particleSystem.transform.GetChild(num).gameObject);
		}
		particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		float num2 = Mathf.Max(0.1f, (to - from) * L);
		Transform transform = particleSystem.transform;
		transform.SetParent(base.transform, worldPositionStays: false);
		transform.localPosition = new Vector3(0f, 0f, (from + to) * 0.5f * L);
		transform.localRotation = Quaternion.identity;
		transform.localScale = Vector3.one;
		ParticleSystem.ShapeModule shape = particleSystem.shape;
		shape.enabled = true;
		shape.shapeType = ParticleSystemShapeType.Box;
		shape.position = Vector3.zero;
		shape.rotation = Vector3.zero;
		shape.scale = new Vector3(width, width, num2);
		ParticleSystem.EmissionModule emission = particleSystem.emission;
		emission.rateOverTime = Mathf.Lerp(16f, 44f, Mathf.InverseLerp(0.3f, 1.6f, num2));
		if (virtualBlade)
		{
			ParticleSystem.MainModule main = particleSystem.main;
			main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.16f);
			emission.rateOverTime = 14f;
			if (forceLocal)
			{
				main.simulationSpace = ParticleSystemSimulationSpace.Local;
				emission.rateOverDistance = 0f;
			}
			else
			{
				main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.42f);
				emission.rateOverDistance = 4f;
			}
		}
		ParticleSystem.CustomDataModule customData = particleSystem.customData;
		customData.enabled = true;
		customData.SetMode(ParticleSystemCustomData.Custom1, ParticleSystemCustomDataMode.Color);
		customData.SetColor(ParticleSystemCustomData.Custom1, new ParticleSystem.MinMaxGradient(core));
		customData.SetMode(ParticleSystemCustomData.Custom2, ParticleSystemCustomDataMode.Color);
		customData.SetColor(ParticleSystemCustomData.Custom2, new ParticleSystem.MinMaxGradient(edge));
		particleSystem.Play(withChildren: true);
		return particleSystem;
	}

	private ParticleSystem Flare(Color color, float size, Vector3 at, string name = "flare")
	{
		ParticleSystem particleSystem = Fx.CloneSystem("fx_Torch_Basic", "light_glow", "flare");
		if (particleSystem == null)
		{
			throw new InvalidOperationException("the game's flare (fx_Torch_Basic) was not found");
		}
		particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		Transform t = particleSystem.transform;
		t.name = "TD " + name;
		t.SetParent(transform, worldPositionStays: false);
		t.localPosition = at;
		t.localRotation = Quaternion.identity;
		t.localScale = Vector3.one;
		ParticleSystem.MainModule main = particleSystem.main;
		main.startColor = color;
		main.startSize = size;
		main.simulationSpace = ParticleSystemSimulationSpace.Local;
		main.scalingMode = ParticleSystemScalingMode.Hierarchy;
		particleSystem.Play(withChildren: true);
		float seed = UnityEngine.Random.value * 50f;
		ticks.Add((float time) =>
		{
			if (t != null)
			{
				t.localScale = Vector3.one * (0.82f + 0.36f * Mathf.PerlinNoise(time * 1.7f, seed));
			}
		});
		return particleSystem;
	}

	private Light Lamp(Color color, float range, float intensity, Vector3 at)
	{
		GameObject gameObject = new GameObject("TD look light");
		gameObject.transform.SetParent(transform, worldPositionStays: false);
		gameObject.transform.localPosition = at;
		Light lamp = gameObject.AddComponent<Light>();
		lamp.type = LightType.Point;
		lamp.color = color;
		lamp.range = range;
		lamp.intensity = intensity;
		lamp.shadows = LightShadows.None;
		float seed = UnityEngine.Random.value * 50f;
		ticks.Add((float time) =>
		{
			if (lamp != null)
			{
				lamp.intensity = intensity * (0.82f + 0.3f * Mathf.PerlinNoise(time * 7f, seed));
			}
		});
		return lamp;
	}

	private Material Shell(Transform weapon, Color color, float push)
	{
		if (virtualBlade)
		{
			return null;
		}
		Material material = WeaponKit.GlowTemplate();
		if (material == null)
		{
			throw new InvalidOperationException("the game's weapon-glow material (Unlit/WeaponGlow) was not found");
		}
		Material material2 = new Material(material);
		material2.SetColor("_Color", color);
		material2.SetVector("_EdgeFading", new Vector4(-100f, -50f, -100f, -50f));
		material2.SetFloat("_VertPush", 0.0005f);
		owned.Add(material2);
		int num = 0;
		MeshFilter[] componentsInChildren = weapon.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			if (!(meshFilter == null) && !(meshFilter.sharedMesh == null) && !Blade.Ours(meshFilter.transform, weapon) && !(meshFilter.GetComponent<MeshRenderer>() == null))
			{
				GameObject gameObject = new GameObject("TD aura shell");
				gameObject.layer = meshFilter.gameObject.layer;
				gameObject.transform.SetParent(meshFilter.transform, worldPositionStays: false);
				gameObject.transform.localPosition = Vector3.zero;
				gameObject.transform.localRotation = Quaternion.identity;
				gameObject.transform.localScale = Vector3.one;
				gameObject.AddComponent<MeshFilter>().sharedMesh = meshFilter.sharedMesh;
				MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
				Material[] array = new Material[Mathf.Max(1, meshFilter.sharedMesh.subMeshCount)];
				for (int j = 0; j < array.Length; j++)
				{
					array[j] = material2;
				}
				meshRenderer.sharedMaterials = array;
				meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
				meshRenderer.receiveShadows = false;
				meshRenderer.lightProbeUsage = LightProbeUsage.Off;
				meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
				WeaponKit.Push(meshRenderer, push);
				shells.Add(gameObject);
				num++;
			}
		}
		if (num == 0)
		{
			Host.Log.LogWarning("WeaponVfx " + Look + ": no mesh to put the aura on.");
		}
		return material2;
	}

	private TrailRenderer Ribbon(string name, Vector3 at, Gradient colour, float seconds, float width, Material material)
	{
		GameObject gameObject = new GameObject("TD " + name);
		gameObject.transform.SetParent(transform, worldPositionStays: false);
		gameObject.transform.localPosition = at;
		TrailRenderer trailRenderer = gameObject.AddComponent<TrailRenderer>();
		trailRenderer.sharedMaterial = material;
		trailRenderer.time = seconds;
		trailRenderer.minVertexDistance = 0.03f;
		trailRenderer.startWidth = width;
		trailRenderer.endWidth = 0f;
		trailRenderer.colorGradient = colour;
		trailRenderer.numCapVertices = 2;
		trailRenderer.numCornerVertices = 2;
		trailRenderer.alignment = LineAlignment.View;
		trailRenderer.textureMode = LineTextureMode.Stretch;
		trailRenderer.shadowCastingMode = ShadowCastingMode.Off;
		trailRenderer.receiveShadows = false;
		trailRenderer.emitting = true;
		trailRenderer.autodestruct = false;
		trails.Add(trailRenderer);
		return trailRenderer;
	}

	private void Rainbow(Transform weapon)
	{
		Material shell = null;
		Try("aura", () =>
		{
			shell = Shell(weapon, Hdr(Hue(0f, 0f), 0.85f, 2.2f), 0.016f);
		});
		List<ParticleSystem> glints = new List<ParticleSystem>();
		Try("glints", () =>
		{
			Material material = Need(WeaponKit.Disc(), "the glints");
			for (int i = 0; i < 4; i++)
			{
				ParticleSystem particleSystem = Emitter("rainbow glints " + i, material);
				particleSystem.transform.localPosition = new Vector3(0f, 0f, ((float)i + 0.5f) / 4f * L);
				float num = Mathf.Min(K, 1.4f);
				Configure(particleSystem, world: false, 0.35f, 0.6f, 0f, 0f, 0.06f * num, 0.11f * num, 26f, 0f, 120);
				BoxShape(particleSystem, new Vector3(Mathf.Max(G, 0.08f) * 1.5f, Mathf.Max(G, 0.08f) * 1.5f, L / 4f), randomDirection: false);
				Fade(particleSystem, 0.25f, 0.5f);
				particleSystem.Play(withChildren: true);
				glints.Add(particleSystem);
			}
		});
		Try("sparkles", () =>
		{
			ParticleSystem particleSystem = Emitter("rainbow sparkles", WeaponKit.Poof() ?? Need(WeaponKit.Disc(), "the sparkles"));
			particleSystem.transform.localPosition = new Vector3(0f, 0f, L * 0.5f);
			Configure(particleSystem, world: true, Hand ? 0.4f : 0.6f, Hand ? 0.7f : 1.1f, 0.05f, 0.3f, 0.03f, 0.075f, 40f, 0f, 200);
			BoxShape(particleSystem, new Vector3(G * 3.5f + 0.25f, G * 3.5f + 0.25f, L * 1.05f), randomDirection: true);
			Gradient gradient = new Gradient();
			GradientColorKey[] colorKeys = new GradientColorKey[6]
			{
				new GradientColorKey(Hdr(0.78f, 0.8f, 1f), 0f),
				new GradientColorKey(Hdr(0.88f, 0.8f, 1f), 0.2f),
				new GradientColorKey(Hdr(0.62f, 0.75f, 1f), 0.4f),
				new GradientColorKey(Hdr(0.5f, 0.7f, 1f), 0.6f),
				new GradientColorKey(Hdr(0.33f, 0.8f, 1f), 0.8f),
				new GradientColorKey(Hdr(0.8f, 0.2f, 1f), 1f)
			};
			gradient.SetKeys(colorKeys, new GradientAlphaKey[2]
			{
				new GradientAlphaKey(1f, 0f),
				new GradientAlphaKey(1f, 1f)
			});
			ParticleSystem.MinMaxGradient startColor = new ParticleSystem.MinMaxGradient(gradient)
			{
				mode = ParticleSystemGradientMode.RandomColor
			};
			ParticleSystem.MainModule main = particleSystem.main;
			main.startColor = startColor;
			Fade(particleSystem, 0.2f, 0.5f);
			Grow(particleSystem, 0.2f, 1f, 0.1f);
			particleSystem.Play(withChildren: true);
		});
		Material ballMaterial = null;
		Material haloMaterial = null;
		Try("pommel", () =>
		{
			Material source = Need(WeaponKit.Disc(), "the pommel ball");
			ballMaterial = new Material(source);
			owned.Add(ballMaterial);
			ParticleSystem particleSystem = Emitter("rainbow pommel ball", ballMaterial);
			particleSystem.transform.localPosition = new Vector3(0f, 0f, -0.07f);
			Configure(particleSystem, world: false, 100f, 100f, 0f, 0f, 0.2f * Mathf.Min(K, 1.3f), 0.2f * Mathf.Min(K, 1.3f), 2f, 0f, 1);
			NoShape(particleSystem);
			particleSystem.Play(withChildren: true);
			ParticleSystem particleSystem2 = Flare(Color.white, 0.8f * Mathf.Min(K, 1.3f), new Vector3(0f, 0f, -0.07f), "rainbow pommel halo");
			haloMaterial = new Material(particleSystem2.GetComponent<ParticleSystemRenderer>().sharedMaterial);
			owned.Add(haloMaterial);
			particleSystem2.GetComponent<ParticleSystemRenderer>().sharedMaterial = haloMaterial;
			ParticleSystem.MainModule main = particleSystem2.main;
			main.startColor = new Color(1f, 1f, 1f, 0.55f);
		});
		Light lamp = null;
		Try("light", () =>
		{
			lamp = Lamp(Hdr(Hue(0f, 0f), 0.8f, 1f), 5.5f * K, 1.6f, new Vector3(0f, 0f, L * 0.5f));
		});
		ticks.Add((float t) =>
		{
			if (shell != null)
			{
				shell.SetColor("_Color", Hdr(Hue(t, 0f), 0.85f, 2.2f));
			}
			for (int i = 0; i < glints.Count; i++)
			{
				if (glints[i] != null)
				{
					ParticleSystem.MainModule main = glints[i].main;
					main.startColor = Hdr(Hue(t, (float)i * 1.2f), 0.85f, 1.4f);
				}
			}
			if (ballMaterial != null)
			{
				ballMaterial.SetColor("_TintColor", Hdr(Hue(t, 2.3f), 0.9f, 1f));
			}
			if (haloMaterial != null)
			{
				haloMaterial.SetColor("_TintColor", Hdr(Hue(t, 2.3f), 0.9f, 1f) * new Color(1f, 1f, 1f, 0.5f));
			}
			if (lamp != null)
			{
				lamp.color = Hdr(Hue(t, 0.6f), 0.8f, 1f);
			}
		});
	}

	private void Crimson(Transform weapon)
	{
		Material shell = null;
		Try("aura", () =>
		{
			shell = Shell(weapon, new Color(3.4f, 0.1f, 0.16f, 1f), 0.02f);
		});
		Try("flames", () =>
		{
			Flame(WeaponKit.Ramp(new Color(2f, 0.55f, 0.45f), new Color(0.35f, 0.02f, 0.03f)), WeaponKit.Ramp(new Color(1.7f, 0f, 0.06f), new Color(0.7f, 0f, 0.03f)), 0f, 1f, Mathf.Clamp(G * 0.6f, 0.07f, 0.16f));
		});
		Try("flare", () =>
		{
			Flare(new Color(1f, 0.1f, 0.15f, 0.12f), 2f * K, new Vector3(0f, 0f, L * 0.55f));
		});
		Try("light", () =>
		{
			Lamp(new Color(1f, 0.12f, 0.1f), 6f * K, 2.4f, new Vector3(0f, 0f, L * 0.5f));
		});
		float seed = UnityEngine.Random.value * 40f;
		if (shell != null)
		{
			ticks.Add((float t) =>
			{
				float num = 0.9f + 0.18f * Mathf.PerlinNoise(t * 3.2f, seed);
				shell.SetColor("_Color", new Color(3.4f * num, 0.1f, 0.16f, 1f));
			});
		}
	}

	private void Gold(Transform weapon)
	{
		Try("flames", () =>
		{
			Flame(WeaponKit.Ramp(new Color(2f, 1.35f, 0.25f), new Color(0.5f, 0.28f, 0f)), WeaponKit.Ramp(new Color(2f, 0.55f, 0f), new Color(0.9f, 0.28f, 0f)), 0.3f, 1f, Mathf.Clamp(G * 0.6f, 0.07f, 0.16f));
		});
		Try("flare", () =>
		{
			Flare(new Color(1f, 0.62f, 0.15f, 0.11f), 2f * K, new Vector3(0f, 0f, L * 0.7f));
		});
		Try("light", () =>
		{
			Lamp(new Color(1f, 0.62f, 0.2f), 6.5f * K, 2.2f, new Vector3(0f, 0f, L * 0.6f));
		});
		Try("ribbons", () =>
		{
			Material material = Need(WeaponKit.Trail(), "the ribbons");
			Gradient gradient = new Gradient();
			gradient.SetKeys(new GradientColorKey[3]
			{
				new GradientColorKey(new Color(1f, 0.95f, 0.7f), 0f),
				new GradientColorKey(new Color(1f, 0.72f, 0.22f), 0.35f),
				new GradientColorKey(new Color(1f, 0.5f, 0.05f), 1f)
			}, new GradientAlphaKey[3]
			{
				new GradientAlphaKey(1f, 0f),
				new GradientAlphaKey(0.85f, 0.4f),
				new GradientAlphaKey(0f, 1f)
			});
			float[] array = new float[6] { 0.28f, 0.46f, 0.62f, 0.78f, 0.92f, 1f };
			for (int i = 0; i < array.Length; i++)
			{
				float radius = 0.025f + 0.012f * (float)i;
				float speed = 5.5f + 1.3f * (float)i;
				float phase = (float)i * 1.7f;
				TrailRenderer trailRenderer = Ribbon("gold ribbon " + i, new Vector3(0f, 0f, array[i] * L), gradient, 0.55f + 0.09f * (float)i, 0.036f - 0.003f * (float)i, material);
				Transform point = trailRenderer.transform;
				Vector3 home = point.localPosition;
				ticks.Add((float t) =>
				{
					if (point != null)
					{
						point.localPosition = home + new Vector3(Mathf.Cos(t * speed + phase), Mathf.Sin(t * speed + phase), 0f) * radius;
					}
				});
			}
		});
		Try("orbs", () =>
		{
			ParticleSystem particleSystem = Emitter("gold orbs", Need(WeaponKit.Disc(), "the orbs"));
			particleSystem.transform.localPosition = new Vector3(0f, 0f, L * 0.6f);
			float num = Mathf.Clamp(K, 0.7f, 1.5f);
			Configure(particleSystem, world: true, 2.2f, 3.6f, 0.1f, 0.35f, 0.09f * num, 0.2f * num, 4f, 2.5f, 120);
			BoxShape(particleSystem, new Vector3(G * 3f + 0.1f, G * 3f + 0.1f, L * 0.9f), randomDirection: true);
			ParticleSystem.MainModule main = particleSystem.main;
			main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.78f, 0.28f, 0.6f), new Color(1f, 0.93f, 0.55f, 0.75f));
			Fade(particleSystem, 0.15f, 0.35f);
			Grow(particleSystem, 0.6f, 1f, 0.85f);
			Wander(particleSystem, 0.12f, 0.6f);
			particleSystem.Play(withChildren: true);
		});
		Try("embers", () =>
		{
			ParticleSystem particleSystem = Emitter("gold embers", Need(WeaponKit.Pixel(), "the embers"));
			particleSystem.transform.localPosition = new Vector3(0f, 0f, L * 0.65f);
			Configure(particleSystem, world: true, 0.8f, 1.6f, 0.05f, 0.3f, 0.015f, 0.03f, 14f, 0f, 100);
			BoxShape(particleSystem, new Vector3(G * 2f + 0.05f, G * 2f + 0.05f, L * 0.7f), randomDirection: true);
			ParticleSystem.MainModule main = particleSystem.main;
			main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.6f, 0.12f, 1f), new Color(1f, 0.85f, 0.35f, 1f));
			main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
			Fade(particleSystem, 0.1f, 0.5f);
			Drift(particleSystem, 0.35f);
			particleSystem.Play(withChildren: true);
		});
	}

	private void Ice(Transform weapon)
	{
		Material shell = null;
		Try("aura", () =>
		{
			shell = Shell(weapon, new Color(0.08f, 1.3f, 2.3f, 1f), 0.02f);
		});
		if (iceDots)
		{
			Try("dots", () =>
			{
				ParticleSystem particleSystem = Emitter("ice dots", Need(WeaponKit.Disc(), "the dots"));
				particleSystem.transform.localPosition = new Vector3(0f, 0f, L * 0.6f);
				Configure(particleSystem, world: true, Hand ? 1.2f : 2.4f, Hand ? 1.8f : 4.2f, 0f, 0.12f, 0.02f, 0.045f, 17f, 0f, 160);
				BoxShape(particleSystem, new Vector3(0.55f + G, 0.55f + G, L * 1.3f), randomDirection: true);
				ParticleSystem.MainModule main = particleSystem.main;
				main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.45f, 0.93f, 1f, 1f), new Color(0.85f, 1f, 1f, 1f));
				Fade(particleSystem, 0.2f, 0.35f);
				Drift(particleSystem, 0.14f);
				Wander(particleSystem, 0.25f, 0.7f);
				particleSystem.Play(withChildren: true);
			});
		}
		if (iceDots)
		{
			Try("pixels", () =>
			{
				ParticleSystem particleSystem = Emitter("ice pixels", Need(WeaponKit.Cold(), "the pixels"));
				particleSystem.transform.localPosition = new Vector3(0f, 0f, L * 0.65f);
				Configure(particleSystem, world: true, Hand ? 0.9f : 1f, Hand ? 1.4f : 2f, 0.05f, 0.3f, 0.03f, 0.06f, 9f, 0f, 80);
				BoxShape(particleSystem, new Vector3(0.45f + G, 0.45f + G, L * 1.1f), randomDirection: true);
				ParticleSystem.MainModule main = particleSystem.main;
				main.startColor = Color.white;
				main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
				Fade(particleSystem, 0.15f, 0.5f);
				Wander(particleSystem, 0.2f, 0.8f);
				particleSystem.Play(withChildren: true);
			});
		}
		float glowLow = (virtualBlade ? 0.45f : 0.85f);
		float lightLow = (virtualBlade ? 0.4f : 0.75f);
		if (iceGlow)
		{
			Try("flare", () =>
			{
				Flare(new Color(0.2f, 0.85f, 1f, 0.2f), 1.6f * K, new Vector3(0f, 0f, L * glowLow));
			});
		}
		if (iceGlow)
		{
			Try("light", () =>
			{
				Lamp(new Color(0.15f, 0.75f, 1f), 6f * K, 2f, new Vector3(0f, 0f, L * lightLow));
			});
		}
		float seed = UnityEngine.Random.value * 40f;
		if (shell != null)
		{
			ticks.Add((float t) =>
			{
				float num = 0.92f + 0.16f * Mathf.PerlinNoise(t * 2.1f, seed);
				shell.SetColor("_Color", new Color(0.08f * num, 1.3f * num, 2.3f * num, 1f));
			});
		}
	}

	private void Green(Transform weapon)
	{
		Material shell = null;
		Try("aura", () =>
		{
			shell = Shell(weapon, new Color(0.22f, 2f, 0.3f, 1f), 0.012f);
		});
		Try("streaks", () =>
		{
			Streaks("green streaks", new Color(0.15f, 1f, 0.25f, 1f), new Color(0.65f, 1f, 0.3f, 1f), 100f, 0.4f, 0.8f, 2.5f, 6.5f, bursts: true);
		});
		Try("cyan streaks", () =>
		{
			Streaks("cyan streaks", new Color(0.3f, 0.9f, 1f, 1f), new Color(0.9f, 1f, 1f, 1f), 30f, 0.25f, 0.5f, 3f, 8f, bursts: false);
		});
		Try("puff", () =>
		{
			Flare(new Color(0.75f, 0.95f, 1f, 0.22f), 1.4f * K, new Vector3(0f, 0f, L * 0.5f), "green puff");
		});
		Try("light", () =>
		{
			Lamp(new Color(0.25f, 1f, 0.35f), 5.5f * K, 1.8f, new Vector3(0f, 0f, L * 0.5f));
		});
		float seed = UnityEngine.Random.value * 40f;
		if (shell != null)
		{
			ticks.Add((float t) =>
			{
				float num = 0.9f + 0.2f * Mathf.PerlinNoise(t * 2.6f, seed);
				shell.SetColor("_Color", new Color(0.22f * num, 2f * num, 0.3f * num, 1f));
			});
		}
	}

	private void GoldTips()
	{
		Try("gold tips", () =>
		{
			Flame(WeaponKit.Ramp(new Color(2f, 1.35f, 0.25f), new Color(0.5f, 0.28f, 0f)), WeaponKit.Ramp(new Color(2f, 0.55f, 0f), new Color(0.9f, 0.28f, 0f)), 0.45f, 1f, Mathf.Clamp(G * 0.6f, 0.07f, 0.16f));
		});
	}

	private void GoldEmbers()
	{
		Try("gold embers", () =>
		{
			ParticleSystem particleSystem = Emitter("gold embers", Need(WeaponKit.Pixel(), "the embers"));
			particleSystem.transform.localPosition = new Vector3(0f, 0f, L * 0.65f);
			Configure(particleSystem, world: true, Hand ? 0.4f : 0.8f, Hand ? 0.7f : 1.6f, 0.05f, 0.3f, 0.015f, 0.03f, 14f, 0f, 100);
			BoxShape(particleSystem, new Vector3(G * 2f + 0.05f, G * 2f + 0.05f, L * 0.7f), randomDirection: true);
			ParticleSystem.MainModule main = particleSystem.main;
			main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.6f, 0.12f, 1f), new Color(1f, 0.85f, 0.35f, 1f));
			main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
			Fade(particleSystem, 0.1f, 0.5f);
			Drift(particleSystem, 0.35f);
			particleSystem.Play(withChildren: true);
		});
	}

	private void GoldRibbons()
	{
		Try("gold ribbons", () =>
		{
			Material material = Need(WeaponKit.Trail(), "the ribbons");
			Gradient gradient = new Gradient();
			gradient.SetKeys(new GradientColorKey[3]
			{
				new GradientColorKey(new Color(1f, 0.95f, 0.7f), 0f),
				new GradientColorKey(new Color(1f, 0.72f, 0.22f), 0.35f),
				new GradientColorKey(new Color(1f, 0.5f, 0.05f), 1f)
			}, new GradientAlphaKey[3]
			{
				new GradientAlphaKey(1f, 0f),
				new GradientAlphaKey(0.85f, 0.4f),
				new GradientAlphaKey(0f, 1f)
			});
			float[] array = new float[2] { 0.5f, 0.9f };
			for (int i = 0; i < array.Length; i++)
			{
				float radius = 0.03f + 0.012f * (float)i;
				float speed = 5.5f + 1.3f * (float)i;
				float phase = (float)i * 1.7f;
				TrailRenderer trailRenderer = Ribbon("gold ribbon " + i, new Vector3(0f, 0f, array[i] * L), gradient, 0.45f, 0.034f - 0.004f * (float)i, material);
				Transform point = trailRenderer.transform;
				Vector3 home = point.localPosition;
				ticks.Add((float t) =>
				{
					if (point != null)
					{
						point.localPosition = home + new Vector3(Mathf.Cos(t * speed + phase), Mathf.Sin(t * speed + phase), 0f) * radius;
					}
				});
			}
		});
	}

	private void BlueRibbons()
	{
		Try("ribbons", () =>
		{
			Material material = Need(WeaponKit.Trail(), "the ribbons");
			Gradient gradient = new Gradient();
			gradient.SetKeys(new GradientColorKey[3]
			{
				new GradientColorKey(new Color(0.85f, 0.97f, 1f), 0f),
				new GradientColorKey(new Color(0.35f, 0.8f, 1f), 0.35f),
				new GradientColorKey(new Color(0.1f, 0.45f, 1f), 1f)
			}, new GradientAlphaKey[3]
			{
				new GradientAlphaKey(1f, 0f),
				new GradientAlphaKey(0.85f, 0.4f),
				new GradientAlphaKey(0f, 1f)
			});
			for (int i = 0; i < 6; i++)
			{
				float num = Mathf.Lerp(0.28f, 1f, (float)i / 5f);
				float radius = 0.025f + 0.012f * (float)i;
				float speed = 5.5f + 1.3f * (float)i;
				float phase = (float)i * 1.7f;
				TrailRenderer trailRenderer = Ribbon("blue ribbon " + i, new Vector3(0f, 0f, num * L), gradient, 0.55f + 0.09f * (float)i, 0.036f - 0.003f * (float)i, material);
				Transform point = trailRenderer.transform;
				Vector3 home = point.localPosition;
				ticks.Add((float t) =>
				{
					if (point != null)
					{
						point.localPosition = home + new Vector3(Mathf.Cos(t * speed + phase), Mathf.Sin(t * speed + phase), 0f) * radius;
					}
				});
			}
		});
	}

	private ParticleSystem Streaks(string name, Color c0, Color c1, float rate, float life0, float life1, float speed0, float speed1, bool bursts)
	{
		ParticleSystem particleSystem = Emitter(name, Need(WeaponKit.Pixel(), "the streaks"), ParticleSystemRenderMode.Stretch);
		particleSystem.transform.localPosition = new Vector3(0f, 0f, L * 0.55f);
		Configure(particleSystem, world: true, life0, life1, speed0, speed1, 0.012f, 0.026f, rate * Mathf.Min(K, 1.5f), 0f, 400);
		BoxShape(particleSystem, new Vector3(G * 1.2f + 0.04f, G * 1.2f + 0.04f, L * 0.95f), randomDirection: true);
		ParticleSystem.MainModule main = particleSystem.main;
		main.startColor = new ParticleSystem.MinMaxGradient(c0, c1);
		ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = particleSystem.velocityOverLifetime;
		velocityOverLifetime.enabled = true;
		velocityOverLifetime.space = ParticleSystemSimulationSpace.World;
		velocityOverLifetime.x = 0f;
		velocityOverLifetime.y = 0f;
		velocityOverLifetime.z = 0f;
		velocityOverLifetime.speedModifier = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.08f)));
		Fade(particleSystem, 0.05f, 0.6f);
		ParticleSystemRenderer component = particleSystem.GetComponent<ParticleSystemRenderer>();
		component.lengthScale = 7f;
		component.velocityScale = 0.05f;
		component.cameraVelocityScale = 0f;
		if (bursts)
		{
			particleSystem.emission.SetBursts(new ParticleSystem.Burst[1]
			{
				new ParticleSystem.Burst(0f, 14, 22, 0, 1.3f)
			});
		}
		particleSystem.Play(withChildren: true);
		return particleSystem;
	}
}
