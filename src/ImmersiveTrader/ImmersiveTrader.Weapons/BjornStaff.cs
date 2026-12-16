using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using HypnoCode.Dungeons;
using HypnoCode.ItemKit;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Weapons;

internal static class BjornStaff
{
	internal sealed class Variant
	{
		internal string Id;

		internal string Kind;

		internal string Name;

		internal string Description;

		internal HitData.DamageTypes Damages;

		internal HitData.DamageTypes PerLevel;

		internal float Stamina;

		internal float Push;
	}

	internal static readonly Variant[] Variants;

	internal const string WispId = "IT_BjornWisp";

	internal const string ChildId = "IT_BjornWispPiece";

	internal const string BangId = "IT_BjornWispBang";

	internal const string GreenFireId = "IT_BjornGreenFire";

	internal const string StormBangId = "IT_BjornStormBang";

	internal const float WispSpeed = 9f;

	internal const float WispRange = 12f;

	internal const float StormRange = 14f;

	private static bool registered;

	internal static Variant Find(string name)
	{
		return Variants.FirstOrDefault((Variant v) => ItemName(v) == name);
	}

	internal static string ItemName(Variant v)
	{
		return "$item_" + v.Id.ToLowerInvariant();
	}

	internal static void Start()
	{
		PrefabManager.OnVanillaPrefabsAvailable += Register;
	}

	internal static void Stop()
	{
		PrefabManager.OnVanillaPrefabsAvailable -= Register;
	}

	private static void Register()
	{
		if (registered)
		{
			return;
		}
		try
		{
			GameObject prefab = PrefabManager.Instance.GetPrefab("THSwordKrom");
			GameObject prefab2 = PrefabManager.Instance.GetPrefab("AxeBerzerkr");
			if (prefab == null || prefab2 == null)
			{
				throw new InvalidOperationException("a game prefab is missing (THSwordKrom " + (prefab != null) + ", AxeBerzerkr " + (prefab2 != null) + ")");
			}
			MakeAreas();
			Variant[] variants = Variants;
			foreach (Variant v in variants)
			{
				MakeStaff(prefab, prefab2, v);
			}
			registered = true;
			PrefabManager.OnVanillaPrefabsAvailable -= Register;
			AddWords(Localization.instance);
			Plugin.Log.LogInfo("Bjorn staffs: " + Variants.Length + " items registered (" + string.Join(", ", Variants.Select((Variant variant) => variant.Id)) + ").");
		}
		catch (Exception ex)
		{
			Plugin.Log.LogError("Bjorn staffs initialization: " + ex);
		}
	}

