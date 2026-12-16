using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Dungeons;

public sealed class Draugmar : MonoBehaviour
{
	[HarmonyPatch(typeof(MonsterAI), "UpdateAI")]
	internal static class AiPatch
	{
		private static bool Prefix(MonsterAI __instance, ref bool __result)
		{
			foreach (Draugmar item in Active)
			{
				if (!(item == null) && !(item.ai != __instance) && item.Scripted)
				{
					__result = true;
					return false;
				}
			}
			return true;
		}
	}

	internal static readonly string PrefabName = Host.Id("TD_CryptWarden_Draugmar");

	internal static readonly string SwordItem = Host.Id("TD_DraugmarSword");

	internal static readonly string MaceItem = Host.Id("TD_DraugmarMace");

	internal const int Balls = 8;

	private const float CircleTime = 1.5f;

	private const float RiseGap = 0.15f;

	private const float RiseTime = 0.7f;

	private const float FireLead = 0.1f;

	private const float FireGap = 0.2f;

	private const float DashTime = 0.32f;

	private static readonly Color Red = new Color(1f, 0.1f, 0.06f, 0.95f);

	internal static readonly List<Draugmar> Active = new List<Draugmar>();

	internal static GameObject SwordPrefab;

	internal static GameObject MacePrefab;

	private Character character;

	private MonsterAI ai;

	private ZNetView nview;

	private ZSyncAnimation zanim;

	private Rigidbody body;

	private CapsuleCollider capsule;

	private DonorRig donor;

	private float height = 3.5f;

	internal bool Scripted;

	private float nextLeap;

	private float nextCharge;

	private float modeStart;

	private int mode;

	private Character target;

	private bool dashing;

	private float dashStart;

	private Vector3 dashFrom;

	private Vector3 dashTo;

	private readonly List<Transform> orbs = new List<Transform>();

	private float orbStart = -1f;

	private float riseStart = -1f;

	private float fireStart = -1f;

	private int launched;

	private LineRenderer crouchRing;

	private float crouchStart = -1f;

	private TrailRenderer trail;

