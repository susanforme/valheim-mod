using System.Collections.Generic;
using EpicLoot.General;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot;

public static class StaffRoles
{
	private sealed class Profile
	{
		public readonly HashSet<StaffRole> Roles = new HashSet<StaffRole>();

		public HitData.DamageTypes Dealt;
	}

	[HarmonyPatch(typeof(ObjectDB), "Awake")]
	private static class ObjectDB_Awake_Patch
	{
		private static void Prefix()
		{
			Cache.Clear();
		}
	}

	private const int MaxSpawnDepth = 4;

	private static readonly Dictionary<ItemDrop.ItemData.SharedData, Profile> Cache = new Dictionary<ItemDrop.ItemData.SharedData, Profile>();

	public static bool IsStaff(ItemDrop.ItemData item)
	{
		Skills.SkillType skillType = item.m_shared.m_skillType;
		if (skillType != Skills.SkillType.BloodMagic)
		{
			return skillType == Skills.SkillType.ElementalMagic;
		}
		return true;
	}

	public static bool HasAnyRole(ItemDrop.ItemData item, List<StaffRole> roles)
	{
		HashSet<StaffRole> roles2 = GetRoles(item);
		foreach (StaffRole role in roles)
		{
			if (roles2.Contains(role))
			{
				return true;
			}
		}
		return false;
	}

	public static HashSet<StaffRole> GetRoles(ItemDrop.ItemData item)
	{
		return GetProfile(item).Roles;
	}

	public static HitData.DamageTypes GetDealtDamage(ItemDrop.ItemData item)
	{
		return GetProfile(item).Dealt;
	}

	private static Profile GetProfile(ItemDrop.ItemData item)
	{
		if (!Cache.TryGetValue(item.m_shared, out var value))
		{
			value = Classify(item.m_shared);
			Cache[item.m_shared] = value;
		}
		return value;
	}

	public static bool CarriesOwnDamage(Character owner, HitData hitData, ItemDrop.ItemData item)
	{
		if (hitData == null && item?.m_shared != null && owner != null && owner == Player.m_localPlayer)
		{
			return IsStaff(item);
		}
		return false;
	}

	private static Profile Classify(ItemDrop.ItemData.SharedData shared)
	{
		Profile profile = new Profile
		{
			Dealt = shared.m_damages
		};
		if (shared.m_damages.EpicLootGetTotalDamage() > 0f)
		{
			profile.Roles.Add(StaffRole.Damage);
		}
		HashSet<GameObject> visited = new HashSet<GameObject>();
		Inspect(shared.m_attack?.m_attackProjectile, spawned: false, receivesHitData: true, 0, visited, profile);
		Inspect(shared.m_secondaryAttack?.m_attackProjectile, spawned: false, receivesHitData: true, 0, visited, profile);
		if (profile.Roles.Count == 0)
		{
			profile.Roles.Add(StaffRole.Support);
		}
		return profile;
	}

	private static void Inspect(GameObject prefab, bool spawned, bool receivesHitData, int depth, HashSet<GameObject> visited, Profile profile)
	{
		if (prefab == null || depth > 4 || !visited.Add(prefab))
		{
			return;
		}
		IProjectile projectile = (spawned ? prefab.GetComponentInChildren<IProjectile>() : prefab.GetComponent<IProjectile>());
		if (!(projectile is SpawnAbility))
		{
			if (!(projectile is Aoe aoe))
			{
				if (projectile is Projectile projectile2)
				{
					if (!receivesHitData && projectile2.m_damage.EpicLootGetTotalDamage() > 0f)
					{
						profile.Roles.Add(StaffRole.Damage);
						profile.Dealt.Add(projectile2.m_damage);
					}
					Inspect(projectile2.m_spawnOnHit, spawned: true, projectile2.m_projectilesInheritHitData, depth + 1, visited, profile);
				}
			}
			else if (!receivesHitData && aoe.m_hitEnemy && aoe.m_damage.EpicLootGetTotalDamage() > 0f)
			{
				profile.Roles.Add(StaffRole.Damage);
				profile.Dealt.Add(aoe.m_damage);
			}
		}
		else
		{
			profile.Roles.Add(StaffRole.Summon);
		}
	}
}