	private static void MakeAreas()
	{
		GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab("IT_BjornWispBang", PrefabManager.Instance.GetPrefab("DvergerStaffFire_fire_aoe"));
		Aoe component = gameObject.GetComponent<Aoe>();
		component.m_radius = 2.6f;
		component.m_ttl = 0.5f;
		component.m_hitInterval = 0f;
		component.m_useAttackSettings = true;
		component.m_attackForce = 0f;
		for (int num = gameObject.transform.childCount - 1; num >= 0; num--)
		{
			UnityEngine.Object.DestroyImmediate(gameObject.transform.GetChild(num).gameObject);
		}
		gameObject.AddComponent<BjornGroundFx>().Preset = "wisphit";
		PrefabManager.Instance.AddPrefab(gameObject);
		GameObject gameObject2 = PrefabManager.Instance.CreateClonedPrefab("IT_BjornGreenFire", PrefabManager.Instance.GetPrefab("bonemass_aoe"));
		Aoe component2 = gameObject2.GetComponent<Aoe>();
		component2.m_radius = 3f;
		component2.m_ttl = 7f;
		component2.m_hitInterval = 1f;
		component2.m_useAttackSettings = true;
		component2.m_attackForce = 0f;
		component2.m_attachToCaster = false;
		component2.m_useTriggers = false;
		for (int num2 = gameObject2.transform.childCount - 1; num2 >= 0; num2--)
		{
			UnityEngine.Object.DestroyImmediate(gameObject2.transform.GetChild(num2).gameObject);
		}
		gameObject2.AddComponent<BjornGroundFx>().Preset = "greenpatch";
		PrefabManager.Instance.AddPrefab(gameObject2);
		GameObject gameObject3 = PrefabManager.Instance.CreateClonedPrefab("IT_BjornStormBang", PrefabManager.Instance.GetPrefab("DvergerStaffFire_fire_aoe"));
		Aoe component3 = gameObject3.GetComponent<Aoe>();
		component3.m_radius = 3f;
		component3.m_ttl = 0.5f;
		component3.m_hitInterval = 0f;
		component3.m_useAttackSettings = true;
		component3.m_attackForce = 0f;
		for (int num3 = gameObject3.transform.childCount - 1; num3 >= 0; num3--)
		{
			UnityEngine.Object.DestroyImmediate(gameObject3.transform.GetChild(num3).gameObject);
		}
		gameObject3.AddComponent<BjornGroundFx>().Preset = "stormhit";
		PrefabManager.Instance.AddPrefab(gameObject3);
		GameObject gameObject4 = PrefabManager.Instance.CreateClonedPrefab("IT_BjornWisp", PrefabManager.Instance.GetPrefab("staff_iceshard_projectile"));
		Projectile component4 = gameObject4.GetComponent<Projectile>();
		component4.m_gravity = 0f;
		component4.m_ttl = 1.3333334f;
		component4.m_rayRadius = 0.2f;
		component4.m_aoe = 0f;
		component4.m_stayTTL = 0.6f;
		component4.m_hitEffects = new EffectList();
		component4.m_spawnOnHit = null;
		for (int num4 = gameObject4.transform.childCount - 1; num4 >= 0; num4--)
		{
			UnityEngine.Object.DestroyImmediate(gameObject4.transform.GetChild(num4).gameObject);
		}
		gameObject4.AddComponent<BjornGroundFx>().Preset = "wispflight";
		gameObject4.AddComponent<BjornWispEnd>();
		PrefabManager.Instance.AddPrefab(gameObject4);
		GameObject gameObject5 = PrefabManager.Instance.CreateClonedPrefab("IT_BjornWispPiece", PrefabManager.Instance.GetPrefab("staff_iceshard_projectile"));
		Projectile component5 = gameObject5.GetComponent<Projectile>();
		component5.m_gravity = 14f;
		component5.m_ttl = 3f;
		component5.m_rayRadius = 0.15f;
		component5.m_aoe = 0f;
		component5.m_stayTTL = 0.6f;
		component5.m_hitEffects = new EffectList();
		component5.m_spawnOnHit = null;
		for (int num5 = gameObject5.transform.childCount - 1; num5 >= 0; num5--)
		{
			UnityEngine.Object.DestroyImmediate(gameObject5.transform.GetChild(num5).gameObject);
		}
		gameObject5.AddComponent<BjornGroundFx>().Preset = "wisppiece";
		gameObject5.AddComponent<BjornWispEnd>();
		PrefabManager.Instance.AddPrefab(gameObject5);
	}

