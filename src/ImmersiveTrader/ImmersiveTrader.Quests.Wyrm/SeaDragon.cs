using System;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Quests.Wyrm;

internal static class SeaDragon
{
	internal const string Id = "IT_SeaDragon";

	internal const string PoisonId = "IT_BilePoison";

	internal static GameObject Prefab;

	internal static GameObject Ball;

	internal static ItemDrop.ItemData.SharedData SpitShared;

	internal static void Register()
	{
		ItSeaDragonPoison itSeaDragonPoison = ScriptableObject.CreateInstance<ItSeaDragonPoison>();
		itSeaDragonPoison.name = "IT_BilePoison";
		itSeaDragonPoison.m_name = "$se_poison_name";
		itSeaDragonPoison.m_tooltip = "$se_poison_tooltip";
		itSeaDragonPoison.m_damageInterval = 1f;
		itSeaDragonPoison.m_baseTTL = 5f;
		itSeaDragonPoison.m_TTLPerDamagePlayer = 0f;
		itSeaDragonPoison.m_TTLPerDamage = 0f;
		itSeaDragonPoison.m_TTLPower = 1f;
		ItemManager.Instance.AddStatusEffect(new CustomStatusEffect(itSeaDragonPoison, fixReference: false));
		GameObject prefab = PrefabManager.Instance.GetPrefab("BonemawSerpent_projectile");
		if (!prefab)
		{
			throw new Exception("BonemawSerpent_projectile missing");
		}
		Ball = PrefabManager.Instance.CreateClonedPrefab("IT_bile_ball", prefab);
		Projectile component = Ball.GetComponent<Projectile>();
		component.m_gravity = 12f;
		component.m_ttl = 12f;
		component.m_aoe = 2.5f;
		component.m_statusEffect = "IT_BilePoison";
		component.m_canHitWater = true;
		component.m_hitWaterEffects = component.m_hitEffects;
		component.m_spawnOnHit = null;
		component.m_spawnOnHitChance = 0f;
		PrefabManager.Instance.AddPrefab(new CustomPrefab(Ball, fixReference: false));
		WyrmCreatures.Registered++;
		GameObject gameObject = WyrmCreatures.Item("Serpent_taunt", "IT_SeaDragon_scream", (ItemDrop.ItemData.SharedData s) =>
		{
			s.m_damages = default;
			s.m_damagesPerLevel = default;
			s.m_aiAttackInterval = 14f;
			s.m_aiAttackRange = 40f;
			s.m_aiAttackRangeMin = 7f;
			s.m_aiAttackMaxAngle = 60f;
			s.m_attack.m_attackType = Attack.AttackType.None;
			SpitShared = s;
		});
		GameObject prefab2 = PrefabManager.Instance.GetPrefab("Serpent_attack");
		if (!prefab2)
		{
			throw new Exception("Serpent_attack missing");
		}
		GameObject gameObject2 = PrefabManager.Instance.CreateClonedPrefab("IT_SeaDragon", "Serpent");
		Humanoid component2 = gameObject2.GetComponent<Humanoid>();
		component2.m_name = Tr.T("Sea Dragon");
		component2.m_defeatSetGlobalKey = "";
		component2.m_health = 550f;
		component2.m_defaultItems = new GameObject[2] { prefab2, gameObject };
		WyrmCreatures.Dress(gameObject2, component2, 1f, air: false, WyrmCreatures.HitLayer, "bile");
		gameObject2.GetComponentInChildren<WyrmBody>(includeInactive: true).Wave = 0.6f;
		gameObject2.AddComponent<SeaDragonBrain>();
		PrefabManager.Instance.AddPrefab(new CustomPrefab(gameObject2, fixReference: false));
		WyrmCreatures.Registered++;
		Prefab = gameObject2;
		Plugin.Instance.LoggerGarden("SeaDragon: registered (body " + WyrmModel.Load("bile").Spine + " joints)");
	}
}
