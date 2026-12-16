using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Quests.Wyrm;

internal static class WyrmCreatures
{
	internal const string WaterId = "IT_Bilewyrm";

	internal const string AirId = "IT_BilewyrmAir";

	internal const string FrostId = "IT_BrineFrost";

	internal const float SplashRadius = 6f;

	internal const float DiveTime = 4f;

	private const float WaterScale = 1f;

	private const float AirScale = 1.5f;

	internal static GameObject WaterPrefab;

	internal static GameObject AirPrefab;

	internal static ItemDrop.ItemData.SharedData BiteShared;

	internal static int Registered;

	internal static int HitLayer;

	private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

	internal static void Register(Action<string> error)
	{
		try
		{
			StatusEffect frost = Frost();
			GameObject projectile = Projectile();
			GameObject gameObject = Item("Serpent_attack", "IT_Bilewyrm_bite", (ItemDrop.ItemData.SharedData s) =>
			{
				s.m_damages = new HitData.DamageTypes
				{
					m_slash = 90f
				};
				s.m_damagesPerLevel = default;
				s.m_aiAttackInterval = 1.5f;
				s.m_aiWhenFlying = false;
				BiteShared = s;
			});
			GameObject gameObject2 = Item("hatchling_spit_cold", "IT_Bilewyrm_spit", (ItemDrop.ItemData.SharedData s) =>
			{
				s.m_damages = new HitData.DamageTypes
				{
					m_pierce = 15f,
					m_frost = 60f
				};
				s.m_damagesPerLevel = default;
				s.m_aiAttackInterval = Plugin.Instance.WyrmSpitInterval.Value;
				s.m_aiAttackRange = 24f;
				s.m_aiAttackRangeMin = 6f;
				s.m_aiAttackMaxAngle = 12f;
				s.m_attackStatusEffect = frost;
				s.m_attackStatusEffectChance = 1f;
				Attack attack = s.m_attack;
				attack.m_attackProjectile = projectile;
				attack.m_projectileBursts = 3;
				attack.m_burstInterval = 0.3f;
				attack.m_projectiles = 1;
				attack.m_projectileVel = 22f;
				attack.m_projectileAccuracy = 5f;
				attack.m_attackOriginJoint = "IT_WyrmMouth";
				attack.m_attackHeight = 0f;
				attack.m_attackRange = 0.3f;
				attack.m_attackOffset = 0f;
			});
			GameObject prefab = PrefabManager.Instance.GetPrefab("Serpent");
			if (!prefab)
			{
				throw new Exception("Serpent missing");
			}
			int layer = prefab.layer;
			Transform[] componentsInChildren = prefab.GetComponentsInChildren<Transform>(includeInactive: true);
			foreach (Transform transform in componentsInChildren)
			{
				if (transform.name == "Tail3")
				{
					layer = transform.gameObject.layer;
					break;
				}
			}
			HitLayer = layer;
			GameObject prefab2 = PrefabManager.Instance.GetPrefab("Serpent_taunt");
			WaterPrefab = Creature("IT_Bilewyrm", "Serpent", (!prefab2) ? new GameObject[1] { gameObject } : new GameObject[2] { gameObject, prefab2 }, 1f, air: false, layer);
			AirPrefab = Creature("IT_BilewyrmAir", "Hatchling", new GameObject[1] { gameObject2 }, 1.5f, air: true, layer);
			Plugin.Instance.LoggerGarden("Bilewyrm: registered (" + Registered + " prefabs, body " + WyrmModel.Load("wyrm").Spine + " joints)");
		}
		catch (Exception ex)
		{
			error(Tr.F("Bilewyrm: {0}", ex));
		}
		try
		{
			SeaDragon.Register();
		}
		catch (Exception ex2)
		{
			error("SeaDragon: " + ex2);
		}
	}

	private static StatusEffect Frost()
	{
		ItBrineFrost itBrineFrost = ScriptableObject.CreateInstance<ItBrineFrost>();
		itBrineFrost.name = "IT_BrineFrost";
		itBrineFrost.m_name = "$se_frost_name";
		itBrineFrost.m_tooltip = "$se_frost_tooltip";
		itBrineFrost.m_ttl = 8f;
		itBrineFrost.m_minSpeedFactor = 0.1f;
		ItemManager.Instance.AddStatusEffect(new CustomStatusEffect(itBrineFrost, fixReference: false));
		return itBrineFrost;
	}

