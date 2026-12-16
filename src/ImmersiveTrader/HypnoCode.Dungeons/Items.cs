using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class Items
{
	internal static readonly string Rope = Host.Id("TD_Rope");

	internal static readonly string CryptKey = Host.Id("TD_CryptKey");

	internal static readonly Color GlowColor = new Color(1f, 0.18f, 0.12f);

	internal static readonly string CryptCog = Host.Id("TD_CryptCog");

	private static GameObject cog;

	internal static readonly string Warden = Host.Id("TD_CryptWarden");

	internal static readonly string WardenTrophy = Host.Id("TD_TrophyCryptWarden");

	private static GameObject trophy;

	internal static readonly string CryptChest = Host.Id("TD_DragonChest");

	internal static readonly string Mire = Host.Id("TD_CryptWarden_Mire");

	internal static readonly string MireTrophy = Host.Id("TD_TrophyMire");

	private static GameObject mireTrophy;

	internal static readonly string BroSeer = Host.Id("TD_CryptWarden_BroSeer");

	internal static readonly string BroGhoul = Host.Id("TD_CryptWarden_BroGhoul");

	internal static readonly string BroDelver = Host.Id("TD_CryptWarden_BroDelver");

	internal static readonly string Warrior = Host.Id("TD_CryptWarden_Warrior");

	internal static readonly string FrostGuardian = Host.Id("TD_FrostGuardian");

	internal static readonly string Wraith = Host.Id("TD_CryptWarden_Wraith");

	internal static readonly string WraithTrophy = Host.Id("TD_TrophyWraith");

	private static GameObject wraithTrophy;

	internal static readonly string[] CryptOnly = new string[3] { Rope, CryptKey, CryptCog };

	internal static void Register()
	{
		try
		{
			PrefabManager.OnVanillaPrefabsAvailable -= Register;
			BrotherLook.RegisterEffects();
			GameObject prefab = PrefabManager.Instance.GetPrefab("Chain");
			GameObject prefab2 = PrefabManager.Instance.GetPrefab("stone_wall_2x1");
			if (prefab == null || prefab.GetComponent<ItemDrop>() == null)
			{
				Host.Log.LogWarning("IT dung: no Chain item to copy, the rope is not made.");
				return;
			}
			if (prefab2 != null)
			{
				Renderer[] componentsInChildren = prefab2.GetComponentsInChildren<Renderer>(includeInactive: true);
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					Material[] sharedMaterials = componentsInChildren[i].sharedMaterials;
					foreach (Material material in sharedMaterials)
					{
						if (material != null && Models.Template == null && material.name.Replace(" (Instance)", "") == "stone_mat")
						{
							Models.Template = material;
						}
					}
				}
			}
			GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab(Rope, prefab);
			ItemDrop component = gameObject.GetComponent<ItemDrop>();
			ItemDrop.ItemData.SharedData sharedData = new ItemDrop.ItemData.SharedData();
			FieldInfo[] fields = typeof(ItemDrop.ItemData.SharedData).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (FieldInfo fieldInfo in fields)
			{
				fieldInfo.SetValue(sharedData, fieldInfo.GetValue(prefab.GetComponent<ItemDrop>().m_itemData.m_shared));
			}
			component.m_itemData = new ItemDrop.ItemData
			{
				m_shared = sharedData,
				m_dropPrefab = gameObject
			};
			sharedData.m_name = Host.T("Rope");
			sharedData.m_description = Host.T("A coil of old, stiff rope. Something with a good throw could use it to cross a gap.");
			sharedData.m_itemType = ItemDrop.ItemData.ItemType.Material;
			sharedData.m_maxStackSize = 10;
			sharedData.m_weight = 0.5f;
			sharedData.m_value = 0;
			sharedData.m_questItem = false;
			Sprite sprite = Icon();
			if (sprite != null)
			{
				sharedData.m_icons = new Sprite[1] { sprite };
			}
			Transform transform = gameObject.transform.Find("model");
			Mesh mesh = Models.Mesh("rope");
			if (transform != null && mesh != null)
			{
				MeshFilter component2 = transform.GetComponent<MeshFilter>();
				MeshRenderer component3 = transform.GetComponent<MeshRenderer>();
				if (component2 != null)
				{
					component2.sharedMesh = mesh;
				}
				if (component3 != null)
				{
					component3.sharedMaterial = Models.Material("rope");
				}
				transform.localScale = Vector3.one;
				transform.localPosition = new Vector3(0f, 0f, 0f);
				transform.localRotation = Quaternion.identity;
				BoxCollider component4 = transform.GetComponent<BoxCollider>();
				if (component4 != null)
				{
					component4.center = mesh.bounds.center;
					component4.size = mesh.bounds.size;
				}
			}
			AddGlow(gameObject);
			if (!ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false)))
			{
				Host.Log.LogWarning("IT dung: the rope item was rejected.");
			}
			else
			{
				Host.Log.LogInfo("IT dung: the rope item (" + Rope + ") is registered.");
			}
		}
		catch (Exception ex)
		{
			Host.Log.LogError("IT dung rope item failed: " + ex);
		}
		RegisterKey();
	}

	private static void RegisterKey()
	{
		try
		{
			GameObject prefab = PrefabManager.Instance.GetPrefab("CryptKey");
			if (prefab == null || prefab.GetComponent<ItemDrop>() == null)
			{
				Host.Log.LogWarning("IT dung: no CryptKey item to copy, the crypt key is not made.");
				return;
			}
			GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab(CryptKey, prefab);
			ItemDrop component = gameObject.GetComponent<ItemDrop>();
			ItemDrop.ItemData.SharedData sharedData = new ItemDrop.ItemData.SharedData();
			FieldInfo[] fields = typeof(ItemDrop.ItemData.SharedData).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (FieldInfo fieldInfo in fields)
			{
				fieldInfo.SetValue(sharedData, fieldInfo.GetValue(prefab.GetComponent<ItemDrop>().m_itemData.m_shared));
			}
			component.m_itemData = new ItemDrop.ItemData
			{
				m_shared = sharedData,
				m_dropPrefab = gameObject
			};
			sharedData.m_name = Host.T("Crypt key");
			sharedData.m_description = Host.T("A heavy iron key, cold to the touch. It fits a barred door somewhere in this crypt.");
			sharedData.m_maxStackSize = 1;
			sharedData.m_value = 0;
			component.m_autoPickup = false;
			gameObject.AddComponent<RuneKeyEffects>();
			AddGlow(gameObject, 1.8f);
			if (!ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false)))
			{
				Host.Log.LogWarning("IT dung: the crypt key was rejected.");
			}
			else
			{
				Host.Log.LogInfo("IT dung: the crypt key (" + CryptKey + ") is registered.");
			}
		}
		catch (Exception ex)
		{
			Host.Log.LogError("IT dung crypt key failed: " + ex);
		}
	}

	private static void AddGlow(GameObject item, float strength = 1f)
	{
		GameObject gameObject = new GameObject("IT dung glow");
		gameObject.transform.SetParent(item.transform, worldPositionStays: false);
		gameObject.transform.localPosition = new Vector3(0f, 0.3f, 0f);
		Light light = gameObject.AddComponent<Light>();
		light.type = LightType.Point;
		light.color = GlowColor;
		light.range = 3f * Mathf.Sqrt(strength);
		light.intensity = 0.4f * strength;
		light.shadows = LightShadows.None;
		ItemBeacon.Add(item, GlowColor, 1.1f, 3.5f * Mathf.Sqrt(strength), 0.22f * strength);
	}

	internal static void RegisterCog(ZNetScene scene, GameObject storage)
	{
		cog = null;
		string text = "COAH_Gear";
		GameObject prefab = scene.GetPrefab(text);
		if (prefab == null || prefab.GetComponent<ItemDrop>() == null)
		{
			text = "CharredCogwheel";
			prefab = scene.GetPrefab(text);
		}
		if (prefab == null || prefab.GetComponent<ItemDrop>() == null)
		{
			Host.Log.LogWarning("IT dung: neither COAH's cogwheel (COAH_Gear) nor the game's (CharredCogwheel) is in the game, the crypt cogwheel is not made.");
			return;
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, storage.transform, worldPositionStays: false);
		gameObject.name = CryptCog;
		ItemDrop component = gameObject.GetComponent<ItemDrop>();
		ItemDrop component2 = prefab.GetComponent<ItemDrop>();
		component.m_itemData = component2.m_itemData.Clone();
		ItemDrop.ItemData.SharedData sharedData = (ItemDrop.ItemData.SharedData)AccessTools.Method(typeof(object), "MemberwiseClone").Invoke(component2.m_itemData.m_shared, null);
		sharedData.m_name = Host.T("Crypt cogwheel");
		sharedData.m_description = Host.T("An old cogwheel from the crypt's vault. It fits the mechanism of the crypt's lift, and nothing else.");
		component.m_itemData.m_shared = sharedData;
		component.m_itemData.m_dropPrefab = gameObject;
		((Dictionary<int, GameObject>)AccessTools.Field(typeof(ZNetScene), "m_namedPrefabs").GetValue(scene))[CryptCog.GetStableHashCode()] = gameObject;
		if (!scene.m_prefabs.Contains(gameObject))
		{
			scene.m_prefabs.Add(gameObject);
		}
		cog = gameObject;
		AddCog(ObjectDB.instance);
		Host.Log.LogInfo("IT dung: the crypt cogwheel (" + CryptCog + ") is made from " + text + ".");
	}

	internal static void AddCog(ObjectDB db)
	{
		if (db == null || db.m_items == null)
		{
			return;
		}
		bool flag = false;
		GameObject[] array = new GameObject[6]
		{
			cog,
			trophy,
			mireTrophy,
			wraithTrophy,
			Draugmar.SwordPrefab,
			Draugmar.MacePrefab
		}.Concat(Creatures.ItemPrefabs).Concat(Trophies.Prefabs).ToArray();
		foreach (GameObject gameObject in array)
		{
			if (gameObject != null && !db.m_items.Contains(gameObject))
			{
				db.m_items.Add(gameObject);
				flag = true;
			}
		}
		if (!flag)
		{
			return;
		}
		try
		{
			AccessTools.Method(typeof(ObjectDB), "UpdateRegisters").Invoke(db, null);
		}
		catch (Exception ex)
		{
			Host.Log.LogError("IT dung: ObjectDB.UpdateRegisters failed: " + ex.Message);
		}
	}

	internal static void ReleaseCog()
	{
		GameObject[] array = new GameObject[6]
		{
			cog,
			trophy,
			mireTrophy,
			wraithTrophy,
			Draugmar.SwordPrefab,
			Draugmar.MacePrefab
		}.Concat(Creatures.ItemPrefabs).Concat(Trophies.Prefabs).ToArray();
		foreach (GameObject gameObject in array)
		{
			if (gameObject != null && ObjectDB.instance != null && ObjectDB.instance.m_items != null)
			{
				ObjectDB.instance.m_items.Remove(gameObject);
			}
		}
		cog = null;
		trophy = null;
		mireTrophy = null;
		wraithTrophy = null;
		Draugmar.SwordPrefab = null;
		Draugmar.MacePrefab = null;
		Creatures.ItemPrefabs.Clear();
		Trophies.Prefabs.Clear();
	}

	internal static void RegisterChest(ZNetScene scene, GameObject storage)
	{
		GameObject prefab = scene.GetPrefab("TreasureChest_forestcrypt");
		if (prefab == null || prefab.GetComponent<Container>() == null)
		{
			Host.Log.LogWarning("IT dung: TreasureChest_forestcrypt is not in the game, the crypt chest is not made.");
			return;
		}
		Dictionary<int, GameObject> dictionary = (Dictionary<int, GameObject>)AccessTools.Field(typeof(ZNetScene), "m_namedPrefabs").GetValue(scene);
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, storage.transform, worldPositionStays: false);
		gameObject.name = CryptChest;
		Container component = gameObject.GetComponent<Container>();
		component.m_width = 4;
		component.m_height = 3;
		DressChest(gameObject);
		gameObject.AddComponent<ChestFiller>();
		dictionary[CryptChest.GetStableHashCode()] = gameObject;
		if (!scene.m_prefabs.Contains(gameObject))
		{
			scene.m_prefabs.Add(gameObject);
		}
		Host.Log.LogInfo("IT dung: the crypt chest (" + CryptChest + ", 4 x 3) is made.");
	}

	private static void DressChest(GameObject chest)
	{
		Transform transform = chest.transform.Find("New/stonechest");
		Transform transform2 = chest.transform.Find("New/stonechesttop_closed");
		Transform transform3 = chest.transform.Find("New/stonechesttop_open");
		Mesh mesh = Models.Mesh("dragon_chest_base");
		Mesh mesh2 = Models.Mesh("dragon_chest_lid");
		Mesh mesh3 = Models.Mesh("dragon_chest_lidopen");
		Texture2D texture2D = Models.SmoothTexture("dragon_chest");
		if (transform == null || transform2 == null || transform3 == null || mesh == null || mesh2 == null || mesh3 == null || texture2D == null)
		{
			Host.Log.LogWarning("IT dung: the dragon chest model is not complete, the reward chest keeps the game's stone look.");
			return;
		}
		Material material = new Material(transform.GetComponent<MeshRenderer>().sharedMaterial)
		{
			name = "IT dung dragon chest"
		};
		material.SetTexture("_MainTex", texture2D);
		material.SetTextureScale("_MainTex", Vector2.one);
		material.SetTextureOffset("_MainTex", Vector2.zero);
		string[] array = new string[3] { "_BumpMap", "_MetallicGlossMap", "_EmissionMap" };
		foreach (string name in array)
		{
			if (material.HasProperty(name))
			{
				material.SetTexture(name, null);
			}
		}
		array = new string[3] { "_NORMALMAP", "_METALLICGLOSSMAP", "_EMISSION" };
		foreach (string keyword in array)
		{
			material.DisableKeyword(keyword);
		}
		array = new string[2] { "_Color", "_BaseColor" };
		foreach (string name2 in array)
		{
			if (material.HasProperty(name2))
			{
				material.SetColor(name2, Color.white);
			}
		}
		KeyValuePair<Transform, Mesh>[] array2 = new KeyValuePair<Transform, Mesh>[3]
		{
			new KeyValuePair<Transform, Mesh>(transform, mesh),
			new KeyValuePair<Transform, Mesh>(transform2, mesh2),
			new KeyValuePair<Transform, Mesh>(transform3, mesh3)
		};
		for (int i = 0; i < array2.Length; i++)
		{
			KeyValuePair<Transform, Mesh> keyValuePair = array2[i];
			Transform key = keyValuePair.Key;
			key.localPosition = Vector3.zero;
			key.localRotation = Quaternion.identity;
			key.localScale = Vector3.one;
			key.GetComponent<MeshFilter>().sharedMesh = keyValuePair.Value;
			key.GetComponent<MeshRenderer>().sharedMaterial = material;
		}
		MeshCollider component = transform.GetComponent<MeshCollider>();
		if (component != null)
		{
			component.sharedMesh = mesh;
			component.convex = false;
		}
		LODGroup componentInChildren = chest.GetComponentInChildren<LODGroup>(includeInactive: true);
		if (componentInChildren != null)
		{
			componentInChildren.RecalculateBounds();
		}
	}

	internal static void RegisterMire(ZNetScene scene, GameObject storage)
	{
		mireTrophy = null;
		GameObject prefab = scene.GetPrefab("Abomination");
		GameObject prefab2 = scene.GetPrefab("TrophyAbomination");
		if (prefab == null || prefab2 == null || prefab2.GetComponent<ItemDrop>() == null)
		{
			Host.Log.LogWarning("IT dung: Abomination or its trophy is not in the game, the swamp crypt's Colossus is not made.");
			return;
		}
		Dictionary<int, GameObject> dictionary = (Dictionary<int, GameObject>)AccessTools.Field(typeof(ZNetScene), "m_namedPrefabs").GetValue(scene);
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab2, storage.transform, worldPositionStays: false);
		gameObject.name = MireTrophy;
		ItemDrop component = gameObject.GetComponent<ItemDrop>();
		ItemDrop component2 = prefab2.GetComponent<ItemDrop>();
		component.m_itemData = component2.m_itemData.Clone();
		ItemDrop.ItemData.SharedData sharedData = (ItemDrop.ItemData.SharedData)AccessTools.Method(typeof(object), "MemberwiseClone").Invoke(component2.m_itemData.m_shared, null);
		sharedData.m_name = Host.T("Mirebound Colossus trophy");
		sharedData.m_description = Host.T("The head of the thing that rose out of the swamp crypt's floor.");
		component.m_itemData.m_shared = sharedData;
		component.m_itemData.m_dropPrefab = gameObject;
		dictionary[MireTrophy.GetStableHashCode()] = gameObject;
		if (!scene.m_prefabs.Contains(gameObject))
		{
			scene.m_prefabs.Add(gameObject);
		}
		mireTrophy = gameObject;
		Trophies.Colossus(gameObject);
		GameObject gameObject2 = UnityEngine.Object.Instantiate(prefab, storage.transform, worldPositionStays: false);
		gameObject2.name = Mire;
		Character component3 = gameObject2.GetComponent<Character>();
		if (component3 != null)
		{
			component3.m_name = Host.T("Mirebound Colossus");
			component3.m_defeatSetGlobalKey = "";
			component3.m_bossEvent = "";
			component3.m_health = 1800f;
		}
		CharacterDrop component4 = gameObject2.GetComponent<CharacterDrop>();
		if (component4 != null)
		{
			foreach (CharacterDrop.Drop drop in component4.m_drops)
			{
				if (drop.m_prefab != null && drop.m_prefab.name == "TrophyAbomination")
				{
					drop.m_prefab = gameObject;
					drop.m_chance = 1f;
					drop.m_amountMin = 1;
					drop.m_amountMax = 1;
				}
			}
		}
		dictionary[Mire.GetStableHashCode()] = gameObject2;
		if (!scene.m_prefabs.Contains(gameObject2))
		{
			scene.m_prefabs.Add(gameObject2);
		}
		AddCog(ObjectDB.instance);
		Host.Log.LogInfo("IT dung: the Mirebound Colossus (" + Mire + ", from Abomination) and its trophy (" + MireTrophy + ") are made.");
	}

	internal static void RegisterBrothers(ZNetScene scene, GameObject storage)
	{
		GameObject fallback = scene.GetPrefab("Draugr");
		if (fallback == null || fallback.GetComponent<Character>() == null)
		{
			Host.Log.LogWarning("IT dung: the Draugr is not in the game, the three brothers are not made.");
			return;
		}
		Dictionary<int, GameObject> named = (Dictionary<int, GameObject>)AccessTools.Field(typeof(ZNetScene), "m_namedPrefabs").GetValue(scene);
		Action<string, string, float, float, Type, string, string> action = (string prefabName, string display, float health, float speed, Type brain, string donorName, string model) =>
		{
			GameObject gameObject = scene.GetPrefab(donorName);
			if (gameObject == null || gameObject.GetComponent<Character>() == null || SkinData.Load(model) == null)
			{
				gameObject = fallback;
			}
			GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, storage.transform, worldPositionStays: false);
			gameObject2.name = prefabName;
			Character component = gameObject2.GetComponent<Character>();
			component.m_name = Host.T(display);
			component.m_defeatSetGlobalKey = "";
			component.m_bossEvent = "";
			component.m_health = health;
			component.m_faction = Character.Faction.Undead;
			component.m_speed = speed;
			component.m_runSpeed = speed;
			component.m_walkSpeed = speed * 0.6f;
			HitData.DamageModifiers damageModifiers = component.m_damageModifiers;
			damageModifiers.m_poison = HitData.DamageModifier.Immune;
			component.m_damageModifiers = damageModifiers;
			CharacterDrop component2 = gameObject2.GetComponent<CharacterDrop>();
			if (component2 != null)
			{
				component2.m_drops = new List<CharacterDrop.Drop>();
			}
			if (component.m_deathEffects != null && component.m_deathEffects.m_effectPrefabs != null)
			{
				List<EffectList.EffectData> list = new List<EffectList.EffectData>();
				EffectList.EffectData[] effectPrefabs = component.m_deathEffects.m_effectPrefabs;
				foreach (EffectList.EffectData effectData in effectPrefabs)
				{
					if (effectData != null && effectData.m_prefab != null && effectData.m_prefab.name.ToLowerInvariant().IndexOf("ragdoll", StringComparison.Ordinal) < 0)
					{
						list.Add(effectData);
					}
				}
				component.m_deathEffects.m_effectPrefabs = list.ToArray();
			}
			if (gameObject != fallback)
			{
				RigKit.Apply(gameObject2, model, BrotherLook.NewMaterial(model), RigKit.Owned);
			}
			gameObject2.AddComponent(brain);
			named[prefabName.GetStableHashCode()] = gameObject2;
			if (!scene.m_prefabs.Contains(gameObject2))
			{
				scene.m_prefabs.Add(gameObject2);
			}
		};
		action(BroGhoul, "Ghoul Brother", 700f, 6.4f, typeof(BroGhoul), "Fenring", "horror");
		action(BroSeer, "Seer Brother", 450f, 4.8f, typeof(BroSeer), "GoblinShaman", "sentinel");
		action(BroDelver, "Delver Brother", 650f, 5.4f, typeof(BroDelver), "Fenring", "burrower");
		Host.Log.LogInfo("IT dung: the three brothers (" + BroGhoul + ", " + BroSeer + ", " + BroDelver + ") are made, on the skeletons of the Fenring and the Fuling shaman.");
	}

	internal static void RegisterWarrior(ZNetScene scene, GameObject storage)
	{
		GameObject gameObject = scene.GetPrefab("Skeleton") ?? scene.GetPrefab("Draugr");
		if (gameObject == null || gameObject.GetComponent<Character>() == null)
		{
			Host.Log.LogWarning("IT dung: no Skeleton in the game, the Skeleton Warrior is not made.");
			return;
		}
		Dictionary<int, GameObject> dictionary = (Dictionary<int, GameObject>)AccessTools.Field(typeof(ZNetScene), "m_namedPrefabs").GetValue(scene);
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, storage.transform, worldPositionStays: false);
		gameObject2.name = Warrior;
		Character component = gameObject2.GetComponent<Character>();
		component.m_name = Host.T("Draugmar the Hollow Knight");
		component.m_defeatSetGlobalKey = "";
		component.m_bossEvent = "";
		component.m_health = 1200f;
		component.m_speed = 4.4f;
		component.m_runSpeed = 4.4f;
		component.m_walkSpeed = Mathf.Min(component.m_walkSpeed, 4.4f);
		HitData.DamageModifiers damageModifiers = component.m_damageModifiers;
		damageModifiers.m_fire = HitData.DamageModifier.Immune;
		damageModifiers.m_poison = HitData.DamageModifier.Immune;
		damageModifiers.m_blunt = HitData.DamageModifier.Weak;
		damageModifiers.m_pierce = HitData.DamageModifier.Resistant;
		component.m_damageModifiers = damageModifiers;
		CharacterDrop component2 = gameObject2.GetComponent<CharacterDrop>();
		if (component2 != null)
		{
			component2.m_drops = new List<CharacterDrop.Drop>();
		}
		if (component.m_deathEffects != null && component.m_deathEffects.m_effectPrefabs != null)
		{
			List<EffectList.EffectData> list = new List<EffectList.EffectData>();
			EffectList.EffectData[] effectPrefabs = component.m_deathEffects.m_effectPrefabs;
			foreach (EffectList.EffectData effectData in effectPrefabs)
			{
				if (effectData != null && effectData.m_prefab != null && effectData.m_prefab.name.ToLowerInvariant().IndexOf("ragdoll", StringComparison.Ordinal) < 0)
				{
					list.Add(effectData);
				}
			}
			component.m_deathEffects.m_effectPrefabs = list.ToArray();
		}
		RigKit.Apply(gameObject2, "warrior", BrotherLook.NewMaterial("warrior"), RigKit.Owned);
		gameObject2.AddComponent<BroWarrior>();
		dictionary[Warrior.GetStableHashCode()] = gameObject2;
		if (!scene.m_prefabs.Contains(gameObject2))
		{
			scene.m_prefabs.Add(gameObject2);
		}
		Host.Log.LogInfo("IT dung: the Skeleton Warrior (" + Warrior + ", from " + gameObject.name + ") is made.");
	}

	internal static void RegisterWraith(ZNetScene scene, GameObject storage)
	{
		wraithTrophy = null;
		GameObject prefab = scene.GetPrefab("Wraith");
		GameObject prefab2 = scene.GetPrefab("TrophyWraith");
		if (prefab == null || prefab2 == null || prefab2.GetComponent<ItemDrop>() == null)
		{
			Host.Log.LogWarning("IT dung: Wraith or its trophy is not in the game, the Mire Wraith is not made.");
			return;
		}
		Dictionary<int, GameObject> dictionary = (Dictionary<int, GameObject>)AccessTools.Field(typeof(ZNetScene), "m_namedPrefabs").GetValue(scene);
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab2, storage.transform, worldPositionStays: false);
		gameObject.name = WraithTrophy;
		ItemDrop component = gameObject.GetComponent<ItemDrop>();
		ItemDrop component2 = prefab2.GetComponent<ItemDrop>();
		component.m_itemData = component2.m_itemData.Clone();
		ItemDrop.ItemData.SharedData sharedData = (ItemDrop.ItemData.SharedData)AccessTools.Method(typeof(object), "MemberwiseClone").Invoke(component2.m_itemData.m_shared, null);
		sharedData.m_name = Host.T("Mire Wraith trophy");
		sharedData.m_description = Host.T("What is left of the thing that hunted through the swamp crypt: a hood with nothing in it.");
		component.m_itemData.m_shared = sharedData;
		component.m_itemData.m_dropPrefab = gameObject;
		dictionary[WraithTrophy.GetStableHashCode()] = gameObject;
		if (!scene.m_prefabs.Contains(gameObject))
		{
			scene.m_prefabs.Add(gameObject);
		}
		wraithTrophy = gameObject;
		GameObject gameObject2 = UnityEngine.Object.Instantiate(prefab, storage.transform, worldPositionStays: false);
		gameObject2.name = Wraith;
		Character component3 = gameObject2.GetComponent<Character>();
		if (component3 != null)
		{
			component3.m_name = Host.T("Mire Wraith");
			component3.m_defeatSetGlobalKey = "";
			component3.m_bossEvent = "";
			component3.m_health = 1800f;
			HitData.DamageModifiers damageModifiers = component3.m_damageModifiers;
			damageModifiers.m_blunt = HitData.DamageModifier.Normal;
			damageModifiers.m_slash = HitData.DamageModifier.Normal;
			damageModifiers.m_pierce = HitData.DamageModifier.Normal;
			damageModifiers.m_frost = HitData.DamageModifier.Immune;
			damageModifiers.m_poison = HitData.DamageModifier.Immune;
			component3.m_damageModifiers = damageModifiers;
		}
		CharacterDrop component4 = gameObject2.GetComponent<CharacterDrop>();
		if (component4 != null)
		{
			component4.m_drops = new List<CharacterDrop.Drop>
			{
				new CharacterDrop.Drop
				{
					m_prefab = gameObject,
					m_amountMin = 1,
					m_amountMax = 1,
					m_chance = 1f,
					m_onePerPlayer = false,
					m_levelMultiplier = false
				}
			};
		}
		RigKit.Apply(gameObject2, "ghost", WraithLook.NewMaterial(), RigKit.Owned);
		MakePhantomBody(prefab, storage);
		gameObject2.AddComponent<MireWraith>();
		dictionary[Wraith.GetStableHashCode()] = gameObject2;
		if (!scene.m_prefabs.Contains(gameObject2))
		{
			scene.m_prefabs.Add(gameObject2);
		}
		AddCog(ObjectDB.instance);
		Host.Log.LogInfo("IT dung: the Mire Wraith (" + Wraith + ", from Wraith) and its trophy (" + WraithTrophy + ") are made.");
	}

	private static void MakePhantomBody(GameObject source, GameObject storage)
	{
		MireWraith.PhantomPrefab = null;
		GameObject gameObject = UnityEngine.Object.Instantiate(source, storage.transform, worldPositionStays: false);
		gameObject.name = Host.Id("TD_WraithPhantomBody");
		Type[] array = new Type[9]
		{
			typeof(CharacterAnimEvent),
			typeof(FootStep),
			typeof(VisEquipment),
			typeof(MonsterAI),
			typeof(CharacterDrop),
			typeof(ZSyncAnimation),
			typeof(ZSyncTransform),
			typeof(Humanoid),
			typeof(ZNetView)
		};
		foreach (Type type in array)
		{
			Component[] componentsInChildren = gameObject.GetComponentsInChildren(type, includeInactive: true);
			for (int j = 0; j < componentsInChildren.Length; j++)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChildren[j]);
			}
		}
		Rigidbody component = gameObject.GetComponent<Rigidbody>();
		if (component != null)
		{
			UnityEngine.Object.DestroyImmediate(component);
		}
		Collider[] componentsInChildren2 = gameObject.GetComponentsInChildren<Collider>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren2[i]);
		}
		MonoBehaviour[] componentsInChildren3 = gameObject.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
		foreach (MonoBehaviour monoBehaviour in componentsInChildren3)
		{
			if (monoBehaviour != null)
			{
				UnityEngine.Object.DestroyImmediate(monoBehaviour);
			}
		}
		if (RigKit.Apply(gameObject, "ghost", WraithLook.NewMaterial(), RigKit.Owned) != null)
		{
			MireWraith.PhantomPrefab = gameObject;
		}
		else
		{
			UnityEngine.Object.Destroy(gameObject);
		}
	}

	internal static void RegisterWarden(ZNetScene scene, GameObject storage)
	{
		trophy = null;
		GameObject prefab = scene.GetPrefab("Skeleton_Hildir");
		GameObject prefab2 = scene.GetPrefab("TrophySkeletonHildir");
		if (prefab == null || prefab2 == null || prefab2.GetComponent<ItemDrop>() == null)
		{
			Host.Log.LogWarning("IT dung: Skeleton_Hildir or its trophy is not in the game, the crypt warden is not made.");
			return;
		}
		Dictionary<int, GameObject> dictionary = (Dictionary<int, GameObject>)AccessTools.Field(typeof(ZNetScene), "m_namedPrefabs").GetValue(scene);
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab2, storage.transform, worldPositionStays: false);
		gameObject.name = WardenTrophy;
		ItemDrop component = gameObject.GetComponent<ItemDrop>();
		ItemDrop component2 = prefab2.GetComponent<ItemDrop>();
		component.m_itemData = component2.m_itemData.Clone();
		ItemDrop.ItemData.SharedData sharedData = (ItemDrop.ItemData.SharedData)AccessTools.Method(typeof(object), "MemberwiseClone").Invoke(component2.m_itemData.m_shared, null);
		sharedData.m_name = Host.T("Crypt Warden trophy");
		sharedData.m_description = Host.T("The burnt skull of the crypt's warden. It is still warm.");
		component.m_itemData.m_shared = sharedData;
		component.m_itemData.m_dropPrefab = gameObject;
		dictionary[WardenTrophy.GetStableHashCode()] = gameObject;
		if (!scene.m_prefabs.Contains(gameObject))
		{
			scene.m_prefabs.Add(gameObject);
		}
		trophy = gameObject;
		Trophies.Enlarge(gameObject, 3f);
		GameObject gameObject2 = UnityEngine.Object.Instantiate(prefab, storage.transform, worldPositionStays: false);
		gameObject2.name = Warden;
		Character component3 = gameObject2.GetComponent<Character>();
		if (component3 != null)
		{
			component3.m_name = Host.T("Crypt Warden");
			component3.m_defeatSetGlobalKey = "";
			component3.m_bossEvent = "";
			component3.m_health = 900f;
		}
		CharacterDrop component4 = gameObject2.GetComponent<CharacterDrop>();
		if (component4 != null)
		{
			component4.m_drops = new List<CharacterDrop.Drop>
			{
				new CharacterDrop.Drop
				{
					m_prefab = gameObject,
					m_amountMin = 1,
					m_amountMax = 1,
					m_chance = 1f,
					m_onePerPlayer = false,
					m_levelMultiplier = false
				}
			};
		}
		dictionary[Warden.GetStableHashCode()] = gameObject2;
		if (!scene.m_prefabs.Contains(gameObject2))
		{
			scene.m_prefabs.Add(gameObject2);
		}
		AddCog(ObjectDB.instance);
		Host.Log.LogInfo("IT dung: the crypt warden (" + Warden + ", from Skeleton_Hildir) and its trophy (" + WardenTrophy + ") are made.");
	}

	private static Sprite Icon()
	{
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ImmersiveTrader.Dungeons.assets.icon_rope.png");
		if (stream == null)
		{
			return null;
		}
		using MemoryStream memoryStream = new MemoryStream();
		stream.CopyTo(memoryStream);
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false)
		{
			name = "IT dung rope icon"
		};
		texture2D.LoadImage(memoryStream.ToArray());
		return Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), 100f);
	}
}
