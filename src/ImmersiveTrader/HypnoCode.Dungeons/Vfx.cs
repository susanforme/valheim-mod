using System;
using System.Collections.Generic;
using System.Globalization;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class Vfx
{
	internal static readonly string Orb = Host.Id("TD_OrbGreen");

	internal static readonly string Shard = Host.Id("TD_OrbGreenShard");

	internal static readonly string OrbAoe = Host.Id("TD_OrbGreenAoe");

	internal static readonly string OrbHit = Host.Id("TD_OrbGreenHit");

	internal static readonly string SkeletonSword = Host.Id("TD_SkeletonSword");

	internal static readonly string SkeletonArcher = Host.Id("TD_SkeletonArcher");

	internal static readonly string Splinter = Host.Id("TD_Splinter");

	internal const float GreenHue = 0.31f;

	private static GameObject storage;

	private static readonly List<string> made = new List<string>();

	private static readonly Dictionary<string, GameObject> visuals = new Dictionary<string, GameObject>();

	private static GameObject visualHolder;

	[ThreadStatic]
	private static bool whitesToo;

	private const string FxRpc = "td_fx";

	internal static void Register(ZNetScene scene, GameObject store)
	{
		storage = store;
		made.Clear();
		Dictionary<int, GameObject> named = (Dictionary<int, GameObject>)AccessTools.Field(typeof(ZNetScene), "m_namedPrefabs").GetValue(scene);
		try
		{
			MakeOrb(scene, named);
		}
		catch (Exception ex)
		{
			Host.Log.LogError("IT dung green orb failed: " + ex);
		}
		try
		{
			MakeSplinter(scene, named);
		}
		catch (Exception ex2)
		{
			Host.Log.LogError("IT dung splinter failed: " + ex2);
		}
		try
		{
			MakeSkeletons(scene, named);
		}
		catch (Exception ex3)
		{
			Host.Log.LogError("IT dung skeletons failed: " + ex3);
		}
	}

	internal static void Release()
	{
		foreach (string item in made)
		{
			Fx.Forget(item);
		}
		made.Clear();
		storage = null;
	}

	private static GameObject Clone(ZNetScene scene, Dictionary<int, GameObject> named, string source, string name)
	{
		GameObject prefab = scene.GetPrefab(source);
		if (prefab == null)
		{
			Host.Log.LogWarning("IT dung: " + source + " is not in the game, " + name + " is not made.");
			return null;
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, storage.transform, worldPositionStays: false);
		gameObject.name = name;
		named[name.GetStableHashCode()] = gameObject;
		if (!scene.m_prefabs.Contains(gameObject))
		{
			scene.m_prefabs.Add(gameObject);
		}
		made.Add(name);
		return gameObject;
	}

	private static void MakeOrb(ZNetScene scene, Dictionary<int, GameObject> named)
	{
		GameObject gameObject = Clone(scene, named, "fx_iceshard_hit", OrbHit);
		GameObject gameObject2 = Clone(scene, named, "staff_OrbofAhri_aoe", OrbAoe);
		GameObject gameObject3 = Clone(scene, named, "staff_OrbofAhri_projectile", Orb);
		GameObject gameObject4 = Clone(scene, named, "staff_OrbofAhri_projectile_return", Shard);
		if (gameObject2 != null)
		{
			Aoe[] componentsInChildren = gameObject2.GetComponentsInChildren<Aoe>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
			}
			Tint(gameObject2, 0.31f);
		}
		if (gameObject != null)
		{
			Tint(gameObject, 0.31f);
		}
		GameObject[] array = new GameObject[2] { gameObject3, gameObject4 };
		foreach (GameObject gameObject5 in array)
		{
			if (gameObject5 == null)
			{
				continue;
			}
			Projectile component = gameObject5.GetComponent<Projectile>();
			if (component == null)
			{
				continue;
			}
			component.m_projectileReturn = false;
			component.m_spawnOnHit = null;
			component.m_randomSpawnOnHit = new List<GameObject>();
			component.m_randomSpawnOnHitCount = 0;
			if (gameObject2 != null && gameObject5 == gameObject4)
			{
				component.m_spawnOnHit = gameObject2;
			}
			if (gameObject2 != null && gameObject5 == gameObject3)
			{
				component.m_randomSpawnOnHit = new List<GameObject> { gameObject2 };
			}
			if (gameObject != null && component.m_hitEffects != null && component.m_hitEffects.m_effectPrefabs != null)
			{
				EffectList.EffectData[] effectPrefabs = component.m_hitEffects.m_effectPrefabs;
				foreach (EffectList.EffectData effectData in effectPrefabs)
				{
					if (effectData != null && effectData.m_prefab != null && effectData.m_prefab.name == "fx_iceshard_hit")
					{
						effectData.m_prefab = gameObject;
					}
				}
			}
			Tint(gameObject5, 0.31f);
		}
		Host.Log.LogInfo("IT dung: the green Orb of Ahri (" + Orb + ", " + Shard + ") is made.");
	}

	private static void MakeSplinter(ZNetScene scene, Dictionary<int, GameObject> named)
	{
		GameObject gameObject = Clone(scene, named, "staff_clusterbombstaff_splinter_projectile", Splinter);
		if (!(gameObject == null))
		{
			Projectile component = gameObject.GetComponent<Projectile>();
			if (!(component == null))
			{
				component.m_drag = 0f;
				component.m_bounce = false;
				component.m_maxBounces = 0;
				component.m_aoe = 0f;
				component.m_spawnOnHit = null;
				component.m_spawnCount = 0;
			}
		}
	}

	private static void MakeSkeletons(ZNetScene scene, Dictionary<int, GameObject> named)
	{
		GameObject gameObject = Clone(scene, named, "Skeleton_NoArcher", SkeletonSword);
		GameObject gameObject2 = Clone(scene, named, "Skeleton", SkeletonArcher);
		GameObject[] array = new GameObject[2] { gameObject, gameObject2 };
		foreach (GameObject gameObject3 in array)
		{
			if (!(gameObject3 == null))
			{
				ZNetView component = gameObject3.GetComponent<ZNetView>();
				if (component != null)
				{
					component.m_persistent = false;
				}
				CharacterDrop component2 = gameObject3.GetComponent<CharacterDrop>();
				if (component2 != null)
				{
					component2.m_drops = new List<CharacterDrop.Drop>();
				}
				Character component3 = gameObject3.GetComponent<Character>();
				if (component3 != null)
				{
					component3.m_faction = Character.Faction.Undead;
				}
			}
		}
		if (gameObject2 != null)
		{
			Humanoid component4 = gameObject2.GetComponent<Humanoid>();
			if (component4 != null)
			{
				GameObject gameObject4 = null;
				array = component4.m_randomWeapon;
				foreach (GameObject gameObject5 in array)
				{
					if (gameObject5 != null && gameObject5.name.IndexOf("bow", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						gameObject4 = gameObject5;
						break;
					}
				}
				if (gameObject4 != null)
				{
					component4.m_randomWeapon = new GameObject[1] { gameObject4 };
				}
				else
				{
					Host.Log.LogWarning("IT dung: the Skeleton has no bow among its weapons, the archer is a swordsman.");
				}
			}
		}
		if (gameObject != null || gameObject2 != null)
		{
			Host.Log.LogInfo("IT dung: the Black Forest skeletons (" + SkeletonSword + ", " + SkeletonArcher + ") are made.");
		}
	}

	internal static GameObject Visual(string prefab, Vector3 at, float scale = 1f)
	{
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab(prefab) : null);
		if (gameObject == null)
		{
			try
			{
				gameObject = WaterSource.LoadPrefabByName(prefab);
			}
			catch (Exception ex)
			{
				Host.Log.LogWarning("IT dung visual " + prefab + ": " + ex.Message);
			}
		}
		if (gameObject == null)
		{
			return null;
		}
		if (visualHolder == null)
		{
			visualHolder = new GameObject("IT dung visual holder");
			visualHolder.SetActive(value: false);
			UnityEngine.Object.DontDestroyOnLoad(visualHolder);
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, visualHolder.transform, worldPositionStays: false);
		Projectile[] componentsInChildren = gameObject2.GetComponentsInChildren<Projectile>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
		}
		Aoe[] componentsInChildren2 = gameObject2.GetComponentsInChildren<Aoe>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren2[i]);
		}
		ItemDrop[] componentsInChildren3 = gameObject2.GetComponentsInChildren<ItemDrop>(includeInactive: true);
		for (int i = 0; i < componentsInChildren3.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren3[i]);
		}
		LODGroup[] componentsInChildren4 = gameObject2.GetComponentsInChildren<LODGroup>(includeInactive: true);
		for (int i = 0; i < componentsInChildren4.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren4[i]);
		}
		ZSyncTransform[] componentsInChildren5 = gameObject2.GetComponentsInChildren<ZSyncTransform>(includeInactive: true);
		for (int i = 0; i < componentsInChildren5.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren5[i]);
		}
		ZNetView[] componentsInChildren6 = gameObject2.GetComponentsInChildren<ZNetView>(includeInactive: true);
		for (int i = 0; i < componentsInChildren6.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren6[i]);
		}
		TimedDestruction[] componentsInChildren7 = gameObject2.GetComponentsInChildren<TimedDestruction>(includeInactive: true);
		for (int i = 0; i < componentsInChildren7.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren7[i]);
		}
		Collider[] componentsInChildren8 = gameObject2.GetComponentsInChildren<Collider>(includeInactive: true);
		for (int i = 0; i < componentsInChildren8.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren8[i]);
		}
		Rigidbody[] componentsInChildren9 = gameObject2.GetComponentsInChildren<Rigidbody>(includeInactive: true);
		for (int i = 0; i < componentsInChildren9.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren9[i]);
		}
		gameObject2.transform.SetParent(null, worldPositionStays: false);
		gameObject2.transform.position = at;
		if (!Mathf.Approximately(scale, 1f))
		{
			gameObject2.transform.localScale = Vector3.one * scale;
		}
		gameObject2.SetActive(value: true);
		return gameObject2;
	}

	internal static GameObject ObeliskVisual(Transform parent, float scale)
	{
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab("Spawner_CharredStone_Elite") : null);
		if (gameObject == null)
		{
			return null;
		}
		if (visualHolder == null)
		{
			visualHolder = new GameObject("IT dung visual holder");
			visualHolder.SetActive(value: false);
			UnityEngine.Object.DontDestroyOnLoad(visualHolder);
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, visualHolder.transform, worldPositionStays: false);
		gameObject2.name = Host.Id("TD_ObeliskStone");
		SpawnArea[] componentsInChildren = gameObject2.GetComponentsInChildren<SpawnArea>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
		}
		Destructible[] componentsInChildren2 = gameObject2.GetComponentsInChildren<Destructible>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren2[i]);
		}
		DropOnDestroyed[] componentsInChildren3 = gameObject2.GetComponentsInChildren<DropOnDestroyed>(includeInactive: true);
		for (int i = 0; i < componentsInChildren3.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren3[i]);
		}
		HoverText[] componentsInChildren4 = gameObject2.GetComponentsInChildren<HoverText>(includeInactive: true);
		for (int i = 0; i < componentsInChildren4.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren4[i]);
		}
		LODGroup[] componentsInChildren5 = gameObject2.GetComponentsInChildren<LODGroup>(includeInactive: true);
		for (int i = 0; i < componentsInChildren5.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren5[i]);
		}
		Collider[] componentsInChildren6 = gameObject2.GetComponentsInChildren<Collider>(includeInactive: true);
		for (int i = 0; i < componentsInChildren6.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren6[i]);
		}
		ZNetView[] componentsInChildren7 = gameObject2.GetComponentsInChildren<ZNetView>(includeInactive: true);
		for (int i = 0; i < componentsInChildren7.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren7[i]);
		}
		Tint(gameObject2, 0.31f);
		gameObject2.transform.SetParent(parent, worldPositionStays: false);
		gameObject2.transform.localPosition = Vector3.zero;
		gameObject2.transform.localRotation = Quaternion.identity;
		gameObject2.transform.localScale = Vector3.one * scale;
		gameObject2.SetActive(value: true);
		return gameObject2;
	}

	internal static void Tint(GameObject go, float hue, bool whites)
	{
		whitesToo = whites;
		try
		{
			Tint(go, hue);
		}
		finally
		{
			whitesToo = false;
		}
	}

	internal static void Tint(GameObject go, float hue)
	{
		ParticleSystem[] componentsInChildren = go.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		foreach (ParticleSystem obj in componentsInChildren)
		{
			ParticleSystem.MainModule main = obj.main;
			main.startColor = Shift(main.startColor, hue);
			ParticleSystem.ColorOverLifetimeModule colorOverLifetime = obj.colorOverLifetime;
			if (colorOverLifetime.enabled)
			{
				colorOverLifetime.color = Shift(colorOverLifetime.color, hue);
			}
			ParticleSystem.ColorBySpeedModule colorBySpeed = obj.colorBySpeed;
			if (colorBySpeed.enabled)
			{
				colorBySpeed.color = Shift(colorBySpeed.color, hue);
			}
			ParticleSystem.TrailModule trails = obj.trails;
			if (trails.enabled)
			{
				trails.colorOverLifetime = Shift(trails.colorOverLifetime, hue);
				trails.colorOverTrail = Shift(trails.colorOverTrail, hue);
			}
		}
		Renderer[] componentsInChildren2 = go.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren2)
		{
			Material[] sharedMaterials = renderer.sharedMaterials;
			bool flag = false;
			for (int j = 0; j < sharedMaterials.Length; j++)
			{
				if (sharedMaterials[j] == null)
				{
					continue;
				}
				Material material = new Material(sharedMaterials[j]);
				string[] array = new string[7] { "_Color", "_TintColor", "_BaseColor", "_EmissionColor", "_EmissiveColor", "_MainColor", "_Tint" };
				foreach (string name in array)
				{
					if (material.HasProperty(name))
					{
						material.SetColor(name, Shift(material.GetColor(name), hue));
					}
				}
				sharedMaterials[j] = material;
				flag = true;
			}
			if (flag)
			{
				renderer.sharedMaterials = sharedMaterials;
			}
		}
		Light[] componentsInChildren3 = go.GetComponentsInChildren<Light>(includeInactive: true);
		foreach (Light obj2 in componentsInChildren3)
		{
			obj2.color = Shift(obj2.color, hue);
		}
	}

	internal static Color Shift(Color c, float hue)
	{
		Color.RGBToHSV(new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b)), out var _, out var S, out var V);
		if (S < 0.12f && !whitesToo)
		{
			return c;
		}
		Color result = Color.HSVToRGB(hue, whitesToo ? 1f : S, V);
		float num = Mathf.Max(c.r, c.g, c.b);
		if (num > 1f)
		{
			result.r *= num;
			result.g *= num;
			result.b *= num;
		}
		result.a = c.a;
		return result;
	}

	private static Gradient Shift(Gradient g, float hue)
	{
		GradientColorKey[] colorKeys = g.colorKeys;
		for (int i = 0; i < colorKeys.Length; i++)
		{
			colorKeys[i].color = Shift(colorKeys[i].color, hue);
		}
		Gradient gradient = new Gradient();
		gradient.SetKeys(colorKeys, g.alphaKeys);
		gradient.mode = g.mode;
		return gradient;
	}

	private static ParticleSystem.MinMaxGradient Shift(ParticleSystem.MinMaxGradient g, float hue)
	{
		switch (g.mode)
		{
		case ParticleSystemGradientMode.Color:
			return new ParticleSystem.MinMaxGradient(Shift(g.color, hue));
		case ParticleSystemGradientMode.TwoColors:
			return new ParticleSystem.MinMaxGradient(Shift(g.colorMin, hue), Shift(g.colorMax, hue));
		case ParticleSystemGradientMode.Gradient:
			return new ParticleSystem.MinMaxGradient(Shift(g.gradient, hue));
		case ParticleSystemGradientMode.TwoGradients:
			return new ParticleSystem.MinMaxGradient(Shift(g.gradientMin, hue), Shift(g.gradientMax, hue));
		default:
		{
			ParticleSystem.MinMaxGradient result = new ParticleSystem.MinMaxGradient(Shift(g.gradient, hue));
			result.mode = ParticleSystemGradientMode.RandomColor;
			return result;
		}
		}
	}

	internal static void RegisterFx(ZNetView nview)
	{
		if (!(nview == null) && nview.IsValid())
		{
			nview.Register("td_fx", (long sender, string name, Vector3 at, float scale) =>
			{
				PlayLocal(name, at, scale);
			});
		}
	}

	private static void PlayLocal(string name, Vector3 at, float scale)
	{
		try
		{
			CultureInfo invariantCulture = CultureInfo.InvariantCulture;
			float result;
			if (name.StartsWith("@storm:"))
			{
				if (float.TryParse(name.Substring(7), NumberStyles.Float, invariantCulture, out result))
				{
					StormSpot.Spawn(at, result, scale);
				}
				return;
			}
			if (name.StartsWith("@shards:"))
			{
				if (float.TryParse(name.Substring(8), NumberStyles.Float, invariantCulture, out result))
				{
					ShardBurst.Spawn(at, result, Mathf.RoundToInt(scale));
				}
				return;
			}
			float result2 = 6f;
			int num = name.IndexOf('@');
			if (num > 0)
			{
				float.TryParse(name.Substring(num + 1), NumberStyles.Float, invariantCulture, out result2);
				name = name.Substring(0, num);
			}
			Fx.Play(name, at, Quaternion.identity, result2, scale);
		}
		catch (Exception ex)
		{
			Host.Log.LogWarning("IT dung fx " + name + ": " + ex.Message);
		}
	}

	internal static void Everywhere(ZNetView nview, string name, Vector3 at, float scale = 1f)
	{
		if (nview == null || !nview.IsValid())
		{
			PlayLocal(name, at, scale);
			return;
		}
		nview.InvokeRPC(ZNetView.Everybody, "td_fx", name, at, scale);
	}
}