	private static GameObject Projectile()
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab("dragon_ice_projectile");
		if (!prefab)
		{
			throw new Exception("dragon_ice_projectile missing");
		}
		GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab("IT_brine_iceball", prefab);
		Projectile component = gameObject.GetComponent<Projectile>();
		component.m_canHitWater = true;
		component.m_hitWaterEffects = component.m_hitEffects;
		component.m_aoe = 3.5f;
		component.m_spawnOnHit = null;
		component.m_spawnOnHitChance = 0f;
		component.m_statusEffect = "IT_BrineFrost";
		PrefabManager.Instance.AddPrefab(new CustomPrefab(gameObject, fixReference: false));
		Registered++;
		return gameObject;
	}

	internal static GameObject Item(string source, string name, Action<ItemDrop.ItemData.SharedData> edit)
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab(source);
		if (!prefab)
		{
			throw new Exception("Missing " + source);
		}
		GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab(name, prefab);
		ItemDrop.ItemData.SharedData shared = prefab.GetComponent<ItemDrop>().m_itemData.m_shared;
		ItemDrop.ItemData.SharedData sharedData = new ItemDrop.ItemData.SharedData();
		FieldInfo[] fields = typeof(ItemDrop.ItemData.SharedData).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (FieldInfo fieldInfo in fields)
		{
			fieldInfo.SetValue(sharedData, fieldInfo.GetValue(shared));
		}
		sharedData.m_attack = shared.m_attack.Clone();
		gameObject.GetComponent<ItemDrop>().m_itemData = new ItemDrop.ItemData
		{
			m_shared = sharedData,
			m_dropPrefab = gameObject,
			m_stack = 1
		};
		edit(sharedData);
		if (!ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false)))
		{
			throw new Exception("Item rejected: " + name);
		}
		Registered++;
		return gameObject;
	}

	internal static Material BodyMaterial(GameObject creature, string model)
	{
		if (materials.TryGetValue(model, out Material value) && (bool)value)
		{
			return value;
		}
		SkinnedMeshRenderer componentInChildren = creature.GetComponentInChildren<SkinnedMeshRenderer>(includeInactive: true);
		if (!componentInChildren || !componentInChildren.sharedMaterial)
		{
			throw new Exception("No creature material to copy");
		}
		Material material = new Material(componentInChildren.sharedMaterial)
		{
			name = "IT " + model
		};
		materials[model] = material;
		Texture2D texture2D = Picture("tex_" + model + ".jpg", linear: false);
		if (!texture2D)
		{
			throw new Exception("tex_" + model + ".jpg is not embedded");
		}
		Texture2D texture2D2 = Picture("tex_" + model + "_n.jpg", linear: true);
		material.SetTexture("_MainTex", texture2D);
		material.SetTextureScale("_MainTex", Vector2.one);
		material.SetTextureOffset("_MainTex", Vector2.zero);
		Texture2D value2 = Flat("IT Bilewyrm black", new Color(0f, 0f, 0f, 0f));
		Texture2D texture2D3 = Flat("IT Bilewyrm flat normal", new Color(0.5f, 0.5f, 1f, 0.5f));
		string[] array = new string[2] { "_MetallicGlossMap", "_EmissionMap" };
		foreach (string name in array)
		{
			if (material.HasProperty(name))
			{
				material.SetTexture(name, value2);
			}
		}
		array = new string[2] { "_BumpMap", "_SkinBumpMap" };
		foreach (string name2 in array)
		{
			if (material.HasProperty(name2))
			{
				material.SetTexture(name2, texture2D2 ? texture2D2 : texture2D3);
			}
		}
		array = new string[4] { "_ChestTex", "_LegsTex", "_StyleTex", "_NoiseGlowTex" };
		foreach (string name3 in array)
		{
			if (material.HasProperty(name3))
			{
				material.SetTexture(name3, null);
			}
		}
		array = new string[2] { "_METALLICGLOSSMAP", "_EMISSION" };
		foreach (string keyword in array)
		{
			material.DisableKeyword(keyword);
		}
		if ((bool)texture2D2)
		{
			material.EnableKeyword("_NORMALMAP");
		}
		else
		{
			material.DisableKeyword("_NORMALMAP");
		}
		array = new string[4] { "_Color", "_BaseColor", "_SkinColor", "_MetalColor" };
		foreach (string name4 in array)
		{
			if (material.HasProperty(name4))
			{
				material.SetColor(name4, Color.white);
			}
		}
		if (material.HasProperty("_EmissionColor"))
		{
			material.SetColor("_EmissionColor", Color.black);
		}
		(string, float)[] array2 = new (string, float)[9]
		{
			("_Metallic", 0f),
			("_MetalGloss", 0.12f),
			("_Glossiness", 0.25f),
			("_UseGlossmap", 0f),
			("_NoiseGlowEnabled", 0f),
			("_Hue", 0f),
			("_Saturation", 0f),
			("_Value", 0f),
			("_BumpScale", 1f)
		};
		for (int i = 0; i < array2.Length; i++)
		{
			(string, float) tuple = array2[i];
			if (material.HasProperty(tuple.Item1))
			{
				material.SetFloat(tuple.Item1, tuple.Item2);
			}
		}
		return material;
	}

	private static Texture2D Picture(string file, bool linear)
	{
		using Stream stream = Packed.Open(Assembly.GetExecutingAssembly(), "IT.QuestGeometry." + file);
		if (stream == null)
		{
			return null;
		}
		byte[] array = new byte[stream.Length];
		stream.Read(array, 0, array.Length);
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGB24, mipChain: true, linear)
		{
			name = "IT " + file,
			wrapMode = TextureWrapMode.Clamp,
			anisoLevel = 4
		};
		texture2D.LoadImage(array);
		return texture2D;
	}

	private static Texture2D Flat(string name, Color colour)
	{
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false, linear: true)
		{
			name = name
		};
		texture2D.SetPixels(new Color[4] { colour, colour, colour, colour });
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		return texture2D;
	}

	private static GameObject Creature(string id, string source, GameObject[] attacks, float scale, bool air, int hitLayer)
	{
		GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab(id, source);
		Humanoid component = gameObject.GetComponent<Humanoid>();
		if (!component)
		{
			throw new Exception(source + " is not a Humanoid");
		}
		Humanoid component2 = PrefabManager.Instance.GetPrefab("Serpent").GetComponent<Humanoid>();
		component.m_name = Tr.T("Bilewyrm");
		component.m_health = Plugin.Instance.WyrmHealth.Value;
		component.m_boss = false;
		component.m_faction = component2.m_faction;
		component.m_defeatSetGlobalKey = "";
		component.m_tolerateWater = true;
		component.m_damageModifiers = new HitData.DamageModifiers
		{
			m_chop = HitData.DamageModifier.Ignore,
			m_pickaxe = HitData.DamageModifier.Ignore,
			m_frost = HitData.DamageModifier.VeryResistant,
			m_poison = HitData.DamageModifier.Resistant,
			m_spirit = HitData.DamageModifier.Immune
		};
		component.m_defaultItems = attacks;
		component.m_randomWeapon = new GameObject[0];
		component.m_randomArmor = new GameObject[0];
		component.m_randomShield = new GameObject[0];
		component.m_randomSets = new Humanoid.ItemSet[0];
		CharacterDrop component3 = gameObject.GetComponent<CharacterDrop>();
		if ((bool)component3)
		{
			component3.m_drops.Clear();
		}
		Dress(gameObject, component, scale, air, hitLayer, "wyrm");
		MonsterAI component4 = gameObject.GetComponent<MonsterAI>();
		if (air)
		{
			component4.m_chanceToLand = 0f;
			component4.m_groundDuration = 0f;
			component4.m_airDuration = 99999f;
			component4.m_chanceToTakeoff = 1f;
			component4.m_flyAltitudeMin = 6f;
			component4.m_flyAltitudeMax = 13f;
			component4.m_viewRange = 60f;
			component4.m_viewAngle = 360f;
			component.m_flySlowSpeed = 8f;
			component.m_flyFastSpeed = 18f;
			component.m_acceleration = 0.12f;
		}
		else
		{
			component.m_swimSpeed = 19f;
			component.m_swimAcceleration = 0.5f;
			component.m_swimTurnSpeed = 220f;
			component4.m_serpentTurnRadius = 8f;
			component4.m_circulateWhileCharging = false;
			component4.m_viewRange = 70f;
		}
		gameObject.AddComponent<WyrmBrain>().Air = air;
		PrefabManager.Instance.AddPrefab(new CustomPrefab(gameObject, fixReference: false));
		Registered++;
		return gameObject;
	}

	internal static void Dress(GameObject clone, Humanoid humanoid, float scale, bool air, int hitLayer, string model)
	{
		List<EffectList.EffectData> list = new List<EffectList.EffectData>();
		EffectList.EffectData[] effectPrefabs = humanoid.m_deathEffects.m_effectPrefabs;
		foreach (EffectList.EffectData effectData in effectPrefabs)
		{
			if (effectData != null && (bool)effectData.m_prefab && !effectData.m_prefab.GetComponent<Ragdoll>())
			{
				list.Add(effectData);
			}
		}
		humanoid.m_deathEffects = new EffectList
		{
			m_effectPrefabs = list.ToArray()
		};
		LevelEffects[] componentsInChildren = clone.GetComponentsInChildren<LevelEffects>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
		}
		LODGroup[] componentsInChildren2 = clone.GetComponentsInChildren<LODGroup>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren2[i]);
		}
		Tameable[] componentsInChildren3 = clone.GetComponentsInChildren<Tameable>(includeInactive: true);
		for (int i = 0; i < componentsInChildren3.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren3[i]);
		}
		Procreation[] componentsInChildren4 = clone.GetComponentsInChildren<Procreation>(includeInactive: true);
		for (int i = 0; i < componentsInChildren4.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren4[i]);
		}
		Tail[] componentsInChildren5 = clone.GetComponentsInChildren<Tail>(includeInactive: true);
		for (int i = 0; i < componentsInChildren5.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren5[i]);
		}
		Collider[] componentsInChildren6 = clone.GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (Collider collider in componentsInChildren6)
		{
			if (collider.gameObject != clone)
			{
				UnityEngine.Object.DestroyImmediate(collider);
			}
		}
		Rigidbody[] componentsInChildren7 = clone.GetComponentsInChildren<Rigidbody>(includeInactive: true);
		foreach (Rigidbody rigidbody in componentsInChildren7)
		{
			if (rigidbody.gameObject != clone)
			{
				UnityEngine.Object.DestroyImmediate(rigidbody);
			}
		}
		humanoid.m_weakSpots = new WeakSpot[0];
		Renderer[] componentsInChildren8 = clone.GetComponentsInChildren<Renderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren8.Length; i++)
		{
			componentsInChildren8[i].enabled = false;
		}
		Animator[] componentsInChildren9 = clone.GetComponentsInChildren<Animator>(includeInactive: true);
		for (int i = 0; i < componentsInChildren9.Length; i++)
		{
			componentsInChildren9[i].cullingMode = AnimatorCullingMode.AlwaysAnimate;
		}
		clone.transform.localScale = Vector3.one * scale;
		Transform transform = clone.transform.Find("Visual");
		if (!transform)
		{
			throw new Exception(clone.name + " has no Visual");
		}
		new GameObject("IT_WyrmMouth").transform.SetParent(transform, worldPositionStays: false);
		WyrmBody.Build(clone, BodyMaterial(PrefabManager.Instance.GetPrefab("Serpent"), model), scale, air, hitLayer, model);
	}

	internal static bool Command(string[] args, Terminal context)
	{
		if (args.Length >= 1 && args[0] == "encounter")
		{
			Player localPlayer = Player.m_localPlayer;
			if (!localPlayer || !SeaEncounterRunner.Instance)
			{
				context.AddString("Enter a world first.");
				return true;
			}
			SeaEncounterRunner.Instance.StartTest(localPlayer.transform.position + localPlayer.transform.forward * 40f);
			context.AddString("Test encounter 40 m ahead of you: shoal now, then stay within 15 m for 5 s.");
			return true;
		}
		if (args.Length < 2 || args[0] != "spawn" || (args[1] != "bilewyrm" && args[1] != "seadragon"))
		{
			return false;
		}
		Player localPlayer2 = Player.m_localPlayer;
		if (!localPlayer2 || !ZNetScene.instance)
		{
			context.AddString("Enter a world first.");
			return true;
		}
		bool flag = args[1] == "seadragon";
		bool flag2 = !flag && args.Length > 2 && args[2] == "air";
		GameObject gameObject;
		if (flag)
		{
			gameObject = SeaDragon.Prefab;
		}
		else
		{
			gameObject = (flag2 ? AirPrefab : WaterPrefab);
		}
		if (!gameObject)
		{
			context.AddString("That creature is not registered; see the log.");
			return true;
		}
		Vector3 vector = localPlayer2.transform.position + localPlayer2.transform.forward * 25f;
		vector.y = Mathf.Max(ZoneSystem.instance.GetGroundHeight(vector), Floating.GetLiquidLevel(vector)) + (flag2 ? 10f : (-1f));
		UnityEngine.Object.Instantiate(gameObject, vector, Quaternion.LookRotation(-localPlayer2.transform.forward));
		context.AddString("Spawned " + (flag ? "Sea Dragon" : ("Bilewyrm (" + (flag2 ? "air" : "water") + ")")) + " 25 m ahead of you.");
		return true;
	}
}