	private static void MakeStaff(GameObject krom, GameObject axe, Variant v)
	{
		GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab(v.Id, krom);
		ItemDrop component = gameObject.GetComponent<ItemDrop>();
		ItemDrop.ItemData itemData = krom.GetComponent<ItemDrop>().m_itemData;
		component.m_itemData = itemData.Clone();
		ItemDrop.ItemData.SharedData sharedData = Stats.Copy(component.m_itemData.m_shared);
		sharedData.m_name = ItemName(v);
		sharedData.m_description = ItemName(v) + "_description";
		sharedData.m_skillType = Skills.SkillType.ElementalMagic;
		sharedData.m_maxQuality = 1;
		sharedData.m_weight = 2.2f;
		sharedData.m_damages = v.Damages;
		sharedData.m_damagesPerLevel = v.PerLevel;
		sharedData.m_attackForce = v.Push;
		sharedData.m_attackStatusEffect = null;
		sharedData.m_equipStatusEffect = null;
		sharedData.m_setName = "";
		sharedData.m_setSize = 0;
		sharedData.m_setStatusEffect = null;
		sharedData.m_maxDurability = 250f;
		sharedData.m_durabilityPerLevel = 40f;
		Attack attack = itemData.m_shared.m_attack;
		Attack secondaryAttack = itemData.m_shared.m_secondaryAttack;
		Attack attack2;
		if (v.Kind == "wisp")
		{
			attack2 = attack.Clone();
			attack2.m_damageMultiplier = 1f;
			attack2.m_lastChainDamageMultiplier = 1.4f;
			attack2.m_attackStamina = 0f;
			attack2.m_attackEitr = 9f;
			attack2.m_attackType = Attack.AttackType.None;
		}
		else
		{
			attack2 = secondaryAttack.Clone();
			attack2.m_damageMultiplier = 1f;
			attack2.m_attackStamina = 0f;
			attack2.m_attackEitr = 9f;
			attack2.m_attackChainLevels = 1;
			if (v.Kind == "storm")
			{
				attack2.m_attackType = Attack.AttackType.None;
			}
			else
			{
				attack2.m_attackRange = 3f;
				attack2.m_attackAngle = 40f;
			}
		}
		attack2.m_raiseSkillAmount = 1f;
		sharedData.m_attack = attack2;
		sharedData.m_secondaryAttack = new Attack();
		BuildModel(gameObject, axe, v);
		sharedData.m_icons = itemData.m_shared.m_icons;
		if (v.Kind == "storm")
		{
			Sprite sprite = Textures.Icon("bjorn_stormchain_icon.png");
			if (sprite != null)
			{
				sharedData.m_icons = new Sprite[1] { sprite };
			}
		}
		component.m_itemData.m_shared = sharedData;
		component.m_itemData.m_dropPrefab = gameObject;
		component.m_itemData.m_quality = 1;
		component.m_itemData.m_stack = 1;
		component.m_itemData.m_durability = sharedData.m_maxDurability;
		if (!ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false)))
		{
			throw new InvalidOperationException("Jotunn rejected " + v.Id);
		}
	}

	private static void BuildModel(GameObject prefab, GameObject axe, Variant v)
	{
		Transform transform = prefab.transform.Find("attach");
		if (transform == null)
		{
			throw new InvalidOperationException("THSwordKrom has no attach node.");
		}
		int layer = ((transform.childCount > 0) ? transform.GetChild(0).gameObject.layer : 0);
		for (int num = transform.childCount - 1; num >= 0; num--)
		{
			UnityEngine.Object.DestroyImmediate(transform.GetChild(num).gameObject);
		}
		LODGroup component = prefab.GetComponent<LODGroup>();
		if (component != null)
		{
			UnityEngine.Object.DestroyImmediate(component);
		}
		Mesh mesh = HypnoCode.Dungeons.Models.Mesh("bjorn_handle");
		if (mesh == null)
		{
			throw new InvalidOperationException("the handle model bjorn_handle is not in the mod");
		}
		Transform transform2 = axe.transform.Find("attach/default");
		Material material = ((transform2 != null) ? transform2.GetComponent<MeshRenderer>().sharedMaterial : null);
		if (material == null)
		{
			throw new InvalidOperationException("the Berserkir axe's material was not found");
		}
		GameObject gameObject = new GameObject("shaft");
		gameObject.transform.SetParent(transform, worldPositionStays: false);
		gameObject.layer = layer;
		gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
		gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
		BoxCollider boxCollider = gameObject.AddComponent<BoxCollider>();
		boxCollider.center = mesh.bounds.center;
		boxCollider.size = mesh.bounds.size;
		float top = mesh.vertices.Max((Vector3 p) => p.z);
		Vector3[] source = mesh.vertices.Where((Vector3 p) => p.z > top - 0.01f).ToArray();
		Vector3 tipLocal = new Vector3(source.Average((Vector3 p) => p.x), source.Average((Vector3 p) => p.y), top);
		BjornPendulum bjornPendulum = transform.gameObject.AddComponent<BjornPendulum>();
		bjornPendulum.Kind = v.Kind;
		bjornPendulum.TipLocal = tipLocal;
	}

	internal static void AddWords(Localization loc)
	{
		if (loc != null)
		{
			MethodInfo add = AccessTools.Method(typeof(Localization), "AddWord");
			Action<string, string> action = (string key, string value) =>
			{
				add.Invoke(loc, new object[2]
				{
					key.TrimStart('$'),
					Tr.T(value)
				});
			};
			Variant[] variants = Variants;
			foreach (Variant variant in variants)
			{
				action(ItemName(variant), variant.Name);
				action(ItemName(variant) + "_description", variant.Description);
			}
		}
	}

	static BjornStaff()
	{
		Variants = new Variant[1]
		{
			new Variant
			{
				Id = "IT_BjornStormchain",
				Kind = "storm",
				Name = "Tethered Storm",
				Stamina = 26f,
				Push = 40f,
				Description = "A gnarled haft with the skull of an undead bear on a chain: a magic rod, it strikes with spirit and lightning. The blow throws the skull out on its chain, fourteen metres where you aim. Where it ends (a foe, a wall, or the fourteen metres) it explodes in a flash six metres wide that throws foes back, and lightning jumps to the foes near.",
				Damages = new HitData.DamageTypes
				{
					m_spirit = 50f,
					m_lightning = 40f
				},
				PerLevel = new HitData.DamageTypes
				{
					m_spirit = 3f,
					m_lightning = 2f
				}
			}
		};
	}
}