	internal static void Register(ZNetScene scene, GameObject storage)
	{
		GameObject prefab = scene.GetPrefab("Skeleton");
		AssetBundle assetBundle = Creatures.Load("td_draugmar");
		if (prefab == null || prefab.GetComponent<Character>() == null || assetBundle == null || SkinData.Load("warrior") == null)
		{
			Host.Log.LogWarning("IT dung: Draugmar (second version) is not made: no Skeleton, bundle or model.");
			return;
		}
		Dictionary<int, GameObject> dictionary = (Dictionary<int, GameObject>)AccessTools.Field(typeof(ZNetScene), "m_namedPrefabs").GetValue(scene);
		GameObject gameObject = CloneItem(scene, storage, dictionary, "skeleton_sword", SwordItem, (ItemDrop.ItemData.SharedData s) =>
		{
			s.m_damages = Damage(0f, 62f, 0f);
			Reach(s, 3.4f, 3f, 3f, 2.6f);
		});
		GameObject gameObject2 = CloneItem(scene, storage, dictionary, "skeleton_mace", MaceItem, (ItemDrop.ItemData.SharedData s) =>
		{
			s.m_damages = Damage(0f, 0f, 84f);
			Reach(s, 3.6f, 3.3f, 4.5f, 2.6f);
		});
		if (gameObject == null || gameObject2 == null)
		{
			Host.Log.LogWarning("IT dung: Draugmar: the skeleton's sword or mace is not in the game.");
			return;
		}
		SwordPrefab = gameObject;
		MacePrefab = gameObject2;
		Items.AddCog(ObjectDB.instance);
		GameObject gameObject3 = UnityEngine.Object.Instantiate(prefab, storage.transform, worldPositionStays: false);
		gameObject3.name = PrefabName;
		Character component = gameObject3.GetComponent<Character>();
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
		Humanoid component2 = gameObject3.GetComponent<Humanoid>();
		if (component2 != null)
		{
			component2.m_defaultItems = new GameObject[2] { gameObject, gameObject2 };
			component2.m_randomWeapon = new GameObject[0];
			component2.m_randomShield = new GameObject[0];
			component2.m_randomArmor = new GameObject[0];
			component2.m_randomSets = new Humanoid.ItemSet[0];
			component2.m_randomItems = new Humanoid.RandomItem[0];
		}
		CharacterDrop component3 = gameObject3.GetComponent<CharacterDrop>();
		if (component3 != null)
		{
			component3.m_drops = new List<CharacterDrop.Drop>();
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
		RigKit.Apply(gameObject3, "warrior", BrotherLook.NewMaterial("warrior"), RigKit.Owned);
		Animator componentInChildren = gameObject3.GetComponentInChildren<Animator>(includeInactive: true);
		if (componentInChildren == null || componentInChildren.runtimeAnimatorController == null)
		{
			Host.Log.LogWarning("IT dung: Draugmar: the donor has no animator.");
			return;
		}
		componentInChildren.runtimeAnimatorController = Overridden(componentInChildren.runtimeAnimatorController, assetBundle);
		componentInChildren.gameObject.AddComponent<DraugmarEvents>();
		gameObject3.AddComponent<Draugmar>();
		dictionary[PrefabName.GetStableHashCode()] = gameObject3;
		if (!scene.m_prefabs.Contains(gameObject3))
		{
			scene.m_prefabs.Add(gameObject3);
		}
		Host.Log.LogInfo("IT dung: Draugmar, second version (" + PrefabName + ", from " + prefab.name + ") is made.");
	}

	private static HitData.DamageTypes Damage(float slash, float pierce, float blunt)
	{
		return new HitData.DamageTypes
		{
			m_slash = slash,
			m_pierce = pierce,
			m_blunt = blunt
		};
	}

	private static void Reach(ItemDrop.ItemData.SharedData s, float range, float aiRange, float interval, float height)
	{
		s.m_attack = s.m_attack.Clone();
		s.m_attack.m_attackRange = range;
		s.m_attack.m_attackHeight = height;
		s.m_attack.m_attackHeightChar1 = 0f;
		s.m_attack.m_attackHeightChar2 = 0f;
		s.m_attack.m_attackRayWidth = 0.6f;
		s.m_aiAttackRange = aiRange;
		s.m_aiAttackRangeMin = 0f;
		s.m_aiAttackInterval = interval;
		s.m_aiAttackMaxAngle = 25f;
	}

	private static GameObject CloneItem(ZNetScene scene, GameObject storage, Dictionary<int, GameObject> named, string source, string name, Action<ItemDrop.ItemData.SharedData> edit)
	{
		GameObject prefab = scene.GetPrefab(source);
		if (prefab == null || prefab.GetComponent<ItemDrop>() == null)
		{
			return null;
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, storage.transform, worldPositionStays: false);
		gameObject.name = name;
		ItemDrop component = gameObject.GetComponent<ItemDrop>();
		ItemDrop component2 = prefab.GetComponent<ItemDrop>();
		component.m_itemData = component2.m_itemData.Clone();
		ItemDrop.ItemData.SharedData sharedData = (ItemDrop.ItemData.SharedData)AccessTools.Method(typeof(object), "MemberwiseClone").Invoke(component2.m_itemData.m_shared, null);
		edit(sharedData);
		component.m_itemData.m_shared = sharedData;
		component.m_itemData.m_dropPrefab = gameObject;
		named[name.GetStableHashCode()] = gameObject;
		if (!scene.m_prefabs.Contains(gameObject))
		{
			scene.m_prefabs.Add(gameObject);
		}
		return gameObject;
	}

	private static RuntimeAnimatorController Overridden(RuntimeAnimatorController donorController, AssetBundle bundle)
	{
		AnimatorOverrideController animatorOverrideController = new AnimatorOverrideController(donorController)
		{
			name = "IT dung Draugmar"
		};
		List<KeyValuePair<AnimationClip, AnimationClip>> list = new List<KeyValuePair<AnimationClip, AnimationClip>>();
		animatorOverrideController.GetOverrides(list);
		Dictionary<string, string> dictionary = new Dictionary<string, string>
		{
			{ "Standing Melee Attack Horizontal", "Thrust" },
			{ "Skeleton_mace", "Slash" },
			{ "Skeleton Fire Attack", "Charge" },
			{ "Bow Aim Recoil", "LeapMain" },
			{ "Bow Aim Idle 01", "LeapIn" }
		};
		List<KeyValuePair<AnimationClip, AnimationClip>> list2 = new List<KeyValuePair<AnimationClip, AnimationClip>>();
		HashSet<string> hashSet = new HashSet<string>();
		foreach (KeyValuePair<AnimationClip, AnimationClip> item in list)
		{
			if (item.Key != null && dictionary.TryGetValue(item.Key.name, out var value))
			{
				AnimationClip animationClip = bundle.LoadAsset<AnimationClip>(value);
				if (animationClip != null)
				{
					list2.Add(new KeyValuePair<AnimationClip, AnimationClip>(item.Key, animationClip));
					hashSet.Add(item.Key.name);
					continue;
				}
			}
			list2.Add(item);
		}
		animatorOverrideController.ApplyOverrides(list2);
		foreach (string key in dictionary.Keys)
		{
			if (!hashSet.Contains(key))
			{
				Host.Log.LogWarning("IT dung Draugmar: the donor's clip '" + key + "' was not found, its animation stays the donor's. The donor's clips: " + string.Join(", ", list.ConvertAll((KeyValuePair<AnimationClip, AnimationClip> x) => (!(x.Key != null)) ? "-" : x.Key.name).ToArray()));
			}
		}
		return animatorOverrideController;
	}

	private void Awake()
	{
		character = GetComponent<Character>();
		ai = GetComponent<MonsterAI>();
		nview = GetComponent<ZNetView>();
		zanim = GetComponent<ZSyncAnimation>();
		body = GetComponent<Rigidbody>();
		capsule = GetComponent<CapsuleCollider>();
		donor = GetComponent<DonorRig>();
		height = ((donor != null) ? donor.Stand : 3.5f);
		float num = Mathf.Max(0.01f, transform.lossyScale.y);
		if (capsule != null)
		{
			capsule.direction = 1;
			capsule.height = height / num;
			capsule.radius = 0.75f / num;
			capsule.center = new Vector3(0f, height / num / 2f, 0f);
		}
		GameObject gameObject = new GameObject(Host.Id("TD_DashTrail"));
		gameObject.transform.SetParent(transform, worldPositionStays: false);
		gameObject.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
		trail = gameObject.AddComponent<TrailRenderer>();
		trail.time = 0.4f;
		trail.startWidth = height * 0.34f;
		trail.endWidth = 0f;
		trail.emitting = false;
		trail.numCapVertices = 2;
		trail.material = BrotherLook.NewLineMaterial();
		trail.startColor = Red;
		trail.endColor = new Color(1f, 0.1f, 0.06f, 0f);
		trail.shadowCastingMode = ShadowCastingMode.Off;
		Active.Add(this);
	}

	private void OnDestroy()
	{
		Active.Remove(this);
		ClearOrbs();
		HideCrouchRing();
	}

	private void OnDisable()
	{
		ClearOrbs();
		HideCrouchRing();
	}

	private void FixedUpdate()
	{
		if (nview == null || !nview.IsValid() || character == null || !nview.IsOwner() || character.IsDead())
		{
			return;
		}
		try
		{
			Tick();
		}
		catch (Exception ex)
		{
			Host.Log.LogWarning("IT dung Draugmar: " + ex);
			EndSpecial();
		}
	}

	private void Tick()
	{
		if (nextLeap == 0f)
		{
			float time = Time.time;
			nextLeap = time + 9f;
			nextCharge = time + 5f;
		}
		target = ((ai != null) ? ai.GetTargetCreature() : null);
		if (mode == 0)
		{
			if (!(target == null) && !character.InAttack() && !character.IsStaggering())
			{
				float num = Vector3.Distance(transform.position, target.transform.position);
				if (Time.time >= nextLeap && num > 7f && num < 20f)
				{
					Begin(1);
				}
				else if (Time.time >= nextCharge && num > 4f && num < 26f)
				{
					Begin(2);
				}
			}
			return;
		}
		Scripted = true;
		character.SetMoveDir(Vector3.zero);
		if (character.IsStaggering() || Time.time - modeStart > 9f)
		{
			EndSpecial();
			return;
		}
		if (target != null && !dashing)
		{
			Face(target.transform.position - transform.position);
		}
		if (dashing)
		{
			float num2 = Mathf.Clamp01((Time.time - dashStart) / 0.32f);
			MoveTo(Vector3.Lerp(dashFrom, dashTo, num2 * num2 * (3f - 2f * num2)));
			if (Time.time - dashStart > 0.72f)
			{
				dashing = false;
				Restore();
			}
		}
		if (mode == 2 && fireStart > 0f && target != null)
		{
			while (launched < 8 && Time.time - fireStart >= 0.1f + (float)launched * 0.2f)
			{
				Vector3 position = target.transform.position;
				position.y = Ground(position) + 0.1f;
				Throw(OrbPos(launched, Time.time), position);
				launched++;
			}
		}
	}

	private void Begin(int m)
	{
		mode = m;
		modeStart = Time.time;
		Scripted = true;
		dashing = false;
		launched = 0;
		if (m == 1)
		{
			nextLeap = Time.time + UnityEngine.Random.Range(14f, 18f);
			nextCharge = Mathf.Max(nextCharge, Time.time + 8f);
		}
		else
		{
			nextCharge = Time.time + UnityEngine.Random.Range(13f, 16f);
			nextLeap = Mathf.Max(nextLeap, Time.time + 6f);
		}
		if (zanim != null)
		{
			zanim.SetTrigger((m == 1) ? "attack_bow" : "attack_fire");
		}
	}

	private void EndSpecial()
	{
		mode = 0;
		Scripted = false;
		dashing = false;
		Restore();
		if (character != null)
		{
			character.SetMoveDir(Vector3.zero);
		}
	}

	private void Restore()
	{
		if (capsule != null)
		{
			capsule.enabled = true;
			capsule.isTrigger = false;
		}
		if (body != null)
		{
			body.useGravity = true;
		}
	}

	private void MoveTo(Vector3 p)
	{
		if (capsule != null)
		{
			capsule.isTrigger = true;
		}
		if (body != null)
		{
			body.position = p;
			body.linearVelocity = Vector3.zero;
			body.useGravity = false;
		}
		transform.position = p;
	}

	private void Face(Vector3 dir)
	{
		dir.y = 0f;
		if (!(dir.sqrMagnitude < 0.01f))
		{
			Quaternion rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized, Vector3.up), 0.25f);
			transform.rotation = rotation;
			if (body != null)
			{
				body.rotation = rotation;
			}
		}
	}

	private static float Ground(Vector3 p)
	{
		if (!Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var hitInfo, 14f, LayerMask.GetMask("Default", "static_solid", "terrain", "piece")))
		{
			return p.y;
		}
		return hitInfo.point.y;
	}

	internal void OnCharge(int step)
	{
		switch (step)
		{
		case 0:
			orbStart = Time.time;
			riseStart = (fireStart = -1f);
			launched = 0;
			MakeOrbs();
			break;
		case 1:
			riseStart = Time.time;
			break;
		case 2:
			fireStart = Time.time;
			launched = 0;
			break;
		case 3:
			ClearOrbs();
			if (nview != null && nview.IsValid() && nview.IsOwner())
			{
				EndSpecial();
			}
			break;
		}
	}

	internal void OnLeap(int step)
	{
		switch (step)
		{
		case 2:
			crouchStart = Time.time;
			ShowCrouchRing();
			return;
		case 0:
			HideCrouchRing();
			if (trail != null)
			{
				trail.Clear();
				trail.emitting = true;
			}
			if (nview != null && nview.IsValid() && nview.IsOwner())
			{
				Vector3 vector = ((target != null) ? target.transform.position : (transform.position + transform.forward * 10f));
				Vector3 vector2 = vector - transform.position;
				vector2.y = 0f;
				if (vector2.sqrMagnitude < 0.01f)
				{
					vector2 = transform.forward;
				}
				vector2.Normalize();
				dashFrom = transform.position;
				dashTo = vector - vector2 * 2.2f;
				dashTo.y = Ground(dashTo);
				dashing = true;
				dashStart = Time.time;
				transform.rotation = Quaternion.LookRotation(vector2, Vector3.up);
			}
			return;
		}
		if (trail != null)
		{
			trail.emitting = false;
		}
		Vector3 vector3 = transform.position + transform.forward * 1.6f;
		vector3.y = Ground(vector3) + 0.05f;
		GameObject gameObject = Fx.Play("vfx_troll_groundslam", vector3, Quaternion.identity, 3f, 1.3f);
		if (gameObject != null)
		{
			Vfx.Tint(gameObject, 0f);
		}
		GameObject gameObject2 = Fx.Play("fx_goblinking_groundpunch", vector3, Quaternion.identity, 3f, 1.6f);
		if (gameObject2 != null)
		{
			Vfx.Tint(gameObject2, 0f);
		}
		Fx.Shake(vector3, 40f, 0.35f);
		StartCoroutine(RingBurst(vector3, 5f, 0.55f));
		if (nview != null && nview.IsValid() && nview.IsOwner())
		{
			if (dashing)
			{
				MoveTo(dashTo);
			}
			dashing = false;
			Restore();
			Burst(vector3, 4.6f, 0f, 84f, 46f);
			Invoke("EndSpecial", 1.1f);
		}
	}

	private LineRenderer MakeRing(float width)
	{
		LineRenderer lineRenderer = new GameObject(Host.Id("TD_RedRing")).AddComponent<LineRenderer>();
		lineRenderer.useWorldSpace = true;
		lineRenderer.loop = true;
		lineRenderer.positionCount = 48;
		lineRenderer.startWidth = width;
		lineRenderer.endWidth = width;
		lineRenderer.material = BrotherLook.NewLineMaterial();
		Color startColor = (lineRenderer.endColor = Red);
		lineRenderer.startColor = startColor;
		lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
		return lineRenderer;
	}

	private static void Circle(LineRenderer lr, Vector3 centre, float radius)
	{
		for (int i = 0; i < lr.positionCount; i++)
		{
			float f = (float)i * MathF.PI * 2f / (float)lr.positionCount;
			Vector3 vector = centre + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * radius;
			vector.y = Ground(vector) + 0.12f;
			lr.SetPosition(i, vector);
		}
	}

	private IEnumerator RingBurst(Vector3 at, float radius, float seconds)
	{
		LineRenderer lr = MakeRing(0.35f);
		for (float t = 0f; t < seconds; t += Time.deltaTime)
		{
			float num = t / seconds;
			Circle(lr, at, radius * (0.15f + 0.85f * Mathf.Sqrt(num)));
			Color red = Red;
			red.a = 1f - num;
			Color startColor = (lr.endColor = red);
			lr.startColor = startColor;
			float startWidth = (lr.endWidth = 0.45f * (1f - 0.7f * num));
			lr.startWidth = startWidth;
			yield return null;
		}
		UnityEngine.Object.Destroy(lr.gameObject);
	}

	private void ShowCrouchRing()
	{
		if (crouchRing == null)
		{
			crouchRing = MakeRing(0.2f);
		}
	}

	private void HideCrouchRing()
	{
		crouchStart = -1f;
		if (crouchRing != null)
		{
			UnityEngine.Object.Destroy(crouchRing.gameObject);
			crouchRing = null;
		}
	}

	private void MakeOrbs()
	{
		ClearOrbs();
		for (int i = 0; i < 8; i++)
		{
			GameObject gameObject = Vfx.Visual("staff_clusterbombstaff_splinter_projectile", transform.position);
			if (gameObject == null)
			{
				break;
			}
			gameObject.name = Host.Id("TD_FireOrb");
			orbs.Add(gameObject.transform);
		}
		if (orbs.Count == 8)
		{
			return;
		}
		foreach (Transform orb in orbs)
		{
			if (orb != null)
			{
				UnityEngine.Object.Destroy(orb.gameObject);
			}
		}
		orbs.Clear();
		Material material = BrotherLook.NewLineMaterial();
		material.color = new Color(1f, 0.55f, 0.12f, 0.95f);
		for (int j = 0; j < 8; j++)
		{
			GameObject gameObject2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			gameObject2.name = Host.Id("TD_FireOrb");
			Collider component = gameObject2.GetComponent<Collider>();
			if (component != null)
			{
				UnityEngine.Object.Destroy(component);
			}
			Renderer component2 = gameObject2.GetComponent<Renderer>();
			component2.sharedMaterial = material;
			component2.shadowCastingMode = ShadowCastingMode.Off;
			orbs.Add(gameObject2.transform);
		}
	}

	private void ClearOrbs()
	{
		foreach (Transform orb in orbs)
		{
			if (orb != null)
			{
				UnityEngine.Object.Destroy(orb.gameObject);
			}
		}
		orbs.Clear();
		orbStart = (riseStart = (fireStart = -1f));
	}

	private Vector3 OrbPos(int i, float now)
	{
		float num = now - orbStart;
		float num2 = 360f * Mathf.Min(num, 1.5f) / 1.5f + Mathf.Max(0f, num - 1.5f) * 110f;
		float num3 = (float)i * 360f / 8f;
		float num4 = 0f;
		if (riseStart > 0f)
		{
			num4 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((now - riseStart - (float)i * 0.15f) / 0.7f));
		}
		float f = (num3 + num2 + num4 * 50f) * (MathF.PI / 180f);
		float num5 = Mathf.Lerp(0.42f, 0.7f, num4) * height;
		float num6 = Mathf.Lerp(0.58f, 1.22f, num4) * height;
		return transform.position + Vector3.up * num6 + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * num5;
	}

	private void Update()
	{
		if (character != null && (character.IsDead() || character.IsStaggering()))
		{
			ClearOrbs();
			HideCrouchRing();
			return;
		}
		if (orbs.Count > 0)
		{
			float time = Time.time;
			if (time - orbStart > 8f)
			{
				ClearOrbs();
			}
			else
			{
				float num = Mathf.Clamp01((time - orbStart) / 0.35f);
				for (int i = 0; i < orbs.Count; i++)
				{
					Transform transform = orbs[i];
					if (!(transform == null))
					{
						bool flag = fireStart > 0f && time - fireStart >= 0.1f + (float)i * 0.2f;
						transform.gameObject.SetActive(!flag);
						transform.position = OrbPos(i, time);
						transform.localScale = Vector3.one * (1.25f * num * (1f + 0.12f * Mathf.Sin(time * 9f + (float)i)));
					}
				}
			}
		}
		if (crouchRing != null)
		{
			float num2 = Time.time - crouchStart;
			if (num2 > 6f)
			{
				HideCrouchRing();
				return;
			}
			float num3 = 0.5f + 0.5f * Mathf.Sin(num2 * (3f + num2 * 2f));
			Circle(crouchRing, base.transform.position, Mathf.Lerp(1.4f, 2.8f, Mathf.Clamp01(num2 / 3.5f)) + 0.2f * num3);
			Color red = Red;
			red.a = 0.35f + 0.6f * Mathf.Clamp01(num2 / 3.5f) * (0.6f + 0.4f * num3);
			LineRenderer lineRenderer = crouchRing;
			Color startColor = (crouchRing.endColor = red);
			lineRenderer.startColor = startColor;
			LineRenderer lineRenderer2 = crouchRing;
			float startWidth = (crouchRing.endWidth = 0.14f + 0.18f * Mathf.Clamp01(num2 / 3.5f));
			lineRenderer2.startWidth = startWidth;
		}
	}

	private void Throw(Vector3 from, Vector3 ground)
	{
		HitData hit = new HitData
		{
			m_blockable = false,
			m_dodgeable = true,
			m_ranged = true,
			m_hitType = HitData.HitType.EnemyHit,
			m_statusEffectHash = 0
		};
		ZNetScene instance = ZNetScene.instance;
		string prefabName = ((instance != null && instance.GetPrefab(Vfx.Splinter) != null) ? Vfx.Splinter : "staff_fireball_projectile");
		Launch(prefabName, from, ground, Vector3.Distance(from, ground) / 0.85f, hit);
		StartCoroutine(StrikeLater(ground, 0.89000005f));
	}

	private IEnumerator StrikeLater(Vector3 ground, float seconds)
	{
		yield return new WaitForSeconds(seconds);
		if (!(character == null) && !character.IsDead())
		{
			BurstElement(ground, 2.3f, 12f, 30f, 28f);
			Vfx.Everywhere(nview, "staff_thunderblood_aoe", ground, 0.9f);
		}
	}

	private void Launch(string prefabName, Vector3 from, Vector3 aim, float speed, HitData hit)
	{
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab(prefabName) : null);
		if (gameObject == null)
		{
			Host.Log.LogWarning("IT dung: " + prefabName + " is not in the game, nothing is shot.");
			return;
		}
		float num = Mathf.Clamp(Vector3.Distance(from, aim) / speed, 0.25f, 2.2f);
		Projectile component = gameObject.GetComponent<Projectile>();
		float num2 = ((component != null) ? component.m_gravity : 0f);
		Vector3 vector = aim - from;
		Vector3 vector2 = new Vector3(vector.x / num, vector.y / num + 0.5f * num2 * num, vector.z / num);
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, from, Quaternion.LookRotation(vector2));
		hit.SetAttacker(character);
		Projectile component2 = gameObject2.GetComponent<Projectile>();
		if (component2 != null)
		{
			component2.Setup(character, vector2, -1f, hit, null, null);
		}
	}

	private void Burst(Vector3 at, float radius, float slash, float blunt, float push)
	{
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (!(allPlayer == null) && !allPlayer.IsDead() && BaseAI.IsEnemy(character, allPlayer))
			{
				Vector3 vector = allPlayer.transform.position - at;
				if (!(Mathf.Abs(vector.y) > 2.5f) && !(new Vector2(vector.x, vector.z).magnitude > radius))
				{
					HitData hitData = new HitData();
					hitData.m_damage.m_slash = slash;
					hitData.m_damage.m_blunt = blunt;
					hitData.m_point = allPlayer.GetCenterPoint();
					hitData.m_dir = ((new Vector3(vector.x, 0f, vector.z).sqrMagnitude > 0.001f) ? new Vector3(vector.x, 0f, vector.z).normalized : transform.forward);
					hitData.m_pushForce = push;
					hitData.m_staggerMultiplier = 1f;
					hitData.m_dodgeable = true;
					hitData.m_blockable = true;
					hitData.SetAttacker(character);
					allPlayer.Damage(hitData);
				}
			}
		}
	}

	private void BurstElement(Vector3 at, float radius, float fire, float lightning, float push)
	{
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (!(allPlayer == null) && !allPlayer.IsDead() && BaseAI.IsEnemy(character, allPlayer))
			{
				Vector3 vector = allPlayer.transform.position - at;
				if (!(Mathf.Abs(vector.y) > 2.5f) && !(new Vector2(vector.x, vector.z).magnitude > radius))
				{
					HitData hitData = new HitData();
					hitData.m_damage.m_fire = fire;
					hitData.m_damage.m_lightning = lightning;
					hitData.m_point = allPlayer.GetCenterPoint();
					hitData.m_dir = ((new Vector3(vector.x, 0f, vector.z).sqrMagnitude > 0.001f) ? new Vector3(vector.x, 0f, vector.z).normalized : transform.forward);
					hitData.m_pushForce = push;
					hitData.m_staggerMultiplier = 1f;
					hitData.m_dodgeable = true;
					hitData.m_blockable = false;
					hitData.SetAttacker(character);
					allPlayer.Damage(hitData);
				}
			}
		}
	}
}
