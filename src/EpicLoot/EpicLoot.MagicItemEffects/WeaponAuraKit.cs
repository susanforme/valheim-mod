using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

internal static class WeaponAuraKit
{
	internal struct Fit
	{
		public Transform Parent;

		public Transform RootPose;

		public Transform FramePose;

		public ParticleSystemShapeType Type;

		public Mesh Mesh;

		public SkinnedMeshRenderer Skin;

		public ParticleSystemMeshShapeType MeshShapeType;

		public Vector3 Position;

		public Vector3 Rotation;

		public Vector3 Scale;

		public Vector3 Center;

		public bool WorldSpace;

		public void Apply(ParticleSystem system)
		{
			ParticleSystem.ShapeModule shape = system.shape;
			shape.enabled = true;
			shape.shapeType = Type;
			shape.position = Position;
			shape.rotation = Rotation;
			shape.scale = Scale;
			if (Type == ParticleSystemShapeType.Mesh)
			{
				shape.mesh = Mesh;
				shape.meshShapeType = MeshShapeType;
				shape.useMeshColors = false;
			}
			else if (Type == ParticleSystemShapeType.SkinnedMeshRenderer)
			{
				shape.skinnedMeshRenderer = Skin;
				shape.meshShapeType = MeshShapeType;
				shape.useMeshColors = false;
			}
			else if (Type == ParticleSystemShapeType.Sphere)
			{
				shape.radius = 0.15f;
			}
			if (WorldSpace)
			{
				ParticleSystem.MainModule main = system.main;
				main.simulationSpace = ParticleSystemSimulationSpace.World;
				if (float.IsInfinity(MaxLifetime(system)))
				{
					ParticleSystem.EmissionModule emission = system.emission;
					emission.enabled = false;
				}
			}
		}
	}

	private const float FallbackRadius = 0.15f;

	internal const float MaxAuraLifetime = 2.5f;

	private static readonly string[] GlowSourceItems = new string[3] { "SwordIron", "SwordBronze", "SwordSilver" };

	private static readonly Dictionary<int, ItemDrop.ItemData.ItemType> ItemTypes = new Dictionary<int, ItemDrop.ItemData.ItemType>();

	private static readonly HashSet<string> MissingLogged = new HashSet<string>();

