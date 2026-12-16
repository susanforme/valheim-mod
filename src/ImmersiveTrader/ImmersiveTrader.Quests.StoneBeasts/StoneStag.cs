using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Quests.StoneBeasts;

internal static class StoneStag
{
	internal const string PrefabName = "IT_StoneStag";

	private const float DamageScale = 0.5462069f;

	private static string report = Tr.T("Stone Stag is not registered.");

	internal static string Report()
	{
		return report;
	}

	internal static void Register(ZNetScene scene)
	{
		GameObject gameObject = StoneKit.Need(scene, "Moose");
		Character character = StoneKit.Need(scene, "Seeker").GetComponent<Character>() ?? throw new InvalidOperationException("Seeker is not a Character.");
		GameObject jotun = StoneKit.Need(scene, "JotunWarrior");
		GameObject prefab = scene.GetPrefab("StoneGolem");
		GameObject gameObject2 = StoneKit.storage ?? throw new InvalidOperationException("storage missing.");
		List<UnityEngine.Object> owned = StoneKit.owned;
		Material material = StoneKit.CreateMaterial(prefab, jotun, "stag5.jpg", "stag5_n.png", compress: true);
		StoneKit.MeshData data = StoneKit.MeshData.Read("stag5_body.bin");
		GameObject gameObject3 = UnityEngine.Object.Instantiate(gameObject, gameObject2.transform, worldPositionStays: false);
		gameObject3.name = "IT_StoneStag";
		Humanoid humanoid = gameObject3.GetComponent<Humanoid>() ?? throw new InvalidOperationException("Moose is not a Humanoid.");
		humanoid.m_name = Tr.T("Stone Stag");
		humanoid.m_health = character.m_health;
		humanoid.m_damageModifiers = character.m_damageModifiers;
		humanoid.m_staggerDamageFactor = character.m_staggerDamageFactor;
		humanoid.m_tolerateFire = true;
		humanoid.m_faction = StoneKit.CultistFaction(scene);
		Character character2 = ((prefab != null) ? prefab.GetComponent<Character>() : null);
		if (character2 != null)
		{
			humanoid.m_hitEffects = character2.m_hitEffects;
		}
		humanoid.m_deathEffects = StoneKit.BuildDeathEffects(humanoid.m_deathEffects, null);
		BaseAI component = gameObject3.GetComponent<BaseAI>();
		if (component != null)
		{
			component.m_avoidFire = false;
			component.m_afraidOfFire = false;
		}
		LevelEffects[] componentsInChildren = gameObject3.GetComponentsInChildren<LevelEffects>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
		}
		Procreation[] componentsInChildren2 = gameObject3.GetComponentsInChildren<Procreation>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren2[i]);
		}
		Tameable[] componentsInChildren3 = gameObject3.GetComponentsInChildren<Tameable>(includeInactive: true);
		for (int i = 0; i < componentsInChildren3.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren3[i]);
		}
		MonoBehaviour[] array = (from m in gameObject3.GetComponentsInChildren<MonoBehaviour>(includeInactive: true)
			where m != null && m.GetType().Name == "Sadle"
			select m).ToArray();
		foreach (MonoBehaviour monoBehaviour in array)
		{
			Collider[] components = monoBehaviour.GetComponents<Collider>();
			for (int num = 0; num < components.Length; num++)
			{
				components[num].enabled = false;
			}
			UnityEngine.Object.DestroyImmediate(monoBehaviour);
		}
		LODGroup[] componentsInChildren4 = gameObject3.GetComponentsInChildren<LODGroup>(includeInactive: true);
		for (int i = 0; i < componentsInChildren4.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren4[i]);
		}
		CharacterDrop component2 = gameObject3.GetComponent<CharacterDrop>();
		if (component2 != null)
		{
			component2.m_drops.Clear();
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine(Tr.T("Stone Stag (base Moose, level reference Seeker)"));
		stringBuilder.AppendLine(Tr.F("Faction {0} (Fenring Cultist)", humanoid.m_faction));
		stringBuilder.AppendLine(Tr.F("HP {0}, attacks x{1} as slash, always level 1", humanoid.m_health, 0.5462069f.ToString("0.000")));
		List<GameObject> list = new List<GameObject>();
		GameObject[] defaultItems = humanoid.m_defaultItems;
		foreach (GameObject gameObject4 in defaultItems)
		{
			if (!(gameObject4 == null))
			{
				ItemDrop itemDrop = gameObject4.GetComponent<ItemDrop>() ?? throw new InvalidOperationException("Attack item missing ItemDrop: " + gameObject4.name);
				GameObject gameObject5 = UnityEngine.Object.Instantiate(gameObject4, gameObject2.transform, worldPositionStays: false);
				gameObject5.name = "IT_StoneStag_" + gameObject4.name;
				ItemDrop component3 = gameObject5.GetComponent<ItemDrop>();
				component3.m_itemData = itemDrop.m_itemData.Clone();
				ItemDrop.ItemData.SharedData sharedData = (ItemDrop.ItemData.SharedData)AccessTools.Method(typeof(object), "MemberwiseClone").Invoke(itemDrop.m_itemData.m_shared, null);
				float totalDamage = sharedData.m_damages.GetTotalDamage();
				sharedData.m_attack = sharedData.m_attack.Clone();
				sharedData.m_attack.m_attackRange *= 0.57f;
				sharedData.m_aiAttackRange *= 0.57f;
				if (gameObject4.name.Contains("sweep"))
				{
					sharedData.m_attackForce = 140f;
					sharedData.m_attack.m_staggerMultiplier = 1.5f;
				}
				sharedData.m_damages = new HitData.DamageTypes
				{
					m_slash = (gameObject4.name.Contains("sweep") ? 92f : (gameObject4.name.Contains("hooves") ? 105f : 99f))
				};
				sharedData.m_damagesPerLevel = default;
				component3.m_itemData.m_shared = sharedData;
				component3.m_itemData.m_dropPrefab = gameObject5;
				list.Add(gameObject5);
				stringBuilder.AppendLine(Tr.F("  {0}: {1}, slash {2} (was {3})", gameObject5.name, sharedData.m_attack.m_attackAnimation, sharedData.m_damages.m_slash.ToString("0.0"), totalDamage.ToString("0")));
			}
		}
		StoneKit.itemPrefabs.AddRange(list);
		humanoid.m_defaultItems = list.ToArray();
		humanoid.m_randomWeapon = new GameObject[0];
		humanoid.m_randomArmor = new GameObject[0];
		humanoid.m_randomShield = new GameObject[0];
		humanoid.m_randomSets = new Humanoid.ItemSet[0];
		Animator animator = gameObject3.GetComponentInChildren<Animator>(includeInactive: true) ?? throw new InvalidOperationException("Moose Animator missing.");
		animator.transform.localScale *= 0.57f;
		StoneKit.ApplySkin(gameObject3, data, material, owned);
		animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
		CapsuleCollider component4 = gameObject3.GetComponent<CapsuleCollider>();
		if (component4 != null)
		{
			component4.direction = 1;
			component4.radius = 0.44f;
			component4.height = 2.15f;
			component4.center = new Vector3(0f, 1.1f, 0f);
		}
		Dictionary<string, Transform> dictionary = new Dictionary<string, Transform>();
		Transform[] componentsInChildren5 = gameObject3.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform in componentsInChildren5)
		{
			if (!dictionary.ContainsKey(transform.name))
			{
				dictionary[transform.name] = transform;
			}
		}
		RnrNeckDriver rnrNeckDriver = gameObject3.AddComponent<RnrNeckDriver>();
		Quaternion quaternion = Quaternion.Inverse(gameObject3.transform.rotation);
		rnrNeckDriver.Bones = new Transform[StagPose.Bones.Length];
		rnrNeckDriver.Rest = new Quaternion[StagPose.Bones.Length];
		rnrNeckDriver.Sculpt = new Quaternion[StagPose.Bones.Length];
		rnrNeckDriver.Untwist = new float[StagPose.Bones.Length];
		for (int num2 = 0; num2 < StagPose.Bones.Length; num2++)
		{
			if (!dictionary.TryGetValue(StagPose.Bones[num2].Name, out rnrNeckDriver.Bones[num2]))
			{
				throw new InvalidOperationException("Moose bone missing: " + StagPose.Bones[num2].Name);
			}
			rnrNeckDriver.Rest[num2] = quaternion * rnrNeckDriver.Bones[num2].rotation;
			rnrNeckDriver.Sculpt[num2] = StagPose.Bones[num2].Sculpt;
			rnrNeckDriver.Untwist[num2] = StagPose.Bones[num2].Untwist;
		}
		rnrNeckDriver.HeadYaw = -77.005f;
		gameObject3.AddComponent<RnrStoneCreature>();
		gameObject3.AddComponent<RnrSidestep>();
		gameObject3.AddComponent<RnrLevelLock>();
		foreach (GameObject item in list)
		{
			StoneKit.RegisterScene(scene, item);
		}
		GameObject ragdoll = StoneKit.BuildRagdoll(scene, gameObject, gameObject3, "IT_StoneStag_Ragdoll", data, material, animator.transform.name, 0.57f, null);
		humanoid.m_deathEffects = StoneKit.BuildDeathEffects(humanoid.m_deathEffects, ragdoll);
		StoneKit.RegisterScene(scene, gameObject3);
		StoneKit.RegisterItems(ObjectDB.instance);
		report = stringBuilder.ToString().TrimEnd();
		StoneKit.Log.LogDebug(report);
	}
}
