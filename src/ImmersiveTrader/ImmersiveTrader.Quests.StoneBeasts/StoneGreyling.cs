using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Quests.StoneBeasts;

internal static class StoneGreyling
{
	private struct AttackSpec
	{
		public string Suffix;

		public string SeekerItem;

		public float Fallback;

		public float AiRange;

		public float AiRangeMin;

		public float AiInterval;

		public float Range;

		public float Angle;

		public float Stagger;

		public float Force;
	}

	internal const string PrefabName = "IT_StoneGreyling";

	private static string report = Tr.T("Stone Greyling is not registered.");

	internal static string Report()
	{
		return report;
	}

	internal static void Register(ZNetScene scene)
	{
		GameObject gameObject = StoneKit.Need(scene, "Greyling");
		GameObject gameObject2 = StoneKit.Need(scene, "Seeker");
		GameObject jotun = StoneKit.Need(scene, "JotunWarrior");
		GameObject prefab = scene.GetPrefab("StoneGolem");
		GameObject prefab2 = scene.GetPrefab("Stone");
		GameObject gameObject3 = StoneKit.storage ?? throw new InvalidOperationException("storage missing.");
		List<UnityEngine.Object> owned = StoneKit.owned;
		Character character = gameObject2.GetComponent<Character>() ?? throw new InvalidOperationException("Seeker is not a Character.");
		GameObject[] source = ((gameObject2.GetComponent<Humanoid>() != null) ? gameObject2.GetComponent<Humanoid>().m_defaultItems : new GameObject[0]);
		Material material = StoneKit.CreateMaterial(prefab, jotun, "greyling5.jpg", "greyling5_n.png", compress: true);
		StoneKit.MeshData data = StoneKit.MeshData.Read("greyling5_body.bin");
		GameObject gameObject4 = UnityEngine.Object.Instantiate(gameObject, gameObject3.transform, worldPositionStays: false);
		gameObject4.name = "IT_StoneGreyling";
		Humanoid humanoid = gameObject4.GetComponent<Humanoid>() ?? throw new InvalidOperationException("Greyling is not a Humanoid.");
		humanoid.m_name = Tr.T("Stone Greyling");
		humanoid.m_faction = StoneKit.CultistFaction(scene);
		humanoid.m_health = character.m_health * 0.8f;
		humanoid.m_damageModifiers = character.m_damageModifiers;
		humanoid.m_staggerDamageFactor = character.m_staggerDamageFactor;
		humanoid.m_tolerateFire = true;
		Character character2 = ((prefab != null) ? prefab.GetComponent<Character>() : null);
		if (character2 != null)
		{
			humanoid.m_hitEffects = character2.m_hitEffects;
		}
		MonsterAI component = gameObject4.GetComponent<MonsterAI>();
		if (component != null)
		{
			component.m_fleeIfLowHealth = 0f;
			component.m_fleeTimeSinceHurt = 30f;
			component.m_avoidFire = false;
			component.m_afraidOfFire = false;
		}
		LevelEffects[] componentsInChildren = gameObject4.GetComponentsInChildren<LevelEffects>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
		}
		LODGroup[] componentsInChildren2 = gameObject4.GetComponentsInChildren<LODGroup>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren2[i]);
		}
		CharacterDrop component2 = gameObject4.GetComponent<CharacterDrop>();
		if (component2 != null)
		{
			component2.m_drops.Clear();
			if (prefab2 != null)
			{
				component2.m_drops.Add(new CharacterDrop.Drop
				{
					m_prefab = prefab2,
					m_amountMin = 2,
					m_amountMax = 4,
					m_chance = 1f
				});
			}
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine(Tr.F("Stone Greyling (base Greyling x{0}, level reference Seeker)", 1.1f));
		stringBuilder.AppendLine(Tr.F("Faction {0} (Fenring Cultist)", humanoid.m_faction));
		stringBuilder.AppendLine(Tr.F("HP {0} (80% of {1}), below {2}% HP turns to stone and mends to 75% in 7 s (at most once per 30 s)", humanoid.m_health.ToString("0"), character.m_health, 20f.ToString("0")));
		GameObject gameObject5 = humanoid.m_defaultItems.FirstOrDefault((GameObject gameObject8) => gameObject8 != null) ?? throw new InvalidOperationException("Greyling attack item missing.");
		ItemDrop component3 = gameObject5.GetComponent<ItemDrop>();
		AttackSpec[] array = new AttackSpec[3]
		{
			new AttackSpec
			{
				Suffix = "quick",
				SeekerItem = "seeker_pincers",
				Fallback = 90f,
				AiRange = 1.8f,
				AiRangeMin = 0f,
				AiInterval = 2f,
				Range = 2f,
				Angle = 90f,
				Stagger = 1f,
				Force = 30f
			},
			new AttackSpec
			{
				Suffix = "strike",
				SeekerItem = "seeker_groundslam",
				Fallback = 100f,
				AiRange = 2.4f,
				AiRangeMin = 0f,
				AiInterval = 5f,
				Range = 2.6f,
				Angle = 35f,
				Stagger = 1.5f,
				Force = 70f
			},
			new AttackSpec
			{
				Suffix = "rush",
				SeekerItem = "seeker_claw_left",
				Fallback = 120f,
				AiRange = 7f,
				AiRangeMin = 3f,
				AiInterval = 8f,
				Range = 2.4f,
				Angle = 60f,
				Stagger = 1.3f,
				Force = 60f
			}
		};
		List<GameObject> list = new List<GameObject>();
		AttackSpec[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			AttackSpec spec = array2[i];
			GameObject gameObject6 = UnityEngine.Object.Instantiate(gameObject5, gameObject3.transform, worldPositionStays: false);
			gameObject6.name = "IT_StoneGreyling_" + spec.Suffix;
			ItemDrop component4 = gameObject6.GetComponent<ItemDrop>();
			component4.m_itemData = component3.m_itemData.Clone();
			ItemDrop.ItemData.SharedData sharedData = (ItemDrop.ItemData.SharedData)AccessTools.Method(typeof(object), "MemberwiseClone").Invoke(component3.m_itemData.m_shared, null);
			sharedData.m_attack = sharedData.m_attack.Clone();
			GameObject gameObject7 = source.FirstOrDefault((GameObject gameObject8) => gameObject8 != null && gameObject8.name == spec.SeekerItem);
			float num = ((gameObject7 != null) ? StoneKit.CharacterDamage(gameObject7.GetComponent<ItemDrop>().m_itemData.m_shared.m_damages) : spec.Fallback);
			if (num <= 0f)
			{
				num = spec.Fallback;
			}
			if (spec.Suffix == "quick")
			{
				num = 82f;
			}
			else
			{
				num = ((spec.Suffix == "strike") ? 90f : 105f);
			}
			sharedData.m_damages = new HitData.DamageTypes
			{
				m_blunt = num
			};
			sharedData.m_damagesPerLevel = default;
			sharedData.m_attackForce = spec.Force;
			sharedData.m_aiAttackRange = spec.AiRange;
			sharedData.m_aiAttackRangeMin = spec.AiRangeMin;
			sharedData.m_aiAttackInterval = spec.AiInterval;
			sharedData.m_aiAttackMaxAngle = 15f;
			sharedData.m_attack.m_attackRange = spec.Range;
			sharedData.m_attack.m_attackAngle = spec.Angle;
			sharedData.m_attack.m_staggerMultiplier = spec.Stagger;
			component4.m_itemData.m_shared = sharedData;
			component4.m_itemData.m_dropPrefab = gameObject6;
			list.Add(gameObject6);
			stringBuilder.AppendLine(Tr.F("  {0}: blunt {1} ({2}), ai range {3}-{4}, interval {5}", gameObject6.name, num.ToString("0.0"), spec.SeekerItem, spec.AiRangeMin, spec.AiRange, spec.AiInterval));
		}
		StoneKit.itemPrefabs.AddRange(list);
		humanoid.m_defaultItems = list.ToArray();
		humanoid.m_randomWeapon = new GameObject[0];
		humanoid.m_randomArmor = new GameObject[0];
		humanoid.m_randomShield = new GameObject[0];
		humanoid.m_randomSets = new Humanoid.ItemSet[0];
		humanoid.m_deathEffects = StoneKit.BuildDeathEffects(humanoid.m_deathEffects, null);
		Animator animator = gameObject4.GetComponentInChildren<Animator>(includeInactive: true) ?? throw new InvalidOperationException("Greyling Animator missing.");
		Transform transform = animator.transform;
		transform.localScale *= 1.1f;
		Dictionary<string, Transform> dictionary = new Dictionary<string, Transform>();
		Transform[] componentsInChildren3 = gameObject4.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform2 in componentsInChildren3)
		{
			if (!dictionary.ContainsKey(transform2.name))
			{
				dictionary[transform2.name] = transform2;
			}
		}
		RnrGreylingBehaviour rnrGreylingBehaviour = gameObject4.AddComponent<RnrGreylingBehaviour>();
		int num2 = GreylingPose.Bones.Length;
		rnrGreylingBehaviour.Bones = new Transform[num2];
		rnrGreylingBehaviour.LocalPos = new Vector3[num2];
		rnrGreylingBehaviour.Lengths = new float[num2];
		rnrGreylingBehaviour.Rest = new Quaternion[num2];
		rnrGreylingBehaviour.Stone = new Quaternion[num2];
		for (int num3 = 0; num3 < num2; num3++)
		{
			if (!dictionary.TryGetValue(GreylingPose.Bones[num3].Name, out var value))
			{
				throw new InvalidOperationException("Greyling bone missing: " + GreylingPose.Bones[num3].Name);
			}
			value.localPosition *= GreylingPose.Bones[num3].Length;
			rnrGreylingBehaviour.Bones[num3] = value;
			rnrGreylingBehaviour.LocalPos[num3] = value.localPosition;
			rnrGreylingBehaviour.Lengths[num3] = GreylingPose.Bones[num3].Length;
			rnrGreylingBehaviour.Stone[num3] = GreylingPose.Bones[num3].Stone;
		}
		Quaternion quaternion = Quaternion.Inverse(gameObject4.transform.rotation);
		for (int num4 = 0; num4 < num2; num4++)
		{
			rnrGreylingBehaviour.Rest[num4] = quaternion * rnrGreylingBehaviour.Bones[num4].rotation;
		}
		rnrGreylingBehaviour.Visual = transform;
		rnrGreylingBehaviour.VisualPos = transform.localPosition;
		rnrGreylingBehaviour.Drop = 0.3f;
		rnrGreylingBehaviour.RushItem = "IT_StoneGreyling_rush";
		rnrGreylingBehaviour.QuickItem = "IT_StoneGreyling_quick";
		StoneKit.ApplySkin(gameObject4, data, material, owned);
		animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
		CapsuleCollider component5 = gameObject4.GetComponent<CapsuleCollider>();
		if (component5 != null)
		{
			component5.radius *= 1.1f;
			component5.height *= 1.1f;
			component5.center = new Vector3(0f, component5.height * 0.5f, 0f);
		}
		gameObject4.AddComponent<RnrStoneCreature>();
		foreach (GameObject item in list)
		{
			StoneKit.RegisterScene(scene, item);
		}
		GameObject ragdoll = StoneKit.BuildRagdoll(scene, gameObject, gameObject4, "IT_StoneGreyling_Ragdoll", data, material, transform.name, 1.1f, GreylingPose.Bones.Select((GreylingPose.Bone b) => new KeyValuePair<string, float>(b.Name, b.Length)));
		humanoid.m_deathEffects = StoneKit.BuildDeathEffects(humanoid.m_deathEffects, ragdoll);
		StoneKit.RegisterScene(scene, gameObject4);
		StoneKit.RegisterItems(ObjectDB.instance);
		report = stringBuilder.ToString().TrimEnd();
		StoneKit.Log.LogDebug(report);
	}
}