	internal static GameObject FindPrefab(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return null;
		}
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(name) : null);
		if (gameObject == null && ObjectDB.instance != null)
		{
			gameObject = ObjectDB.instance.GetItemPrefab(name);
		}
		if (gameObject == null)
		{
			gameObject = PrefabManager.Cache.GetPrefab<GameObject>(name);
		}
		return gameObject;
	}

	internal static Transform FindSource(string path, string logTag)
	{
		if (string.IsNullOrEmpty(path))
		{
			return null;
		}
		int num = path.IndexOf('/');
		GameObject gameObject = FindPrefab((num > 0) ? path.Substring(0, num) : path);
		Transform transform;
		if (gameObject == null)
		{
			transform = null;
		}
		else
		{
			transform = ((num > 0) ? gameObject.transform.Find(path.Substring(num + 1)) : gameObject.transform);
		}
		if (transform == null && MissingLogged.Add(path))
		{
			EpicLoot.LogWarning("[" + logTag + "] could not find '" + path + "'; showing the effect without it.");
		}
		return transform;
	}

	internal static Transform FindDeep(Transform parent, string name)
	{
		foreach (Transform item in parent)
		{
			if (item.name == name)
			{
				return item;
			}
			Transform transform2 = FindDeep(item, name);
			if (transform2 != null)
			{
				return transform2;
			}
		}
		return null;
	}

	internal static ParticleSystem FindGlowSource()
	{
		string[] glowSourceItems = GlowSourceItems;
		for (int i = 0; i < glowSourceItems.Length; i++)
		{
			GameObject gameObject = FindPrefab(glowSourceItems[i]);
			ParticleIntensityScaler particleIntensityScaler = ((gameObject != null) ? gameObject.GetComponentInChildren<ParticleIntensityScaler>(includeInactive: true) : null);
			ParticleSystem particleSystem = ((particleIntensityScaler != null) ? particleIntensityScaler.GetComponentInChildren<ParticleSystem>(includeInactive: true) : null);
			if (particleSystem != null)
			{
				return particleSystem;
			}
		}
		return null;
	}

	internal static ParticleSystem FindSparkleSource()
	{
		string[] glowSourceItems = GlowSourceItems;
		for (int i = 0; i < glowSourceItems.Length; i++)
		{
			GameObject gameObject = FindPrefab(glowSourceItems[i]);
			ParticleSystem particleSystem = ((gameObject != null) ? gameObject.GetComponent<ParticleSystem>() : null);
			if (particleSystem != null)
			{
				return particleSystem;
			}
		}
		return null;
	}

	internal static ParticleSystem CopySystem(ParticleSystem source, Transform parent, string name)
	{
		GameObject gameObject = Object.Instantiate(source.gameObject, parent, worldPositionStays: false);
		gameObject.name = name;
		gameObject.SetActive(value: true);
		for (int num = gameObject.transform.childCount - 1; num >= 0; num--)
		{
			Object.DestroyImmediate(gameObject.transform.GetChild(num).gameObject);
		}
		MonoBehaviour[] components = gameObject.GetComponents<MonoBehaviour>();
		for (int i = 0; i < components.Length; i++)
		{
			Object.DestroyImmediate(components[i]);
		}
		Component[] components2 = gameObject.GetComponents<Component>();
		foreach (Component component in components2)
		{
			if (!(component is Transform) && !(component is ParticleSystem) && !(component is ParticleSystemRenderer))
			{
				Object.DestroyImmediate(component);
			}
		}
		gameObject.transform.localPosition = Vector3.zero;
		gameObject.transform.localRotation = Quaternion.identity;
		gameObject.transform.localScale = Vector3.one;
		ParticleSystem component2 = gameObject.GetComponent<ParticleSystem>();
		ParticleSystem.MainModule main = component2.main;
		main.loop = true;
		main.playOnAwake = true;
		main.prewarm = false;
		main.stopAction = ParticleSystemStopAction.None;
		main.scalingMode = ParticleSystemScalingMode.Shape;
		if (main.simulationSpace == ParticleSystemSimulationSpace.Custom)
		{
			main.simulationSpace = ParticleSystemSimulationSpace.Local;
		}
		ParticleSystem.ExternalForcesModule externalForces = component2.externalForces;
		externalForces.enabled = false;
		ParticleSystem.SubEmittersModule subEmitters = component2.subEmitters;
		subEmitters.enabled = false;
		ParticleSystem.CollisionModule collision = component2.collision;
		collision.enabled = false;
		ParticleSystem.TriggerModule trigger = component2.trigger;
		trigger.enabled = false;
		ParticleSystem.LightsModule lights = component2.lights;
		lights.enabled = false;
		return component2;
	}

	internal static List<ParticleSystem> CopyBranch(Transform branch, Transform parent, float scale, bool includeRoot, bool clampLifetime = true)
	{
		List<ParticleSystem> list = new List<ParticleSystem>();
		if (branch == null)
		{
			return list;
		}
		Transform root = branch.root;
		ParticleSystem[] componentsInChildren = branch.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		foreach (ParticleSystem particleSystem in componentsInChildren)
		{
			if ((!(particleSystem.transform == root) || includeRoot) && particleSystem.gameObject.activeSelf)
			{
				ParticleSystem particleSystem2 = CopySystem(particleSystem, parent, particleSystem.name);
				ScaleSystem(particleSystem2, scale);
				if (clampLifetime)
				{
					ClampLifetime(particleSystem2, 2.5f);
				}
				list.Add(particleSystem2);
			}
		}
		return list;
	}

	internal static void ScaleSystem(ParticleSystem system, float scale)
	{
		if (!Mathf.Approximately(scale, 1f))
		{
			ParticleSystem.MainModule main = system.main;
			if (main.startSize3D)
			{
				main.startSizeX = Scaled(main.startSizeX, scale);
				main.startSizeY = Scaled(main.startSizeY, scale);
				main.startSizeZ = Scaled(main.startSizeZ, scale);
			}
			else
			{
				main.startSize = Scaled(main.startSize, scale);
			}
			main.startSpeed = Scaled(main.startSpeed, scale);
		}
	}

	internal static ParticleSystem.MinMaxCurve Scaled(ParticleSystem.MinMaxCurve curve, float scale)
	{
		switch (curve.mode)
		{
		case ParticleSystemCurveMode.Constant:
			curve.constant *= scale;
			break;
		case ParticleSystemCurveMode.TwoConstants:
			curve.constantMin *= scale;
			curve.constantMax *= scale;
			break;
		default:
			curve.curveMultiplier *= scale;
			break;
		}
		return curve;
	}

	internal static float MaxLifetime(ParticleSystem system)
	{
		ParticleSystem.MinMaxCurve startLifetime = system.main.startLifetime;
		return startLifetime.mode switch
		{
			ParticleSystemCurveMode.Constant => startLifetime.constant,
			ParticleSystemCurveMode.TwoConstants => startLifetime.constantMax,
			_ => startLifetime.curveMultiplier,
		};
	}

	internal static void ClampLifetime(ParticleSystem system, float max)
	{
		float num = MaxLifetime(system);
		if (num > max && num > 0f && !float.IsInfinity(num))
		{
			ParticleSystem.MainModule main = system.main;
			main.startLifetime = Scaled(main.startLifetime, max / num);
		}
	}

	internal static void Tint(ParticleSystem system, Color color, Color pale)
	{
		ParticleSystem.MainModule main = system.main;
		main.startColor = new ParticleSystem.MinMaxGradient(color, pale);
		SetFadeInOut(system);
	}

	internal static void SetFadeInOut(ParticleSystem system)
	{
		Gradient gradient = new Gradient();
		gradient.SetKeys(new GradientColorKey[2]
		{
			new GradientColorKey(Color.white, 0f),
			new GradientColorKey(Color.white, 1f)
		}, new GradientAlphaKey[4]
		{
			new GradientAlphaKey(0f, 0f),
			new GradientAlphaKey(1f, 0.15f),
			new GradientAlphaKey(1f, 0.7f),
			new GradientAlphaKey(0f, 1f)
		});
		ParticleSystem.ColorOverLifetimeModule colorOverLifetime = system.colorOverLifetime;
		colorOverLifetime.enabled = true;
		colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);
	}

	internal static void SetRate(ParticleSystem system, float perSecond)
	{
		ParticleSystem.EmissionModule emission = system.emission;
		emission.enabled = true;
		emission.rateOverTime = perSecond;
		emission.rateOverDistance = 0f;
		emission.burstCount = 0;
		ParticleSystem.MainModule main = system.main;
		main.maxParticles = Mathf.Max(main.maxParticles, Mathf.CeilToInt(perSecond * Mathf.Max(0.1f, MaxLifetime(system)) * 1.5f) + 1);
	}

	internal static ParticleSystem AddGlow(ParticleSystem source, Transform frame, Color color, float alpha, float minSize, float maxSize, float rate, float speed = -1f)
	{
		ParticleSystem particleSystem = CopySystem(source, frame, "Glow");
		ParticleSystem.MainModule main = particleSystem.main;
		main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
		if (speed >= 0f)
		{
			main.startSpeed = speed;
		}
		Color pale = Color.Lerp(color, Color.white, 0.35f);
		color.a = alpha;
		pale.a = alpha;
		Tint(particleSystem, color, pale);
		SetRate(particleSystem, rate);
		ClampLifetime(particleSystem, 2.5f);
		return particleSystem;
	}

	internal static ParticleSystem AddGlints(ParticleSystem source, Transform frame, Color color, float rate)
	{
		ParticleSystem particleSystem = CopySystem(source, frame, "Glints");
		ParticleSystem.MainModule main = particleSystem.main;
		main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.18f);
		main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.2f);
		main.startSpeed = 0f;
		Tint(particleSystem, color, Color.Lerp(color, Color.white, 0.5f));
		SetRate(particleSystem, rate);
		return particleSystem;
	}

	internal static Light AddLight(Transform frame, Color color, float intensity, float range)
	{
		GameObject gameObject = new GameObject("Light");
		gameObject.transform.SetParent(frame, worldPositionStays: false);
		Light light = gameObject.AddComponent<Light>();
		light.type = LightType.Point;
		light.color = color;
		light.range = range;
		light.intensity = intensity;
		light.shadows = LightShadows.None;
		return light;
	}

	internal static Transform NewTemplate(Transform holder, string name, out GameObject root)
	{
		root = new GameObject(name);
		root.transform.SetParent(holder, worldPositionStays: false);
		Transform transform = new GameObject("Frame").transform;
		transform.SetParent(root.transform, worldPositionStays: false);
		return transform;
	}

	internal static GameObject GetWeaponModel(VisEquipment vis, out Transform hand)
	{
		hand = null;
		if (vis == null)
		{
			return null;
		}
		if (vis.m_rightItemInstance != null && IsWeapon(vis.m_currentRightItemHash))
		{
			hand = vis.m_rightHand;
			return vis.m_rightItemInstance;
		}
		if (vis.m_leftItemInstance != null && IsWeapon(vis.m_currentLeftItemHash))
		{
			hand = vis.m_leftHand;
			return vis.m_leftItemInstance;
		}
		return null;
	}

	internal static GameObject GetStowedWeaponModel(VisEquipment vis, out Transform joint)
	{
		joint = null;
		if (vis == null)
		{
			return null;
		}
		GameObject gameObject = null;
		if (vis.m_rightBackItemInstance != null && IsWeapon(vis.m_currentRightBackItemHash))
		{
			gameObject = vis.m_rightBackItemInstance;
		}
		else if (vis.m_leftBackItemInstance != null && IsWeapon(vis.m_currentLeftBackItemHash))
		{
			gameObject = vis.m_leftBackItemInstance;
		}
		joint = ((gameObject != null) ? gameObject.transform.parent : null);
		return gameObject;
	}

	private static bool IsWeapon(int itemHash)
	{
		if (itemHash == 0 || itemHash == -1)
		{
			return false;
		}
		if (!ItemTypes.TryGetValue(itemHash, out var value))
		{
			GameObject gameObject = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(itemHash) : null);
			ItemDrop itemDrop = ((gameObject != null) ? gameObject.GetComponent<ItemDrop>() : null);
			if (itemDrop == null)
			{
				return false;
			}
			value = itemDrop.m_itemData.m_shared.m_itemType;
			ItemTypes[itemHash] = value;
		}
		if ((uint)(value - 3) <= 1u || value == ItemDrop.ItemData.ItemType.TwoHandedWeapon || value == ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft)
		{
			return true;
		}
		return false;
	}

	internal static GameObject AttachFitted(GameObject template, GameObject weapon, Transform hand)
	{
		return AttachFitted(template, FindFit(weapon, hand));
	}

	internal static GameObject AttachToHand(GameObject template, Transform hand)
	{
		return AttachFitted(template, new Fit
		{
			Parent = hand,
			Type = ParticleSystemShapeType.Sphere,
			Scale = Vector3.one
		});
	}

	internal static GameObject AttachFitted(GameObject template, Fit fit)
	{
		GameObject gameObject = Object.Instantiate(template, fit.Parent, worldPositionStays: false);
		gameObject.name = template.name;
		Transform transform = gameObject.transform;
		Transform child = transform.GetChild(0);
		if (fit.RootPose != null)
		{
			transform.localPosition = fit.RootPose.localPosition;
			transform.localRotation = fit.RootPose.localRotation;
			transform.localScale = fit.RootPose.localScale;
		}
		if (fit.FramePose != null)
		{
			if (fit.FramePose.parent == fit.RootPose)
			{
				child.localPosition = fit.FramePose.localPosition;
				child.localRotation = fit.FramePose.localRotation;
				child.localScale = fit.FramePose.localScale;
			}
			else
			{
				child.SetPositionAndRotation(fit.FramePose.position, fit.FramePose.rotation);
				child.localScale = Divide(fit.FramePose.lossyScale, transform.lossyScale);
			}
		}
		ParticleSystem[] componentsInChildren = gameObject.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		foreach (ParticleSystem system in componentsInChildren)
		{
			fit.Apply(system);
		}
		Light[] componentsInChildren2 = gameObject.GetComponentsInChildren<Light>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			componentsInChildren2[i].transform.localPosition = fit.Center;
		}
		gameObject.SetActive(value: true);
		return gameObject;
	}

	internal static Fit FindFit(GameObject weapon, Transform hand)
	{
		ParticleIntensityScaler componentInChildren = weapon.GetComponentInChildren<ParticleIntensityScaler>(includeInactive: true);
		ParticleSystem particleSystem = ((componentInChildren != null) ? componentInChildren.GetComponentInChildren<ParticleSystem>(includeInactive: true) : null);
		if (particleSystem != null)
		{
			ParticleSystem.ShapeModule shape = particleSystem.shape;
			Mesh mesh = shape.mesh;
			if (shape.shapeType == ParticleSystemShapeType.Mesh && mesh != null)
			{
				return new Fit
				{
					Parent = ((componentInChildren.transform.parent != null) ? componentInChildren.transform.parent : weapon.transform),
					RootPose = componentInChildren.transform,
					FramePose = particleSystem.transform,
					Type = ParticleSystemShapeType.Mesh,
					Mesh = mesh,
					MeshShapeType = shape.meshShapeType,
					Position = shape.position,
					Rotation = shape.rotation,
					Scale = shape.scale,
					Center = shape.position + Quaternion.Euler(shape.rotation) * Vector3.Scale(mesh.bounds.center, shape.scale)
				};
			}
		}
		SkinnedMeshRenderer skinnedMeshRenderer = ((hand != null && weapon.transform.parent != hand) ? FindLargestSkin(weapon) : null);
		if (skinnedMeshRenderer != null)
		{
			return new Fit
			{
				Parent = hand,
				Type = ParticleSystemShapeType.SkinnedMeshRenderer,
				Skin = skinnedMeshRenderer,
				MeshShapeType = ParticleSystemMeshShapeType.Triangle,
				Scale = Vector3.one,
				WorldSpace = true
			};
		}
		MeshFilter meshFilter = null;
		float num = 0f;
		MeshFilter[] componentsInChildren = weapon.GetComponentsInChildren<MeshFilter>();
		foreach (MeshFilter meshFilter2 in componentsInChildren)
		{
			Mesh sharedMesh = meshFilter2.sharedMesh;
			MeshRenderer component = meshFilter2.GetComponent<MeshRenderer>();
			if (!(sharedMesh == null) && !(component == null) && component.enabled)
			{
				float magnitude = Vector3.Scale(sharedMesh.bounds.size, meshFilter2.transform.lossyScale).magnitude;
				if (magnitude > num)
				{
					meshFilter = meshFilter2;
					num = magnitude;
				}
			}
		}
		if (meshFilter != null)
		{
			Bounds bounds = meshFilter.sharedMesh.bounds;
			return new Fit
			{
				Parent = meshFilter.transform,
				Type = ParticleSystemShapeType.Box,
				Position = bounds.center,
				Scale = bounds.size,
				Center = bounds.center
			};
		}
		return new Fit
		{
			Parent = ((hand != null) ? hand : weapon.transform),
			Type = ParticleSystemShapeType.Sphere,
			Scale = Vector3.one
		};
	}

	private static SkinnedMeshRenderer FindLargestSkin(GameObject weapon)
	{
		SkinnedMeshRenderer result = null;
		float num = 0f;
		SkinnedMeshRenderer[] componentsInChildren = weapon.GetComponentsInChildren<SkinnedMeshRenderer>();
		foreach (SkinnedMeshRenderer skinnedMeshRenderer in componentsInChildren)
		{
			if (!(skinnedMeshRenderer.sharedMesh == null) && skinnedMeshRenderer.enabled)
			{
				float sqrMagnitude = skinnedMeshRenderer.sharedMesh.bounds.size.sqrMagnitude;
				if (sqrMagnitude > num)
				{
					result = skinnedMeshRenderer;
					num = sqrMagnitude;
				}
			}
		}
		return result;
	}

	internal static Vector3 Divide(Vector3 a, Vector3 b)
	{
		return new Vector3(Divide(a.x, b.x), Divide(a.y, b.y), Divide(a.z, b.z));
	}

	private static float Divide(float a, float b)
	{
		if (!(Mathf.Abs(b) > 1E-05f))
		{
			return a;
		}
		return a / b;
	}
}
